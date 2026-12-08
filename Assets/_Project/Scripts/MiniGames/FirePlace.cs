using UnityEngine;

namespace Shal
{
    // Место костра на SCN_L2_Mazar. В инспекторе: promptKey = LOC_Act_Fire.
    // Есть 6 палок → «Действие» открывает MG_Spark. Успех → палки тратятся,
    // SparkGame сам шлёт GameEvents.FireLit(позиция), огонь зажигает FireSource (роль 2).
    public class FirePlace : Interactable
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private SparkGame spark;
        [SerializeField] private string stickItemId = "ITEM_Stick";

        private bool isLit;

        public override bool CanInteract() =>
            !isLit && spark != null && GameEvents.GetItemCount(stickItemId) >= balance.sticksForFire;

        public override void Interact()
        {
            spark.OnSuccess -= HandleSparkSuccess; // на случай повторного открытия
            spark.OnSuccess += HandleSparkSuccess;
            spark.Closed -= HandleSparkClosed;
            spark.Closed += HandleSparkClosed;
            spark.OpenAt(transform.position);
        }

        private void HandleSparkSuccess()
        {
            isLit = true;
            GameEvents.RemoveItem(stickItemId, balance.sticksForFire);
        }

        // Окно закрылось (успех или «Назад») — больше не слушаем эту мини-игру.
        private void HandleSparkClosed()
        {
            spark.OnSuccess -= HandleSparkSuccess;
            spark.Closed -= HandleSparkClosed;
        }
    }
}
