using System.Collections;
using UnityEngine;

namespace Shal
{
    // Разовые анимации Касыма.
    // По команде из любой части игры:
    //   GameEvents.KasymAction("Kneel");  — поклон у надгробия, Касым не ходит;
    //   GameEvents.KasymAction("Swing");  — взмах головнёй, ходить можно;
    //   GameEvents.KasymAction("Dodge");  — уклон, ходить можно.
    // Анимацию урона (Hurt) этот скрипт включает сам, когда здоровье уменьшилось.
    [RequireComponent(typeof(Animator), typeof(PlayerController))]
    public class KasymActions : MonoBehaviour
    {
        // Имена действий и триггеров в AC_Kasym совпадают.
        private const string Kneel = "Kneel";
        private const string Swing = "Swing";
        private const string Dodge = "Dodge";
        private const string Hurt = "Hurt";
        private const string KneelClip = "ANM_Kasym_Kneel";

        private Animator animator;
        private PlayerController controller;
        private bool isKneeling;
        private int lastHealth; // 0, пока здоровье ещё ни разу не приходило

        private void Awake()
        {
            animator = GetComponent<Animator>();
            controller = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            GameEvents.OnKasymAction += HandleAction;
            GameEvents.OnPlayerDamaged += HandleHealthChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnKasymAction -= HandleAction;
            GameEvents.OnPlayerDamaged -= HandleHealthChanged;
            // Unity сам остановит корутину, поэтому управление возвращаем здесь.
            if (isKneeling)
            {
                Finish();
            }
        }

        private void HandleAction(string action)
        {
            switch (action)
            {
                case Kneel:
                    // Повторный вызов во время поклона не нужен: триггер сработал бы второй раз.
                    if (!isKneeling)
                    {
                        StartCoroutine(PlayKneel());
                    }
                    break;

                case Swing:
                case Dodge:
                    PlayCombat(action);
                    break;

                default:
                    Debug.LogWarning("KasymActions: неизвестное действие «" + action + "».");
                    break;
            }
        }

        // Событие приходит и на старте, и при восстановлении: боль — только если стало меньше.
        private void HandleHealthChanged(int health)
        {
            bool wasHit = health < lastHealth;
            lastHealth = health;

            if (wasHit && health > 0) // при смерти Hurt не играем
            {
                PlayCombat(Hurt);
            }
        }

        // Только триггер: управление и направление взгляда не меняются.
        private void PlayCombat(string trigger)
        {
            if (isKneeling)
            {
                return;
            }

            // Если прошлая боевая анимация ещё идёт, в очереди остаётся только самая новая.
            ResetCombatTriggers();
            animator.SetTrigger(trigger);
        }

        private void ResetCombatTriggers()
        {
            animator.ResetTrigger(Swing);
            animator.ResetTrigger(Dodge);
            animator.ResetTrigger(Hurt);
        }

        private IEnumerator PlayKneel()
        {
            isKneeling = true;
            controller.SetControlEnabled(false);
            controller.FaceDown(); // поклон нарисован только лицом вниз
            ResetCombatTriggers(); // иначе отложенный взмах сыграл бы после поклона
            animator.SetTrigger(Kneel);

            // Ждём столько, сколько длится клип: поменяют кадры — код менять не надо.
            yield return new WaitForSeconds(ClipLength(KneelClip));
            yield return null; // ещё кадр: иначе последний кадр поклона успевает отразиться

            Finish();
        }

        private void Finish()
        {
            isKneeling = false;
            controller.SetControlEnabled(true);
        }

        private float ClipLength(string clipName)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == clipName)
                {
                    return clip.length;
                }
            }

            Debug.LogWarning("KasymActions: в Animator нет клипа " + clipName + ".");
            return 0f;
        }
    }
}
