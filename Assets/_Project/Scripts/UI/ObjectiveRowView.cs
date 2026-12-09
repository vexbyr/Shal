using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Одна строка в окне целей: галочка + текст.
    public class ObjectiveRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image check;

        public void Show(string text, bool done)
        {
            gameObject.SetActive(true);
            label.text = text;
            // Галочку не выключаем, а делаем невидимой: так тексты всех строк стоят ровно.
            check.enabled = done;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
