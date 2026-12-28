using Alterverse.Combat;
using UnityEngine;

namespace Alterverse.Match
{
    public enum PlanetBuffType { Flux, Guard }

    public enum MidMatchPerkType
    {
        None = 0,
        Movement = 1,
        Damage = 2,
        MaxHealth = 3
    }

    [RequireComponent(typeof(Health))]
    public sealed class PlanetBuffReceiver : MonoBehaviour
    {
        private float fluxUntil, guardUntil;
        private Transform planetBuffRing;
        private LineRenderer planetBuffRingLine;
        private Material planetBuffRingMaterial;
        private const int PlanetRingSegments = 64;
        private MidMatchPerkType selectedPerk;
        private bool networkPerkSynced;

        public const float FluxDamageBonus = .15f, GuardDamageReduction = .20f;
        public const float MidMatchMoveBonus = .15f;
        public const float MidMatchDamageBonus = .15f;
        public const float MidMatchHealthBonus = .15f;

        public bool FluxActive => Time.time < fluxUntil;
        public bool GuardActive => Time.time < guardUntil;
        public float FluxRemaining => Mathf.Max(0, fluxUntil - Time.time);
        public float GuardRemaining => Mathf.Max(0, guardUntil - Time.time);
        public float ActiveRemaining => Mathf.Max(FluxRemaining, GuardRemaining);

        public MidMatchPerkType SelectedPerk => selectedPerk;
        public bool HasSelectedMidMatchPerk => selectedPerk != MidMatchPerkType.None;

        public float CooldownMultiplier => 1f;

        // Read automatically by HeroMotor.MoveSpeed and MobaBotMover.MoveSpeed
        public float MoveSpeedMultiplier =>
            selectedPerk == MidMatchPerkType.Movement &&
            (!Alterverse.Multiplayer.CoopAuthority.Active || Alterverse.Multiplayer.CoopAuthority.LocalHasServerAuthority || networkPerkSynced)
                ? 1f + MidMatchMoveBonus : 1f;

        public void ConfirmNetworkPerkSync() => networkPerkSynced = true;

        // Read automatically by Health.TakeDamage for all basic attacks, skillshots & abilities
        public float OutgoingDamageMultiplier =>
            (FluxActive ? 1f + FluxDamageBonus : 1f) *
            (selectedPerk == MidMatchPerkType.Damage ? 1f + MidMatchDamageBonus : 1f);

        public float DamageTakenMultiplier => GuardActive ? 1f - GuardDamageReduction : 1f;

        public string ActiveLabel =>
            FluxActive && GuardActive ? "FLUX + GUARD" :
            FluxActive ? "FLUX • +15% DAMAGE" :
            GuardActive ? "GUARD • -20% DAMAGE TAKEN" : "";

        public string MidMatchPerkLabel => selectedPerk switch
        {
            MidMatchPerkType.Movement => "PASSIVE • +15% MOVEMENT",
            MidMatchPerkType.Damage => "PASSIVE • +15% DAMAGE",
            MidMatchPerkType.MaxHealth => "PASSIVE • +15% MAX HP",
            _ => ""
        };

