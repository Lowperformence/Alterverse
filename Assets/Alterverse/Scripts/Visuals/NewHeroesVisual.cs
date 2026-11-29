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
        private readonly bool[] upperBody;

        internal GameObject Root { get; }
        internal Clip[] Clips => data.clips;
        internal string[] MaterialNames => data.materials;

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
            upperBody = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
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
            var root = new GameObject(folder + "_AuthoredModel");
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
        private Transform visualRoot, gatlingMuzzle, grenadeMuzzle, heavyContact, vfxCore;
        private Vector3 basePosition;
        private HeroMotor motor;
        private Health health;
        private HeroIdentity identity;
        private CoopHeroSlot replicaSlot;
        private readonly HeroPresentationBuffer presentation = new();
        private Vector3 lastPosition, snapshotPosition, smoothPlanarVelocity;
        private bool hasLastPosition, hasSnapshotPosition, wasDead, firing;
        private float fireHoldUntil, oneShotUntil, oneShotDuration, displayedSpeed, walkTime;
        private string activeOneShot;
        private Material[] materials;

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
                displayedSpeed = walkTime = 0f;
            }
        }

        private void Awake() => EnsureBuilt();
        private void Start() => EnsureBuilt();

        public void EnsureBuilt()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { enabled = false; return; }
            identity = GetComponent<HeroIdentity>();
            motor = GetComponent<HeroMotor>();
            health = GetComponent<Health>();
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

            ConfigureMaterials(model.Root, hero);
            gatlingMuzzle = FindDeep(model.Root.transform, "socket_gatling_muzzle");
            grenadeMuzzle = FindDeep(model.Root.transform, "socket_grenade_muzzle");
            heavyContact = FindDeep(model.Root.transform, "socket_heavy_contact");
            vfxCore = FindDeep(model.Root.transform, "socket_vfx_core");

            clips.Clear();
            foreach (var clip in model.Clips)
                if (clip != null && !string.IsNullOrEmpty(clip.name))
                    clips[clip.name] = clip;

            GroundedIdle();
            GetComponent<OriginalWeaponColorwayState>()?.Sync(identity);
        }

        private void GroundedIdle()
        {
            activeOneShot = null;
            oneShotUntil = fireHoldUntil = walkTime = displayedSpeed = 0f;
            firing = false;
            lastPosition = transform.position;
            hasLastPosition = true;
            presentation.Clear();
            PresentedPosition = transform.position;
            PresentedRotation = transform.rotation;
            if (visualRoot != null)
            {
                visualRoot.localPosition = basePosition;
                visualRoot.localRotation = Quaternion.identity;
            }
            Sample("Idle", 0f, true);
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
                    // Hexagonal micro-weave + brushed armor seam normal map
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
                // Mechanism_Graphite / Undersuit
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
            fireHoldUntil = Time.time + 0.34f;
            if (!firing)
            {
                firing = true;
                TriggerOneShot("Fire_Loop", 0.28f);
            }
        }

        private void TriggerSkill(int slot)
        {
            EnsureBuilt();
            if (slot == 0) TriggerOneShot("Grenade", 0.52f);
            else if (slot == 1) TriggerOneShot("Heavy_Ram", 0.62f);
            else if (slot == 2) TriggerOneShot("Heavy_Ram", 0.48f);
            else if (slot == 3) TriggerOneShot("Ultimate", 0.95f);
        }

        private void TriggerOneShot(string name, float fallbackSeconds)
        {
            activeOneShot = name;
            oneShotDuration = clips.TryGetValue(name, out var clip) && clip != null ? Mathf.Max(0.15f, clip.length) : fallbackSeconds;
            oneShotUntil = Time.time + oneShotDuration;
        }

        private void LateUpdate()
        {
            if (model == null) return;
            float now = health == null ? Time.unscaledTime : Time.time;
            float dt = Mathf.Max(0.001f, health == null ? Time.unscaledDeltaTime : Time.deltaTime);

            Vector3 presented = transform.position;
            Quaternion rotation = transform.rotation;
            if (RemoteReplica && presentation.Ready)
                presentation.Evaluate(Time.unscaledTime, out presented, out rotation);
            PresentedPosition = presented;
            PresentedRotation = rotation;

            if (visualRoot != null)
            {
                visualRoot.localPosition = basePosition + transform.InverseTransformVector(presented - transform.position);
                visualRoot.rotation = rotation;
            }

            bool dead = health != null && health.IsDead;
            if (dead)
            {
                if (!wasDead)
                {
                    wasDead = true;
                    oneShotDuration = clips.TryGetValue("Death", out var d) ? d.length : 1.5f;
                    oneShotUntil = now + oneShotDuration;
                }
                float elapsed = oneShotDuration - Mathf.Max(0f, oneShotUntil - now);
                Sample("Death", elapsed, false);
                return;
            }
            if (wasDead)
            {
                wasDead = false;
                GroundedIdle();
            }

            Vector3 velocity = ResolvePlanarVelocity(presented, dt);
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            displayedSpeed = RemoteReplica ? Mathf.Lerp(displayedSpeed, speed, 1f - Mathf.Exp(-12f * dt)) : speed;
            if (firing && Time.time >= fireHoldUntil) firing = false;

            bool moving = displayedSpeed * displayedSpeed > 0.15f;
            walkTime += dt;
            if (moving) Sample("Walk", walkTime, true);
            else Sample("Idle", walkTime, true);

            if (Time.time < oneShotUntil && !string.IsNullOrEmpty(activeOneShot))
                Sample(activeOneShot, oneShotDuration - (oneShotUntil - Time.time), false, moving);
            else if (firing)
                Sample("Fire_Loop", walkTime, true, moving);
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
            if (materials == null) return;
            foreach (var m in materials) if (m != null) Destroy(m);
        }
    }
}
