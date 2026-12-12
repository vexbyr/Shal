using System;
using UnityEngine;

namespace Shal
{
    // Что катсцена делает по Signal-меткам Timeline (GDD: «облачка и звуки запускаются Signal-метками»).
    // В SignalReceiver на метку вешается один из методов ниже со строкой-параметром:
    //   ShowBubble("ask")         — облачко из списка cues по ID;
    //   ShowDialogue("DLG_…")     — реплики словами из списка dialogues;
    //   KasymAction("Kneel")      — разовая анимация Касыма (KasymActions роли 1);
    //   SetWeather("FogOrWind")   — сменить погоду: туман, снег и холод включаются сами;
    //   PlaySfx("SFX_Wolf_Howl")  — звук через AudioManager.
    public class CutsceneCues : MonoBehaviour
    {
        [Serializable]
        public class BubbleCue
        {
            public string id = "";
            public Transform who;                       // над кем облачко; пусто — над настоящим Касымом
            public BubbleType type = BubbleType.Say;
            public string[] icons = { "ICON_" };        // по порядку, как в таблице катсцен GDD
            public string beepId = "SFX_Beep_Kasym";    // пусто — без пиканья
        }

        [SerializeField] private BubbleCue[] cues = new BubbleCue[0];
        [SerializeField] private DialogueData[] dialogues = new DialogueData[0]; // реплики словами (окно диалога)

        // Разговор по ID (DLG_CS…). Пока окно открыто, игра и Timeline стоят на паузе.
        public void ShowDialogue(string id)
        {
            foreach (DialogueData dialogue in dialogues)
            {
                if (dialogue != null && dialogue.Id == id)
                {
                    GameEvents.ShowDialogue(dialogue);
                    return;
                }
            }
            Debug.LogWarning($"CutsceneCues: диалога {id} нет в списке на {name}");
        }

        public void ShowBubble(string cueId)
        {
            foreach (BubbleCue cue in cues)
            {
                if (cue.id == cueId)
                {
                    Transform who = cue.who != null ? cue.who : FindKasym();
                    if (who != null)
                    {
                        GameEvents.ShowBubble(who, cue.type, cue.icons, cue.beepId);
                    }
                    return;
                }
            }
            Debug.LogWarning($"CutsceneCues: реплики {cueId} нет в списке на {name}");
        }

        public void KasymAction(string action) => GameEvents.KasymAction(action);

        // Звук из AudioLibrary по ID (SFX_Wolf_Howl, SFX_Dig_Snow…). Нет AudioManager — тишина без ошибок.
        public void PlaySfx(string id) => AudioManager.Instance?.PlaySfx(id);

        public void SetWeather(string weather)
        {
            if (Enum.TryParse(weather, out WeatherType type))
            {
                GameEvents.WeatherChanged(type);
            }
            else
            {
                Debug.LogWarning($"CutsceneCues: нет погоды {weather}");
            }
        }

        // Касым живёт в сцене уровня, а не в префабе катсцены — ищем его по тегу.
        private static Transform FindKasym()
        {
            GameObject player = GameObject.FindWithTag("Player");
            return player != null ? player.transform : null;
        }
    }
}
