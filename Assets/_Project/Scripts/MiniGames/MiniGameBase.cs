using System;
using UnityEngine;

namespace Shal
{
    // Общая основа всех мини-игр (GDD «Мини-игры»).
    // Мини-игра открывается поверх игры (игра на паузе), а при успехе сама закрывается.
    // Окно (UI, роль 4) только показывает состояние и вызывает публичные методы наследника.
    public abstract class MiniGameBase : MonoBehaviour
    {
        // ID из GDD, например MG_Spark.
        [SerializeField] private string miniGameId = "MG_";
        // Ставить ли игру на паузу, пока мини-игра открыта.
        [SerializeField] private bool pauseGame = true;

        public string Id => miniGameId;
        public bool IsOpen { get; private set; }

        // Окно подписывается на Opened/Closed, чтобы показаться и спрятаться.
        public event Action Opened;
        public event Action Closed;
        // Из GDD: успех (мини-игра пройдена) и неудача (например, промах в MG_Spark).
        public event Action OnSuccess;
        public event Action OnFail;

        public void Open()
        {
            if (IsOpen || !CanOpen())
            {
                return;
            }

            IsOpen = true;
            SetPause(true);
            OnOpen();
            Opened?.Invoke();
        }

        // Закрыть без успеха (кнопка «Назад» в окне).
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            SetPause(false);
            Closed?.Invoke();
        }

        // Можно ли открыть сейчас (например, есть ли нужные предметы).
        protected virtual bool CanOpen() => true;

        // Наследник сбрасывает здесь своё состояние.
        protected virtual void OnOpen() { }

        protected void Succeed()
        {
            OnSuccess?.Invoke();
            Close();
        }

        protected void Fail() => OnFail?.Invoke();

        private void SetPause(bool paused)
        {
            if (pauseGame && GameManager.Instance != null)
            {
                GameManager.Instance.SetPaused(paused);
            }
        }

        // Если объект выключили посреди мини-игры — снять паузу.
        protected virtual void OnDisable() => Close();
    }
}
