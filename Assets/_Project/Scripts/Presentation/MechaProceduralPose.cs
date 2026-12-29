#if UNITY_5_3_OR_NEWER
using UnityEngine;
using StrikeZero.Core;
using StrikeZero.Data;

namespace StrikeZero.Presentation
{
    /// <summary>
    /// Eliminates "zombie T-pose sliding" via SpaceHover hero stance, velocity-driven pitch/bank,
    /// wing sweep, upper-body aim tracking, and zero-GC MaterialPropertyBlock shader uniforms.
    /// </summary>
    public sealed class MechaProceduralPose : MonoBehaviour
    {
        private static readonly int PropPsDeactivated = Shader.PropertyToID("_PsDeactivated");
        private static readonly int PropHitFlash = Shader.PropertyToID("_HitFlash");
        private static readonly int PropRimColor = Shader.PropertyToID("_RimColor");
        private static readonly int PropCloakAmount = Shader.PropertyToID("_CloakAmount");

        [Header("Hero Stance & Zero-G Dynamics")]
        [SerializeField] private float hoverBobAmplitude = 0.08f;
        [SerializeField] private float hoverBobSpeed = 2.4f;
        [SerializeField] private float maxForwardLeanDeg = 18f;
        [SerializeField] private float maxBackLeanDeg = 12f;
        [SerializeField] private float maxBankRollDeg = 22f;
        [SerializeField] private float poseSmooth = 10f;
        [SerializeField] private Transform upperBodyPivot;

        private MaterialPropertyBlock _mpb;
        private Renderer[] _renderers;
        private Vector3 _baseLocalPos;
        private float _curPitch;
        private float _curRoll;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _baseLocalPos = transform.localPosition;
        }

        public void ApplyPose(Vector3 velocity, Vector3 aimDir, bool isDashing, bool isBraking, float dt)
        {
            Vector3 fwd = aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : transform.forward;
            float fwdSpeed = Vector3.Dot(velocity, fwd);
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float strafeSpeed = Vector3.Dot(velocity, right);

            float targetPitch = isBraking
                ? -maxBackLeanDeg
                : Mathf.Clamp(fwdSpeed / 16f, -0.6f, 1f) * (isDashing ? maxForwardLeanDeg : maxForwardLeanDeg * 0.65f);
            float targetRoll = Mathf.Clamp(-strafeSpeed / 16f, -1f, 1f) * maxBankRollDeg;

            _curPitch = Mathf.Lerp(_curPitch, targetPitch, 1f - Mathf.Exp(-poseSmooth * dt));
            _curRoll = Mathf.Lerp(_curRoll, targetRoll, 1f - Mathf.Exp(-poseSmooth * dt));

            float bob = Mathf.Sin(Time.time * hoverBobSpeed) * hoverBobAmplitude;
            transform.localPosition = _baseLocalPos + Vector3.up * bob;
            // Subtle 12° heroic side-turn during hover idle
            float idleTwist = velocity.sqrMagnitude < 0.25f ? 12f : 0f;
            Quaternion aimRot = Quaternion.LookRotation(fwd, Vector3.up);
            transform.rotation = aimRot * Quaternion.Euler(_curPitch, idleTwist, _curRoll);

            if (upperBodyPivot != null)
            {
                upperBodyPivot.rotation = Quaternion.Slerp(upperBodyPivot.rotation, aimRot, 1f - Mathf.Exp(-14f * dt));
            }
        }

        public void ApplyMaterialState(float psDeactivated, float hitFlash, Color rimColor, float cloakAmount = 0f)
        {
            if (_renderers == null) return;
            _mpb.SetFloat(PropPsDeactivated, psDeactivated);
            _mpb.SetFloat(PropHitFlash, hitFlash);
            _mpb.SetColor(PropRimColor, rimColor);
            _mpb.SetFloat(PropCloakAmount, cloakAmount);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
#endif
