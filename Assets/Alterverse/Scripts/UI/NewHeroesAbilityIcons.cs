using Alterverse.Characters;
using UnityEngine;

namespace Alterverse.UI
{
    /// <summary>
    /// High-resolution authored ability and basic attack button icons for Pyra Solaris (HeroId.Solaris)
    /// and Kryos Vane (HeroId.Kryos). Rendered once at runtime and cached in memory for AbilityButtonView.
    /// </summary>
    internal static class NewHeroesAbilityIcons
    {
        private const int Size = 128;
        private static readonly Texture2D[] solarisCache = new Texture2D[5];
        private static readonly Texture2D[] kryosCache = new Texture2D[5];

        // Solaris Palette
        private static readonly Color SolarVoid = new(0.035f, 0.008f, 0.008f, 1f);
        private static readonly Color SolarDeep = new(0.14f, 0.025f, 0.015f, 1f);
        private static readonly Color SolarCrimson = new(0.95f, 0.18f, 0.06f, 1f);
        private static readonly Color SolarAmber = new(1f, 0.56f, 0.08f, 1f);
        private static readonly Color SolarGold = new(1f, 0.85f, 0.32f, 1f);
        private static readonly Color PureWhite = new(1f, 0.99f, 0.94f, 1f);

        // Kryos Palette
        private static readonly Color CryoVoid = new(0.006f, 0.014f, 0.032f, 1f);
        private static readonly Color CryoDeep = new(0.022f, 0.065f, 0.14f, 1f);
        private static readonly Color CryoCobalt = new(0.08f, 0.46f, 0.92f, 1f);
        private static readonly Color CryoCyan = new(0.18f, 0.86f, 1f, 1f);
        private static readonly Color CryoIce = new(0.72f, 0.96f, 1f, 1f);
        private static readonly Color CryoSteel = new(0.45f, 0.56f, 0.68f, 1f);

