#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.UI;
using StrikeZero.Data;

namespace StrikeZero.Narrative
{
    /// <summary>Non-blocking bottom-right radio comms overlay listening to NarrativeEventChannelSO.</summary>
    public sealed class CommsOverlayController : MonoBehaviour
    {
        public NarrativeEventChannelSO channel;
        public CommsDialogueSO[] dialogues;
        public GameObject panelRoot;
        public Text speakerLabel;
        public Text bodyLabel;
        public Image portraitImage;
        public float displayDuration = 3.6f;

        private float _timer;

        private void OnEnable()
        {
            if (channel != null) channel.OnNarrativeTrigger += HandleTrigger;
        }

        private void OnDisable()
        {
            if (channel != null) channel.OnNarrativeTrigger -= HandleTrigger;
        }

        private void HandleTrigger(string eventId, string contextTag)
        {
            if (dialogues == null || panelRoot == null) return;
            foreach (var d in dialogues)
            {
                if (d != null && d.eventId == eventId)
                {
                    if (speakerLabel != null) speakerLabel.text = $"{d.speaker} // {d.callsign}";
                    if (bodyLabel != null) bodyLabel.text = d.line;
                    if (portraitImage != null && d.portrait != null) portraitImage.sprite = d.portrait;
                    panelRoot.SetActive(true);
                    _timer = displayDuration;
                    return;
                }
            }
        }

        private void Update()
        {
            if (_timer > 0f)
            {
                _timer -= Time.unscaledDeltaTime;
                if (_timer <= 0f && panelRoot != null) panelRoot.SetActive(false);
            }
        }
    }
}
#endif
