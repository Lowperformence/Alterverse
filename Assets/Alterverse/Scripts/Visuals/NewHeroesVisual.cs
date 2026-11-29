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

    public sealed class NewHeroVisual : MonoBehaviour
    {
        public const float ModelScale = 0.72f;
        private readonly Dictionary<string, AuthoredRigModel.Clip> clips = new();
        private AuthoredRigModel model;
        private Transform visualRoot, gatlingMuzzle, grenadeMuzzle, heavyContact, vfxCore;
        private HeroMotor motor;
        private Health health;
        private HeroIdentity identity;
        private Vector3 lastPosition, snapshotPosition, smoothPlanarVelocity;
        private bool hasLastPosition, hasSnapshotPosition, wasDead, firing;
        private float fireHoldUntil, oneShotUntil, oneShotDuration;
        private string activeOneShot;
        private Material[] materials;

        public Transform GatlingMuzzle => gatlingMuzzle != null ? gatlingMuzzle : transform;
        public Transform GrenadeMuzzle => grenadeMuzzle != null ? grenadeMuzzle : transform;
        public Transform HeavyContact => heavyContact != null ? heavyContact : transform;
        public Transform VfxCore => vfxCore != null ? vfxCore : transform;
        public Transform WeaponRoot => visualRoot != null ? visualRoot : transform;

        public static void NotifyBasicShot(GameObject actor) => actor?.GetComponent<NewHeroVisual>()?.TriggerBasic();
        public static void NotifySkill(GameObject actor, int slot) => actor?.GetComponent<NewHeroVisual>()?.TriggerSkill(slot);

        public static NewHeroVisual Create(GameObject actor)
        {
            if (actor == null) return null;
            var v = actor.GetComponent<NewHeroVisual>() ?? actor.AddComponent<NewHeroVisual>();
            v.EnsureBuilt();
            return v;
        }

        private void Awake() => EnsureBuilt();
        private void Start() => EnsureBuilt();

        public void EnsureBuilt()
        {
            identity = GetComponent<HeroIdentity>();
            motor = GetComponent<HeroMotor>();
            health = GetComponent<Health>();
            if (visualRoot != null && model != null) return;

            Transform old = transform.Find("StylizedHeroVisual");
            if (old != null) Destroy(old.gameObject);
            Transform oldRig = transform.Find("DF_VisualRoot");
            if (oldRig != null) Destroy(oldRig.gameObject);

            var root = new GameObject("DF_VisualRoot");
            root.layer = gameObject.layer;
            visualRoot = root.transform;
            visualRoot.SetParent(transform, false);
            visualRoot.localScale = Vector3.one * ModelScale;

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

            Sample("Idle", 0f, true);
            GetComponent<OriginalWeaponColorwayState>()?.Sync(identity);
        }

        private void ConfigureMaterials(GameObject instance, HeroId hero)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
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
                    var m = new Material(shader) { name = hero + "_" + matName };
                    ApplyPalette(m, hero, matName);
                    mats[i] = m;
                    list.Add(m);
                }
                renderer.sharedMaterials = mats;
            }
            materials = list.ToArray();
        }

        private static void ApplyPalette(Material m, HeroId hero, string matName)
        {
            bool kryos = hero == HeroId.Kryos;
            Color baseCol;
            Color emission = Color.black;
            float metallic = 0.45f;
            float smoothness = 0.62f;

            if (matName.Contains("Amber") || matName.Contains("Eyes"))
            {
                baseCol = kryos ? new Color(0.28f, 0.94f, 1f) : new Color(1f, 0.58f, 0.10f);
                emission = kryos ? new Color(0.22f, 1.45f, 1.95f) : new Color(2.1f, 0.85f, 0.14f);
                metallic = 0.15f;
                smoothness = 0.90f;
            }
            else if (matName.Contains("Visor"))
            {
                baseCol = kryos ? new Color(0.12f, 0.76f, 0.98f) : new Color(1f, 0.36f, 0.08f);
                emission = kryos ? new Color(0.15f, 0.95f, 1.45f) : new Color(1.55f, 0.42f, 0.08f);
                metallic = 0.25f;
                smoothness = 0.92f;
            }
            else if (matName.Contains("Gold") || matName.Contains("Accent"))
            {
                baseCol = kryos ? new Color(0.74f, 0.88f, 0.98f) : new Color(0.98f, 0.74f, 0.22f);
                emission = kryos ? new Color(0.06f, 0.14f, 0.22f) : new Color(0.24f, 0.14f, 0.02f);
                metallic = 0.85f;
                smoothness = 0.78f;
            }
            else if (matName.Contains("Ivory") || matName.Contains("Armor"))
            {
                baseCol = kryos ? new Color(0.16f, 0.36f, 0.58f) : new Color(0.68f, 0.14f, 0.12f);
                metallic = 0.42f;
                smoothness = 0.64f;
            }
            else if (matName.Contains("Steel"))
            {
                baseCol = kryos ? new Color(0.32f, 0.44f, 0.56f) : new Color(0.28f, 0.22f, 0.24f);
                metallic = 0.78f;
                smoothness = 0.70f;
            }
            else
            {
                // Mechanism_Graphite
                baseCol = kryos ? new Color(0.09f, 0.15f, 0.24f) : new Color(0.12f, 0.09f, 0.11f);
                metallic = 0.58f;
                smoothness = 0.54f;
            }

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (emission.maxColorComponent > 0.001f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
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
            bool dead = health != null && health.IsDead;
            if (dead)
            {
                if (!wasDead) { wasDead = true; oneShotDuration = clips.TryGetValue("Death", out var d) ? d.length : 1.5f; oneShotUntil = Time.time + oneShotDuration; }
                float elapsed = oneShotDuration - Mathf.Max(0f, oneShotUntil - Time.time);
                Sample("Death", elapsed, false);
                return;
            }
            wasDead = false;
            Vector3 velocity = ResolvePlanarVelocity();
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            if (firing && Time.time >= fireHoldUntil) firing = false;

            bool moving = speed > 0.15f;
            if (moving) Sample("Walk", Time.time, true);
            else Sample("Idle", Time.time, true);

            if (Time.time < oneShotUntil && !string.IsNullOrEmpty(activeOneShot))
                Sample(activeOneShot, oneShotDuration - (oneShotUntil - Time.time), false, moving);
            else if (firing)
                Sample("Fire_Loop", Time.time, true, moving);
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

        private Vector3 ResolvePlanarVelocity()
        {
            Vector3 delta = hasLastPosition ? (transform.position - lastPosition) / Mathf.Max(0.0001f, Time.deltaTime) : Vector3.zero;
            lastPosition = transform.position;
            hasLastPosition = true;
            delta.y = 0f;

            var slot = GetComponent<CoopHeroSlot>();
            if (slot != null && CoopMatchTransport.Instance != null && CoopMatchTransport.Instance.AuthoritativeActive && !slot.IsLocalHuman)
            {
                smoothPlanarVelocity = Vector3.Lerp(smoothPlanarVelocity, delta, 1f - Mathf.Exp(-16f * Time.deltaTime));
                return smoothPlanarVelocity.sqrMagnitude > 0.0225f ? smoothPlanarVelocity : Vector3.zero;
            }
            hasSnapshotPosition = false;
            if (motor != null && motor.PlanarVelocity.sqrMagnitude > 0.01f) return motor.PlanarVelocity;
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
