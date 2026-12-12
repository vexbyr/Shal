using UnityEngine;

namespace Shal
{
    // B6: пролог (сцена SCN_Prologue). Играем CS_01_Hunters, потом CS_02_Family,
    // потом грузим уровень 1. «Пропустить» просто заканчивает текущую катсцену —
    // дальше всё идёт так же, поэтому пролог можно пролистать двумя нажатиями.
    public class PrologueController : MonoBehaviour
    {
        [SerializeField] private string firstCutscene = "CS_01_Hunters";
        [SerializeField] private string secondCutscene = "CS_02_Family";
        [SerializeField] private string nextScene = "SCN_L1_Aul";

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
            else if (id == secondCutscene && GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(nextScene);
            }
        }
    }
}
