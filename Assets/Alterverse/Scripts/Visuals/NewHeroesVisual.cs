using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using Alterverse.Characters;
using Alterverse.Combat;
using Alterverse.Multiplayer;
using UnityEngine;
using UnityEngine.Rendering;

namespace Alterverse.Visuals
{
    internal sealed class AuthoredRigModel
    {
        [Serializable] private sealed class Bone { public string name; public int parent; public float[] pose; }
        [Serializable] private sealed class Submesh { public int[] triangles; }
        [Serializable] internal sealed class Clip
        {
            public string name; public int fps, frames; public float[] poses;
            public float length => (frames - 1) / (float)fps;
        }
        [Serializable] private sealed class Data
        {
            public int version; public Bone[] bones, sockets; public string[] materials;
            public float[] vertices, normals, uvs; public int[] boneIndices; public Submesh[] submeshes; public Clip[] clips;
        }

        private static readonly Dictionary<string, Data> dataCache = new();
        private static readonly Dictionary<string, Mesh> meshCache = new();

        private readonly Data data;
        private readonly Transform[] bones;
        private readonly Vector3[] restPositions;
        private readonly Quaternion[] restRotations;
        private readonly bool[] upperBody;

        internal GameObject Root { get; }
        internal Clip[] Clips => data.clips;
        internal string[] MaterialNames => data.materials;
        internal Transform[] Bones => bones;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (var m in meshCache.Values) if (m != null) UnityEngine.Object.Destroy(m);
            meshCache.Clear();
            dataCache.Clear();
        }

