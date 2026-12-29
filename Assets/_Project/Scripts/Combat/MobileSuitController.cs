#if UNITY_5_3_OR_NEWER
using UnityEngine;
using StrikeZero.Core;
using StrikeZero.Combat;
using StrikeZero.Data;
using StrikeZero.Presentation;

namespace StrikeZero.Combat
{
    /// <summary>Core player controller: EXVS Zunda BD / Rainbow Step, 0ms Q parry, CIWS, SEED burst.</summary>
    [RequireComponent(typeof(MechaProceduralPose))]
    public sealed class MobileSuitController : MonoBehaviour
    {
        public MobileSuitDataSO suitData;
        public NarrativeEventChannelSO narrativeChannel;
        public MobileSuitFSMState CurrentState { get; private set; } = MobileSuitFSMState.IDLE;
        public BatteryPSModule PowerArmor { get; private set; }
        public InputRingBuffer InputBuffer { get; } = new InputRingBuffer();

        private MechaProceduralPose _pose;
        private Vector3 _velocity;
        private Vector3 _aimDir = Vector3.forward;
        private float _boost = 100f;
        private bool _overheated;
        private float _overheatTimer;
        private float _guardWindowMs;
        private float _guardCooldownMs;
        private float _hitFlash;
        private float _seed = 25f;
        private float _seedActiveTimer;

        private void Awake()
        {
            _pose = GetComponent<MechaProceduralPose>();
            float hp = suitData != null ? suitData.maxHp : 220f;
            float bat = suitData != null && suitData.defaultPack != null ? suitData.defaultPack.maxBattery : 100f;
            int ext = suitData != null && suitData.defaultPack != null ? suitData.defaultPack.externalBatteryCount : 0;
            PowerArmor = new BatteryPSModule(hp, bat, ext);
            PowerArmor.OnPowerDown += () => narrativeChannel?.Raise("ON_PS_DOWN", "ALERT");
            PowerArmor.OnPowerRestart += () => narrativeChannel?.Raise("ON_PS_RESTART", "STRIKE-01");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            PowerArmor.Tick(dt);
            _hitFlash = Mathf.Max(0f, _hitFlash - dt / 0.065f);
            _guardWindowMs = Mathf.Max(0f, _guardWindowMs - dt * 1000f);
            _guardCooldownMs = Mathf.Max(0f, _guardCooldownMs - dt * 1000f);
            if (_seedActiveTimer > 0f) _seedActiveTimer = Mathf.Max(0f, _seedActiveTimer - dt);

            if (_overheated)
            {
                _overheatTimer -= dt;
                if (_overheatTimer <= 0f) { _overheated = false; _boost = 100f; }
            }
            else if (CurrentState != MobileSuitFSMState.BOOST_DASH && CurrentState != MobileSuitFSMState.RAINBOW_STEP)
            {
                float rate = (_boost > 1f && _boost <= 25f) ? 65f : 38f;
                _boost = Mathf.Min(100f, _boost + rate * dt);
            }

            Vector2 moveIn = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector3 targetVel = new Vector3(moveIn.x, 0f, moveIn.y).normalized * (suitData != null ? suitData.baseMaxSpeed : 16f);
            bool braking = Vector3.Dot(_velocity, targetVel) < 0f;
            float accel = braking ? 18f * 1.9f : 11.5f;
            _velocity = Vector3.Lerp(_velocity, targetVel, 1f - Mathf.Exp(-accel * dt));
            transform.position += _velocity * dt;

            if (Input.GetKeyDown(KeyCode.Q) && _guardCooldownMs <= 0f)
            {
                _guardWindowMs = 230f;
                CurrentState = MobileSuitFSMState.GUARD;
            }
            if (Input.GetKeyDown(KeyCode.E) && _seed >= 50f && _seedActiveTimer <= 0f)
            {
                _seed -= CurrentState == MobileSuitFSMState.HITSTUN ? 80f : 50f;
                _seed = Mathf.Max(0f, _seed);
                _seedActiveTimer = 5f;
                CurrentState = MobileSuitFSMState.SEED_BURST;
            }

            if (moveIn.sqrMagnitude > 0.04f) _aimDir = new Vector3(moveIn.x, 0f, moveIn.y).normalized;
            _pose.ApplyPose(_velocity, _aimDir, CurrentState == MobileSuitFSMState.BOOST_DASH, braking, dt);
            _pose.ApplyMaterialState(
                PowerArmor.IsPowerDown ? 1f : 0f,
                _hitFlash,
                _seedActiveTimer > 0f ? new Color(0.98f, 0.75f, 0.14f) : new Color(0.73f, 0.90f, 0.99f));
        }
    }
}
#endif
