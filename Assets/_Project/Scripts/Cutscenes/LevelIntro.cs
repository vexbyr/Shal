using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Вступление к уровню (задача A15): титр главы показывает ChapterTitle, а это — 2 облачка над Касымом
    // «кто, где, зачем». Сцены не трогаем: загрузилась SCN_L2_… → берём префаб Resources/CS_Intro_L2
    // и запускаем его. Каждое вступление — один раз за запуск игры (после «Попробовать снова» не повторяется).
    [RequireComponent(typeof(CutsceneDirector))]
    public class LevelIntro : MonoBehaviour
    {
        private const string ScenePrefix = "SCN_L";
        private const string PrefabPrefix = "CS_Intro_L";

        // Катсцена из Resources, которая идёт раньше вступления (уровень 3: CS_06_Revenge). Пусто — нет.
        [SerializeField] private string playBefore = "";

        private static readonly HashSet<int> played = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => played.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            // Запуск Play прямо со сцены уровня: она уже загружена, события не будет.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                HandleSceneLoaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
            }
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            int level = LevelOf(scene.name);
            if (level <= 0 || played.Contains(level))
            {
                return;
            }
            GameObject prefab = Resources.Load<GameObject>(PrefabPrefix + level);
            if (prefab == null)
            {
                return; // для этого уровня вступления нет (например, уровень 4)
            }
            played.Add(level);
            GameObject intro = Instantiate(prefab);
            intro.name = prefab.name;
            SceneManager.MoveGameObjectToScene(intro, scene); // уйдёт вместе со сценой уровня
        }

        // "SCN_L2_Mazar" → 2; не уровень → 0.
        private static int LevelOf(string sceneName)
        {
            if (!sceneName.StartsWith(ScenePrefix) || sceneName.Length <= ScenePrefix.Length)
            {
                return 0;
            }
            char digit = sceneName[ScenePrefix.Length];
            return char.IsDigit(digit) ? digit - '0' : 0;
        }

        // Ждём, пока закончится другая катсцена (например, CS_06 в начале уровня 3), потом играем.
        private IEnumerator Start()
        {
            if (!string.IsNullOrEmpty(playBefore))
            {
                GameObject prefab = Resources.Load<GameObject>(playBefore);
                if (prefab != null && prefab.TryGetComponent(out CutsceneDirector before))
                {
                    GameObject first = Instantiate(prefab);
                    first.name = prefab.name;
                    SceneManager.MoveGameObjectToScene(first, gameObject.scene);
                    yield return null;
                    CutsceneDirector.Play(before.Id);
                }
            }
            yield return null;
            while (CutsceneDirector.Current != null)
            {
                yield return null;
            }
            CutsceneDirector.Play(GetComponent<CutsceneDirector>().Id);
        }
    }
}
