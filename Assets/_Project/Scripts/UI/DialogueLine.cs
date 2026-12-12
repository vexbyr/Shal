using System;
using UnityEngine;

namespace Shal
{
    // Одна реплика диалога: кто говорит и ключ перевода текста.
    [Serializable]
    public class DialogueLine
    {
        [SerializeField] private DialogueSpeaker speaker;
        [SerializeField] private string textKey = "LOC_";

        public DialogueSpeaker Speaker => speaker;
        public string TextKey => textKey;
    }
}
