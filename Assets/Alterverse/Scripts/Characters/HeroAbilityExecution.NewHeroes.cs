using System.Collections;
using Alterverse.AI;
using Alterverse.Audio;
using Alterverse.Combat;
using Alterverse.Multiplayer;
using Alterverse.Visuals;
using UnityEngine;

namespace Alterverse.Characters
{
    public sealed partial class HeroAbilityExecution
    {
        private bool TryCastKryosSpecial(int slot, Health target, AimPose pose)
        {
            NewHeroVisual.NotifySkill(gameObject, slot);
            if (slot == 1)
            {
                // W: Cryo Bastion (Self + nearby allies glacial shield)
                if (self.TemporaryShield >= NewHeroesBalance.KryosBastionSelfShield - 5f && WoundedAlly(NewHeroesBalance.KryosBastionRadius, true) == null) return false;
                HeroCombatAudio.Cast(gameObject, 1);
                self.AddShield(NewHeroesBalance.KryosBastionSelfShield, NewHeroesBalance.KryosBastionSelfShieldSeconds, false);
                HeroSkillVfx.Support(gameObject, self, true, NewHeroesBalance.KryosBastionSelfShieldSeconds);
                HeroSkillVfx.KryosBastionAura(gameObject, transform.position, NewHeroesBalance.KryosBastionRadius);
                TeamMember own = GetComponent<TeamMember>();
                float r2 = NewHeroesBalance.KryosBastionRadius * NewHeroesBalance.KryosBastionRadius;
                for (int i = 0; i < Health.Active.Count; i++)
                {
                    Health ally = Health.Active[i];
                    if (ally == null || ally == self || ally.IsDead || !ally.isActiveAndEnabled || ally.GetComponent<HeroIdentity>() == null) continue;
                    TeamMember member = ally.GetComponent<TeamMember>();
                    if (own == null || member == null || own.Team != member.Team) continue;
                    Vector3 d = ally.transform.position - transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude <= r2)
                    {
                        ally.AddShield(NewHeroesBalance.KryosBastionAllyShield, NewHeroesBalance.KryosBastionAllyShieldSeconds, false, gameObject);
                        HeroSkillVfx.Support(gameObject, ally, true, NewHeroesBalance.KryosBastionAllyShieldSeconds);
                    }
                }
                return true;
            }
            if (slot == 2)
            {
                // E: Frost Rush (Short vanguard charge + frontal ice spike cone)
                Vector3 dir = pose.Direction;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
                dir.Normalize();
                Vector3 from = transform.position;
                Vector3 end = from + dir * NewHeroesBalance.KryosRushDash;
                MobaBotMover mover = GetComponent<MobaBotMover>();
                if (mover != null && target != null && Vector3.Dot(dir, target.transform.position - from) > 0f)
                    end = from + dir * Mathf.Min(NewHeroesBalance.KryosRushDash, Mathf.Max(0f, HeroCombatRules.TargetDistance(from, target) - 1.1f));
                end = GameplayCollision.ClampToRoundedArena(end, ArenaLayout.MovementHalfWidth, ArenaLayout.MovementHalfHeight);
                if ((end - from).sqrMagnitude < 0.01f || (mover != null && !mover.CanRepositionTo(end))) return false;
                if (!locomotion.BeginDash(end)) return false;
                HeroCombatAudio.Cast(gameObject, 2);
                mover?.ResetSteering();
                HeroSkillVfx.Dash(gameObject, from, locomotion.DashDestination, 2);
                StartCoroutine(ResolveKryosFrostRush(dir, life));
                return true;
            }
            return false;
        }

        private IEnumerator ResolveKryosFrostRush(Vector3 dir, int castLife)
        {
            yield return new WaitForSeconds(NewHeroesBalance.KryosRushWindup);
            if (castLife != life || self == null || self.IsDead || !HeroCombatStatus.CanAct(gameObject)) yield break;
            Vector3 origin = transform.position;
            HeroSkillVfx.KryosFrostRushSpikes(gameObject, origin, dir, NewHeroesBalance.KryosRushRange);
            bool anyHit = false;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                Health enemy = Health.Active[i];
                if (!HeroCombatRules.Enemy(gameObject, enemy)) continue;
                if (!AimGeometry.ConeBody(enemy, origin, dir, NewHeroesBalance.KryosRushRange, 75f, true)) continue;
                Hit(2, enemy, true, true);
                anyHit = true;
            }
            if (anyHit) HeroCombatAudio.Impact(gameObject, 2, origin + dir * 1.6f);
        }

        private IEnumerator ResolveSolarisMagmaBurnZone(Vector3 center, float radius, int castLife)
        {
            float started = Time.time;
            int ticks = 0;
            while (ticks < NewHeroesBalance.SolarisRiftBurnTicks)
            {
                yield return null;
                if (castLife != life || self == null || self.IsDead || !Alterverse.Multiplayer.CoopAuthority.CanSimulateHostGameplay)
                    yield break;
                float elapsed = Time.time - started;
                int due = Mathf.Min(NewHeroesBalance.SolarisRiftBurnTicks, Mathf.FloorToInt((elapsed + 0.0001f) / 0.5f));
                if (due <= ticks) continue;

                bool confirmed = false;
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                {
                    Health enemy = Health.Active[i];
                    if (!HeroCombatRules.Enemy(gameObject, enemy)) continue;
                    if (!AimGeometry.Circle(center, enemy.transform.position, radius)) continue;
                    float before = enemy.Current + enemy.Shield;
                    for (int t = ticks; t < due; t++)
                        HeroCombatRules.Damage(gameObject, enemy, NewHeroesBalance.SolarisRiftBurnTickDamage);
                    if (enemy.Current + enemy.Shield < before)
                    {
                        confirmed = true;
                        HeroCombatStatus.Apply(enemy, NewHeroesBalance.SolarisRiftSlow, 0.75f);
                        HeroSkillVfx.Impact(gameObject, enemy, 1);
                    }
                }
                if (confirmed) HeroCombatAudio.Impact(gameObject, 1, center);
                ticks = due;
            }
        }
    }
}
