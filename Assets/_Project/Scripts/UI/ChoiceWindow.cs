using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Окно выбора (уровень 3, «Жертва хромой овцы»): одна кнопка «Оставить [имя]» и таймер.
    // Игра стоит на стоп-кадре. Если нажать не успели, LameSheepSacrifice сам вызовет Choose() через 10 с.
    // Окно показывает кнопку, таймер и вызывает Choose(). Решение принимает логика роли 3.
    public class ChoiceWindow : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button leaveButton;
        [SerializeField] private TMP_Text leaveLabel;
        [SerializeField] private TMP_Text timerText;
        // Полоска оставшегося времени (Image, Filled horizontal).
        [SerializeField] private Image timerFill;
        // Необязательно: если пусто, найдём в сцене.
        [SerializeField] private LameSheepSacrifice sacrifice;

        private const float SearchInterval = 0.5f;
        private float nextSearch;
        private bool wasChoosing;
        private float totalTime = 1f;

        private void Awake() => leaveButton.onClick.AddListener(Leave);

        private void Start() => panel.SetActive(false);

        private void Update()
        {
            FindSacrificeIfMissing();

            bool show = sacrifice != null && sacrifice.IsChoosing;
            if (show != wasChoosing)
            {
                wasChoosing = show;
                panel.SetActive(show);
                if (show)
                {
                    // Запоминаем полное время, чтобы полоска уменьшалась от полной до пустой.
                    totalTime = Mathf.Max(0.01f, sacrifice.ChoiceTimeLeft);
                }
            }

            if (show)
            {
                ShowState();
            }
        }

        private void ShowState()
        {
            leaveLabel.text = LocKey.Format("LOC_Choice_Leave", "Оставить {0}", sacrifice.LameSheepName);

            float left = sacrifice.ChoiceTimeLeft;
            timerText.text = Mathf.CeilToInt(left).ToString();
            timerFill.fillAmount = Mathf.Clamp01(left / totalTime);
        }

        private void Leave()
        {
            if (sacrifice != null)
            {
                sacrifice.Choose();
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
