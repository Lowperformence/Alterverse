using Alterverse.Characters;
using Alterverse.Combat;
using UnityEngine;

namespace Alterverse.Visuals
{
    public sealed partial class HeroSkillVfx
    {
        private static readonly Color SolarCore = new(1f, 0.96f, 0.84f, 0.98f);
        private static readonly Color SolarAmber = new(1f, 0.56f, 0.10f, 0.94f);
        private static readonly Color SolarCrimson = new(0.95f, 0.20f, 0.06f, 0.90f);
        private static readonly Color SolarGold = new(1f, 0.82f, 0.28f, 0.94f);

        private static readonly Color CryoCore = new(0.94f, 0.99f, 1f, 0.98f);
        private static readonly Color CryoCyan = new(0.18f, 0.88f, 1f, 0.94f);
        private static readonly Color CryoCobalt = new(0.08f, 0.44f, 0.94f, 0.90f);
        private static readonly Color CryoIce = new(0.68f, 0.94f, 1f, 0.92f);

        public static void SolarisLanceBeam(GameObject actor, Vector3 impact, float travelTime, Transform target = null)
        {
            if (actor == null) return;
            Vector3 start = Muzzle(actor);
            Vector3 end = impact + Vector3.up * 0.25f;
            float range = HeroAbilityKit.LoadoutFor(HeroId.Solaris).Q.Range;
            float duration = Mathf.Max(0.16f, travelTime);
            Quaternion facing = Face(start, end);

            HeroVfxPool.Emit(HeroFxShape.Laser, start, end, new Vector3(0.32f, 0.32f, 1f),
                SolarAmber, duration, HeroFxMotion.LaserBeam, owner: actor,
                follow: target != null ? actor.transform : null, endFollow: target,
                cancelOnOwnerDeath: true, maxRange: range);
            HeroVfxPool.Emit(HeroFxShape.Laser, start, end, new Vector3(0.11f, 0.11f, 1f),
                SolarCore, duration, HeroFxMotion.LaserBeam, owner: actor,
                follow: target != null ? actor.transform : null, endFollow: target,
                cancelOnOwnerDeath: true, maxRange: range);
            Fx(HeroFxShape.Burst, start, SolarGold, 0.36f, 0.12f, rotation: facing, actor: actor);
            Fx(HeroFxShape.Ring, start, SolarCrimson, 0.42f, 0.16f, HeroFxMotion.Expand, facing, actor);
        }

        public static void SolarisMagmaEruption(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            Vector3 ground = Ground(center);
            float burnDuration = NewHeroesBalance.SolarisRiftBurnDuration;
            Fx(HeroFxShape.Ring, ground, SolarCrimson, radius * 1.05f, 0.42f, HeroFxMotion.Expand, actor: actor);
            Fx(HeroFxShape.Ring, ground + Vector3.up * 0.04f, SolarGold, radius * 0.78f, 0.36f, HeroFxMotion.Expand, actor: actor);
            HeroVfxPool.Emit(HeroFxShape.ShockDome, ground + Vector3.up * 0.18f, ground + Vector3.up * 0.18f,
                new Vector3(radius * 1.15f, 1.45f, radius * 1.15f), SolarAmber, 0.38f, HeroFxMotion.Expand, owner: actor);
            Fx(HeroFxShape.Orb, ground + Vector3.up * 0.55f, SolarCore, radius * 0.45f, 0.32f, HeroFxMotion.Contract, actor: actor);
            Shards(actor, ground + Vector3.up * 0.25f, radius * 0.65f, 4);

            // Persistent 3-second burning ground flame zone
            Fx(HeroFxShape.Ring, ground + Vector3.up * 0.02f, new Color(SolarCrimson.r, SolarCrimson.g, SolarCrimson.b, 0.82f),
                radius, burnDuration, HeroFxMotion.Hold, actor: actor);
            Fx(HeroFxShape.Cracks, ground + Vector3.up * 0.025f, SolarAmber, radius * 0.94f, burnDuration, HeroFxMotion.Hold, actor: actor);
            Fx(HeroFxShape.Runes, ground + Vector3.up * 0.05f, new Color(SolarGold.r, SolarGold.g, SolarGold.b, 0.76f),
                radius * 0.82f, burnDuration, HeroFxMotion.Orbit, actor: actor);

            for (int wave = 0; wave < 6; wave++)
            {
                float delay = wave * 0.48f;
                Vector3 flameCenter = ground + Vector3.up * 0.06f;
                HeroVfxPool.Sprite(HeroFxSprite.Fireball, flameCenter + Vector3.up * 0.22f, flameCenter + Vector3.up * 0.62f,
                    new Vector2(radius * 0.72f, radius * 0.72f),
                    wave % 2 == 0 ? SolarAmber : SolarCrimson, 0.52f, actor,
                    HeroFxMotion.Expand, delay: delay);
                Fx(HeroFxShape.Ring, flameCenter, SolarGold, radius * 0.88f, 0.46f,
                    HeroFxMotion.Contract, actor: actor, delay: delay);
            }
        }

