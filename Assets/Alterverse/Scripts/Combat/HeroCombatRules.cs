using Alterverse.Characters;
using Alterverse.Match;
using UnityEngine;
namespace Alterverse.Combat
{
    public static class HeroCombatRules
    {
        public static float Distance(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        // Heroes and minions intentionally use centre-to-centre combat ranges. Large objectives
        // use their physical surface instead, including trigger colliders such as dimension planets.
        // This prevents short-range heroes from having to walk inside a planet/objective model
        // before an otherwise valid melee attack or targeted ability can connect.
        public static float TargetDistance(Vector3 origin,Health target)
        {
            if(target==null)return float.MaxValue;
            if(target.GetComponent<HeroIdentity>()!=null||target.GetComponent<LaneMinion>()!=null)
                return Distance(origin,target.transform.position);
            Collider body=target.GetComponent<Collider>();
            if(body==null||!body.enabled)body=target.GetComponentInChildren<Collider>();
            if(body==null||!body.enabled)return Distance(origin,target.transform.position);
            Vector3 point=origin;point.y=body.bounds.center.y;
            return Distance(origin,body.ClosestPoint(point));
        }

        public static float BasicDistance(Vector3 origin,Health target)=>TargetDistance(origin,target);

        // One ordering for cone preview, automatic ranged acquisition and damage:
        // enemy hero class, then remaining HP, then distance. No weighted score
        // can let a nearby minion outrank an eligible hero.
        public static bool PreferConeTarget(Health candidate,Health best,Vector3 origin)
        {
            if(best==null)return true;
            bool hero=candidate.GetComponent<HeroIdentity>()!=null;
            bool bestHero=best.GetComponent<HeroIdentity>()!=null;
            if(hero!=bestHero)return hero;
            if(!Mathf.Approximately(candidate.Current,best.Current))
                return candidate.Current<best.Current;
            return TargetDistance(origin,candidate)<TargetDistance(origin,best);
        }

        public static bool Enemy(GameObject actor, Health target)
        {
            if (target == null || target.IsDead || !target.isActiveAndEnabled || target.gameObject == actor) return false;
            TeamMember member = actor.GetComponent<TeamMember>(); if (member == null) return false;
            RealityCore core = target.GetComponent<RealityCore>();
            if (core != null) return core.Team != member.Team && core.IsVulnerable;
            DimensionPlanet planet = target.GetComponent<DimensionPlanet>(); if (planet != null) return planet.Available;
            LaneMinion minion = target.GetComponent<LaneMinion>(); if (minion != null) return minion.Team != member.Team;
            LaneTower tower = target.GetComponent<LaneTower>(); if (tower != null) return tower.Team != member.Team;
            TeamMember other = target.GetComponent<TeamMember>(); return other != null && other.Team != member.Team;
        }
        public static float Damage(GameObject actor, Health target, float amount)
        {
            if (!Enemy(actor, target)) return 0;
            float before = target.Current;
            float beforeTotal=target.Current+target.Shield;
            target.TakeDamage(amount, actor);
            Alterverse.Multiplayer.CoopGameplayCommands.RecordAuthoritativeDamage(actor,Mathf.Max(0,beforeTotal-target.Current-target.Shield));
            return Mathf.Max(0, before - target.Current);
        }
        public static float Interval(GameObject actor, float baseline)
        { return baseline * (actor.GetComponent<PlanetBuffReceiver>()?.CooldownMultiplier ?? 1f); }
        public static void BasicHit(GameObject actor, Health target, float amount)
        {
            HeroCombatProfile profile=actor.GetComponent<HeroCombatProfile>();
            HeroAttackDelivery.For(actor).Basic(target,amount,profile!=null?profile.AttackRange:TargetDistance(actor.transform.position,target)+.05f);
        }
        internal static void ResolveBasicHit(GameObject actor,Health target,float amount)
        {
            float before=target.Current+target.Shield;
            float dealt = Damage(actor, target, amount);
            bool damaged = target.Current+target.Shield<before;
            if(damaged){actor.GetComponent<VoidKnightState>()?.RecordBasicHit();Alterverse.Audio.HeroCombatAudio.Play(actor,0,true,target.transform.position);Alterverse.Visuals.HeroSkillVfx.Impact(actor,target,-1);}
            HeroIdentity identity = actor.GetComponent<HeroIdentity>();
            Health hp = actor.GetComponent<Health>();
            if (identity != null && identity.Hero == HeroId.Rook && hp != null && hp.Normalized < .6f && target.GetComponent<HeroIdentity>() != null)
                hp.Heal(dealt * .12f,false);
            if (damaged && identity != null && identity.Hero == HeroId.Kryos && Random.value < NewHeroesBalance.KryosBasicSlowChance)
            {
                HeroCombatStatus.Apply(target, NewHeroesBalance.KryosBasicSlow, NewHeroesBalance.KryosBasicSlowSeconds);
                Alterverse.Visuals.HeroSkillVfx.Debuff(actor, target, -1);
            }
        }
    }
}
