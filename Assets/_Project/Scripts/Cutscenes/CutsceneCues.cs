using System;
using UnityEngine;

namespace Shal
{
    // Облачка внутри катсцены по Signal-меткам Timeline (GDD: «облачка и звуки запускаются Signal-метками»).
    // Как пользоваться:
    // 1) в инспекторе этого компонента заполнить список cues: ID реплики, кто говорит, рамка, иконки, пиканье;
    // 2) на дорожке Signal в Timeline поставить метку, в SignalReceiver выбрать CutsceneCues.ShowBubble
    //    и вписать ID реплики, например «hunter_ask».
    public class CutsceneCues : MonoBehaviour
    {
        [Serializable]
        public class BubbleCue
        {
            public string id = "";
            public Transform who;                       // над кем облачко (актёр внутри префаба)
            public BubbleType type = BubbleType.Say;
            public string[] icons = { "ICON_" };        // по порядку, как в таблице катсцен GDD
            public string beepId = "SFX_Beep_Kasym";    // пусто — без пиканья
        }

        [SerializeField] private BubbleCue[] cues = new BubbleCue[0];

        // Вызывается из SignalReceiver (UnityEvent со строкой).
        public void ShowBubble(string cueId)
        {
            foreach (BubbleCue cue in cues)
            {
                if (cue.id == cueId)
                {
                    GameEvents.ShowBubble(cue.who, cue.type, cue.icons, cue.beepId);
                    return;
                }
            }
            Debug.LogWarning($"CutsceneCues: реплики {cueId} нет в списке на {name}");
        }
    }
}