        public static Texture2D Get(HeroId hero, int slot)
        {
            slot = Mathf.Clamp(slot, 0, 4);
            bool kryos = hero == HeroId.Kryos;
            Texture2D[] bank = kryos ? kryosCache : solarisCache;
            if (bank[slot] != null) return bank[slot];

            Texture2D resourceIcon = Resources.Load<Texture2D>((kryos ? "Kryos/Icons/" : "Solaris/Icons/") + slot);
            if (resourceIcon != null)
            {
                bank[slot] = resourceIcon;
                return resourceIcon;
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false)
            {
                name = $"DF_{hero}_AbilityIcon_{slot}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Vector2 uv = new((x + 0.5f) / Size, (y + 0.5f) / Size);
                pixels[y * Size + x] = kryos ? RenderKryos(slot, uv, x, y) : RenderSolaris(slot, uv, x, y);
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            bank[slot] = texture;
            return texture;
        }

        private static Color RenderSolaris(int slot, Vector2 uv, int x, int y)
        {
            Vector2 p = (uv - new Vector2(0.5f, 0.5f)) * 2f;
            float r = p.magnitude;
            float radial = Mathf.Clamp01(1f - r * 0.72f);
            Color c = Color.Lerp(SolarVoid, SolarDeep, radial * 0.95f);

            // Ember sparks in background
            float spark = Hash(x, y);
            if (spark > 0.982f && r < 0.85f)
            {
                float s = Mathf.InverseLerp(0.982f, 1f, spark);
                c = Add(c, Color.Lerp(SolarAmber, PureWhite, s), 0.25f + 0.55f * s);
            }

            // Warm corona haze
            c = Add(c, SolarCrimson, Mathf.Exp(-p.sqrMagnitude * 2.1f) * 0.16f);

            c = slot switch
            {
                0 => SolarisLance(c, p),
                1 => SolarisMagmaRift(c, p),
                2 => SolarisFlareSurge(c, p),
                3 => SolarisSupernova(c, p),
                _ => SolarisBasic(c, p)
            };

            if (slot != 3)
            {
                c = GlowRing(c, p, Vector2.zero, 0.88f, 0.016f, 0.055f, SolarAmber, 0.78f);
                c = GlowRing(c, p, Vector2.zero, 0.88f, 0.006f, 0.022f, SolarGold, 0.65f);
            }
            return c;
        }

        // Q: Solar Lance — Piercing solar plasma spear & sun halo ring
        private static Color SolarisLance(Color c, Vector2 p)
        {
            Vector2 origin = new(-0.52f, -0.38f);
            Vector2 tip = new(0.84f, 0.68f);
            c = GlowEllipse(c, p, new Vector2(-0.28f, -0.18f), 0.22f, 0.42f, -38f, SolarAmber, 0.025f, 0.12f, 1.0f);
            c = GlowLine(c, p, origin, tip, 0.048f, 0.22f, SolarCrimson, 1.05f);
            c = GlowLine(c, p, origin, tip, 0.026f, 0.11f, SolarAmber, 1.2f);
            c = GlowLine(c, p, origin, tip, 0.012f, 0.055f, PureWhite, 1.4f);
            c = Shard(c, p, new Vector2(0.64f, 0.52f), 0.18f, 52f, SolarGold, 1.1f);
            c = GlowDisc(c, p, new Vector2(0.55f, 0.44f), 0.08f, PureWhite, 0.06f, 0.18f, 1.15f);
            return c;
        }

        // W: Magma Rift — Erupting molten crater with magma cracks and rising fire pillars
        private static Color SolarisMagmaRift(Color c, Vector2 p)
        {
            Vector2 crater = new(0f, -0.24f);
            c = GlowEllipse(c, p, crater, 0.72f, 0.28f, 0f, SolarCrimson, 0.035f, 0.16f, 1.1f);
            c = GlowEllipse(c, p, crater, 0.52f, 0.18f, 0f, SolarGold, 0.022f, 0.09f, 1.2f);
            // Magma cracks
            c = GlowLine(c, p, new Vector2(-0.55f, -0.26f), new Vector2(0.55f, -0.22f), 0.018f, 0.07f, PureWhite, 1.1f);
            c = GlowLine(c, p, new Vector2(-0.25f, -0.38f), new Vector2(0.28f, -0.10f), 0.015f, 0.06f, SolarAmber, 1.0f);
            // Rising magma plume
            c = GlowLine(c, p, new Vector2(0f, -0.20f), new Vector2(0f, 0.74f), 0.065f, 0.28f, SolarCrimson, 0.95f);
            c = GlowLine(c, p, new Vector2(-0.26f, -0.18f), new Vector2(-0.34f, 0.52f), 0.035f, 0.15f, SolarAmber, 0.90f);
            c = GlowLine(c, p, new Vector2(0.26f, -0.18f), new Vector2(0.34f, 0.52f), 0.035f, 0.15f, SolarAmber, 0.90f);
            c = GlowLine(c, p, new Vector2(0f, -0.18f), new Vector2(0f, 0.65f), 0.022f, 0.09f, PureWhite, 1.25f);
            c = Shard(c, p, new Vector2(-0.35f, 0.55f), 0.11f, 18f, SolarGold, 0.95f);
            c = Shard(c, p, new Vector2(0.38f, 0.48f), 0.10f, -22f, SolarGold, 0.95f);
            return c;
        }

        // E: Flare Surge — Rocket-propelled solar dash with blazing wings and barrier ring
        private static Color SolarisFlareSurge(Color c, Vector2 p)
        {
            // Barrier shield arc
            c = GlowRing(c, p, new Vector2(0.18f, 0.08f), 0.54f, 0.022f, 0.09f, SolarGold, 0.95f);
            // Blazing dash chevrons
            c = GlowLine(c, p, new Vector2(-0.75f, -0.35f), new Vector2(0.45f, 0.25f), 0.042f, 0.18f, SolarCrimson, 1.0f);
            c = GlowLine(c, p, new Vector2(-0.65f, -0.30f), new Vector2(0.48f, 0.26f), 0.018f, 0.075f, PureWhite, 1.3f);
            // Solar wings
            c = GlowLine(c, p, new Vector2(0.12f, 0.12f), new Vector2(-0.35f, 0.68f), 0.032f, 0.14f, SolarAmber, 1.05f);
            c = GlowLine(c, p, new Vector2(0.12f, 0.12f), new Vector2(0.58f, -0.45f), 0.032f, 0.14f, SolarAmber, 1.05f);
            c = GlowDisc(c, p, new Vector2(0.45f, 0.25f), 0.09f, PureWhite, 0.06f, 0.18f, 1.25f);
            return c;
        }

        // Ultimate: Supernova Collapse — Blazing star core with 8 solar flare spikes & corona rings
        private static Color SolarisSupernova(Color c, Vector2 p)
        {
            c = GlowDisc(c, p, Vector2.zero, 0.44f, SolarCrimson, 0.10f, 0.34f, 0.65f);
            c = GlowDisc(c, p, Vector2.zero, 0.26f, SolarAmber, 0.06f, 0.22f, 0.95f);
            c = GlowDisc(c, p, Vector2.zero, 0.13f, PureWhite, 0.04f, 0.14f, 1.35f);
            c = GlowRing(c, p, Vector2.zero, 0.56f, 0.024f, 0.095f, SolarGold, 1.15f);
            c = GlowEllipse(c, p, Vector2.zero, 0.78f, 0.28f, 26f, PureWhite, 0.016f, 0.065f, 1.05f);
            c = GlowEllipse(c, p, Vector2.zero, 0.78f, 0.28f, -26f, SolarAmber, 0.016f, 0.065f, 1.05f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                float len = (i % 2 == 0) ? 0.92f : 0.68f;
                c = GlowLine(c, p, dir * 0.20f, dir * len, (i % 2 == 0) ? 0.022f : 0.014f, 0.085f, (i % 2 == 0) ? PureWhite : SolarGold, 1.2f);
            }
            return c;
        }

        // Basic: Twin Solar Plasma Bolt
        private static Color SolarisBasic(Color c, Vector2 p)
        {
            c = GlowDisc(c, p, new Vector2(-0.36f, -0.18f), 0.16f, SolarAmber, 0.05f, 0.16f, 1.0f);
            c = GlowRing(c, p, new Vector2(-0.36f, -0.18f), 0.26f, 0.015f, 0.06f, SolarGold, 0.85f);
            Vector2 a1 = new(-0.24f, -0.06f), b1 = new(0.76f, 0.44f);
            Vector2 a2 = new(-0.18f, -0.26f), b2 = new(0.68f, 0.18f);
            c = GlowLine(c, p, a1, b1, 0.034f, 0.15f, SolarAmber, 1.1f);
            c = GlowLine(c, p, a1, b1, 0.014f, 0.055f, PureWhite, 1.35f);
            c = GlowLine(c, p, a2, b2, 0.026f, 0.12f, SolarCrimson, 0.95f);
            c = GlowLine(c, p, a2, b2, 0.010f, 0.045f, SolarGold, 1.15f);
            c = GlowDisc(c, p, b1, 0.055f, PureWhite, 0.04f, 0.12f, 1.2f);
            return c;
        }

        private static Color RenderKryos(int slot, Vector2 uv, int x, int y)
        {
            Vector2 p = (uv - new Vector2(0.5f, 0.5f)) * 2f;
            float r = p.magnitude;
            float radial = Mathf.Clamp01(1f - r * 0.72f);
            Color c = Color.Lerp(CryoVoid, CryoDeep, radial * 0.95f);

            float snow = Hash(x + 17, y + 31);
            if (snow > 0.982f && r < 0.85f)
            {
                float s = Mathf.InverseLerp(0.982f, 1f, snow);
                c = Add(c, Color.Lerp(CryoIce, PureWhite, s), 0.22f + 0.55f * s);
            }

            c = Add(c, CryoCobalt, Mathf.Exp(-p.sqrMagnitude * 2.1f) * 0.16f);

            c = slot switch
            {
                0 => KryosGlacialCleave(c, p),
                1 => KryosBastion(c, p),
                2 => KryosFrostRush(c, p),
                3 => KryosAbsoluteZero(c, p),
                _ => KryosBasic(c, p)
            };

            if (slot != 3)
            {
                c = GlowRing(c, p, Vector2.zero, 0.88f, 0.016f, 0.055f, CryoCyan, 0.78f);
                c = GlowRing(c, p, Vector2.zero, 0.88f, 0.006f, 0.022f, CryoIce, 0.65f);
            }
            return c;
        }

        // Q: Glacial Cleave — Frost Halberd crescent sweep with ice crystals
        private static Color KryosGlacialCleave(Color c, Vector2 p)
        {
            // Halberd shaft
            c = GlowLine(c, p, new Vector2(-0.65f, -0.62f), new Vector2(0.45f, 0.48f), 0.028f, 0.09f, CryoSteel, 0.95f);
            // Sweeping frost crescent arc
            c = GlowEllipse(c, p, new Vector2(-0.08f, -0.05f), 0.68f, 0.52f, -35f, CryoCyan, 0.038f, 0.18f, 1.15f);
            c = GlowEllipse(c, p, new Vector2(-0.04f, -0.02f), 0.64f, 0.48f, -35f, PureWhite, 0.016f, 0.075f, 1.35f);
            // Crystalline axe head & frost shards
            c = Shard(c, p, new Vector2(0.32f, 0.36f), 0.28f, -40f, CryoIce, 1.15f);
            c = Shard(c, p, new Vector2(0.58f, 0.05f), 0.15f, 15f, CryoCyan, 0.95f);
            c = Shard(c, p, new Vector2(0.05f, 0.58f), 0.15f, -70f, CryoCyan, 0.95f);
            return c;
        }

        // W: Cryo Bastion — Hexagonal glacial fortress shield with glowing frost crest
        private static Color KryosBastion(Color c, Vector2 p)
        {
            c = GlowRing(c, p, Vector2.zero, 0.66f, 0.024f, 0.10f, CryoCyan, 1.05f);
            // Shield outline
            Vector2 top = new(0f, 0.54f), l1 = new(-0.44f, 0.28f), l2 = new(-0.36f, -0.26f), bot = new(0f, -0.58f), r2 = new(0.36f, -0.26f), r1 = new(0.44f, 0.28f);
            c = GlowLine(c, p, top, l1, 0.025f, 0.09f, CryoIce, 1.15f);
            c = GlowLine(c, p, l1, l2, 0.025f, 0.09f, CryoIce, 1.15f);
            c = GlowLine(c, p, l2, bot, 0.025f, 0.09f, CryoIce, 1.15f);
            c = GlowLine(c, p, bot, r2, 0.025f, 0.09f, CryoIce, 1.15f);
            c = GlowLine(c, p, r2, r1, 0.025f, 0.09f, CryoIce, 1.15f);
            c = GlowLine(c, p, r1, top, 0.025f, 0.09f, CryoIce, 1.15f);
            // Central ice diamond
            c = Shard(c, p, Vector2.zero, 0.30f, 0f, PureWhite, 1.25f);
            c = Shard(c, p, Vector2.zero, 0.20f, 45f, CryoCyan, 1.0f);
            return c;
        }

        // E: Frost Rush — Glacial vanguard charge erupting 3 ice spikes forward
        private static Color KryosFrostRush(Color c, Vector2 p)
        {
            c = GlowLine(c, p, new Vector2(-0.78f, -0.18f), new Vector2(0.35f, -0.18f), 0.036f, 0.16f, CryoCyan, 1.0f);
            c = Shard(c, p, new Vector2(-0.22f, 0.05f), 0.24f, -18f, CryoCobalt, 0.95f);
            c = Shard(c, p, new Vector2(0.12f, 0.16f), 0.32f, -15f, CryoCyan, 1.10f);
            c = Shard(c, p, new Vector2(0.50f, 0.28f), 0.42f, -12f, PureWhite, 1.30f);
            c = GlowDisc(c, p, new Vector2(0.52f, 0.25f), 0.08f, PureWhite, 0.05f, 0.16f, 1.15f);
            return c;
        }

        // Ultimate: Absolute Zero — 6-point crystalline snowflake nova & blizzard vortex
        private static Color KryosAbsoluteZero(Color c, Vector2 p)
        {
            c = GlowDisc(c, p, Vector2.zero, 0.42f, CryoCobalt, 0.10f, 0.34f, 0.65f);
            c = GlowRing(c, p, Vector2.zero, 0.62f, 0.024f, 0.10f, CryoCyan, 1.15f);
            c = GlowRing(c, p, Vector2.zero, 0.34f, 0.018f, 0.075f, CryoIce, 1.1f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 perp = new(-dir.y, dir.x);
                c = GlowLine(c, p, Vector2.zero, dir * 0.86f, 0.022f, 0.085f, PureWhite, 1.25f);
                Vector2 branch = dir * 0.52f;
                c = GlowLine(c, p, branch, branch + (dir + perp) * 0.20f, 0.014f, 0.055f, CryoIce, 1.05f);
                c = GlowLine(c, p, branch, branch + (dir - perp) * 0.20f, 0.014f, 0.055f, CryoIce, 1.05f);
            }
            c = GlowDisc(c, p, Vector2.zero, 0.11f, PureWhite, 0.04f, 0.14f, 1.35f);
            return c;
        }

        // Basic: Cryo Halberd Strike
        private static Color KryosBasic(Color c, Vector2 p)
        {
            Vector2 a = new(-0.62f, -0.58f), b = new(0.62f, 0.62f);
            c = GlowLine(c, p, a, b, 0.032f, 0.12f, CryoSteel, 1.0f);
            c = Shard(c, p, new Vector2(0.36f, 0.36f), 0.30f, -45f, CryoCyan, 1.15f);
            c = Shard(c, p, new Vector2(0.46f, 0.46f), 0.18f, -45f, PureWhite, 1.3f);
            c = GlowDisc(c, p, new Vector2(0.55f, 0.55f), 0.06f, PureWhite, 0.04f, 0.13f, 1.2f);
            return c;
        }

        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.InverseLerp(edge0, Mathf.Max(edge0 + 0.0001f, edge1), x);
            return t * t * (3f - 2f * t);
        }

