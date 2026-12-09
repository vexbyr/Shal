using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Шкала «Опасность» над отарой (уровень 3). Видна, пока Касым в зоне и шкала растёт
    // (LameSheepSacrifice.IsFilling). Сама ничего не решает и не нажимается.
    public class DangerBarView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        // Image с типом Filled (horizontal): заполняется по Progress 0–1.
        [SerializeField] private Image fill;
        // Необязательно: если пусто, найдём в сцене.
        [SerializeField] private LameSheepSacrifice sacrifice;

        private const float SearchInterval = 0.5f;
        private float nextSearch;

        private void Start() => panel.SetActive(false);

        private void Update()
        {
            FindSacrificeIfMissing();

            bool show = sacrifice != null && sacrifice.IsFilling;
            if (panel.activeSelf != show)
            {
                panel.SetActive(show);
            }
            if (show)
            {
                fill.fillAmount = sacrifice.Progress;
            }
        }

        private void FindSacrificeIfMissing()
        {
            if (sacrifice != null || Time.unscaledTime < nextSearch)
            {
                return;
            }
            nextSearch = Time.unscaledTime + SearchInterval;
            sacrifice = FindAnyObjectByType<LameSheepSacrifice>();
        }
    }
}
