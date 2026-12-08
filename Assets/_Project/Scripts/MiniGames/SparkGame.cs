using UnityEngine;

namespace Shal
{
    // MG_Spark (уровень 2, и шаг 2 в MG_Ignite): высечь искру ножом о кремень.
    // Бегунок качается по шкале 0–1; тап, когда он в зелёной зоне, — попадание.
    // 3 попадания подряд = огонь. Промах — искра гаснет (попадания с нуля), можно сразу снова.
    // Окно UI_MG_Spark (роль 4) рисует бегунок по MarkerPosition, зону по ZoneStart/ZoneEnd
    // и вызывает Tap() по большой кнопке.
    public class SparkGame : MiniGameBase
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private string knifeItemId = "ITEM_Knife";
        [SerializeField] private string flintItemId = "ITEM_Flint";

        private float openTime;
        private Vector2 firePosition;

        public int Hits { get; private set; }
        public int HitsNeeded => balance.sparkHitsToFire;
        public float ZoneStart { get; private set; }
        public float ZoneEnd { get; private set; }

        // Игра на паузе (timeScale = 0), поэтому время берём без масштаба.
        // PingPong ходит 0 → 1 → 0, скорость — проходов шкалы в секунду.
        public float MarkerPosition =>
            Mathf.PingPong((Time.unscaledTime - openTime) * balance.sparkMarkerSpeed, 1f);

        // Открыть у места костра: туда потом придёт событие огня.
        public void OpenAt(Vector2 position)
        {
            firePosition = position;
            Open();
        }

        protected override bool CanOpen() =>
            balance != null
            && GameEvents.GetItemCount(knifeItemId) > 0
            && GameEvents.GetItemCount(flintItemId) > 0;

        protected override void OnOpen()
        {
            openTime = Time.unscaledTime;
            Hits = 0;
            PlaceZone();
        }

        // Большая кнопка в окне.
        public void Tap()
        {
            if (!IsOpen)
            {
                return;
            }

            float marker = MarkerPosition;
            if (marker >= ZoneStart && marker <= ZoneEnd)
            {
                Hits++;
                if (Hits >= HitsNeeded)
                {
                    GameEvents.FireLit(firePosition);
                    Succeed();
                    return;
                }
            }
            else
            {
                Hits = 0;
                Fail();
            }

            // После каждого тапа зона прыгает в новое место — чтобы не тапать в одну точку.
            PlaceZone();
        }

        private void PlaceZone()
        {
            float width = Mathf.Clamp(balance.sparkZoneWidth, 0.05f, 1f);
            ZoneStart = Random.Range(0f, 1f - width);
            ZoneEnd = ZoneStart + width;
        }
    }
}
