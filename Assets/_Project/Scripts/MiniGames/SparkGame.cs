using System;
using UnityEngine;

namespace Shal
{
    // MG_Spark (уровень 2, и шаг 2 в MG_Ignite): высечь искру ножом о кремень.
    // Бегунок качается по шкале 0–1; тап, когда он в зелёной зоне, — попадание.
    // 3 попадания подряд = огонь. Промах — искра гаснет (попадания с нуля), можно сразу снова.
    // Окно UI_MG_Spark (роль 4) рисует бегунок по MarkerPosition, зону по ZoneStart/ZoneEnd
    // и вызывает Tap() по большой кнопке.
    // A43: бегунок на экране широкий, поэтому попадание считается по всей его ширине
    // (MarkerHalfWidth задаёт окно), а не только по центру.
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
        // Половина ширины бегунка в долях шкалы (0–0,5). Окно знает размеры и ставит её само.
        public float MarkerHalfWidth { get; set; }

        // Каждый удар ножом о кремень: true — попал в зону (искра), false — промах.
        // Окно по нему играет звук и рисует искры.
        public event Action<bool> Struck;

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

            // Попал, если хоть часть бегунка заходит в зелёную зону.
            float marker = MarkerPosition;
            float half = Mathf.Clamp(MarkerHalfWidth, 0f, 0.5f);
            bool hit = marker + half >= ZoneStart && marker - half <= ZoneEnd;
            Struck?.Invoke(hit);
            if (hit)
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
            ZoneStart = UnityEngine.Random.Range(0f, 1f - width);
            ZoneEnd = ZoneStart + width;
        }
    }
}
