using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Музыка и звуки. Создаёт себя сам при запуске игры (префаб Resources/AudioManager),
    // сцены править не нужно. Сам слушает GameEvents и играет звуки.
    // Не играет: пиканье облачков (это BubbleSystem) и звук выполненной цели (это ObjectivesLine).
    // Своим системам: AudioManager.Instance?.PlaySfx("SFX_Wolf_Bite");
    public class AudioManager : MonoBehaviour
    {
        private const string PrefabName = "AudioManager";
        private const float MusicGain = 0.5f;        // GDD: музыка тише эффектов на 6 дБ (= x0,5)
        private const float MusicFadeTime = 1.5f;    // кроссфейд музыки, секунды
        private const float AmbientFadeTime = 1f;    // плавное включение и выключение ветра
        private const float SettingsPollInterval = 0.2f;
        private const float RepeatGap = 0.1f;        // тот же эффект не чаще, чем раз в 0,1 с

        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioLibrary library;
        [SerializeField] private AudioSource musicA;
        [SerializeField] private AudioSource musicB;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioSource ambient;

        private SettingsData settings = new SettingsData();
        private float nextPoll;

        private string musicId = "";        // какую музыку просили последней
        private string levelMusicId = "";   // музыка текущего уровня (к ней возвращаемся после катсцены)
        private AudioSource activeMusic;    // источник, который сейчас звучит
        private float levelA, levelB;       // громкость источников 0..1 (до умножения на настройки)

        private string ambientWanted = "";  // какая петля нужна
        private string ambientPlaying = ""; // какая петля реально звучит
        private float ambientLevel;

        private int lastHp = -1;
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private AudioListener ownListener;  // «уши» для сцен без своей камеры со слушателем (меню)

        // Для проверки в Play.
        public string CurrentMusicId => musicId;
        public string AmbientId => ambientWanted;
        public string LastSfxId { get; private set; } = "";
        public string LastSfxClipName { get; private set; } = "";
        public readonly Dictionary<string, int> SfxCounts = new Dictionary<string, int>();
        public AudioSource MusicSourceA => musicA;
        public AudioSource MusicSourceB => musicB;
        public AudioSource SfxSource => sfx;
        public AudioSource AmbientSource => ambient;
        public float SfxVolume => settings.sfxVolume;
        public AudioLibrary Library { get => library; set { library = value; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnStart()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject prefab = Resources.Load<GameObject>(PrefabName);
            if (prefab == null)
            {
                Debug.LogWarning("AudioManager: нет префаба Resources/" + PrefabName);
                return;
            }
            GameObject go = Instantiate(prefab);
            go.name = PrefabName;
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            activeMusic = musicA;
            musicA.loop = true;
            musicB.loop = true;
            ambient.loop = true;
            ReadSettings();
            gameObject.AddComponent<AudioFootsteps>();
            ownListener = gameObject.AddComponent<AudioListener>();
            UpdateListener();

            if (library != null)
            {
                int empty = library.CountEmptyIds();
                Debug.Log($"AudioLibrary: пустых ID {empty} из {AudioLibrary.AllIds.Length}");
            }
        }

        private void Start() => PickMusicForScene(SceneManager.GetActiveScene().name);

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnKasymAction += HandleKasymAction;
            GameEvents.OnFireLit += HandleFireLit;
            GameEvents.OnLevelFailed += HandleLevelFailed;
            GameEvents.OnSheepLost += HandleSheepLost;
            GameEvents.OnSheepMarked += HandleSheepMarked;
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnKasymAction -= HandleKasymAction;
            GameEvents.OnFireLit -= HandleFireLit;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
            GameEvents.OnSheepLost -= HandleSheepLost;
            GameEvents.OnSheepMarked -= HandleSheepMarked;
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Всё плавное делаем по реальному времени: на паузе (timeScale 0) музыка не замирает.
        private void Update()
        {
            // Настройки перечитываем 5 раз в секунду. Почему опрос: SettingsScreen (роль 1)
            // просто сохраняет ползунки и события об изменении не шлёт, а чужой код мы не меняем.
            if (Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + SettingsPollInterval;
                ReadSettings();
            }

            UpdateMusic(Time.unscaledDeltaTime);
            UpdateAmbient(Time.unscaledDeltaTime);
            sfx.volume = settings.sfxVolume;
        }

        // ----- Публичное API -----

        // Разовый звук. Нет клипа — тихо.
        public void PlaySfx(string id)
        {
            if (library == null || !library.TryGetClip(id, out AudioClip clip))
            {
                return;
            }
            // Шесть овец могут потеряться в один кадр: шесть блеяний разом звучали бы как грохот.
            if (lastPlayed.TryGetValue(id, out float time) && Time.unscaledTime - time < RepeatGap)
            {
                return;
            }
            lastPlayed[id] = Time.unscaledTime;
            LastSfxId = id;
            LastSfxClipName = clip.name;
            SfxCounts[id] = SfxCounts.TryGetValue(id, out int n) ? n + 1 : 1;
            sfx.volume = settings.sfxVolume;
            sfx.PlayOneShot(clip);
        }

        // Звук в точке мира. Игра 2D с одним слушателем, поэтому сейчас играет так же, как PlaySfx.
        public void PlaySfxAt(string id, Vector3 position) => PlaySfx(id);

        // Включить музыку с кроссфейдом. Та же музыка уже играет — ничего не делаем.
        public void PlayMusic(string id)
        {
            id = id ?? "";
            if (id == musicId)
            {
                return;
            }
            musicId = id;

            AudioSource next = activeMusic == musicA ? musicB : musicA;
            if (library != null && library.TryGetClip(id, out AudioClip clip))
            {
                next.clip = clip;
                next.time = 0f;
                next.Play();
                SetLevel(next, 0f);
                activeMusic = next;
            }
            else
            {
                activeMusic = null; // клипа нет: прежняя музыка просто затихает
            }
        }

        // ----- Слушатель -----

        // В уровнях слушатель стоит на камере (CameraRig), в меню его нет — тогда включаем свой.
        // Два слушателя сразу Unity не разрешает, поэтому свой выключаем, если есть другой.
        private void UpdateListener()
        {
            bool other = false;
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                if (listener != ownListener && listener.isActiveAndEnabled)
                {
                    other = true;
                }
            }
            ownListener.enabled = !other;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => UpdateListener();

        private void HandleSceneUnloaded(Scene scene) => UpdateListener();

        // ----- Музыка -----

        private float GetLevel(AudioSource s) => s == musicA ? levelA : levelB;

        private void SetLevel(AudioSource s, float v)
        {
            if (s == musicA) levelA = v; else levelB = v;
        }

        private void UpdateMusic(float dt)
        {
            float step = dt / MusicFadeTime;
            float volume = settings.musicVolume * MusicGain;
            FadeSource(musicA, step, volume);
            FadeSource(musicB, step, volume);
        }

        private void FadeSource(AudioSource s, float step, float volume)
        {
            float target = s == activeMusic ? 1f : 0f;
            float level = Mathf.MoveTowards(GetLevel(s), target, step);
            SetLevel(s, level);
            s.volume = level * volume;
            if (level <= 0f && s != activeMusic && s.isPlaying)
            {
                s.Stop();
            }
        }

        private void HandleActiveSceneChanged(Scene oldScene, Scene newScene) => PickMusicForScene(newScene.name);

        // Какая музыка у какой сцены. Тестовые и неизвестные сцены музыку не меняют.
        private void PickMusicForScene(string sceneName)
        {
            string id = null;
            switch (sceneName)
            {
                case "SCN_Menu":
                case "SCN_Prologue": id = "MUS_Title"; break;
                case "SCN_L1_Aul": id = "MUS_Steppe"; break;
                case "SCN_L2_Mazar": id = "MUS_Fog"; break;
                case "SCN_L3_Revenge": id = "MUS_Night_Tension"; break;
                case "SCN_L4_FireCircle": id = "MUS_Fight"; break;
            }
            // В меню и прологе нет погоды: ветер прошлого уровня выключаем.
            if (sceneName == "SCN_Menu" || sceneName == "SCN_Prologue")
            {
                ambientWanted = "";
            }
            if (id != null)
            {
                levelMusicId = id;
                PlayMusic(id);
            }
        }

        private void HandleCutsceneStart(string cutsceneId)
        {
            if (cutsceneId == null)
            {
                return;
            }
            if (cutsceneId.StartsWith("CS_06") || cutsceneId.StartsWith("CS_07"))
            {
                PlayMusic("MUS_Sorrow");
            }
            else if (cutsceneId.StartsWith("CS_10"))
            {
                PlayMusic("MUS_Credits");
            }
        }

        private void HandleCutsceneEnd(string cutsceneId)
        {
            if (cutsceneId == null)
            {
                return;
            }
            bool special = cutsceneId.StartsWith("CS_06") || cutsceneId.StartsWith("CS_07") || cutsceneId.StartsWith("CS_10");
            if (special && !string.IsNullOrEmpty(levelMusicId))
            {
                PlayMusic(levelMusicId);
            }
        }

        // ----- Фоновая петля (ветер) -----

        private void UpdateAmbient(float dt)
        {
            if (ambientPlaying != ambientWanted)
            {
                // Сначала затихаем, потом меняем петлю.
                ambientLevel = Mathf.MoveTowards(ambientLevel, 0f, dt / AmbientFadeTime);
                if (ambientLevel <= 0f)
                {
                    ambient.Stop();
                    ambient.clip = null;
                    ambientPlaying = ambientWanted;
                    if (library != null && library.TryGetClip(ambientPlaying, out AudioClip clip))
                    {
                        ambient.clip = clip;
                        ambient.Play();
                    }
                }
            }
            else if (ambient.clip != null && ambientPlaying != "")
            {
                ambientLevel = Mathf.MoveTowards(ambientLevel, 1f, dt / AmbientFadeTime);
            }
            ambient.volume = ambientLevel * settings.sfxVolume;
        }

        private void HandleWeatherChanged(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.FogOrWind: ambientWanted = "SFX_Wind_Light"; break;
                case WeatherType.NightOrBlizzard: ambientWanted = "SFX_Wind_Blizzard"; break;
                default: ambientWanted = ""; break;
            }
        }

        // ----- Настройки -----

        private void ReadSettings() => settings = SaveSystem.LoadSettings();

        // ----- События -> звуки -----

        // Событие приходит и при старте, и при восстановлении: играем только если здоровье упало.
        private void HandlePlayerDamaged(int hp)
        {
            if (lastHp >= 0 && hp < lastHp)
            {
                PlaySfx("SFX_Hurt");
            }
            lastHp = hp;
        }

        private void HandleKasymAction(string action)
        {
            if (action == "Swing") PlaySfx("SFX_Swing");
            else if (action == "Dodge") PlaySfx("SFX_Dodge");
        }

        private void HandleFireLit(Vector2 position) => PlaySfx("SFX_Fire_Ignite");

        private void HandleLevelFailed(int level) => PlaySfx("SFX_Lose");

        private void HandleSheepLost(int index) => PlaySfx("SFX_Sheep_Bleat");

        private void HandleSheepMarked(int index, string sheepName) => PlaySfx("SFX_Paint");
    }
}