        private static Color Shard(Color c, Vector2 p, Vector2 center, float size, float degrees, Color color, float strength)
        {
            float a = degrees * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector2 d = p - center;
            Vector2 q = new(d.x * ca + d.y * sa, -d.x * sa + d.y * ca);
            float diamond = Mathf.Abs(q.x) / (size * 0.42f) + Mathf.Abs(q.y) / size;
            float core = 1f - SmoothStep01(0.70f, 1f, diamond);
            float halo = 1f - SmoothStep01(0.85f, 1.65f, diamond);
            return Add(Add(c, color, halo * 0.25f * strength), color, core * 0.85f * strength);
        }

        private static Color GlowLine(Color c, Vector2 p, Vector2 a, Vector2 b, float core, float halo, Color color, float strength)
            => Add(c, color, GlowLineValue(p, a, b, core, halo) * strength);

        private static Color GlowDisc(Color c, Vector2 p, Vector2 center, float radius, Color color, float core, float halo, float strength)
        {
            float d = Vector2.Distance(p, center);
            float v = d <= radius ? 1f : 1f - SmoothStep01(radius + core, radius + halo, d);
            return Add(c, color, Mathf.Clamp01(v) * strength);
        }

        private static Color GlowRing(Color c, Vector2 p, Vector2 center, float radius, float core, float halo, Color color, float strength)
            => Add(c, color, GlowDistance(Mathf.Abs(Vector2.Distance(p, center) - radius), core, halo) * strength);

