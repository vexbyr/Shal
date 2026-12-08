using UnityEngine;

namespace Shal
{
    // Костёр: загорается по событию огня и даёт головню. В инспекторе: promptKey = LOC_Act_TakeBrand.
    // Тепло считает ColdSystem, страх волков — WolfAI: оба сами слушают OnFireLit.
    public class FireSource : Interactable
    {
        [SerializeField] private GameObject litVisual;      // пламя и свет
        [SerializeField] private bool startLit;             // горит с начала уровня
        [SerializeField] private bool giveBrand = true;     // можно взять головню
        [SerializeField] private float catchRadius = 1f;    // событие огня ближе этого зажигает костёр
        [SerializeField] private string brandItemId = "ITEM_Brand";

        private bool isLit;

        public bool IsLit => isLit;

        private void Awake() => ShowFlame(false);

        protected override void OnEnable()
        {
            base.OnEnable(); // добавляет нас в список для кнопки «Действие»
            GameEvents.OnFireLit += HandleFireLit;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            GameEvents.OnFireLit -= HandleFireLit;
        }

        // В Start, а не в Awake: к этому моменту все уже подписались на событие.
        private void Start()
        {
            if (startLit)
            {
                Ignite();
                GameEvents.FireLit(transform.position); // сообщаем холоду и волкам
            }
        }

        public override bool CanInteract() =>
            isLit && giveBrand && GameEvents.GetItemCount(brandItemId) == 0;

        public override void Interact() => GameEvents.AddItem(brandItemId, 1);

        private void HandleFireLit(Vector2 position)
        {
            if (Vector2.Distance(transform.position, position) < catchRadius)
            {
                Ignite();
            }
        }

        private void Ignite()
        {
            if (!isLit)
            {
                isLit = true;
                ShowFlame(true);
            }
        }

        private void ShowFlame(bool show)
        {
            if (litVisual != null)
            {
                litVisual.SetActive(show);
            }
        }
    }
}
