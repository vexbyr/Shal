using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Инструмент редактора: собирает префаб UI_Dialogue, говорящих и тестовый диалог (задача A36).
    // Меню: Shal → Role 4 → Build UI_Dialogue prefab. Можно запускать снова — всё пересоберётся.
    //
    // UI_Dialogue (Canvas поверх катсцен, DialogueWindow, AudioSource)
    //   Window
    //     TapArea       — прозрачная кнопка на весь экран
    //     SafeArea
    //       Box         — рамка внизу: портрет слева, текст справа, «Дальше» в углу
    //       NamePlate   — имя над рамкой
    //       Choices     — две кнопки ответа над рамкой справа
    public static class DialoguePrefabBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/Resources/UI_Dialogue.prefab";
        private const string DataFolder = "Assets/_Project/Data/Dialogue";
        private const string SpeakerFolder = DataFolder + "/Speakers";
        private const string FontPath = "Assets/_Project/Art/UI/Fonts/PressStart2P SDF.asset";
        private const string PortraitPath = "Assets/_Project/Art/Characters/Portraits/SPR_Portrait_";
        private const string BubbleLibraryPath = "Assets/_Project/Data/Icons/BubbleLibrary.asset";

        private const float PortraitSize = 192f; // 32 px × 6: пиксель портрета = пиксель игры (320×180)
        private const float BoxHeight = 300f;

        // Цвета из палитры (docs/GDD.md, Арт-гайд) — такие же, как у UI_Pause.
        private static readonly Color Outline = new Color(0.106f, 0.086f, 0.129f, 1f);  // #1B1621
        private static readonly Color Snow = new Color(0.957f, 0.965f, 0.973f, 1f);     // #F4F6F8
        private static readonly Color FireLight = new Color(1f, 0.878f, 0.541f, 1f);    // #FFE08A
        private static readonly Color Wood = new Color(0.353f, 0.227f, 0.165f, 1f);     // #5A3A2A

        [MenuItem("Shal/Role 4/Build UI_Dialogue prefab")]
        public static void Build()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            BubbleLibrary beeps = AssetDatabase.LoadAssetAtPath<BubbleLibrary>(BubbleLibraryPath);
            if (font == null || beeps == null)
            {
                Debug.LogError("DialoguePrefabBuilder: нет шрифта или BubbleLibrary");
                return;
            }
            if (!BuildData())
            {
                return;
            }

            // Сортировка 21 — над катсценами (19) и кнопкой «Пропустить» (20):
            // пока идёт разговор, катсцена стоит, а нажатие должно листать реплики.
            var root = new GameObject("UI_Dialogue", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 21;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            AudioSource audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;

            RectTransform window = Child("Window", root.transform);
            Stretch(window, 0f);

            RectTransform tap = Child("TapArea", window);
            Stretch(tap, 0f);
            Image tapImage = tap.gameObject.AddComponent<Image>();
            tapImage.color = Color.clear; // невидимая, но нажатия ловит
            Button tapButton = AddButton(tap.gameObject, tapImage);
            tapButton.transition = Selectable.Transition.None;

            RectTransform safeArea = Child("SafeArea", window);
            Stretch(safeArea, 0f);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            // ---------- рамка ----------
            RectTransform box = Child("Box", safeArea);
            box.anchorMin = Vector2.zero;
            box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.offsetMin = new Vector2(32f, 32f);
            box.offsetMax = new Vector2(-32f, 32f + BoxHeight);
            Panel(box.gameObject, Wood);

            RectTransform inner = Child("Inner", box);
            Stretch(inner, 8f);
            Panel(inner.gameObject, Outline);

            RectTransform portraitRect = Child("Portrait", box);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0f, 0.5f);
            portraitRect.pivot = new Vector2(0f, 0.5f);
            portraitRect.anchoredPosition = new Vector2(40f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitSize, PortraitSize);
            Image portrait = portraitRect.gameObject.AddComponent<Image>();
            portrait.raycastTarget = false;
            portrait.preserveAspect = true;

            RectTransform textRect = Child("Text", box);
            Stretch(textRect, 0f);
            textRect.offsetMin = new Vector2(40f + PortraitSize + 40f, 56f);
            textRect.offsetMax = new Vector2(-40f, -40f);
            TextMeshProUGUI text = AddText(textRect.gameObject, font, 36, Snow, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.lineSpacing = 40f; // у пиксельного шрифта строки иначе слипаются

            RectTransform next = Child("Next", box);
            next.anchorMin = next.anchorMax = new Vector2(1f, 0f);
            next.pivot = new Vector2(1f, 0f);
            next.anchoredPosition = new Vector2(-32f, 24f);
            next.sizeDelta = new Vector2(420f, 32f);
            TextMeshProUGUI nextText = AddText(next.gameObject, font, 24, FireLight, TextAlignmentOptions.BottomRight);
            AddLocKey(next.gameObject, "LOC_Dialogue_Next", "Дальше");

            // ---------- имя над рамкой ----------
            RectTransform plate = Child("NamePlate", safeArea);
            plate.anchorMin = plate.anchorMax = Vector2.zero;
            plate.pivot = Vector2.zero;
            plate.anchoredPosition = new Vector2(32f, 32f + BoxHeight);
            plate.sizeDelta = new Vector2(0f, 72f);
            Panel(plate.gameObject, Wood);
            HorizontalLayoutGroup plateLayout = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
            plateLayout.padding = new RectOffset(56, 56, 16, 16); // 56: рамка UI_Frame 8 px × 6 — имя не налезает на неё
            plateLayout.childAlignment = TextAnchor.MiddleLeft;
            plateLayout.childControlWidth = true;
            plateLayout.childControlHeight = true;
            plateLayout.childForceExpandWidth = false;
            // Ширина таблички — по длине имени.
            plate.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            RectTransform nameRect = Child("Name", plate);
            TextMeshProUGUI nameText = AddText(nameRect.gameObject, font, 36, FireLight, TextAlignmentOptions.MidlineLeft);

            // ---------- ответы ----------
            RectTransform choices = Child("Choices", safeArea);
            choices.anchorMin = choices.anchorMax = new Vector2(1f, 0f);
            choices.pivot = new Vector2(1f, 0f);
            choices.anchoredPosition = new Vector2(-32f, 32f + BoxHeight + 24f);
            choices.sizeDelta = new Vector2(640f, 248f);
            VerticalLayoutGroup list = choices.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 24f;
            list.childAlignment = TextAnchor.LowerRight;
            list.childControlWidth = true;
            list.childControlHeight = true;
            list.childForceExpandHeight = true;

            var buttons = new Button[2];
            var labels = new TMP_Text[2];
            for (int i = 0; i < 2; i++)
            {
                RectTransform choice = Child("Choice" + i, choices);
                Image back = Panel(choice.gameObject, Wood);
                buttons[i] = AddButton(choice.gameObject, back);
                RectTransform label = Child("Label", choice);
                Stretch(label, 8f);
                labels[i] = AddText(label.gameObject, font, 36, Snow, TextAlignmentOptions.Center);
            }

            DialogueWindow script = root.AddComponent<DialogueWindow>();
            var so = new SerializedObject(script);
            Set(so, "window", window.gameObject);
            Set(so, "portrait", portrait);
            Set(so, "nameLabel", nameText);
            Set(so, "textLabel", text);
            Set(so, "nextHint", next.gameObject);
            Set(so, "tapArea", tapButton);
            Set(so, "choicePanel", choices.gameObject);
            Set(so, "beeps", beeps);
            Set(so, "audioSource", audio);
            SetArray(so, "choiceButtons", buttons);
            SetArray(so, "choiceLabels", labels);
            so.ApplyModifiedPropertiesWithoutUndo();

            nextText.text = "Дальше";
            next.gameObject.SetActive(false);
            choices.gameObject.SetActive(false);
            window.gameObject.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            ApplyTheme();
            Debug.Log("DialoguePrefabBuilder: готово — " + PrefabPath);
        }

        // Единый стиль окон (A34, роль 3): рамка UI_Frame у окна и таблички с именем,
        // пиксельная кнопка UI_Button у ответов. Те же настройки, что в UiThemeBuilder:
        // 9-slice, 1 пиксель картинки = 6 единиц холста (как пиксель игры).
        private static void ApplyTheme()
        {
            Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Frame.png");
            Sprite button = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Button.png");
            if (frame == null || button == null)
            {
                Debug.LogWarning("DialoguePrefabBuilder: нет UI_Frame/UI_Button — сначала Shal → Role 3 → Apply UI Theme (A34)");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                bool isFrame = image.name == "Box" || image.name == "NamePlate";
                bool isChoice = image.name.StartsWith("Choice") && image.GetComponent<Button>() != null;
                if (!isFrame && !isChoice)
                {
                    continue;
                }
                image.sprite = isFrame ? frame : button;
                image.type = Image.Type.Sliced;
                image.fillCenter = true;
                image.pixelsPerUnitMultiplier = 1f / 6f;
                if (isFrame)
                {
                    image.color = Color.white; // цвета уже в картинке рамки
                }
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------- говорящие и тестовый диалог ----------

        private static bool BuildData()
        {
            EnsureFolder("Assets/_Project/Data", "Dialogue");
            EnsureFolder(DataFolder, "Speakers");

            // Пиканья для соседки и старика пока нет в BubbleLibrary — у них пусто.
            DialogueSpeaker kasym = Speaker("Kasym", "SFX_Beep_Kasym");
            DialogueSpeaker grandson = Speaker("Grandson", "SFX_Beep_Grandson");
            DialogueSpeaker neighbor = Speaker("Neighbor", "");
            DialogueSpeaker elder = Speaker("Elder", "");
            DialogueSpeaker hunter = Speaker("Hunter", "SFX_Beep_Hunter");
            if (kasym == null || grandson == null || neighbor == null || elder == null || hunter == null)
            {
                return false;
            }

            DialogueData test = Asset<DialogueData>(DataFolder + "/DLG_Test.asset");
            var so = new SerializedObject(test);
            so.FindProperty("id").stringValue = "DLG_Test";
            SerializedProperty lines = so.FindProperty("lines");
            lines.arraySize = 2;
            SetLine(lines.GetArrayElementAtIndex(0), neighbor, "LOC_Dlg_Test_1");
            SetLine(lines.GetArrayElementAtIndex(1), kasym, "LOC_Dlg_Test_2");
            SerializedProperty keys = so.FindProperty("choiceKeys");
            keys.arraySize = 2;
            keys.GetArrayElementAtIndex(0).stringValue = "LOC_Choice_Accept";
            keys.GetArrayElementAtIndex(1).stringValue = "LOC_Choice_Decline";
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return true;
        }

        private static DialogueSpeaker Speaker(string name, string beepId)
        {
            Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitPath + name + ".png");
            if (portrait == null)
            {
                Debug.LogError("DialoguePrefabBuilder: портрет не импортирован как Sprite: " + name);
                return null;
            }

            DialogueSpeaker speaker = Asset<DialogueSpeaker>(SpeakerFolder + "/CH_" + name + ".asset");
            var so = new SerializedObject(speaker);
            so.FindProperty("id").stringValue = "CH_" + name;
            so.FindProperty("nameKey").stringValue = "LOC_Name_" + name;
            so.FindProperty("portrait").objectReferenceValue = portrait;
            so.FindProperty("beepId").stringValue = beepId;
            so.ApplyModifiedPropertiesWithoutUndo();
            return speaker;
        }

        private static void SetLine(SerializedProperty line, DialogueSpeaker speaker, string textKey)
        {
            line.FindPropertyRelative("speaker").objectReferenceValue = speaker;
            line.FindPropertyRelative("textKey").stringValue = textKey;
        }

        // Ассет уже есть — обновляем его (ссылки на него не ломаются), нет — создаём.
        private static T Asset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        // ---------- помощники ----------

        private static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
        }

        private static Image Panel(GameObject go, Color color)
        {
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false; // нажатия проходят к TapArea
            return image;
        }

        private static Button AddButton(GameObject go, Image image)
        {
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            // Без навигации: стрелки и WASD не выбирают кнопку, и пробел не нажмёт её случайно.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static TextMeshProUGUI AddText(GameObject go, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static void AddLocKey(GameObject go, string key, string russianText)
        {
            LocKey loc = go.AddComponent<LocKey>();
            var so = new SerializedObject(loc);
            so.FindProperty("key").stringValue = key;
            so.FindProperty("russianText").stringValue = russianText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(SerializedObject so, string field, Object value) =>
            so.FindProperty(field).objectReferenceValue = value;

        private static void SetArray(SerializedObject so, string field, Object[] values)
        {
            SerializedProperty array = so.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }
    }
}
