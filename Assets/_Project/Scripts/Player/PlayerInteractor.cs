using UnityEngine;
using UnityEngine.InputSystem;

namespace Shal
{
    // Кнопка «Действие»: находит ближайший Interactable и вызывает его Interact().
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;

        private InputAction interactAction;
        private bool controlEnabled = true;
        private bool isDead;
        private string shownPromptKey = "";

        // Удержание: копится только с нового нажатия и только на одной цели.
        private bool isHolding;
        private float heldTime;

        public Interactable CurrentTarget { get; private set; }

        // Действовать можно, если нет катсцены, смерти и игра не на паузе.
        private bool CanAct =>
            controlEnabled && !isDead && !(GameManager.Instance != null && GameManager.Instance.IsPaused);

        private void OnEnable()
        {
            interactAction = InputSystem.actions.FindAction("Player/Interact", true);
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnPlayerRestored += HandlePlayerRestored;
        }

        private void OnDisable()
        {
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnPlayerRestored -= HandlePlayerRestored;
            SetTarget(null);
        }

        private void Update()
        {
            // В катсцене и на паузе цели нет: подсказка и шкала прячутся.
            if (!CanAct)
            {
                SetTarget(null);
                return;
            }

            SetTarget(FindNearest());

            if (CurrentTarget == null)
            {
                return;
            }

            if (interactAction.WasPressedThisFrame())
            {
                if (CurrentTarget.HoldSeconds <= 0f)
                {
                    CurrentTarget.Interact();
                    return;
                }

                isHolding = true;
            }

            if (isHolding)
            {
                UpdateHold();
            }
        }

        private void UpdateHold()
        {
            if (interactAction.WasReleasedThisFrame() || !interactAction.IsPressed())
            {
                CancelHold();
                return;
            }

            heldTime += Time.deltaTime;
            float progress = Mathf.Clamp01(heldTime / CurrentTarget.HoldSeconds);
            GameEvents.InteractHoldProgress(progress);

            if (progress >= 1f)
            {
                // Сначала сбрасываем шкалу: чтобы повторить, кнопку нужно нажать заново.
                Interactable target = CurrentTarget;
                CancelHold();
                target.Interact();
            }
        }

        private void CancelHold()
        {
            if (!isHolding)
            {
                return;
            }

            isHolding = false;
            heldTime = 0f;
            GameEvents.InteractHoldProgress(0f);
        }

        private Interactable FindNearest()
        {
            Interactable nearest = null;
            float bestDistance = balance.interactRadius;

            foreach (Interactable item in Interactable.Active)
            {
                float distance = Vector2.Distance(transform.position, item.transform.position);
                if (distance <= bestDistance && item.CanInteract())
                {
                    nearest = item;
                    bestDistance = distance;
                }
            }

            return nearest;
        }

        private void SetTarget(Interactable target)
        {
            // ReferenceEquals, а не !=: для Unity уничтоженный объект «равен» null,
            // и его пропажу во время удержания мы бы не заметили.
            if (!ReferenceEquals(target, CurrentTarget))
            {
                // Ушли или появился объект ближе — удержание начинается сначала.
                CancelHold();
                CurrentTarget = target;
            }

            // Событие шлём по смене ключа: так UI узнает и о смене подсказки
            // у того же объекта, и о пропаже удалённого объекта.
            string key = CurrentTarget != null ? CurrentTarget.PromptKey : "";
            if (key != shownPromptKey)
            {
                shownPromptKey = key;
                GameEvents.InteractTargetChanged(key);
            }
        }

        private void HandleCutsceneStart(string cutsceneId)
        {
            controlEnabled = false;
            SetTarget(null);
        }

        private void HandleCutsceneEnd(string cutsceneId) => controlEnabled = true;

        private void HandlePlayerDied()
        {
            isDead = true;
            SetTarget(null);
        }

        private void HandlePlayerRestored() => isDead = false;
    }
}
