using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Окно UI_MG_Spark (уровень 2 у костра, шаг 2 в MG_Ignite): высечь искру.
    // Логика — в SparkGame (роль 3). Бегунок едет по шкале; тап в зелёной зоне — попадание,
    // 3 попадания подряд — огонь. Промах гасит искру (счётчик с нуля), можно сразу снова.
    // Окно рисует шкалу и вызывает Tap() по большой кнопке.
    // A43: сообщает игре ширину бегунка (попадание — как видит игрок), искры, звук и вспышка —
    // в SparkWindowEffects (добавляется сам).
    public class SparkWindow : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        // Полоса шкалы. Зона и бегунок — её дочерние RectTransform с якорями по X от 0 до 1.
        [SerializeField] private RectTransform zone;
        [SerializeField] private RectTransform marker;
        [SerializeField] private Button tapButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text hitsText;
        // Необязательно: если пусто, мини-игру найдём в сцене.
        [SerializeField] private SparkGame game;

        private const float SearchInterval = 0.5f;
        private float nextSearch;
        private bool wasOpen;
        private Action backAction;
        private SparkWindowEffects effects;
        private SparkGame subscribed;

        private void Awake()
        {
            backAction = CloseGame;
            tapButton.onClick.AddListener(Tap);
            backButton.onClick.AddListener(CloseGame);
            effects = gameObject.AddComponent<SparkWindowEffects>();
            effects.Init((RectTransform)transform, FindRect("Flint"), FindRect("Knife"));
        }

        private void OnDestroy() => Subscribe(null);

        // Картинки ножа и кремня в префабе ищем по имени, чтобы не менять префаб.
        private RectTransform FindRect(string objectName)
        {
            foreach (RectTransform r in GetComponentsInChildren<RectTransform>(true))
            {
                if (r.name == objectName)
                {
                    return r;
                }
            }
            return null;
        }

        private void Subscribe(SparkGame target)
        {
            if (subscribed == target)
            {
                return;
            }
            if (subscribed != null)
            {
                subscribed.Struck -= effects.Strike;
                subscribed.OnSuccess -= effects.Flash;
            }
            subscribed = target;
            if (subscribed != null)
            {
                subscribed.Struck += effects.Strike;
                subscribed.OnSuccess += effects.Flash;
            }
        }

        private void Start()
        {
            UIManager.EnsureEventSystem(transform);
            panel.SetActive(false);
        }

        private void Update()
        {
            FindGameIfMissing();
            Subscribe(game);

            bool open = game != null && game.IsOpen;
            if (open != wasOpen)
            {
                wasOpen = open;
                panel.SetActive(open);
                if (open)
                {
                    UIManager.Instance.SetBackAction(backAction);
                }
                else
                {
                    UIManager.Instance.ClearBackAction(backAction);
                }
            }

            if (open)
            {
                ShowState();
            }
        }

        private void FindGameIfMissing()
        {
            if (game != null || Time.unscaledTime < nextSearch)
            {
                return;
            }
            nextSearch = Time.unscaledTime + SearchInterval;
            game = FindAnyObjectByType<SparkGame>();
        }

        // Зелёная зона и бегунок ставятся по долям шкалы 0–1; логика меняет их сама.
        private void ShowState()
        {
            zone.anchorMin = new Vector2(game.ZoneStart, 0f);
            zone.anchorMax = new Vector2(game.ZoneEnd, 1f);
            zone.offsetMin = Vector2.zero;
            zone.offsetMax = Vector2.zero;

            float position = game.MarkerPosition;
            marker.anchorMin = new Vector2(position, 0.5f);
            marker.anchorMax = new Vector2(position, 0.5f);
            marker.anchoredPosition = Vector2.zero;

            // Шкала — родитель зоны. Половина ширины бегунка в долях шкалы.
            var bar = (RectTransform)zone.parent;
            game.MarkerHalfWidth = bar.rect.width > 0f ? marker.rect.width * 0.5f / bar.rect.width : 0f;

            hitsText.text = LocKey.Format("LOC_Spark_Hits", "Попадания: {0}/{1}", game.Hits, game.HitsNeeded);
        }

        private void Tap()
        {
            if (game != null)
            {
                game.Tap();
            }
        }

        private void CloseGame()
        {
            if (game != null)
            {
                game.Close();
            }
        }
    }
}
