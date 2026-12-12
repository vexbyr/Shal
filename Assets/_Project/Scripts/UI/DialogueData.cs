using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Один разговор: реплики по порядку и, если нужно, два ответа после последней.
    // Показать: GameEvents.ShowDialogue(dialogue). Ассеты лежат в Data/Dialogue.
    [CreateAssetMenu(menuName = "Shal/Dialogue", fileName = "DLG_")]
    public class DialogueData : ScriptableObject
    {
        [SerializeField] private string id = "DLG_";
        [SerializeField] private DialogueLine[] lines = new DialogueLine[0];
        [Tooltip("Пусто или ровно 2 ключа LOC_")]
        [SerializeField] private string[] choiceKeys = new string[0];

        public string Id => id;
        public IReadOnlyList<DialogueLine> Lines => lines;
        public IReadOnlyList<string> ChoiceKeys => choiceKeys;
    }
}
