using System.Collections;
using UnityEngine;

namespace Shal
{
    // B6: пролог (сцена SCN_Prologue). Играем CS_01_Hunters, потом CS_02_Family,
    // потом грузим уровень 1. «Пропустить» просто заканчивает текущую катсцену —
    // дальше всё идёт так же, поэтому пролог можно пролистать двумя нажатиями.
    // A69: переход в уровень 1 — под чёрным экраном. Экран темнеет, уровень грузится
    // (подгрузку не видно), и только когда началось вступление уровня, экран плавно светлеет.
    public class PrologueController : MonoBehaviour
    {
        // Чёрный экран поверх всего интерфейса (у остальных окон порядок до 22).
        private const int BlackSortOrder = 100;

        [SerializeField] private string firstCutscene = "CS_01_Hunters";
        [SerializeField] private string secondCutscene = "CS_02_Family";
        [SerializeField] private string nextScene = "SCN_L1_Aul";
        [SerializeField] private float fadeOutTime = 0.4f; // темнеет (после «Пропустить» — не рывком)
        [SerializeField] private float fadeInTime = 1f;    // уровень 1 проявляется

        private bool leaving;

        private void OnEnable() => GameEvents.OnCutsceneEnd += HandleCutsceneEnd;

        private void OnDisable() => GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;

        // В Start: к этому моменту обе катсцены уже записались в CutsceneDirector (OnEnable).
        private void Start() => CutsceneDirector.Play(firstCutscene);

        private void HandleCutsceneEnd(string id)
        {
            if (id == firstCutscene)
            {
                CutsceneDirector.Play(secondCutscene);
            }
            else if (id == secondCutscene && GameManager.Instance != null && !leaving)
            {
                leaving = true;
                // Корутину запускает сам чёрный экран: пролог выгрузится, а экран живёт дальше.
                BlackScreen black = BlackScreen.Create(BlackSortOrder);
                black.StartCoroutine(GoToLevel(black));
            }
        }

        private IEnumerator GoToLevel(BlackScreen black)
        {
            // Пролог сейчас выгрузится вместе с этим скриптом — нужное запоминаем заранее.
            string level = nextScene;
            float fadeIn = fadeInTime;

            yield return black.Fade(0f, 1f, fadeOutTime);

            GameManager.Instance.LoadScene(level);
            // Ждём, пока уровень загрузится и станет главной сценой.
            while (GameManager.Instance.CurrentScene != level)
            {
                yield return null;
            }
            // Ещё пару кадров: уровень включает вступление и прячет HUD (иначе он мелькнёт).
            yield return null;
            yield return null;

            yield return black.Fade(1f, 0f, fadeIn);
            Destroy(black.gameObject);
        }
    }
}