        private void Update()
        {
            // The ring is a cosmetic indicator only. It follows the existing timed
            // planet buffs and never changes gameplay, targeting, or collision.
            bool showRing = FluxActive || GuardActive;
            if (!showRing)
            {
                if (planetBuffRing != null) planetBuffRing.gameObject.SetActive(false);
                return;
            }

            EnsurePlanetBuffRing();
            if (planetBuffRing == null || planetBuffRingLine == null) return;
            if (!planetBuffRing.gameObject.activeSelf) planetBuffRing.gameObject.SetActive(true);

            Collider body = GetComponent<Collider>();
            float height = body != null ? Mathf.Max(1f, body.bounds.size.y) : 1.8f;
            float radius = body != null ? Mathf.Clamp(Mathf.Max(body.bounds.extents.x, body.bounds.extents.z) * 1.45f, .62f, 1.25f) : .78f;
            planetBuffRing.localPosition = new Vector3(0f, height * .48f + Mathf.Sin(Time.time * 2.2f) * .045f, 0f);
            planetBuffRing.localRotation = Quaternion.Euler(0f, Time.time * 42f, 0f);
            planetBuffRingLine.startWidth = planetBuffRingLine.endWidth = .045f + Mathf.Sin(Time.time * 3f) * .006f;
            for (int i = 0; i <= PlanetRingSegments; i++)
            {
                float angle = (float)i / PlanetRingSegments * Mathf.PI * 2f;
                planetBuffRingLine.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
        }

        private void EnsurePlanetBuffRing()
        {
            if (planetBuffRing != null) return;
            GameObject ringObject = new GameObject("DF_PlanetBuff_RedOrbit");
            planetBuffRing = ringObject.transform;
            planetBuffRing.SetParent(transform, false);
            planetBuffRingLine = ringObject.AddComponent<LineRenderer>();
            planetBuffRingLine.useWorldSpace = false;
            planetBuffRingLine.loop = false;
            planetBuffRingLine.positionCount = PlanetRingSegments + 1;
            planetBuffRingLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            planetBuffRingLine.receiveShadows = false;
            planetBuffRingLine.textureMode = LineTextureMode.Stretch;
            planetBuffRingLine.alignment = LineAlignment.View;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            if (shader != null)
            {
                planetBuffRingMaterial = new Material(shader);
                Color materialRed = new Color(1f, .025f, .035f, 1f);
                if (planetBuffRingMaterial.HasProperty("_BaseColor"))
                    planetBuffRingMaterial.SetColor("_BaseColor", materialRed);
                if (planetBuffRingMaterial.HasProperty("_Color"))
                    planetBuffRingMaterial.SetColor("_Color", materialRed);

                // URP Unlit is opaque by default; enable alpha blending so the
                // LineRenderer's 0.5 vertex alpha is rendered as actual transparency.
                if (planetBuffRingMaterial.HasProperty("_Surface"))
                    planetBuffRingMaterial.SetFloat("_Surface", 1f);
                if (planetBuffRingMaterial.HasProperty("_Blend"))
                    planetBuffRingMaterial.SetFloat("_Blend", 0f);
                if (planetBuffRingMaterial.HasProperty("_SrcBlend"))
                    planetBuffRingMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (planetBuffRingMaterial.HasProperty("_DstBlend"))
                    planetBuffRingMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (planetBuffRingMaterial.HasProperty("_ZWrite"))
                    planetBuffRingMaterial.SetFloat("_ZWrite", 0f);
                planetBuffRingMaterial.SetOverrideTag("RenderType", "Transparent");
                planetBuffRingMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                planetBuffRingMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                planetBuffRingMaterial.DisableKeyword("_ALPHATEST_ON");
                planetBuffRingLine.material = planetBuffRingMaterial;
            }
            // Half alpha on the line keeps the ring clearly red while letting the
            // character and battlefield show through it.
            Color halfTransparentRed = new Color(1f, .025f, .035f, .5f);
            planetBuffRingLine.startColor = planetBuffRingLine.endColor = halfTransparentRed;
            planetBuffRingLine.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (planetBuffRing != null) Destroy(planetBuffRing.gameObject);
            if (planetBuffRingMaterial != null) Destroy(planetBuffRingMaterial);
        }

        public void Apply(PlanetBuffType type, float duration)
        {
            float until = Time.time + Mathf.Max(1, duration);
            if (type == PlanetBuffType.Flux) fluxUntil = Mathf.Max(fluxUntil, until);
            else guardUntil = Mathf.Max(guardUntil, until);
        }

        public bool SelectMidMatchPerk(MidMatchPerkType perk)
        {
            if (perk == MidMatchPerkType.None || selectedPerk != MidMatchPerkType.None)
                return false;

            selectedPerk = perk;
            if (Alterverse.Multiplayer.CoopAuthority.Active && !Alterverse.Multiplayer.CoopAuthority.LocalHasServerAuthority)
                Alterverse.Multiplayer.CoopHeroStateSync.NotifyLocalMidMatchPerk(gameObject, (int)perk);
            else
                networkPerkSynced = true;

            if (perk == MidMatchPerkType.MaxHealth)
            {
                Health health = GetComponent<Health>();
                if (health != null)
                    health.ApplyMidMatchVitalityBonus(MidMatchHealthBonus);
            }

            if (Alterverse.Characters.LocalHeroContext.IsLocal(gameObject))
                Alterverse.Audio.DimensionAudio.Play(Alterverse.Audio.DimensionSound.Heal, .55f);

            return true;
        }

        public void ResetMidMatchPerk()
        {
            selectedPerk = MidMatchPerkType.None;
            networkPerkSynced = false;
        }
    }
}