        public static void SolarisFlareDash(GameObject actor, Vector3 from, Vector3 to)
        {
            if (actor == null) return;
            Quaternion face = Face(from, to);
            float distance = Vector3.Distance(from, to);
            Fx(HeroFxShape.Burst, from + Vector3.up * 0.42f, SolarCrimson, 0.72f, 0.20f, rotation: face, actor: actor);
            Fx(HeroFxShape.Ring, to + Vector3.up * 0.45f, SolarGold, 0.85f, 0.26f, HeroFxMotion.Expand, face, actor);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, (i + 0.5f) / 3f) + Vector3.up * 0.32f;
                HeroVfxPool.Emit(HeroFxShape.Bolt, p, p, new Vector3(0.32f, 0.32f, Mathf.Min(1.05f, distance * 0.32f)),
                    SolarAmber, 0.22f, HeroFxMotion.Contract, face, actor, delay: i * 0.03f);
            }
            actor.GetComponent<HeroVisualMotion>()?.PulseDash();
        }

        public static void SolarisSupernovaDetonation(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            Vector3 ground = Ground(center);
            HeroVfxPool.Emit(HeroFxShape.PressureWave, ground, ground, Vector3.one * (radius * 1.12f),
                SolarAmber, 0.54f, HeroFxMotion.RadialPulse, owner: actor);
            Fx(HeroFxShape.Ring, ground + Vector3.up * 0.04f, SolarCore, radius * 1.05f, 0.48f, HeroFxMotion.Expand, actor: actor);
            Fx(HeroFxShape.Cracks, ground + Vector3.up * 0.02f, SolarCrimson, radius * 0.96f, 0.52f, HeroFxMotion.Expand, actor: actor);
            HeroVfxPool.Emit(HeroFxShape.ShockDome, ground + Vector3.up * 0.24f, ground + Vector3.up * 0.24f,
                new Vector3(radius * 1.45f, 1.95f, radius * 1.45f), SolarCrimson, 0.46f, HeroFxMotion.Expand, owner: actor);
            Fx(HeroFxShape.Orb, ground + Vector3.up * 0.82f, SolarCore, radius * 0.68f, 0.40f, HeroFxMotion.Contract, actor: actor);
            Fx(HeroFxShape.Runes, ground + Vector3.up * 0.35f, SolarGold, radius * 0.90f, 0.46f, HeroFxMotion.Orbit, actor: actor);
            Shards(actor, ground + Vector3.up * 0.35f, radius * 0.95f, 6);
        }

        public static void KryosBasicHalberdSlash(GameObject actor, Vector3 impact)
        {
            if (actor == null) return;
            Vector3 origin = actor.transform.position;
            Vector3 forward = impact - origin;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = actor.transform.forward;
            forward.Normalize();
            Quaternion facing = Quaternion.LookRotation(forward, Vector3.up);
            Vector3 p = Vector3.Lerp(Muzzle(actor), impact + Vector3.up * 0.22f, 0.55f);

            HeroVfxPool.Emit(HeroFxShape.Slash, p, p, new Vector3(0.54f, 1f, 0.48f),
                CryoCyan, 0.17f, HeroFxMotion.Sweep, facing, actor);
            Fx(HeroFxShape.Slash, p + Vector3.up * 0.03f, CryoCore, 0.40f, 0.12f,
                HeroFxMotion.Sweep, facing, actor);
        }

        public static void KryosGlacialCleave(GameObject actor, Vector3 impact)
        {
            if (actor == null) return;
            Vector3 origin = actor.transform.position;
            Vector3 forward = impact - origin;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = actor.transform.forward;
            forward.Normalize();
            float range = Mathf.Max(1.8f, Vector3.Distance(origin, impact));
            KryosGlacialCleave(actor, origin, forward, range);
        }

        public static void KryosGlacialCleave(GameObject actor, Vector3 origin, Vector3 forward, float range)
        {
            if (actor == null) return;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = actor.transform.forward;
            forward.Normalize();
            Quaternion facing = Quaternion.LookRotation(forward, Vector3.up);
            Vector3 p = origin + forward * Mathf.Min(1.05f, range * 0.45f) + Vector3.up * 0.26f;

            HeroVfxPool.Emit(HeroFxShape.Slash, p, p, new Vector3(0.86f, 1f, 0.74f),
                CryoCyan, 0.20f, HeroFxMotion.Sweep, facing, actor);
            Fx(HeroFxShape.Slash, p + Vector3.up * 0.05f, CryoCore, 0.64f, 0.15f,
                HeroFxMotion.Sweep, facing * Quaternion.Euler(0f, 180f, 0f), actor);
            Fx(HeroFxShape.Hex, p, CryoIce, 0.48f, 0.18f, HeroFxMotion.Contract, Quaternion.Euler(25f, 0f, 0f), actor);
            Fx(HeroFxShape.Cracks, Ground(p), CryoCyan, 0.46f, 0.20f, actor: actor);
            Shards(actor, p, 0.52f, 2);
        }

        public static void KryosBastionAura(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            Vector3 ground = Ground(center);
            Fx(HeroFxShape.Hex, ground + Vector3.up * 0.04f, CryoCyan, radius * 0.95f, 0.48f, HeroFxMotion.Expand, actor: actor);
            Fx(HeroFxShape.Ring, ground + Vector3.up * 0.08f, CryoCore, radius * 0.76f, 0.42f, HeroFxMotion.Expand, actor: actor);
            Fx(HeroFxShape.Shield, center + Vector3.up * 0.55f, CryoIce, 1.25f, 0.44f, HeroFxMotion.Contract, actor: actor, follow: actor.transform);
        }

        public static void KryosFrostRushSpikes(GameObject actor, Vector3 from, Vector3 to)
        {
            if (actor == null) return;
            Vector3 dir = to - from;
            dir.y = 0f;
            float range = Mathf.Max(2.2f, dir.magnitude);
            if (dir.sqrMagnitude < 0.001f) dir = actor.transform.forward;
            dir.Normalize();
            KryosFrostRushSpikes(actor, from, dir, range);
            actor.GetComponent<HeroVisualMotion>()?.PulseDash();
        }

        public static void KryosFrostRushSpikes(GameObject actor, Vector3 origin, Vector3 forward, float range)
        {
            if (actor == null) return;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = actor.transform.forward;
            forward.Normalize();
            Quaternion facing = Quaternion.LookRotation(forward, Vector3.up);
            for (int i = 0; i < 4; i++)
            {
                float dist = Mathf.Lerp(0.65f, range * 0.95f, i / 3f);
                Vector3 pos = Ground(origin + forward * dist);
                float scale = Mathf.Lerp(0.55f, 1.05f, i / 3f);
                Fx(HeroFxShape.Shard, pos + Vector3.up * (0.28f * scale), i == 3 ? CryoCore : CryoCyan,
                    scale, 0.34f, HeroFxMotion.Expand, facing * Quaternion.Euler(22f, (i % 2 == 0 ? 14f : -14f), 0f),
                    actor, delay: i * 0.025f);
                if (i % 2 == 1)
                    Fx(HeroFxShape.Hex, pos + Vector3.up * 0.03f, CryoIce, 0.52f * scale, 0.28f, HeroFxMotion.Contract, actor: actor);
            }
        }

        public static void KryosAbsoluteZeroNova(GameObject actor, Vector3 center, float radius)
        {
            if (actor == null) return;
            Vector3 ground = Ground(center);
            HeroVfxPool.Emit(HeroFxShape.PressureWave, ground, ground, Vector3.one * (radius * 1.08f),
                CryoCyan, 0.54f, HeroFxMotion.RadialPulse, owner: actor);
            Fx(HeroFxShape.Hex, ground + Vector3.up * 0.05f, CryoCore, radius * 0.96f, 0.50f, HeroFxMotion.Expand, actor: actor);
            Fx(HeroFxShape.Cracks, ground + Vector3.up * 0.02f, CryoIce, radius * 0.92f, 0.52f, HeroFxMotion.Expand, actor: actor);
            HeroVfxPool.Emit(HeroFxShape.ShockDome, ground + Vector3.up * 0.20f, ground + Vector3.up * 0.20f,
                new Vector3(radius * 1.35f, 1.65f, radius * 1.35f), CryoCobalt, 0.45f, HeroFxMotion.Expand, owner: actor);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 spirePos = ground + dir * (radius * 0.72f) + Vector3.up * 0.35f;
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(20f, 0f, 0f);
                Fx(HeroFxShape.Shard, spirePos, i % 2 == 0 ? CryoCore : CryoCyan, 0.92f, 0.46f, HeroFxMotion.Expand, rot, actor);
            }
            Shards(actor, ground + Vector3.up * 0.35f, radius * 0.88f, 6);
        }
    }
}
