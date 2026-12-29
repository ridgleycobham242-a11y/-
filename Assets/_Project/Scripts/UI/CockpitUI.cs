#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.UI;
using StrikeZero.Combat;

namespace StrikeZero.UI
{
    /// <summary>
    /// Minimal frameless 22-deg angled cockpit HUD placeholder referencing Assets/_Project/Art/UI/ 9-slice sprites.
    /// Designed to bind directly to AC6 center reticle arcs, EXVS armor/SEED emblem, and F3 dev stats.
    /// </summary>
    public sealed class CockpitHUD : MonoBehaviour
    {
        public MobileSuitController player;
        public Text statusLabel;
        public GameObject devOverlay;
        public Text devStatsLabel;

        private bool _devOpen;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3))
            {
                _devOpen = !_devOpen;
                if (devOverlay != null) devOverlay.SetActive(_devOpen);
            }

            if (player != null && player.PowerArmor != null && statusLabel != null)
            {
                string ps = player.PowerArmor.IsPowerDown ? "PS DOWN // ARMOR SCHNEIDER" : "PS ON";
                statusLabel.text = $"GAT-X105  HP {player.PowerArmor.Hp:0}/{player.PowerArmor.MaxHp:0}  BAT {player.PowerArmor.CurrentEnergy:0}/{player.PowerArmor.MaxEnergy:0}  [{ps}]";
            }

            if (_devOpen && devStatsLabel != null)
            {
                float fps = 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
                devStatsLabel.text = $"FPS: {fps:0} | State: {(player != null ? player.CurrentState.ToString() : "N/A")}";
            }
        }
    }
}
#endif