        private static Color GlowEllipse(Color c, Vector2 p, Vector2 center, float rx, float ry, float degrees, Color color, float core, float halo, float strength)
        {
            float a = -degrees * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector2 d = p - center;
            Vector2 q = new(d.x * ca - d.y * sa, d.x * sa + d.y * ca);
            float n = Mathf.Sqrt(q.x * q.x / (rx * rx) + q.y * q.y / (ry * ry));
            float dist = Mathf.Abs(n - 1f) * Mathf.Min(rx, ry);
            return Add(c, color, GlowDistance(dist, core, halo) * strength);
        }

        private static float GlowLineValue(Vector2 p, Vector2 a, Vector2 b, float core, float halo)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return GlowDistance(Vector2.Distance(p, a + ab * t), core, halo);
        }

        private static float GlowDistance(float d, float core, float halo)
        {
            if (d <= core) return 1f;
            return 1f - SmoothStep01(core, Mathf.Max(core + 0.001f, halo), d);
        }

        private static Color Add(Color baseColor, Color glow, float amount)
        {
            float a = Mathf.Clamp01(amount);
            return new Color(
                Mathf.Clamp01(baseColor.r + glow.r * a),
                Mathf.Clamp01(baseColor.g + glow.g * a),
                Mathf.Clamp01(baseColor.b + glow.b * a),
                1f);
        }

        private static float Hash(int x, int y)
        {
            float n = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }
    }
}
