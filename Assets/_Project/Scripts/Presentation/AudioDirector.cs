#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace StrikeZero.Presentation
{
    public enum MusicStemLayer { Deck, Combat, Boss, BossPhase3 }

    /// <summary>136 BPM D Minor 3-layer adaptive music director with 80ms bullet-time 450Hz LPF sweep.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public AudioSource deckSource;
        public AudioSource combatSource;
        public AudioSource bossSource;
        public AudioLowPassFilter masterLowPass;

        private MusicStemLayer _targetStem = MusicStemLayer.Deck;
        private float _targetCutoff = 22000f;

        public void SetStem(MusicStemLayer stem) => _targetStem = stem;
        public void SetBulletTimeFilter(bool active) => _targetCutoff = active ? 450f : 22000f;

        private void Update()
        {
            float fade = 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            if (deckSource != null) deckSource.volume = Mathf.Lerp(deckSource.volume, _targetStem == MusicStemLayer.Deck ? 0.65f : 0f, fade);
            if (combatSource != null) combatSource.volume = Mathf.Lerp(combatSource.volume, _targetStem == MusicStemLayer.Combat ? 0.72f : 0f, fade);
            if (bossSource != null)
            {
                bool isBoss = _targetStem == MusicStemLayer.Boss || _targetStem == MusicStemLayer.BossPhase3;
                bossSource.volume = Mathf.Lerp(bossSource.volume, isBoss ? 0.80f : 0f, fade);
                bossSource.pitch = Mathf.Lerp(bossSource.pitch, _targetStem == MusicStemLayer.BossPhase3 ? 1.12f : 1.0f, fade);
            }
            if (masterLowPass != null)
            {
                float lpfRate = 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime);
                masterLowPass.cutoffFrequency = Mathf.Lerp(masterLowPass.cutoffFrequency, _targetCutoff, lpfRate);
            }
        }
    }
}
#endif
