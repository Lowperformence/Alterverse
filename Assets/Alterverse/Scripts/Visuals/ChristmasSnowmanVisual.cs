using UnityEngine;
using UnityEngine.Rendering;

namespace Alterverse.Visuals
{
    /// <summary>Shared shard crystal mesh for map shard drops; presentation adds no colliders or pickup authority.</summary>
    public sealed class ChristmasSnowmanVisual : MonoBehaviour
    {
        static Mesh shardMesh, ringMesh;
        static Material shardCyan, shardViolet, glowRing;
        Transform art, ring;
        float phase;

        public static GameObject Create(Transform parent, Vector3 ground, int id)
        {
            EnsureAssets();
            GameObject root = new("DF_ShardDrop_" + id);
            root.transform.SetParent(parent, false);
            root.transform.position = ground;
            var view = root.AddComponent<ChristmasSnowmanVisual>();
            view.phase = id * .71f;

            view.art = new GameObject("ShardCrystal").transform;
            view.art.SetParent(root.transform, false);

            // Primary faceted diamond-shard crystal matching the cyan/blue/violet Shard icon.
            Part("CrystalMain", view.art, shardMesh, shardCyan,
                new Vector3(0, 1.05f, 0), new Vector3(.48f, .92f, .30f), Quaternion.Euler(0, 0, -9f));
            // Subtle offset violet core sliver so the shard reads clearly from every camera angle.
            Part("CrystalAccent", view.art, shardMesh, shardViolet,
                new Vector3(-.12f, .88f, .06f), new Vector3(.22f, .52f, .16f), Quaternion.Euler(6f, 48f, 14f));

            view.ring = Part("ShardBaseRing", root.transform, ringMesh, glowRing,
                new Vector3(0, .06f, 0), new Vector3(.68f, 1f, .68f), Quaternion.identity).transform;

            view.Animate(); // Initialize immediately, including during a paused match.
            return root;
        }

        void Update() => Animate();

        void Animate()
        {
            float t = Time.time;
            if (art != null)
            {
                art.localPosition = Vector3.up * (.08f + Mathf.Sin(t * 2.4f + phase) * .11f);
                art.localRotation = Quaternion.Euler(0, t * 54f + phase * 35f, 0);
            }
            if (ring != null)
            {
                float pulse = .64f + Mathf.Sin(t * 2.4f + phase) * .08f;
                ring.localScale = new Vector3(pulse, 1f, pulse);
                ring.localRotation = Quaternion.Euler(0, -t * 22f, 0);
            }
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material material,
            Vector3 position, Vector3 scale, Quaternion rotation)
        {
            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        static Material Make(Color color, float emission, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material result = new(shader) { color = color };
            if (result.HasProperty("_BaseColor")) result.SetColor("_BaseColor", color);
            if (result.HasProperty("_Smoothness")) result.SetFloat("_Smoothness", smoothness);
            if (result.HasProperty("_Metallic")) result.SetFloat("_Metallic", .18f);
            if (emission > 0 && result.HasProperty("_EmissionColor"))
            {
                result.EnableKeyword("_EMISSION");
                result.SetColor("_EmissionColor", color * emission);
            }
            return result;
        }

        static void EnsureAssets()
        {
            if (shardMesh != null) return;
            shardCyan = Make(new Color(.24f, .88f, 1f), .85f, .85f);
            shardViolet = Make(new Color(.48f, .44f, 1f), .65f, .78f);
            glowRing = Make(new Color(.22f, .82f, 1f), .95f, .55f);

            // Asymmetric 4-sided bipyramid matching the DF_ShardCrystal silhouette.
            // Unshared triangles give crisp, flat-shaded crystal facets.
            Vector3 top = new(0f, 1f, 0f);
            Vector3 bottom = new(0f, -1f, 0f);
            Vector3[] belt =
            {
                new(1f, .06f, 0f),
                new(0f, .06f, .88f),
                new(-1f, -.04f, 0f),
                new(0f, -.04f, -.88f)
            };

            var vertices = new Vector3[belt.Length * 6];
            var triangles = new int[vertices.Length];
            for (int i = 0; i < belt.Length; i++)
            {
                Vector3 a = belt[i];
                Vector3 b = belt[(i + 1) % belt.Length];
                int v = i * 6;
                // Upper facet (outward winding)
                vertices[v] = top; vertices[v + 1] = b; vertices[v + 2] = a;
                // Lower facet (outward winding)
                vertices[v + 3] = bottom; vertices[v + 4] = a; vertices[v + 5] = b;
                for (int k = 0; k < 6; k++) triangles[v + k] = v + k;
            }
            shardMesh = new Mesh { name = "DF_SharedShardCrystal", vertices = vertices, triangles = triangles };
            shardMesh.RecalculateNormals();
            shardMesh.RecalculateBounds();

            // Thin flat octagonal ground halo ring.
            const int sides = 16;
            const float innerR = .82f, outerR = 1f;
            var rv = new Vector3[sides * 2];
            var rt = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                rv[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
                rv[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
                int n = (i + 1) % sides;
                int ti = i * 6;
                rt[ti] = i * 2; rt[ti + 1] = n * 2 + 1; rt[ti + 2] = i * 2 + 1;
                rt[ti + 3] = i * 2; rt[ti + 4] = n * 2; rt[ti + 5] = n * 2 + 1;
            }
            ringMesh = new Mesh { name = "DF_SharedShardRing", vertices = rv, triangles = rt };
            ringMesh.RecalculateNormals();
            ringMesh.RecalculateBounds();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetShared()
        {
            if (shardMesh != null) Destroy(shardMesh);
            if (ringMesh != null) Destroy(ringMesh);
            if (shardCyan != null) Destroy(shardCyan);
            if (shardViolet != null) Destroy(shardViolet);
            if (glowRing != null) Destroy(glowRing);
            shardMesh = null; ringMesh = null;
            shardCyan = null; shardViolet = null; glowRing = null;
        }
    }
}