        private AuthoredRigModel(Data data, GameObject root, Transform[] bones)
        {
            this.data = data;
            Root = root;
            this.bones = bones;
            restPositions = new Vector3[bones.Length];
            restRotations = new Quaternion[bones.Length];
            upperBody = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                restPositions[i] = V(data.bones[i].pose);
                restRotations[i] = Q(data.bones[i].pose);
                int parent = data.bones[i].parent;
                upperBody[i] = data.bones[i].name == "Chest" || (parent >= 0 && upperBody[parent]);
            }
        }

        private static Vector3 V(float[] a, int i = 0) => new Vector3(a[i], a[i + 1], a[i + 2]);
        private static Quaternion Q(float[] a, int i = 0) => new Quaternion(a[i + 3], a[i + 4], a[i + 5], a[i + 6]);
        private static bool Finite(float[] a) { if (a == null) return false; foreach (float f in a) if (float.IsNaN(f) || float.IsInfinity(f)) return false; return true; }

        private static bool Valid(Data d)
        {
            if (d == null || d.version != 1 || d.bones == null || d.bones.Length != 19 || d.vertices == null || d.vertices.Length == 0 || d.vertices.Length % 3 != 0 || d.vertices.Length > 2000000 || d.normals == null || d.normals.Length != d.vertices.Length || d.uvs == null || d.uvs.Length != d.vertices.Length / 3 * 2 || d.boneIndices == null || d.boneIndices.Length != d.vertices.Length / 3 || d.materials == null || d.submeshes == null || d.materials.Length != d.submeshes.Length || d.clips == null || d.clips.Length != 15 || d.sockets == null) return false;
            if (!Finite(d.vertices) || !Finite(d.normals) || !Finite(d.uvs)) return false;
            for (int i = 0; i < d.bones.Length; i++) { var b = d.bones[i]; if (b == null || string.IsNullOrEmpty(b.name) || b.parent < -1 || b.parent >= i || b.pose == null || b.pose.Length != 7 || !Finite(b.pose)) return false; }
            foreach (var b in d.sockets) if (b == null || b.parent < -1 || b.parent >= d.bones.Length || b.pose == null || b.pose.Length != 7 || !Finite(b.pose)) return false;
            foreach (int b in d.boneIndices) if (b < 0 || b >= d.bones.Length) return false;
            foreach (var sub in d.submeshes) { if (sub?.triangles == null || sub.triangles.Length % 3 != 0) return false; foreach (int i in sub.triangles) if (i < 0 || i >= d.boneIndices.Length) return false; }
            foreach (var clip in d.clips) if (clip == null || string.IsNullOrEmpty(clip.name) || clip.fps <= 0 || clip.frames < 2 || clip.poses == null || clip.poses.Length != clip.frames * d.bones.Length * 7 || !Finite(clip.poses)) return false;
            return true;
        }

        private static bool Load(string folder)
        {
            if (meshCache.TryGetValue(folder, out var existingMesh) && existingMesh != null && dataCache.ContainsKey(folder)) return true;
            var source = Resources.Load<TextAsset>(folder + "/Model") ?? Resources.Load<TextAsset>("Bolt7/Model");
            if (source == null) return false;
            try
            {
                Data d;
                using (var zip = new GZipStream(new MemoryStream(source.bytes), CompressionMode.Decompress))
                using (var reader = new StreamReader(zip)) d = JsonUtility.FromJson<Data>(reader.ReadToEnd());
                if (!Valid(d)) throw new InvalidDataException("invalid mesh, skeleton or authored pose data");
                int count = d.boneIndices.Length;
                var vertices = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count]; var weights = new BoneWeight[count];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = V(d.vertices, i * 3);
                    normals[i] = V(d.normals, i * 3);
                    uv[i] = new Vector2(d.uvs[i * 2], d.uvs[i * 2 + 1]);
                    weights[i] = new BoneWeight { boneIndex0 = d.boneIndices[i], weight0 = 1f };
                }
                var rest = new Matrix4x4[d.bones.Length]; var bind = new Matrix4x4[rest.Length];
                for (int i = 0; i < rest.Length; i++)
                {
                    var b = d.bones[i];
                    var local = Matrix4x4.TRS(V(b.pose), Q(b.pose), Vector3.one);
                    rest[i] = b.parent >= 0 ? rest[b.parent] * local : local;
                    bind[i] = rest[i].inverse;
                }
                var m = new Mesh { name = folder + "_AuthoredRuntimeMesh", indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.vertices = vertices; m.normals = normals; m.uv = uv; m.boneWeights = weights; m.bindposes = bind; m.subMeshCount = d.submeshes.Length;
                for (int i = 0; i < d.submeshes.Length; i++) m.SetTriangles(d.submeshes[i].triangles, i, false);
                m.RecalculateBounds(); m.RecalculateTangents();
                dataCache[folder] = d;
                meshCache[folder] = m;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("DF " + folder + " model: " + error.Message);
                return false;
            }
        }

        private static Transform Part(Bone b, Transform parent, int layer)
        {
            var go = new GameObject(b.name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = V(b.pose);
            go.transform.localRotation = Q(b.pose);
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        internal static AuthoredRigModel Create(string folder, Transform parent)
        {
            if (!Load(folder)) return null;
            var d = dataCache[folder];
            var m = meshCache[folder];
            var root = new GameObject(folder.ToUpperInvariant() + "_AuthoredModel");
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var bones = new Transform[d.bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var b = d.bones[i];
                bones[i] = Part(b, b.parent >= 0 ? bones[b.parent] : root.transform, root.layer);
            }
            foreach (var b in d.sockets) Part(b, b.parent >= 0 ? bones[b.parent] : root.transform, root.layer);
            var body = new GameObject(folder + "_LOD0");
            body.layer = root.layer;
            body.transform.SetParent(root.transform, false);
            var skin = body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = m;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.quality = SkinQuality.Bone1;
            skin.updateWhenOffscreen = true;
            skin.localBounds = new Bounds(new Vector3(0, 1.5f, 0), Vector3.one * 6f);
            skin.sharedMaterials = new Material[d.materials.Length];
            return new AuthoredRigModel(d, root, bones);
        }

        internal void ResetToBindPose()
        {
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                bones[i].localPosition = restPositions[i];
                bones[i].localRotation = restRotations[i];
            }
        }

        internal void Sample(Clip clip, float seconds, bool upperBodyOnly = false)
        {
            float frame = Mathf.Clamp(seconds * clip.fps, 0, clip.frames - 1);
            int a = Mathf.FloorToInt(frame), b = Mathf.Min(a + 1, clip.frames - 1);
            float t = frame - a;
            for (int i = 0; i < bones.Length; i++)
            {
                if (upperBodyOnly && !upperBody[i]) continue;
                int from = (a * bones.Length + i) * 7, to = (b * bones.Length + i) * 7;
                bones[i].localPosition = Vector3.Lerp(V(clip.poses, from), V(clip.poses, to), t);
                bones[i].localRotation = Quaternion.Slerp(Q(clip.poses, from), Q(clip.poses, to), t);
            }
        }
    }

    [DefaultExecutionOrder(1100)]
    public sealed class NewHeroVisual : MonoBehaviour
    {
        public const float ModelScale = 0.85f;
        private static Texture2D microNormalMap;
        private static Texture2D solarBaseMap;
        private static Texture2D kryosBaseMap;

        private readonly Dictionary<string, AuthoredRigModel.Clip> clips = new();
        private AuthoredRigModel model;
        private Transform visualRoot, modelTransform, gatlingMuzzle, grenadeMuzzle, heavyContact, vfxCore;
        private Vector3 basePosition;
        private HeroMotor motor;
        private HeroLocomotion locomotion;
        private Health health;
        private HeroIdentity identity;
        private CoopHeroSlot replicaSlot;
        private readonly HeroPresentationBuffer presentation = new();
        private Vector3 lastPosition, snapshotPosition, smoothPlanarVelocity, displayedTravelDirection;
        private bool hasLastPosition, hasSnapshotPosition, wasDead;
        private float displayedSpeed, walkTime, gaitPhase, locomotionWeight, runBlend;
        private float previousHeading, smoothedBank, leanPitch;
        private Material[] materials;

        // Skeletal joints for fluid locomotion v2 + dynamic combat choreography
        private Transform rootBone, pelvisBone, chestBone, headBone;
        private Transform shoulderL, upperArmL, weaponL;
        private Transform shoulderR, upperArmR, weaponR;
        private Vector3 pelvisRestLocalPos;
        private readonly Transform[] legBones = new Transform[6];
        private readonly Quaternion[] legAnatomicalOffset = new Quaternion[6];
        private readonly Quaternion[] legSampledPose = new Quaternion[6];
        private readonly LocomotionAnimationLibrary.Clip[] locoClips = new LocomotionAnimationLibrary.Clip[5];
        private readonly float[] locoWeights = new float[5];
        private readonly float[] locoStrides = new float[5];
        private float legLength = 0.95f;
        private bool locoReady;

        // Combat action state (-1 = none, 0 = Basic, 1 = Q, 2 = W, 3 = E, 4 = R)
        private int activeAction = -1;
        private int basicSerial;
        private float actionStarted = -100f;
        private float actionDuration;
        private float actionContact;
        private float hitStarted = -100f;
        private float hitUntil = -100f;
        private float hitSide;

        private bool RemoteReplica => replicaSlot != null && CoopAuthority.Active &&
            !CoopAuthority.LocalHasServerAuthority && !replicaSlot.IsLocalHuman;

        public bool HasNetworkPresentation => isActiveAndEnabled && visualRoot != null && RemoteReplica && presentation.Ready;
        public Vector3 PresentedPosition { get; private set; }
        public Quaternion PresentedRotation { get; private set; } = Quaternion.identity;

        public Transform GatlingMuzzle => gatlingMuzzle != null ? gatlingMuzzle : transform;
        public Transform GrenadeMuzzle => grenadeMuzzle != null ? grenadeMuzzle : transform;
        public Transform HeavyContact => heavyContact != null ? heavyContact : transform;
        public Transform VfxCore => vfxCore != null ? vfxCore : transform;
        public Transform WeaponRoot => visualRoot != null ? visualRoot : transform;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (microNormalMap != null) Destroy(microNormalMap);
            if (solarBaseMap != null) Destroy(solarBaseMap);
            if (kryosBaseMap != null) Destroy(kryosBaseMap);
            microNormalMap = null;
            solarBaseMap = null;
            kryosBaseMap = null;
        }

        public static void NotifyBasicShot(GameObject actor) => actor?.GetComponent<NewHeroVisual>()?.TriggerBasic();
        public static void NotifySkill(GameObject actor, int slot) => actor?.GetComponent<NewHeroVisual>()?.TriggerSkill(slot);

        public static NewHeroVisual Create(GameObject actor)
        {
            if (actor == null) return null;
            var v = actor.GetComponent<NewHeroVisual>() ?? actor.AddComponent<NewHeroVisual>();
            v.EnsureBuilt();
            return v;
        }

        public void ReceivePresentationSnapshot(Vector3 position, Quaternion rotation, bool discontinuity, bool forcedMoving, float sampledAt = float.NaN)
        {
            replicaSlot ??= GetComponent<CoopHeroSlot>();
            if (!RemoteReplica) return;
            bool reset = discontinuity || !presentation.Ready;
            if (float.IsNaN(sampledAt)) presentation.Push(position, rotation, Time.unscaledTime, reset);
            else presentation.PushRemote(position, rotation, sampledAt, Time.unscaledTime, reset);
            if (reset)
            {
                PresentedPosition = lastPosition = position;
                PresentedRotation = rotation;
                displayedSpeed = walkTime = locomotionWeight = 0f;
            }
        }

        private void Awake() => EnsureBuilt();
        private void Start() => EnsureBuilt();

        public void EnsureBuilt()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { enabled = false; return; }
            identity = GetComponent<HeroIdentity>();
            motor = GetComponent<HeroMotor>();
            locomotion = GetComponent<HeroLocomotion>();
            if (health != null) health.Damaged -= OnDamaged;
            health = GetComponent<Health>();
            if (health != null) health.Damaged += OnDamaged;
            replicaSlot = GetComponent<CoopHeroSlot>();
            if (visualRoot != null && model != null) return;

            Transform old = transform.Find("StylizedHeroVisual");
            if (old != null) Destroy(old.gameObject);
            Transform oldRig = transform.Find("DF_VisualRoot");
            if (oldRig != null) Destroy(oldRig.gameObject);

            var root = new GameObject("DF_VisualRoot");
            root.layer = gameObject.layer;
            visualRoot = root.transform;
            visualRoot.SetParent(transform, false);
            visualRoot.localPosition = Vector3.down * 0.98f;
            visualRoot.localScale = Vector3.one * ModelScale;
            basePosition = visualRoot.localPosition;

            HeroId hero = identity != null ? identity.Hero : HeroId.Solaris;
            string folder = hero == HeroId.Kryos ? "Kryos" : "Solaris";
            model = AuthoredRigModel.Create(folder, visualRoot);
            if (model == null) return;
            modelTransform = model.Root.transform;

            ConfigureMaterials(model.Root, hero);
            gatlingMuzzle = FindDeep(modelTransform, "socket_gatling_muzzle");
            grenadeMuzzle = FindDeep(modelTransform, "socket_grenade_muzzle");
            heavyContact = FindDeep(modelTransform, "socket_heavy_contact");
            vfxCore = FindDeep(modelTransform, "socket_vfx_core");

            clips.Clear();
            foreach (var clip in model.Clips)
                if (clip != null && !string.IsNullOrEmpty(clip.name))
                    clips[clip.name] = clip;

            InitializeLocomotionAndCombatRig();
            GroundedIdle();
            GetComponent<OriginalWeaponColorwayState>()?.Sync(identity);
        }

        private void InitializeLocomotionAndCombatRig()
        {
            if (model == null || modelTransform == null) return;
            model.ResetToBindPose();

            rootBone = FindDeep(modelTransform, "Root");
            pelvisBone = FindDeep(modelTransform, "Pelvis");
            chestBone = FindDeep(modelTransform, "Chest");
            headBone = FindDeep(modelTransform, "Head");
            shoulderL = FindDeep(modelTransform, "Shoulder.L");
            upperArmL = FindDeep(modelTransform, "UpperArm.L");
            weaponL = FindDeep(modelTransform, "Weapon.L");
            shoulderR = FindDeep(modelTransform, "Shoulder.R");
            upperArmR = FindDeep(modelTransform, "UpperArm.R");
            weaponR = FindDeep(modelTransform, "Weapon.R");

            if (pelvisBone != null) pelvisRestLocalPos = pelvisBone.localPosition;

            string[] legNames = { "Thigh.L", "Shin.L", "Foot.L", "Thigh.R", "Shin.R", "Foot.R" };
            for (int i = 0; i < 6; i++)
            {
                legBones[i] = FindDeep(modelTransform, legNames[i]);
                if (legBones[i] == null) return;
            }

            legLength = (Vector3.Distance(legBones[0].position, legBones[1].position) +
                         Vector3.Distance(legBones[1].position, legBones[2].position) +
                         Vector3.Distance(legBones[3].position, legBones[4].position) +
                         Vector3.Distance(legBones[4].position, legBones[5].position)) * 0.5f;
            if (legLength < 0.05f) legLength = 0.95f;

            for (int i = 0; i < 6; i++)
            {
                Vector3 along = (i == 2 || i == 5)
                    ? modelTransform.forward - modelTransform.up * 0.3f
                    : legBones[i + 1].position - legBones[i].position;
                Quaternion frame = CombatAnimationLibrary.Frame(modelTransform.InverseTransformDirection(along), Vector3.forward);
                legAnatomicalOffset[i] = Quaternion.Inverse(frame) * Quaternion.Inverse(modelTransform.rotation) * legBones[i].rotation;
            }

            if (LocomotionAnimationLibrary.Ready)
            {
                string[] clipNames = { "walk", "run", "left", "right", "back" };
                bool allFound = true;
                for (int i = 0; i < 5; i++)
                {
                    locoClips[i] = LocomotionAnimationLibrary.Find(clipNames[i]);
                    if (locoClips[i] == null) allFound = false;
                }
                if (allFound)
                {
                    CalibrateLocomotionStrides();
                    locoReady = true;
                    Debug.Log("DF: locomotion v2 coherent native FK active on " +
                        (identity != null ? identity.DisplayName : name) +
                        " (Quaternius walk/sprint, directional CC0 steps; native stride/sole/pelvis).", this);
                }
            }
        }

        private void CalibrateLocomotionStrides()
        {
            var rest = new Quaternion[6];
            for (int b = 0; b < 6; b++) rest[b] = legBones[b].localRotation;
            Vector3[] directions = { Vector3.forward, Vector3.forward, -Vector3.right, Vector3.right, -Vector3.forward };
            try
            {
                for (int c = 0; c < 5; c++)
                {
                    int count = locoClips[c].frames - 1;
                    var samples = new float[count * 2];
                    Vector3 along = modelTransform.rotation * directions[c];
                    for (int f = 0; f < count; f++)
                    {
                        float phase = (float)f / count;
                        for (int b = 0; b < 6; b++)
                            legBones[b].rotation = modelTransform.rotation * locoClips[c].Rotation(b, phase) * legAnatomicalOffset[b];
                        for (int s = 0; s < 2; s++)
                            samples[f * 2 + s] = Vector3.Dot(legBones[s * 3 + 2].position - legBones[s * 3].position, along);
                    }
                    var distances = new List<float>();
                    for (int f = 0; f < count; f++)
                    {
                        int next = (f + 1) % count;
                        for (int s = 0; s < 2; s++)
                        {
                            if (locoClips[c].Contact(s, (float)f / count) >= 0.5f &&
                                locoClips[c].Contact(s, (float)next / count) >= 0.5f)
                            {
                                float d = -(samples[next * 2 + s] - samples[f * 2 + s]) * count;
                                if (d > legLength * 0.1f) distances.Add(d);
                            }
                        }
                    }
                    distances.Sort();
                    locoStrides[c] = distances.Count > 0 ? distances[distances.Count / 2] : legLength * locoClips[c].stride;
                }
            }
            finally
            {
                for (int b = 0; b < 6; b++) legBones[b].localRotation = rest[b];
            }
        }

        private void OnDamaged(float applied, float absorbed, GameObject source)
        {
            if (applied <= 0f && absorbed <= 0f) return;
            hitStarted = Time.time;
            hitUntil = Time.time + 0.34f;
            hitSide = 0f;
            if (source != null)
            {
                Vector3 localSource = transform.InverseTransformPoint(source.transform.position);
                hitSide = Mathf.Abs(localSource.x) < 0.05f ? 0f : Mathf.Sign(localSource.x);
            }
        }

        private void GroundedIdle()
        {
            activeAction = -1;
            actionStarted = -100f;
            walkTime = displayedSpeed = locomotionWeight = runBlend = gaitPhase = smoothedBank = leanPitch = 0f;
            lastPosition = transform.position;
            hasLastPosition = true;
            displayedTravelDirection = transform.forward;
            previousHeading = transform.eulerAngles.y;
            presentation.Clear();
            PresentedPosition = transform.position;
            PresentedRotation = transform.rotation;
            if (visualRoot != null)
            {
                visualRoot.localPosition = basePosition;
                visualRoot.localRotation = Quaternion.identity;
            }
            model?.ResetToBindPose();
            ApplyStandingGuard(0f);
        }

        private void ConfigureMaterials(GameObject instance, HeroId hero)
        {
            var list = new List<Material>();
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                string[] names = model.MaterialNames;
                var mats = new Material[names.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    string matName = names[i] ?? "Armor";
                    var m = CreateHeroMaterial(hero, matName);
                    mats[i] = m;
                    list.Add(m);
                }
                renderer.sharedMaterials = mats;
            }
            materials = list.ToArray();
        }

        private static Texture2D EnsureMicroNormalMap()
        {
            if (microNormalMap != null) return microNormalMap;
            const int size = 256;
            microNormalMap = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "DF_HeroArmorMicroNormal",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float hexX = Mathf.Sin((u * 24f + (y & 1) * 0.5f) * Mathf.PI * 2f) * 0.14f;
                    float hexY = Mathf.Cos(v * 24f * Mathf.PI * 2f) * 0.14f;
                    float seamX = (x % 64 == 0) ? 0.32f : (x % 64 == 1) ? -0.32f : 0f;
                    float seamY = (y % 64 == 0) ? 0.32f : (y % 64 == 1) ? -0.32f : 0f;
                    float nx = Mathf.Clamp(hexX + seamX, -0.8f, 0.8f);
                    float ny = Mathf.Clamp(hexY + seamY, -0.8f, 0.8f);
                    float nz = Mathf.Sqrt(Mathf.Max(0.2f, 1f - nx * nx - ny * ny));
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt((nx * 0.5f + 0.5f) * 255f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((ny * 0.5f + 0.5f) * 255f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((nz * 0.5f + 0.5f) * 255f), 0, 255);
                    pixels[y * size + x] = new Color32(r, g, b, r);
                }
            }
            microNormalMap.SetPixels32(pixels);
            microNormalMap.Apply(true, false);
            return microNormalMap;
        }

        private static Texture2D EnsureSurfaceAlbedoMap(bool kryos)
        {
            ref Texture2D target = ref (kryos ? ref kryosBaseMap : ref solarBaseMap);
            if (target != null) return target;
            const int size = 256;
            target = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = kryos ? "DF_KryosSurfaceMap" : "DF_SolarisSurfaceMap",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float brushed = 0.94f + 0.06f * Mathf.Sin((u * 32f + v * 8f) * Mathf.PI * 2f);
                    float facet = kryos
                        ? 0.92f + 0.08f * Mathf.Abs(Mathf.Sin((u * 10f - v * 10f) * Mathf.PI))
                        : 0.93f + 0.07f * Mathf.Cos(u * 16f * Mathf.PI) * Mathf.Sin(v * 16f * Mathf.PI);
                    bool panelGroove = (x % 64 == 0) || (y % 64 == 0);
                    float shade = Mathf.Clamp01(brushed * facet * (panelGroove ? 0.82f : 1f));
                    byte c = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * size + x] = new Color32(c, c, c, 255);
                }
            }
            target.SetPixels32(pixels);
            target.Apply(true, false);
            return target;
        }

        private static Material CreateHeroMaterial(HeroId hero, string matName)
        {
            bool kryos = hero == HeroId.Kryos;
            Color baseCol;
            Color emission = Color.black;
            float metallic = 0.45f;
            float smoothness = 0.58f;

            if (matName.Contains("Amber") || matName.Contains("Eyes"))
            {
                baseCol = kryos ? new Color(0.24f, 0.94f, 1.00f) : new Color(1.00f, 0.62f, 0.12f);
                emission = kryos ? new Color(0.20f, 1.35f, 1.85f) : new Color(1.95f, 0.82f, 0.15f);
                metallic = 0.18f;
                smoothness = 0.86f;
            }
            else if (matName.Contains("Visor"))
            {
                baseCol = kryos ? new Color(0.10f, 0.78f, 0.98f) : new Color(1.00f, 0.38f, 0.08f);
                emission = kryos ? new Color(0.14f, 0.92f, 1.40f) : new Color(1.50f, 0.44f, 0.08f);
                metallic = 0.25f;
                smoothness = 0.88f;
            }
            else if (matName.Contains("Gold") || matName.Contains("Accent"))
            {
                baseCol = kryos ? new Color(0.76f, 0.89f, 0.98f) : new Color(0.96f, 0.72f, 0.22f);
                emission = kryos ? new Color(0.05f, 0.12f, 0.20f) : new Color(0.20f, 0.11f, 0.02f);
                metallic = 0.84f;
                smoothness = 0.74f;
            }
            else if (matName.Contains("Ivory") || matName.Contains("Armor"))
            {
                baseCol = kryos ? new Color(0.15f, 0.36f, 0.58f) : new Color(0.74f, 0.14f, 0.12f);
                metallic = 0.46f;
                smoothness = 0.62f;
            }
            else if (matName.Contains("Steel"))
            {
                baseCol = kryos ? new Color(0.32f, 0.45f, 0.58f) : new Color(0.26f, 0.20f, 0.22f);
                metallic = 0.78f;
                smoothness = 0.66f;
            }
            else
            {
                baseCol = kryos ? new Color(0.06f, 0.11f, 0.18f) : new Color(0.09f, 0.06f, 0.08f);
                metallic = 0.42f;
                smoothness = 0.46f;
            }

            Material m = RuntimeShaderLibrary.Create(baseCol, false, metallic, smoothness, emission);
            if (m == null)
            {
                Shader fallback = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(fallback);
            }
            m.name = hero + "_" + matName;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);

            Texture2D albedo = EnsureSurfaceAlbedoMap(kryos);
            if (albedo != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", albedo);
            }

            Texture2D normal = EnsureMicroNormalMap();
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
                if (m.HasProperty("_NormalEncoding")) m.SetFloat("_NormalEncoding", 0f);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.45f);
            }

            if (emission.maxColorComponent > 0.001f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return m;
        }

        private void TriggerBasic()
        {
            EnsureBuilt();
            bool kryos = identity != null && identity.Hero == HeroId.Kryos;
            basicSerial++;
            activeAction = 0;
            actionStarted = Time.time;
            actionContact = kryos ? NewHeroesBalance.KryosBasicWindup : NewHeroesBalance.SolarisBasicWindup;
            actionDuration = kryos ? 0.56f : 0.46f;
        }

        private void TriggerSkill(int slot)
        {
            EnsureBuilt();
            bool kryos = identity != null && identity.Hero == HeroId.Kryos;
            activeAction = Mathf.Clamp(slot + 1, 1, 4);
            actionStarted = Time.time;
            if (slot == 0)
            {
                actionContact = kryos ? NewHeroesBalance.KryosCleaveWindup : NewHeroesBalance.SolarisLanceWindup;
                actionDuration = kryos ? 0.64f : 0.54f;
            }
            else if (slot == 1)
            {
                actionContact = kryos ? 0.14f : 0.25f;
                actionDuration = kryos ? 0.58f : 0.64f;
            }
            else if (slot == 2)
            {
                actionContact = kryos ? NewHeroesBalance.KryosRushWindup : 0.10f;
                actionDuration = kryos ? 0.54f : 0.44f;
            }
            else
            {
                actionContact = kryos ? NewHeroesBalance.KryosZeroWindup : 0.35f;
                actionDuration = kryos ? 0.96f : 0.92f;
            }
        }

        private void LateUpdate()
        {
            if (model == null || modelTransform == null) return;
            float now = health == null ? Time.unscaledTime : Time.time;
            float dt = Mathf.Max(0.001f, health == null ? Time.unscaledDeltaTime : Time.deltaTime);

            Vector3 presented = transform.position;
            Quaternion rotation = transform.rotation;
            if (RemoteReplica && presentation.Ready)
                presentation.Evaluate(Time.unscaledTime, out presented, out rotation);
            PresentedPosition = presented;
            PresentedRotation = rotation;

            bool dead = health != null && health.IsDead;
            if (dead)
            {
                if (!wasDead)
                {
                    wasDead = true;
                    actionStarted = now;
                    actionDuration = clips.TryGetValue("Death", out var d) ? d.length : 1.5f;
                }
                if (visualRoot != null)
                {
                    visualRoot.localPosition = basePosition + transform.InverseTransformVector(presented - transform.position);
                    visualRoot.rotation = rotation;
                }
                Sample("Death", Mathf.Max(0f, now - actionStarted), false);
                return;
            }
            if (wasDead)
            {
                wasDead = false;
                GroundedIdle();
            }

            walkTime += dt;
            Vector3 velocity = ResolvePlanarVelocity(presented, dt);
            float rawSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            displayedSpeed = Mathf.Lerp(displayedSpeed, rawSpeed, 1f - Mathf.Exp(-16f * dt));

            float maxRunSpeed = locomotion != null ? Mathf.Max(3.5f, locomotion.RunningSpeed) : 5.2f;
            bool dashing = locomotion != null && locomotion.IsDashing;
            bool moving = displayedSpeed > 0.08f || dashing;

            if (velocity.sqrMagnitude > 0.01f)
                displayedTravelDirection = Vector3.Slerp(displayedTravelDirection, velocity.normalized, 1f - Mathf.Exp(-18f * dt));
            else
                displayedTravelDirection = Vector3.Slerp(displayedTravelDirection, rotation * Vector3.forward, 1f - Mathf.Exp(-10f * dt));

            float targetLocoWeight = dashing ? 0.35f : Mathf.Clamp01((displayedSpeed - 0.05f) / (maxRunSpeed * 0.38f));
            locomotionWeight = Mathf.MoveTowards(locomotionWeight, targetLocoWeight, dt * (targetLocoWeight > locomotionWeight ? 7.5f : 5.5f));
            runBlend = Mathf.Clamp01((displayedSpeed - maxRunSpeed * 0.42f) / (maxRunSpeed * 0.52f));

            // Turn rate banking & forward acceleration lean like Zhaev / HeroVisualMotion
            float heading = rotation.eulerAngles.y;
            float turnRate = Mathf.DeltaAngle(previousHeading, heading) / dt;
            previousHeading = heading;
            float targetBank = moving ? Mathf.Clamp(-turnRate * 0.032f, -9.5f, 9.5f) * locomotionWeight : 0f;
            smoothedBank = Mathf.Lerp(smoothedBank, targetBank, 1f - Mathf.Exp(-12f * dt));
            float targetLean = dashing ? 14f : locomotionWeight * Mathf.Lerp(3.5f, 8.5f, runBlend);
            leanPitch = Mathf.Lerp(leanPitch, targetLean, 1f - Mathf.Exp(-12f * dt));

            if (visualRoot != null)
            {
                visualRoot.localPosition = basePosition + transform.InverseTransformVector(presented - transform.position);
                visualRoot.rotation = rotation * Quaternion.Euler(leanPitch, 0f, smoothedBank);
            }

            // Start each frame from clean rest pose, then layer standing guard -> Quaternius/CC0 directional legs -> Upper-body gait -> Combat action -> Hit flinch
            model.ResetToBindPose();
            ApplyStandingGuard(walkTime);

            if (locomotionWeight > 0.002f)
            {
                ApplyDirectionalLocomotion(dt, rotation);
            }

            if (activeAction >= 0)
            {
                float age = now - actionStarted;
                if (age >= 0f && age < actionDuration)
                    ApplyCombatActionPose(activeAction, age);
                else
                    activeAction = -1;
            }

            if (now < hitUntil && hitUntil > hitStarted)
            {
                float ht = Mathf.Clamp01((now - hitStarted) / Mathf.Max(0.01f, hitUntil - hitStarted));
                float pulse = Mathf.Sin(ht * Mathf.PI) * (1f - ht * 0.45f);
                if (chestBone != null)
                    RotateWorld(chestBone, -11f * pulse, hitSide * 14f * pulse, -hitSide * 7f * pulse);
                if (headBone != null)
                    RotateWorld(headBone, -7f * pulse, -hitSide * 8f * pulse, 0f);
            }
        }

        private void ApplyStandingGuard(float t)
        {
            bool kryos = identity != null && identity.Hero == HeroId.Kryos;
            float breath = Mathf.Sin(t * 2.2f);
            float sway = Mathf.Cos(t * 1.4f);

            if (pelvisBone != null)
                pelvisBone.localPosition = pelvisRestLocalPos + new Vector3(0f, breath * 0.012f, 0f);

            if (kryos)
            {
                // Kryos Vane: Glacial Vanguard Tank ready guard — Aegis shield angled forward-left, Frost Halberd poised right
                if (chestBone != null) RotateWorld(chestBone, 3.5f + breath * 1.4f, -10f + sway * 1.2f, 0f);
                if (headBone != null) RotateWorld(headBone, -2f - breath * 0.8f, 10f - sway * 1.0f, 0f);
                if (upperArmL != null) RotateWorld(upperArmL, -22f + breath * 1.5f, 18f, -12f);
                if (weaponL != null) RotateWorld(weaponL, -18f, 22f, 0f);
                if (upperArmR != null) RotateWorld(upperArmR, -14f - breath * 1.5f, -12f, 14f);
                if (weaponR != null) RotateWorld(weaponR, -16f, -6f, 6f);
            }
            else
            {
                // Pyra Solaris: Solar Artillery Battle-Mage agile caster guard
                if (chestBone != null) RotateWorld(chestBone, 2.5f + breath * 1.6f, 6f + sway * 1.5f, 0f);
                if (headBone != null) RotateWorld(headBone, -1.5f - breath * 0.9f, -6f - sway * 1.2f, 0f);
                if (upperArmL != null) RotateWorld(upperArmL, -16f + breath * 2.0f, -10f, -14f);
                if (weaponL != null) RotateWorld(weaponL, -14f, 6f, -6f);
                if (upperArmR != null) RotateWorld(upperArmR, -18f - breath * 2.0f, 10f, 14f);
                if (weaponR != null) RotateWorld(weaponR, -14f, -6f, 6f);
            }
        }

        private void ApplyDirectionalLocomotion(float dt, Quaternion worldRotation)
        {
            Vector3 localDir = Quaternion.Inverse(worldRotation) * displayedTravelDirection;
            float forward = Mathf.Max(0f, localDir.z);
            float back = Mathf.Max(0f, -localDir.z);
            float left = Mathf.Max(0f, -localDir.x);
            float right = Mathf.Max(0f, localDir.x);
            float sum = forward + back + left + right;
            if (sum < 0.001f) { forward = sum = 1f; back = left = right = 0f; }

            locoWeights[0] = (forward / sum) * (1f - runBlend);
            locoWeights[1] = (forward / sum) * runBlend;
            locoWeights[2] = left / sum;
            locoWeights[3] = right / sum;
            locoWeights[4] = back / sum;

            float stride = 0f;
            if (locoReady)
            {
                for (int i = 0; i < 5; i++) stride += locoStrides[i] * locoWeights[i];
            }
            if (stride < 0.35f) stride = legLength * Mathf.Lerp(1.10f, 1.68f, runBlend);

            gaitPhase = Mathf.Repeat(gaitPhase + (displayedSpeed / stride) * dt * Mathf.PI * 2f, Mathf.PI * 2f);
            float normalizedPhase = Mathf.Repeat(gaitPhase / (Mathf.PI * 2f), 1f);

            if (locoReady)
            {
                float total = 0f;
                float pelvisOffsetNorm = 0f;
                for (int c = 0; c < 5; c++)
                {
                    float w = locoWeights[c];
                    if (w <= 0.00001f) continue;
                    float blend = w / (total + w);
                    for (int b = 0; b < 6; b++)
                    {
                        Quaternion rot = locoClips[c].Rotation(b, normalizedPhase);
                        legSampledPose[b] = total == 0f ? rot : Quaternion.Slerp(legSampledPose[b], rot, blend);
                    }
                    float srcLen = Mathf.Max(0.1f, locoClips[c].sourceLegLength);
                    float mean = locoClips[c].pelvisMean;
                    float h = mean + Mathf.Clamp(locoClips[c].PelvisHeight(normalizedPhase) - mean, -srcLen * 0.055f, srcLen * 0.055f);
                    pelvisOffsetNorm += (h / srcLen) * w;
                    total += w;
                }

                for (int b = 0; b < 6; b++)
                {
                    Quaternion targetRot = modelTransform.rotation * legSampledPose[b] * legAnatomicalOffset[b];
                    legBones[b].rotation = Quaternion.Slerp(legBones[b].rotation, targetRot, locomotionWeight);
                }

                if (pelvisBone != null)
                {
                    float bounce = Mathf.Sin(gaitPhase * 2f) * 0.032f * Mathf.Lerp(0.75f, 1.25f, runBlend);
                    pelvisBone.position += Vector3.up * ((pelvisOffsetNorm * legLength * 0.55f + bounce) * locomotionWeight);
                }
            }
            else if (clips.TryGetValue(runBlend > 0.45f ? "Run" : "Walk", out var fallbackClip))
            {
                model.Sample(fallbackClip, walkTime % Mathf.Max(0.1f, fallbackClip.length), false);
            }

            // Upper-body counter-rotation, hip twist, chest roll & arm stride swing (like Zhaev / HeroUpperBodyGait)
            HeroId hero = identity != null ? identity.Hero : HeroId.Solaris;
            float actionMask = activeAction >= 0 ? 0.20f : 1f;
            HeroUpperBodyGait.Pose gait = HeroUpperBodyGait.Sample(
                hero == HeroId.Kryos ? HeroId.Veyr : HeroId.Veyr,
                gaitPhase,
                locomotionWeight * actionMask,
                runBlend,
                localDir.z,
                localDir.x);

            float bodyScale = hero == HeroId.Kryos ? 1.15f : 1.30f;
            if (pelvisBone != null)
                RotateWorld(pelvisBone, 0f, gait.hipYaw * bodyScale, 0f);
            if (chestBone != null)
                RotateWorld(chestBone, gait.chestPitch * bodyScale, gait.chestYaw * bodyScale * 1.25f, gait.chestRoll * bodyScale);
            if (headBone != null)
                RotateWorld(headBone, -gait.chestPitch * 0.45f, gait.neckYaw * bodyScale, -gait.chestRoll * 0.4f);

            float armSwingScale = hero == HeroId.Kryos ? 1.35f : 1.65f;
            float leftShieldMask = hero == HeroId.Kryos ? 0.72f : 1.0f;
            if (upperArmL != null)
                RotateWorld(upperArmL, gait.leftShoulder * armSwingScale * leftShieldMask, 0f, 0f);
            if (weaponL != null)
                RotateWorld(weaponL, -gait.leftElbow * armSwingScale * leftShieldMask, 0f, 0f);
            if (upperArmR != null)
                RotateWorld(upperArmR, gait.rightShoulder * armSwingScale, 0f, 0f);
            if (weaponR != null)
                RotateWorld(weaponR, -gait.rightElbow * armSwingScale, 0f, 0f);
        }

        private void ApplyCombatActionPose(int action, float age)
        {
            bool kryos = identity != null && identity.Hero == HeroId.Kryos;
            float contact = Mathf.Max(0.04f, actionContact);
            float duration = Mathf.Max(contact + 0.08f, actionDuration);

            // 3-phase combat envelope: windup (-0.45..0) -> impact strike (0..+1.0) -> recovery (+1.0..0)
            float windupEnd = contact * 0.58f;
            float strikePeak = contact + (duration - contact) * 0.26f;
            float swing;
            float envelope;
            if (age < windupEnd)
            {
                float t = CombatMotion.Ease(age / Mathf.Max(0.001f, windupEnd));
                swing = Mathf.Lerp(0f, -0.52f, t);
                envelope = t;
            }
            else if (age < strikePeak)
            {
                float t = CombatMotion.Ease((age - windupEnd) / Mathf.Max(0.001f, strikePeak - windupEnd));
                swing = Mathf.Lerp(-0.52f, 1.0f, t);
                envelope = 1f;
            }
            else
            {
                float t = CombatMotion.Ease((age - strikePeak) / Mathf.Max(0.001f, duration - strikePeak));
                swing = Mathf.Lerp(1.0f, 0f, t);
                envelope = 1f - t;
            }

            if (kryos)
            {
                if (action == 0)
                {
                    // Kryos Basic: Alternating 3-hit Cryo Halberd Cleave Combo
                    int combo = basicSerial % 3;
                    if (combo == 0)
                    {
                        // Wide Right-to-Left diagonal Halberd Slash
                        RotateWorld(chestBone, 14f * swing, -34f * swing, -6f * swing);
                        RotateWorld(headBone, -6f * swing, 24f * swing, 0f);
                        RotateWorld(upperArmR, -58f * swing, -46f * swing, 26f * envelope);
                        RotateWorld(weaponR, -44f * swing, -28f * swing, 18f * swing);
                        RotateWorld(upperArmL, -16f * envelope, -24f * swing, -18f * envelope);
                    }
                    else if (combo == 1)
                    {
                        // Reverse Left-to-Right Halberd Rip + Shield Brace
                        RotateWorld(chestBone, 12f * swing, 30f * swing, 6f * swing);
                        RotateWorld(headBone, -5f * swing, -20f * swing, 0f);
                        RotateWorld(upperArmR, -52f * swing, 42f * swing, 22f * envelope);
                        RotateWorld(weaponR, -38f * swing, 32f * swing, -16f * swing);
                        RotateWorld(upperArmL, -34f * swing, 26f * swing, -14f * envelope);
                    }
                    else
                    {
                        // Overhead Crushing Halberd Slam
                        RotateWorld(chestBone, 24f * swing, -18f * swing, 0f);
                        RotateWorld(headBone, -12f * swing, 12f * swing, 0f);
                        RotateWorld(upperArmR, -82f * swing, -12f * swing, 14f * envelope);
                        RotateWorld(weaponR, -54f * swing, 0f, 0f);
                        RotateWorld(upperArmL, -24f * envelope, 20f * envelope, -20f * envelope);
                    }
                }
                else if (action == 1)
                {
                    // Q: Glacial Cleave — Massive 140-degree frontal Halberd arc
                    RotateWorld(pelvisBone, 6f * swing, -22f * swing, 0f);
                    RotateWorld(chestBone, 18f * swing, -44f * swing, -10f * swing);
                    RotateWorld(headBone, -8f * swing, 32f * swing, 0f);
                    RotateWorld(upperArmR, -68f * swing, -62f * swing, 32f * envelope);
                    RotateWorld(weaponR, -52f * swing, -42f * swing, 24f * swing);
                    RotateWorld(upperArmL, -28f * envelope, -30f * swing, -24f * envelope);
                }
                else if (action == 2)
                {
                    // W: Cryo Bastion — Lock Aegis Tower Shield front-and-center & raise Halberd banner
                    float brace = Mathf.Sin(Mathf.Clamp01(age / duration) * Mathf.PI);
                    RotateWorld(chestBone, -8f * brace, 14f * brace, 0f);
                    RotateWorld(upperArmL, -54f * brace, 42f * brace, -12f * brace);
                    RotateWorld(weaponL, -28f * brace, 32f * brace, 0f);
                    RotateWorld(upperArmR, -64f * brace, -18f * brace, 24f * brace);
                    RotateWorld(weaponR, -32f * brace, 0f, 0f);
                }
                else if (action == 3)
                {
                    // E: Frost Rush — Battering-ram shield charge into ice-spike Halberd upward shatter
                    RotateWorld(chestBone, 24f * envelope, -24f * swing, 0f);
                    RotateWorld(headBone, -14f * envelope, 16f * swing, 0f);
                    RotateWorld(upperArmL, -48f * envelope, 34f * envelope, -16f * envelope);
                    RotateWorld(weaponL, -22f * envelope, 24f * envelope, 0f);
                    RotateWorld(upperArmR, -62f * swing, -26f * swing, 20f * envelope);
                    RotateWorld(weaponR, -46f * swing, -18f * swing, 0f);
                }
                else if (action == 4)
                {
                    // R: Absolute Zero — High windup raise then cataclysmic ground slam at contact
                    RotateWorld(pelvisBone, 12f * swing, 0f, 0f);
                    RotateWorld(chestBone, 28f * swing, 0f, 0f);
                    RotateWorld(headBone, -14f * swing, 0f, 0f);
                    RotateWorld(upperArmR, -92f * swing, -16f * swing, 26f * envelope);
                    RotateWorld(weaponR, -62f * swing, 0f, 0f);
                    RotateWorld(upperArmL, -78f * swing, 16f * swing, -26f * envelope);
                    RotateWorld(weaponL, -44f * swing, 0f, 0f);
                }
            }
            else
            {
                // Pyra Solaris combat animations
                if (action == 0)
                {
                    // Solaris Basic: Alternating Left/Right/Twin Solar Lance Plasma Casts
                    int combo = basicSerial % 3;
                    if (combo == 0)
                    {
                        RotateWorld(chestBone, 12f * swing, -26f * swing, -5f * swing);
                        RotateWorld(headBone, -5f * swing, 18f * swing, 0f);
                        RotateWorld(upperArmR, -66f * swing, 14f * swing, 16f * envelope);
                        RotateWorld(weaponR, -38f * swing, 8f * swing, 0f);
                        RotateWorld(upperArmL, 22f * swing, -14f * envelope, -18f * envelope);
                    }
                    else if (combo == 1)
                    {
                        RotateWorld(chestBone, 12f * swing, 26f * swing, 5f * swing);
                        RotateWorld(headBone, -5f * swing, -18f * swing, 0f);
                        RotateWorld(upperArmL, -66f * swing, -14f * swing, -16f * envelope);
                        RotateWorld(weaponL, -38f * swing, -8f * swing, 0f);
                        RotateWorld(upperArmR, 22f * swing, 14f * envelope, 18f * envelope);
                    }
                    else
                    {
                        RotateWorld(chestBone, 18f * swing, 0f, 0f);
                        RotateWorld(headBone, -8f * swing, 0f, 0f);
                        RotateWorld(upperArmR, -64f * swing, 12f * swing, 14f * envelope);
                        RotateWorld(weaponR, -36f * swing, 0f, 0f);
                        RotateWorld(upperArmL, -64f * swing, -12f * swing, -14f * envelope);
                        RotateWorld(weaponL, -36f * swing, 0f, 0f);
                    }
                }
                else if (action == 1)
                {
                    // Q: Solar Lance — Convergent Twin-Lance Piercing Plasma Beam Thrust
                    RotateWorld(chestBone, 20f * swing, 0f, 0f);
                    RotateWorld(headBone, -10f * swing, 0f, 0f);
                    RotateWorld(upperArmR, -76f * swing, -18f * envelope, 12f * envelope);
                    RotateWorld(weaponR, -42f * swing, -10f * envelope, 0f);
                    RotateWorld(upperArmL, -76f * swing, 18f * envelope, -12f * envelope);
                    RotateWorld(weaponL, -42f * swing, 10f * envelope, 0f);
                }
                else if (action == 2)
                {
                    // W: Corona Flare — Skyward Solar Invocation & Downward Eruption Snap
                    RotateWorld(chestBone, 18f * swing, 0f, 0f);
                    RotateWorld(headBone, -12f * swing, 0f, 0f);
                    RotateWorld(upperArmR, -84f * swing, 14f * envelope, 28f * envelope);
                    RotateWorld(weaponR, -48f * swing, 0f, 0f);
                    RotateWorld(upperArmL, -84f * swing, -14f * envelope, -28f * envelope);
                    RotateWorld(weaponL, -48f * swing, 0f, 0f);
                }
                else if (action == 3)
                {
                    // E: Helios Surge — Blazing Solar Dash with Twin-Lance Wing Sweep
                    float glide = Mathf.Sin(Mathf.Clamp01(age / duration) * Mathf.PI);
                    RotateWorld(chestBone, 24f * glide, 0f, 0f);
                    RotateWorld(headBone, -16f * glide, 0f, 0f);
                    RotateWorld(upperArmR, 48f * glide, 18f * glide, 32f * glide);
                    RotateWorld(weaponR, 26f * glide, 0f, 0f);
                    RotateWorld(upperArmL, 48f * glide, -18f * glide, -32f * glide);
                    RotateWorld(weaponL, 26f * glide, 0f, 0f);
                }
                else if (action == 4)
                {
                    // R: Supernova — Ascendant Star Channel into Cataclysmic Twin-Lance Detonation
                    RotateWorld(pelvisBone, 10f * swing, 0f, 0f);
                    RotateWorld(chestBone, 26f * swing, 0f, 0f);
                    RotateWorld(headBone, -14f * swing, 0f, 0f);
                    RotateWorld(upperArmR, -94f * swing, -22f * swing, 36f * envelope);
                    RotateWorld(weaponR, -56f * swing, 0f, 0f);
                    RotateWorld(upperArmL, -94f * swing, 22f * swing, -36f * envelope);
                    RotateWorld(weaponL, -56f * swing, 0f, 0f);
                }
            }
        }

        private void RotateWorld(Transform bone, float pitchRight, float yawUp, float rollForward)
        {
            if (bone == null || modelTransform == null) return;
            Quaternion delta =
                Quaternion.AngleAxis(yawUp, modelTransform.up) *
                Quaternion.AngleAxis(pitchRight, modelTransform.right) *
                Quaternion.AngleAxis(rollForward, modelTransform.forward);
            bone.rotation = delta * bone.rotation;
        }

        private void Sample(string name, float time, bool loop, bool upperBodyOnly = false)
        {
            if (!clips.TryGetValue(name, out var clip) || clip == null)
            {
                if (name != "Idle" && clips.TryGetValue("Idle", out clip) && clip != null) loop = true;
                else return;
            }
            float length = Mathf.Max(0.033f, clip.length);
            float t = loop ? Mathf.Repeat(time, length) : Mathf.Clamp(time, 0f, length);
            model.Sample(clip, t, upperBodyOnly);
        }

        private Vector3 ResolvePlanarVelocity(Vector3 currentPos, float dt)
        {
            Vector3 delta = hasLastPosition ? (currentPos - lastPosition) / dt : Vector3.zero;
            lastPosition = currentPos;
            hasLastPosition = true;
            delta.y = 0f;

            if (RemoteReplica)
            {
                smoothPlanarVelocity = Vector3.Lerp(smoothPlanarVelocity, delta, 1f - Mathf.Exp(-14f * dt));
                return smoothPlanarVelocity.sqrMagnitude > 0.0225f ? smoothPlanarVelocity : Vector3.zero;
            }
            hasSnapshotPosition = false;
            return delta;
        }

        public void RecordNetworkSnapshot(Vector3 worldPosition, float deltaSeconds)
        {
            if (deltaSeconds <= 0.0001f) return;
            if (hasSnapshotPosition)
            {
                Vector3 velocity = (worldPosition - snapshotPosition) / deltaSeconds;
                velocity.y = 0f;
                smoothPlanarVelocity = velocity.sqrMagnitude > 225f ? Vector3.zero : Vector3.Lerp(smoothPlanarVelocity, velocity, 0.55f);
            }
            snapshotPosition = worldPosition;
            hasSnapshotPosition = true;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private void OnDestroy()
        {
            if (health != null) health.Damaged -= OnDamaged;
            if (materials == null) return;
            foreach (var m in materials) if (m != null) Destroy(m);
        }
    }
}
