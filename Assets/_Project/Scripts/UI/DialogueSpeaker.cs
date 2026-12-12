using UnityEngine;

namespace Shal
{
    // Кто говорит в окне диалога: имя, портрет и «голос» (пиканье).
    // Ассеты лежат в Data/Dialogue/Speakers.
    [CreateAssetMenu(menuName = "Shal/Dialogue Speaker", fileName = "SPEAKER_")]
    public class DialogueSpeaker : ScriptableObject
    {
        [SerializeField] private string id = "CH_";
        [SerializeField] private string nameKey = "LOC_Name_";
        [SerializeField] private Sprite portrait;   // 32×32
        [SerializeField] private string beepId;     // SFX_Beep_…; пусто — без звука

        public string Id => id;
        public string NameKey => nameKey;
        public Sprite Portrait => portrait;
        public string BeepId => beepId;
    }
}
