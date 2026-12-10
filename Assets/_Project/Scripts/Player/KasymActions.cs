using System.Collections;
using UnityEngine;

namespace Shal
{
    // Разовые анимации Касыма.
    // По команде из любой части игры:
    //   GameEvents.KasymAction("Kneel");  — поклон у надгробия, Касым не ходит;
    //   GameEvents.KasymAction("Swing");  — взмах головнёй, ходить можно;
    //   GameEvents.KasymAction("Dodge");  — уклон, ходить можно.
    //   GameEvents.KasymAction("Cry");    — плачет ≈ 2 с, Касым не ходит (B11);
    //   GameEvents.KasymAction("Sleep");  — ложится спать у огня (B11);
    //   GameEvents.KasymAction("Fall");   — падает в снег (B11).
    //   GameEvents.KasymAction("Stand");  — встаёт после Sleep / Fall (и сам — в конце катсцены).
    // Медленная ходьба (WalkSlow) включается в AC_Kasym сама — по скорости, код не нужен.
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
        private const string Cry = "Cry";
        private const string Sleep = "Sleep";
        private const string Fall = "Fall";
        private const string Stand = "Stand";
        private const string CryClip = "ANM_Kasym_Cry";
        private const int CryLoops = 2; // столько же кругов клипа ждёт AC_Kasym (exitTime = 2)

        private Animator animator;
        private PlayerController controller;
        private bool isKneeling; // идёт поклон или плач — Касым стоит на месте
        private bool isLying;    // лежит после Sleep / Fall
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
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnKasymAction -= HandleAction;
            GameEvents.OnPlayerDamaged -= HandleHealthChanged;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            // Unity сам остановит корутину, поэтому управление возвращаем здесь.
            if (isKneeling || isLying)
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
                    if (!isKneeling && !isLying)
                    {
                        StartCoroutine(PlayInPlace(Kneel, ClipLength(KneelClip)));
                    }
                    break;

                case Cry:
                    if (!isKneeling && !isLying)
                    {
                        StartCoroutine(PlayInPlace(Cry, ClipLength(CryClip) * CryLoops));
                    }
                    break;

                case Sleep:
                case Fall:
                    LieDown(action);
                    break;

                case Stand:
                    StandUp();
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
            if (isKneeling || isLying)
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

        // Поклон и плач: Касым стоит на месте, пока идёт клип, потом снова ходит.
        private IEnumerator PlayInPlace(string trigger, float seconds)
        {
            isKneeling = true;
            controller.SetControlEnabled(false);
            controller.FaceDown(); // эти анимации нарисованы только лицом вниз
            ResetCombatTriggers(); // иначе отложенный взмах сыграл бы после поклона
            animator.SetTrigger(trigger);

            // Ждём столько, сколько длится клип: поменяют кадры — код менять не надо.
            yield return new WaitForSeconds(seconds);
            yield return null; // ещё кадр: иначе последний кадр успевает отразиться

            Finish();
        }

        // Сон и падение: Касым лежит, пока не придёт Stand или не кончится катсцена.
        private void LieDown(string trigger)
        {
            StopAllCoroutines(); // если шёл поклон — он прерывается
            isKneeling = false;
            isLying = true;
            controller.SetControlEnabled(false);
            controller.FaceDown();
            ResetCombatTriggers();
            animator.ResetTrigger(Stand);
            animator.SetTrigger(trigger);
        }

        private void StandUp()
        {
            if (!isLying)
            {
                return;
            }
            animator.SetTrigger(Stand);
            Finish();
        }

        // Катсцену пропустили или она кончилась, а Касым лежит, — встаёт сам, иначе игрок застрянет.
        private void HandleCutsceneEnd(string cutsceneId) => StandUp();

        private void Finish()
        {
            isKneeling = false;
            isLying = false;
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
