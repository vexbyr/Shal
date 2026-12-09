using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Справочник облачков: ICON_ ID -> спрайт, SFX_Beep_ ID -> звук, рамки трёх видов.
    // Иконки (задача A8) и звуки (A10) просто кладутся в списки этого ассета.
    [CreateAssetMenu(menuName = "Shal/Bubble Library", fileName = "BubbleLibrary")]
    public class BubbleLibrary : ScriptableObject
    {
        [Serializable]
        public class IconEntry
        {
            public string id;     // например ICON_Wolf
            public Sprite sprite; // 12x12; пока пусто — будет серая заглушка
        }

        [Serializable]
        public class BeepEntry
        {
            public string id;     // например SFX_Beep_Kasym
            public AudioClip clip;
        }

        public List<IconEntry> icons = new List<IconEntry>();
        public List<BeepEntry> beeps = new List<BeepEntry>();

        [Header("Рамки (9-slice, углы 8 px)")]
        public Sprite sayFrame;
        public Sprite thinkFrame;
        public Sprite memoryFrame;

        [Header("Заглушка, если иконки нет")]
        public Sprite missingIcon;

        private Dictionary<string, Sprite> iconMap;
        private Dictionary<string, AudioClip> beepMap;

        // Найти иконку. false — ID неизвестен или спрайт ещё не положили.
        public bool TryGetIcon(string id, out Sprite sprite)
        {
            if (iconMap == null)
            {
                iconMap = new Dictionary<string, Sprite>();
                foreach (IconEntry e in icons)
                {
                    if (e != null && !string.IsNullOrEmpty(e.id) && e.sprite != null)
                    {
                        iconMap[e.id] = e.sprite;
                    }
                }
            }
            return iconMap.TryGetValue(id ?? "", out sprite);
        }

        // Найти звук пиканья. false — нет клипа (тогда тихо).
        public bool TryGetBeep(string id, out AudioClip clip)
        {
            if (beepMap == null)
            {
                beepMap = new Dictionary<string, AudioClip>();
                foreach (BeepEntry e in beeps)
                {
                    if (e != null && !string.IsNullOrEmpty(e.id) && e.clip != null)
                    {
                        beepMap[e.id] = e.clip;
                    }
                }
            }
            return beepMap.TryGetValue(id ?? "", out clip);
        }

        public Sprite GetFrame(BubbleType type)
        {
            switch (type)
            {
                case BubbleType.Think: return thinkFrame;
                case BubbleType.Memory: return memoryFrame;
                default: return sayFrame;
            }
        }

        // Если в редакторе поменяли списки, словари пересоберутся.
        private void OnValidate()
        {
            iconMap = null;
            beepMap = null;
        }
    }
}
