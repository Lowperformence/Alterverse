using Alterverse.Characters;
using UnityEngine;

namespace Alterverse.Visuals
{
    public static partial class HeroSkillVfx
    {
        private static readonly Color SolarCore = new(1f, 0.96f, 0.84f);
        private static readonly Color SolarAmber = new(1f, 0.56f, 0.10f);
        private static readonly Color SolarCrimson = new(0.95f, 0.20f, 0.06f);
        private static readonly Color SolarGold = new(1f, 0.82f, 0.28f);

        private static readonly Color CryoCore = new(0.94f, 0.99f, 1f);
        private static readonly Color CryoCyan = new(0.18f, 0.88f, 1f);
        private static readonly Color CryoCobalt = new(0.08f, 0.44f, 0.94f);
        private static readonly Color CryoIce = new(0.68f, 0.94f, 1f);

        public static void SolarisMagmaEruption(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            FloorRing(center, radius * 0.45f, radius * 1.05f, 0.06f, 0.42f, SolarCrimson);
            FloorRing(center, radius * 0.22f, radius * 0.82f, 0.05f, 0.36f, SolarGold);
            HeroVfxPool.Play(HeroVfxShape.Sphere, center + Vector3.up * 0.35f, Quaternion.identity,
                new Vector3(radius * 0.55f, 0.85f, radius * 0.55f), new Vector3(radius * 1.15f, 2.2f, radius * 1.15f),
                0.38f, SolarAmber, true);
            HeroVfxPool.Play(HeroVfxShape.Cylinder, center + Vector3.up * 1.15f, Quaternion.identity,
                new Vector3(radius * 0.36f, 1.15f, radius * 0.36f), new Vector3(0.08f, 1.75f, 0.08f),
                0.34f, SolarCore, true);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Beam(center + dir * 0.2f, center + dir * (radius * 0.95f), 0.11f, 0.34f, i % 2 == 0 ? SolarGold : SolarCrimson);
            }
        }

        public static void SolarisSupernovaDetonation(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            // Collapsing star core + twin shockwave rings + solar flare pillars
            FloorRing(center, radius * 0.15f, radius * 1.18f, 0.09f, 0.56f, SolarAmber);
            FloorRing(center, radius * 0.40f, radius * 1.02f, 0.06f, 0.48f, SolarCore);
            HeroVfxPool.Play(HeroVfxShape.Sphere, center + Vector3.up * 0.85f, Quaternion.identity,
                Vector3.one * (radius * 0.35f), Vector3.one * (radius * 1.45f), 0.52f, SolarCrimson, true);
            HeroVfxPool.Play(HeroVfxShape.Sphere, center + Vector3.up * 0.85f, Quaternion.identity,
                Vector3.one * (radius * 0.18f), Vector3.one * (radius * 0.95f), 0.42f, SolarCore, true);
            HeroVfxPool.Play(HeroVfxShape.Cylinder, center + Vector3.up * 2.2f, Quaternion.identity,
                new Vector3(radius * 0.52f, 2.2f, radius * 0.52f), new Vector3(0.10f, 3.2f, 0.10f),
                0.50f, SolarGold, true);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Beam(center + Vector3.up * 0.25f, center + dir * (radius * 1.08f) + Vector3.up * 0.55f, 0.13f, 0.45f, i % 2 == 0 ? SolarCore : SolarAmber);
            }
        }

        public static void KryosGlacialCleave(GameObject actor, Vector3 origin, Vector3 forward, float range)
        {
            if (actor == null) return;
            Vector3 f = Flat(forward, actor.transform.forward);
            Arc(origin, f, range * 0.95f, 0.26f, 115f, CryoCyan);
            Arc(origin + Vector3.up * 0.12f, f, range * 0.84f, 0.22f, 100f, CryoCore);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 22f, 0f) * f;
                Vector3 spikePos = origin + dir * (range * 0.72f);
                Quaternion tilt = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(28f, 0f, 0f);
                HeroVfxPool.Play(HeroVfxShape.Cube, spikePos + Vector3.up * 0.45f, tilt,
                    new Vector3(0.18f, 0.15f, 0.18f), new Vector3(0.26f, 1.05f, 0.26f),
                    0.34f, i == 0 ? CryoCore : CryoCyan, true);
            }
        }

        public static void KryosBastionAura(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            FloorRing(center, 0.45f, radius, 0.06f, 0.48f, CryoCyan);
            FloorRing(center, 0.30f, radius * 0.72f, 0.05f, 0.42f, CryoCore);
            HeroVfxPool.Play(HeroVfxShape.Sphere, center + Vector3.up * 1.05f, Quaternion.identity,
                Vector3.one * 0.9f, Vector3.one * 2.25f, 0.44f, CryoIce, true);
        }

        public static void KryosFrostRushSpikes(GameObject actor, Vector3 origin, Vector3 forward, float range)
        {
            if (actor == null) return;
            Vector3 f = Flat(forward, actor.transform.forward);
            Beam(origin, origin + f * (range * 0.92f), 0.16f, 0.30f, CryoCyan);
            for (int i = 0; i < 4; i++)
            {
                float dist = Mathf.Lerp(0.75f, range * 0.92f, i / 3f);
                float h = Mathf.Lerp(0.65f, 1.35f, i / 3f);
                Vector3 pos = origin + f * dist;
                Quaternion rot = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(24f, (i % 2 == 0 ? 12f : -12f), 0f);
                HeroVfxPool.Play(HeroVfxShape.Cube, pos + Vector3.up * (h * 0.45f), rot,
                    new Vector3(0.16f, 0.12f, 0.16f), new Vector3(0.28f, h, 0.28f),
                    0.36f, i == 3 ? CryoCore : CryoCyan, true);
            }
        }

        public static void KryosAbsoluteZeroNova(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            FloorRing(center, 0.35f, radius * 1.08f, 0.08f, 0.56f, CryoCyan);
            FloorRing(center, 0.20f, radius * 0.78f, 0.06f, 0.50f, CryoCore);
            HeroVfxPool.Play(HeroVfxShape.Sphere, center + Vector3.up * 0.9f, Quaternion.identity,
                Vector3.one * (radius * 0.35f), Vector3.one * (radius * 1.38f), 0.52f, CryoCobalt, true);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Beam(center + Vector3.up * 0.18f, center + dir * radius + Vector3.up * 0.18f, 0.14f, 0.48f, CryoCore);
                Vector3 spirePos = center + dir * (radius * 0.78f);
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(18f, 0f, 0f);
                HeroVfxPool.Play(HeroVfxShape.Cube, spirePos + Vector3.up * 0.75f, rot,
                    new Vector3(0.22f, 0.15f, 0.22f), new Vector3(0.34f, 1.55f, 0.34f),
                    0.50f, i % 2 == 0 ? CryoCore : CryoCyan, true);
            }
        }
    }
}
