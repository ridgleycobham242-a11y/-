#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.UI;
using StrikeZero.Roguelite;

namespace StrikeZero.UI
{
    /// <summary>Frameless 22-deg angled floating nav menu leaving right 65% open for hero 3D Strike.</summary>
    public sealed class HangarUI : MonoBehaviour
    {
        public RectTransform[] navStrips;
        public float hoverSlideX = 12f;
        public System.Action OnSortieClicked;
        public void TriggerSortie() => OnSortieClicked?.Invoke();
    }

    /// <summary>Hades-style vertical 22-deg metallic plaque boon selection modal.</summary>
    public sealed class BoonCardModal : MonoBehaviour
    {
        public GameObject root;
        public Button[] cardButtons;
        public Text[] cardTitles;
        public Text[] cardDescs;
        public System.Action<int> OnBoonChosen;

        public void Show(string[] titles, string[] descs)
        {
            if (root != null) root.SetActive(true);
            for (int i = 0; i < cardButtons.Length; i++)
            {
                bool active = i < titles.Length;
                cardButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                int idx = i;
                cardTitles[i].text = titles[i];
                cardDescs[i].text = descs[i];
                cardButtons[i].onClick.RemoveAllListeners();
                cardButtons[i].onClick.AddListener(() => { root?.SetActive(false); OnBoonChosen?.Invoke(idx); });
            }
        }
    }

    /// <summary>Displays S/A/B/C rating breakdown using SaveManager.ComputeRating formula.</summary>
    public sealed class AfterActionReport : MonoBehaviour
    {
        public GameObject root;
        public Text gradeText;
        public Text statsText;

        public void Present(AfterActionMetrics metrics)
        {
            var r = SaveManager.ComputeRating(metrics);
            if (gradeText != null) gradeText.text = r.Grade;
            if (statsText != null)
                statsText.text = $"得分 {r.Score} | 战斗数据 +{r.DataEarned}\n宙域 {metrics.ClearedSectors} | 弹反 {metrics.ParryCount} | 处决 {metrics.FinisherCount}";
            root?.SetActive(true);
        }
    }
}
#endif
