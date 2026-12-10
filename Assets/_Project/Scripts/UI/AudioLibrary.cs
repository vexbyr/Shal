using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Справочник звуков: ID из GDD -> один или несколько AudioClip (несколько = случайный вариант).
    // Файлы (задача A10) просто кладутся в списки этого ассета; пока клипов нет, игра молчит.
    [CreateAssetMenu(menuName = "Shal/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;        // например SFX_Hurt или MUS_Steppe
            public AudioClip[] clips = new AudioClip[0];
        }

        // Все ID из GDD (раздел «Звук и музыка»): 25 эффектов, 6 музыкальных тем и MUS_Fight.
        // Пиканье облачков (SFX_Beep_*) живёт в BubbleLibrary.
        public static readonly string[] AllIds =
        {
            "SFX_Jeep_Engine", "SFX_Paint", "SFX_Sheep_Bleat", "SFX_Horse_Neigh", "SFX_Horse_Neigh_Cut",
            "SFX_Steps_Grass", "SFX_Steps_Snow", "SFX_Wind_Light", "SFX_Wind_Blizzard", "SFX_Stick_Pickup",
            "SFX_Spark", "SFX_Fire_Ignite", "SFX_Fire_Loop", "SFX_Wolf_Howl", "SFX_Wolf_Growl",
            "SFX_Wolf_Bite", "SFX_Wolf_Yelp", "SFX_Swing", "SFX_Dodge", "SFX_Hurt",
            "SFX_Dig_Snow", "SFX_Heartbeat", "SFX_UI_Click", "SFX_UI_Objective", "SFX_Lose",
            "MUS_Title", "MUS_Steppe", "MUS_Fog", "MUS_Night_Tension", "MUS_Sorrow", "MUS_Credits",
            "MUS_Fight"
        };

        public List<Entry> entries = new List<Entry>();

        private Dictionary<string, AudioClip[]> map;

        // Найти клип по ID. Вариантов несколько — берём случайный. false — клипа нет (тогда тихо).
        public bool TryGetClip(string id, out AudioClip clip)
        {
            clip = null;
            if (map == null)
            {
                BuildMap();
            }
            if (string.IsNullOrEmpty(id) || !map.TryGetValue(id, out AudioClip[] variants) || variants.Length == 0)
            {
                return false;
            }
            clip = variants[variants.Length == 1 ? 0 : UnityEngine.Random.Range(0, variants.Length)];
            return clip != null;
        }

        // Сколько ID без единого клипа (для сообщения при старте).
        public int CountEmptyIds()
        {
            int empty = 0;
            foreach (string id in AllIds)
            {
                if (!HasClip(id))
                {
                    empty++;
                }
            }
            return empty;
        }

        public bool HasClip(string id)
        {
            if (map == null)
            {
                BuildMap();
            }
            return map.TryGetValue(id ?? "", out AudioClip[] v) && v.Length > 0;
        }

        // Сбросить кэш (после смены списка из кода, например в проверках).
        public void Rebuild() => map = null;

        private void BuildMap()
        {
            map = new Dictionary<string, AudioClip[]>();
            foreach (Entry e in entries)
            {
                if (e == null || string.IsNullOrEmpty(e.id) || e.clips == null)
                {
                    continue;
                }
                List<AudioClip> valid = new List<AudioClip>();
                foreach (AudioClip c in e.clips)
                {
                    if (c != null)
                    {
                        valid.Add(c);
                    }
                }
                map[e.id] = valid.ToArray();
            }
        }

        private void OnValidate() => map = null;
    }
}
