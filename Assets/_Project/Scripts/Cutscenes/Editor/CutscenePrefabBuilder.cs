using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace Shal
{
    // Инструмент редактора роли 4 для катсцен (задача B5).
    // Shal → Role 4 → Build UI_CutsceneSkip prefab — кнопка «Пропустить» (Resources, создаётся в игре сама).
    // Shal → Role 4 → Create cutscene from template — заготовка новой катсцены CS_XX: Timeline-ассет
    //   в Timelines/, префаб в Prefabs/Cutscenes/ с CutsceneDirector, CutsceneCues, SignalReceiver
    //   и дорожкой Signal с одной меткой «пример облачка» на 1-й секунде. Дальше — актёры и анимация руками.
    public static class CutscenePrefabBuilder
    {
        private const string SkipPath = "Assets/_Project/Prefabs/Cutscenes/Resources/UI_CutsceneSkip.prefab";
        private const string CutscenePrefabs = "Assets/_Project/Prefabs/Cutscenes/";
        private const string Timelines = "Assets/_Project/Timelines/";
        private const string FontPath = "Assets/_Project/Art/UI/Fonts/PressStart2P SDF.asset";

        private static readonly Color Outline = new Color(0.106f, 0.086f, 0.129f, 0.75f); // #1B1621, как кнопка паузы
        private static readonly Color Snow = new Color(0.957f, 0.965f, 0.973f, 1f);       // #F4F6F8

        [MenuItem("Shal/Role 4/Build UI_CutsceneSkip prefab")]
        public static void BuildSkipButton()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Debug.LogError("CutscenePrefabBuilder: нет шрифта " + FontPath);
                return;
            }
            // Сортировка 22 — поверх HUD, облачков, окон и окна диалога (21): «Пропустить» нажимается всегда.
            // Сортировка 20 — поверх HUD, облачков и окон: кнопка должна быть видна всегда.
            var root = new GameObject("UI_CutsceneSkip", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            RectTransform safeArea = Child("SafeArea", root.transform);
            safeArea.anchorMin = Vector2.zero;
            safeArea.anchorMax = Vector2.one;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            // Правый верхний угол: внизу экрана окно диалога (A57) со своей кнопкой «Дальше».
            // Правый нижний угол: в катсцене тач-кнопки спрятаны, место свободно.
            RectTransform buttonRect = Child("SkipButton", safeArea);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, 1f); // правый верх: внизу окно диалога со своим «Дальше»
            buttonRect.pivot = new Vector2(1f, 1f);
            buttonRect.anchoredPosition = new Vector2(-32f, -32f);
            buttonRect.sizeDelta = new Vector2(440f, 112f);
            Image back = buttonRect.gameObject.AddComponent<Image>();
            back.color = Outline;
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;

            RectTransform label = Child("Label", buttonRect);
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = Vector2.zero;
            label.offsetMax = Vector2.zero;
            TextMeshProUGUI text = label.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 36;
            text.color = Snow;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            LocKey loc = label.gameObject.AddComponent<LocKey>();
            SetFields(loc, ("key", "LOC_Cutscene_Skip"), ("russianText", "Пропустить"));
            text.text = "Пропустить";

            CutsceneSkipButton skip = root.AddComponent<CutsceneSkipButton>();
            SetRefs(skip, ("content", safeArea.gameObject), ("button", button));
            safeArea.gameObject.SetActive(false); // показывается только во время катсцены

            EnsureFolder("Assets/_Project/Prefabs/Cutscenes", "Resources");
            PrefabUtility.SaveAsPrefabAsset(root, SkipPath);
            Object.DestroyImmediate(root);
            Debug.Log("CutscenePrefabBuilder: готово — " + SkipPath);
        }

        [MenuItem("Shal/Role 4/Create cutscene from template")]
        public static void CreateTemplate() => CreateCutscene("CS_Template", 3f);

        // Заготовка катсцены: id — как в таблице GDD (CS_03_Weather), seconds — длительность.
        public static GameObject CreateCutscene(string id, float seconds)
        {
            string timelinePath = Timelines + id + ".playable";
            string signalPath = Timelines + id + "_Bubble.signal";
            string prefabPath = CutscenePrefabs + id + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<Object>(prefabPath) != null)
            {
                Debug.LogError($"CutscenePrefabBuilder: {prefabPath} уже есть — не перезаписываю");
                return null;
            }

            // Timeline фиксированной длины: без клипов длина была бы 0 и катсцена кончилась бы сразу.
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = seconds;
            AssetDatabase.CreateAsset(timeline, timelinePath);

            SignalAsset bubbleSignal = ScriptableObject.CreateInstance<SignalAsset>();
            AssetDatabase.CreateAsset(bubbleSignal, signalPath);

            SignalTrack signals = timeline.CreateTrack<SignalTrack>(null, "Bubbles");
            SignalEmitter emitter = signals.CreateMarker<SignalEmitter>(1.0);
            emitter.asset = bubbleSignal;
            emitter.retroactive = false;
            emitter.emitOnce = true;
            AssetDatabase.SaveAssets();

            var root = new GameObject(id);
            PlayableDirector director = root.AddComponent<PlayableDirector>();
            director.playableAsset = timeline;
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.None;

            CutsceneDirector cutscene = root.AddComponent<CutsceneDirector>();
            SetFields(cutscene, ("cutsceneId", id));

            // Актёр-заглушка: облачко примера появится над ним. Свои копии актёров — сюда же, в префаб.
            var actor = new GameObject("Actor_Kasym");
            actor.transform.SetParent(root.transform, false);

            CutsceneCues cues = root.AddComponent<CutsceneCues>();
            var so = new SerializedObject(cues);
            SerializedProperty list = so.FindProperty("cues");
            list.arraySize = 1;
            SerializedProperty cue = list.GetArrayElementAtIndex(0);
            cue.FindPropertyRelative("id").stringValue = "example";
            cue.FindPropertyRelative("who").objectReferenceValue = actor.transform;
            cue.FindPropertyRelative("type").enumValueIndex = (int)BubbleType.Say;
            SerializedProperty icons = cue.FindPropertyRelative("icons");
            icons.arraySize = 1;
            icons.GetArrayElementAtIndex(0).stringValue = "ICON_Question";
            cue.FindPropertyRelative("beepId").stringValue = "SFX_Beep_Kasym";
            so.ApplyModifiedPropertiesWithoutUndo();

            // Метка «Bubble» на дорожке → SignalReceiver → CutsceneCues.ShowBubble("example").
            SignalReceiver receiver = root.AddComponent<SignalReceiver>();
            var reaction = new UnityEvent();
            UnityEventTools.AddStringPersistentListener(reaction, cues.ShowBubble, "example");
            receiver.AddReaction(bubbleSignal, reaction);
            director.SetGenericBinding(signals, root);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"CutscenePrefabBuilder: готово — {prefabPath} и {timelinePath}");
            Selection.activeObject = prefab;
            return prefab;
        }

        // ---------- помощники ----------

        private static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        // Заполняет приватные [SerializeField] поля, как ввод в инспекторе.
        private static void SetFields(Object target, params (string field, string value)[] values)
        {
            var so = new SerializedObject(target);
            foreach ((string field, string value) in values)
            {
                so.FindProperty(field).stringValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRefs(Object target, params (string field, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach ((string field, Object value) in refs)
            {
                so.FindProperty(field).objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
