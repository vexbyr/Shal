using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Всё, с чем Касым может взаимодействовать кнопкой «Действие».
    // Наследник пишет только Interact(), а поиск и кнопку делает PlayerInteractor.
    public abstract class Interactable : MonoBehaviour
    {
        // LOC_ ключ подсказки, например LOC_Act_Take.
        [SerializeField] private string promptKey;
        // 0 — обычное нажатие, больше 0 — кнопку надо держать столько секунд.
        [SerializeField] private float holdSeconds;

        // Все включённые объекты сцены: искать среди них проще, чем настраивать физические слои.
        private static readonly List<Interactable> active = new List<Interactable>();

        public static IReadOnlyList<Interactable> Active => active;
        public string PromptKey => promptKey;
        public float HoldSeconds => holdSeconds;

        // Если наследнику нужны свои OnEnable/OnDisable — override и вызвать base.
        protected virtual void OnEnable() => active.Add(this);

        protected virtual void OnDisable() => active.Remove(this);

        // Можно ли взаимодействовать сейчас (например, овца уже помечена — false).
        public virtual bool CanInteract() => true;

        public abstract void Interact();
    }
}
