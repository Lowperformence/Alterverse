using UnityEngine;

namespace Alterverse.CameraSystem
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class MobaCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 12.24f, -9.18f);
        [SerializeField, Min(0.1f)] private float followSharpness = 12f;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.8f, 0f);
        [SerializeField, Range(30f, 70f)] private float fieldOfView = 46f;

        private UnityEngine.Camera gameplayCamera;
        private Vector3 lastTargetPosition;
        private float insertionFraming;
        private Vector3 ActiveOffset => offset * Mathf.Lerp(1f, 1.45f, Mathf.Max(insertionFraming, finaleFraming));
        private Alterverse.Characters.HeroLocomotion locomotion;
        private bool finaleActive;
        private Vector3 finaleStartPosition, finaleTargetPosition;
        private float finaleStartedAt, finaleFraming, finaleShake;

        private void Awake()
        {
            gameplayCamera = GetComponent<UnityEngine.Camera>();
            gameplayCamera.fieldOfView = fieldOfView;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            finaleActive = false;
            finaleFraming = 0f;
            finaleShake = 0f;
            locomotion=target!=null?target.GetComponent<Alterverse.Characters.HeroLocomotion>():null;
            SnapToTarget();
        }

        /// <summary>Presentation only: widen the spawn view for the cargo lander, then return continuously.</summary>
        public void SetInsertionFraming(float weight)
        {
            insertionFraming = Mathf.Clamp01(weight);
            SnapToTarget();
        }

        /// <summary>Sweep camera across the arena to frame the losing base Reality Core collapse.</summary>
        public void BeginFinaleFocus(Vector3 coreWorldPosition)
        {
            finaleStartPosition = target != null ? target.position : ( transform.position - ActiveOffset );
            finaleTargetPosition = coreWorldPosition;
            finaleStartedAt = Time.unscaledTime;
            finaleActive = true;
        }

        public void TriggerFinaleShake(float intensity)
        {
            finaleShake = Mathf.Max(finaleShake, Mathf.Clamp(intensity, 0f, 1.5f));
        }

        public void ClearFinaleFocus()
        {
            finaleActive = false;
            finaleFraming = 0f;
            finaleShake = 0f;
        }

        private void LateUpdate()
        {
            if (finaleActive)
            {
                float elapsed = Mathf.Max(0f, Time.unscaledTime - finaleStartedAt);
                float sweepT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.72f));
                finaleFraming = Mathf.SmoothStep(0f, 0.85f, Mathf.Clamp01(elapsed / 0.90f));
                Vector3 focus = Vector3.Lerp(finaleStartPosition, finaleTargetPosition, sweepT);
                finaleShake = Mathf.MoveTowards(finaleShake, 0f, Time.unscaledDeltaTime * 1.85f);
                Vector3 shakeOffset = Vector3.zero;
                if (finaleShake > 0.001f)
                {
                    float s = finaleShake * 0.55f;
                    shakeOffset = new Vector3(
                        Mathf.Sin(Time.unscaledTime * 47f) * s,
                        Mathf.Cos(Time.unscaledTime * 59f) * s * 0.65f,
                        Mathf.Sin(Time.unscaledTime * 53f + 1.2f) * s);
                }
                Vector3 desiredFinalePos = focus + ActiveOffset + shakeOffset;
                float finaleBlend = 1f - Mathf.Exp(-14f * Mathf.Max(0.001f, Time.unscaledDeltaTime));
                transform.position = Vector3.Lerp(transform.position, desiredFinalePos, finaleBlend);
                transform.rotation = Quaternion.LookRotation(lookOffset - ActiveOffset, Vector3.up);
                return;
            }

            if (target == null) return;

            if((target.position-lastTargetPosition).sqrMagnitude>144f){SnapToTarget();return;}
            lastTargetPosition=target.position;
            Vector3 desiredPosition = target.position + ActiveOffset;
            float blend = 1f - Mathf.Exp(-(locomotion!=null&&locomotion.OwnsMovementFrame?Mathf.Max(24,followSharpness):followSharpness) * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            // Following position must not steer camera-relative input by changing camera yaw.
            transform.rotation=Quaternion.LookRotation(lookOffset-ActiveOffset,Vector3.up);
        }

        private void SnapToTarget()
        {
            if (target == null) return;
            lastTargetPosition=target.position;
            transform.position = target.position + ActiveOffset;
            // Following position must not steer camera-relative input by changing camera yaw.
            transform.rotation=Quaternion.LookRotation(lookOffset-ActiveOffset,Vector3.up);
        }
    }
}

