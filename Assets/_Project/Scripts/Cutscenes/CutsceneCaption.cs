using TMPro;
using UnityEngine;

namespace Shal
{
    // Подпись поверх катсцены («Касым уснул…», A52). Катсцена включает объект в нужный момент,
    // а скрипт в этот момент ставит текст на выбранном языке (LocKey) — так язык подхватывается сразу.
    [RequireComponent(typeof(TMP_Text))]
    public class CutsceneCaption : MonoBehaviour
    {
        [SerializeField] private string textKey = "LOC_";
        [SerializeField] private string fallback = "";

        private void OnEnable()
        {
            GetComponent<TMP_Text>().text = LocKey.Get(textKey, fallback);
        }
    }
}
