#if UNITY_5_3_OR_NEWER
using UnityEngine;
using StrikeZero.Core;
using StrikeZero.Data;
using StrikeZero.Combat;

namespace StrikeZero.Loadout
{
    /// <summary>Live Striker Pack swapping with 450ms docking i-frames, rear eject impact, and +20 battery.</summary>
    public sealed class LoadoutController : MonoBehaviour
    {
        public StrikerPackDataSO primaryPack;
        public StrikerPackDataSO secondaryPack;
        public NarrativeEventChannelSO narrativeChannel;
        public StrikerPackId ActivePackId { get; private set; } = StrikerPackId.AILE;
        public float SwapCooldown { get; private set; }
        public float SwapInvulnTimer { get; private set; }

        private MobileSuitController _suit;
        private GameObject _activeVisual;

        private void Awake() => _suit = GetComponent<MobileSuitController>();

        private void Update()
        {
            if (SwapCooldown > 0f) SwapCooldown = Mathf.Max(0f, SwapCooldown - Time.deltaTime);
            if (SwapInvulnTimer > 0f) SwapInvulnTimer = Mathf.Max(0f, SwapInvulnTimer - Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.R) && SwapCooldown <= 0f) TriggerSwap();
        }

        public bool TriggerSwap()
        {
            if (SwapCooldown > 0f || primaryPack == null || secondaryPack == null) return false;
            var next = ActivePackId == primaryPack.packId ? secondaryPack : primaryPack;
            ActivePackId = next.packId;
            SwapCooldown = 12f;
            SwapInvulnTimer = 0.45f;
            _suit?.PowerArmor?.RestoreEnergy(20f);
            if (_suit?.PowerArmor != null) _suit.PowerArmor.DrainRate = next.drainRate;
            narrativeChannel?.Raise("ON_STRIKER_SWAP", next.modelCode);
            if (next.suitVariantPrefab != null)
            {
                if (_activeVisual != null) Destroy(_activeVisual);
                _activeVisual = Instantiate(next.suitVariantPrefab, transform);
            }
            return true;
        }
    }
}
#endif
