using System.Collections;
using UnityEngine;

namespace Shal
{
    // Разовые действия Касыма по команде из любой части игры:
    //   GameEvents.KasymAction("Kneel");  — поклон у надгробия.
    // Пока идёт анимация, Касым не ходит.
    [RequireComponent(typeof(Animator), typeof(PlayerController))]
    public class KasymActions : MonoBehaviour
    {
        private const string Kneel = "Kneel"; // имя действия и триггера в AC_Kasym
        private const string KneelClip = "ANM_Kasym_Kneel";

        private Animator animator;
        private PlayerController controller;
        private bool isBusy;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            controller = GetComponent<PlayerController>();
        }

        private void OnEnable() => GameEvents.OnKasymAction += HandleAction;

        private void OnDisable()
        {
            GameEvents.OnKasymAction -= HandleAction;
            // Unity сам остановит корутину, поэтому управление возвращаем здесь.
            if (isBusy)
            {
                Finish();
            }
        }

        private void HandleAction(string action)
        {
            if (action != Kneel)
            {
                Debug.LogWarning("KasymActions: неизвестное действие «" + action + "».");
                return;
            }

            // Повторный вызов во время поклона не нужен: триггер сработал бы второй раз.
            if (!isBusy)
            {
                StartCoroutine(PlayKneel());
            }
        }

        private IEnumerator PlayKneel()
        {
            isBusy = true;
            controller.SetControlEnabled(false);
            controller.FaceDown(); // поклон нарисован только лицом вниз
            animator.SetTrigger(Kneel);

            // Ждём столько, сколько длится клип: поменяют кадры — код менять не надо.
            yield return new WaitForSeconds(ClipLength(KneelClip));
            yield return null; // ещё кадр: иначе последний кадр поклона успевает отразиться

            Finish();
        }

        private void Finish()
        {
            isBusy = false;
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
