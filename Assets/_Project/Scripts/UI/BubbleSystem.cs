using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Облачка над персонажами. Слушает GameEvents.OnShowBubble.
    // Создаёт себя сам при запуске игры (префаб Resources/UI_BubbleSystem), сцены править не нужно.
    public class BubbleSystem : MonoBehaviour
    {
        private const string PrefabName = "UI_BubbleSystem";
        private const int PoolSize = 4;
        private const float Gap = 0.25f;          // отступ над головой, единиц
        private const float NoRendererHeight = 1f; // если у персонажа нет спрайта
        private const int BeepsPerIcon = 3;       // GDD: 3 пика на иконку
        private const float BeepInterval = 0.09f;
        private const float BeepPitchSpread = 0.1f; // высота ±10%

        public static BubbleSystem Instance { get; private set; }

        [SerializeField] private BubbleLibrary library;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Material spriteMaterial; // Unlit, чтобы ночной свет не затемнял облачко

        private readonly List<BubbleView> views = new List<BubbleView>();
        private readonly HashSet<string> warnedIcons = new HashSet<string>();

        // Для проверки в Play: сколько пиков сыграно и какая была высота.
        public int BeepsPlayed { get; private set; }
        public readonly List<float> BeepPitches = new List<float>();

        public IReadOnlyList<BubbleView> Views => views;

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
                Debug.LogWarning("BubbleSystem: нет префаба Resources/" + PrefabName);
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
            for (int i = 0; i < PoolSize; i++)
            {
                GameObject go = new GameObject("Bubble" + i);
                go.transform.SetParent(transform, false);
                BubbleView view = go.AddComponent<BubbleView>();
                view.Init(spriteMaterial);
                views.Add(view);
            }
        }

        private void OnEnable() => GameEvents.OnShowBubble += HandleShowBubble;

        private void OnDisable() => GameEvents.OnShowBubble -= HandleShowBubble;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleShowBubble(Transform who, BubbleType type, string[] icons, string beepId)
        {
            if (who == null || icons == null || icons.Length == 0 || library == null)
            {
                return;
            }

            // Одно облачко на персонажа: то же who — берём его старое; иначе свободное; иначе самое старое.
            BubbleView view = null;
            BubbleView oldest = null;
            foreach (BubbleView v in views)
            {
                if (v.IsActive && v.Who == who)
                {
                    view = v;
                    break;
                }
                if (!v.IsActive && view == null)
                {
                    view = v;
                }
                if (v.IsActive && (oldest == null || v.Age > oldest.Age))
                {
                    oldest = v;
                }
            }
            if (view == null)
            {
                view = oldest;
            }
            view.Hide(); // остановит пиканье старого облачка

            List<Sprite[]> cells = new List<Sprite[]>();
            foreach (string cellId in icons)
            {
                // "ICON_A+ICON_B" — две иконки в одной клетке, вторая поверх первой.
                string[] parts = (cellId ?? "").Split('+');
                Sprite[] sprites = new Sprite[Mathf.Min(parts.Length, 2)];
                for (int i = 0; i < sprites.Length; i++)
                {
                    sprites[i] = ResolveIcon(parts[i].Trim());
                }
                cells.Add(sprites);
            }

            view.Show(who, type, library.GetFrame(type), cells);
            Reposition(view);

            if (!string.IsNullOrEmpty(beepId) && library.TryGetBeep(beepId, out AudioClip clip))
            {
                view.BeepRoutine = view.StartCoroutine(BeepRoutine(view, clip, cells.Count));
            }
        }

        private Sprite ResolveIcon(string id)
        {
            if (library.TryGetIcon(id, out Sprite sprite))
            {
                return sprite;
            }
            if (warnedIcons.Add(id)) // предупреждаем один раз на ID
            {
                Debug.LogWarning("BubbleSystem: нет иконки «" + id + "» в BubbleLibrary, показываю заглушку.");
            }
            return library.missingIcon;
        }

        // Пиканье: 3 пика на иконку, высота случайная ±10%, громкость — SFX из настроек.
        // Для Memory пики идут вместе с появлением клеток.
        private IEnumerator BeepRoutine(BubbleView view, AudioClip clip, int iconCount)
        {
            float volume = SaveSystem.LoadSettings().sfxVolume;
            for (int icon = 0; icon < iconCount; icon++)
            {
                if (view.Type == BubbleType.Memory && icon > 0)
                {
                    // ждём момента, когда клетка появится
                    while (view.IsActive && view.Age < icon * BubbleView.MemoryStep)
                    {
                        yield return null;
                    }
                }
                for (int n = 0; n < BeepsPerIcon; n++)
                {
                    float pitch = 1f + Random.Range(-BeepPitchSpread, BeepPitchSpread);
                    if (audioSource != null)
                    {
                        audioSource.pitch = pitch;
                        audioSource.PlayOneShot(clip, volume);
                    }
                    BeepsPlayed++;
                    BeepPitches.Add(pitch);
                    yield return new WaitForSeconds(BeepInterval);
                }
            }
        }

        private void LateUpdate()
        {
            foreach (BubbleView v in views)
            {
                if (!v.IsActive)
                {
                    continue;
                }
                // Персонаж уничтожен или выключен — облачко исчезает.
                if (v.Who == null || !v.Who.gameObject.activeInHierarchy)
                {
                    v.Hide();
                    continue;
                }
                v.Tick();
                if (v.IsActive)
                {
                    Reposition(v);
                }
            }
        }

        // Над верхом спрайтов персонажа; позиция округляется до пикселя (PPU 16), чтобы не дрожало.
        private static void Reposition(BubbleView view)
        {
            Transform who = view.Who;
            if (who == null)
            {
                return;
            }
            bool found = false;
            Bounds b = default;
            foreach (SpriteRenderer r in who.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!r.enabled || r.sprite == null)
                {
                    continue;
                }
                if (!found)
                {
                    b = r.bounds;
                    found = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
            Vector3 p = found
                ? new Vector3(b.center.x, b.max.y + Gap, 0f)
                : who.position + Vector3.up * NoRendererHeight;
            p.x = Mathf.Round(p.x * 16f) / 16f;
            p.y = Mathf.Round(p.y * 16f) / 16f;
            view.transform.position = p;
        }
    }
}
