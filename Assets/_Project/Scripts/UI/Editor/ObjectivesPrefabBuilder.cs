using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Инструмент редактора роли 4: собирает префаб UI_Objectives (задача A14).
    // Меню: Shal → Role 4 → Build UI_Objectives prefab. Можно запускать снова — префаб пересоберётся.
    //
    // Что внутри:
    // UI_Objectives (Canvas поверх HUD, ObjectivesLine, ObjectivesWindow, AudioSource)
    //   SafeArea
    //     Line        — правый верх, левее кнопки паузы: [галочка] текст текущей цели
    //     OpenButton  — значок «список целей» между строкой и паузой
    //   Window        — тёмный экран: заголовок «Цели», список строк, кнопка «Назад»
    public static class ObjectivesPrefabBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/UI_Objectives.prefab";
        private const string FontPath = "Assets/_Project/Art/UI/Fonts/PressStart2P SDF.asset";
        private const string CheckPath = "Assets/_Project/Art/UI/UI_Check.png";
        private const string IconPath = "Assets/_Project/Art/UI/UI_ObjectivesIcon.png";

        // Цвета из палитры (docs/GDD.md, Арт-гайд) — такие же, как у UI_Pause.
        private static readonly Color Outline = new Color(0.106f, 0.086f, 0.129f, 1f);   // #1B1621
        private static readonly Color Snow = new Color(0.957f, 0.965f, 0.973f, 1f);      // #F4F6F8
        private static readonly Color FireLight = new Color(1f, 0.878f, 0.541f, 1f);     // #FFE08A
        private static readonly Color Wood = new Color(0.353f, 0.227f, 0.165f, 1f);      // #5A3A2A

        [MenuItem("Shal/Role 4/Build UI_Objectives prefab")]
        public static void Build()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Sprite check = LoadPixelSprite(CheckPath);
            Sprite icon = LoadPixelSprite(IconPath);
            if (font == null || check == null || icon == null)
            {
                Debug.LogError("ObjectivesPrefabBuilder: нет шрифта или картинок UI_Check / UI_ObjectivesIcon в Art/UI");
                return;
            }

            // Корень с Canvas. Сортировка 6 — над HUD (5), под окнами паузы (11).
            var root = new GameObject("UI_Objectives", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            AudioSource audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;

            RectTransform safeArea = Child("SafeArea", root.transform);
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            // ---------- строка текущей цели ----------
            // Кнопка паузы занимает справа 32 + 144 px, значок целей — ещё 24 + 144, строка — левее.
            RectTransform line = Child("Line", safeArea);
            Corner(line, new Vector2(-368f, -68f), new Vector2(0f, 72f));
            line.gameObject.AddComponent<Image>().color = WithAlpha(Outline, 0.75f);
            HorizontalLayoutGroup lineLayout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            lineLayout.padding = new RectOffset(16, 20, 12, 12);
            lineLayout.spacing = 12f;
            lineLayout.childAlignment = TextAnchor.MiddleRight;
            SetLayout(lineLayout);
            // Ширина строки подстраивается под длину текста, правый край стоит на месте.
            line.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image lineCheck = Picture("Check", line, check, 48f);
            TextMeshProUGUI lineLabel = Text("Label", line, font, 32, Snow, TextAlignmentOptions.MidlineRight);
            lineLabel.text = "Цель";

            // ---------- кнопка-значок «список целей» ----------
            RectTransform openButton = Child("OpenButton", safeArea);
            Corner(openButton, new Vector2(-200f, -32f), new Vector2(144f, 144f));
            Image openBack = openButton.gameObject.AddComponent<Image>();
            openBack.color = WithAlpha(Outline, 0.75f);
            Button open = openButton.gameObject.AddComponent<Button>();
            open.targetGraphic = openBack;
            RectTransform openIcon = Child("Icon", openButton);
            openIcon.sizeDelta = new Vector2(96f, 96f); // 12 px × 8 — только целый масштаб
            Image openIconImage = openIcon.gameObject.AddComponent<Image>();
            openIconImage.sprite = icon;
            openIconImage.raycastTarget = false;

            // ---------- окно со списком ----------
            RectTransform window = Child("Window", root.transform);
            Stretch(window);
            window.gameObject.AddComponent<Image>().color = WithAlpha(Outline, 0.85f); // заодно ловит нажатия

            RectTransform title = Child("Title", window);
            title.anchorMin = title.anchorMax = new Vector2(0.5f, 1f);
            title.pivot = new Vector2(0.5f, 1f);
            title.anchoredPosition = new Vector2(0f, -60f);
            title.sizeDelta = new Vector2(1200f, 180f);
            TextMeshProUGUI titleText = AddText(title.gameObject, font, 96, FireLight, TextAlignmentOptions.Center);
            AddLocKey(title.gameObject, "LOC_Objectives_Title", "Цели");

            RectTransform list = Child("List", window);
            list.anchorMin = list.anchorMax = new Vector2(0.5f, 0.5f);
            list.anchoredPosition = new Vector2(0f, 40f);
            list.sizeDelta = new Vector2(1440f, 560f);
            VerticalLayoutGroup listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 24f;
            listLayout.childAlignment = TextAnchor.UpperLeft;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;

            RectTransform row = Child("RowTemplate", list);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            HorizontalLayoutGroup rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 20f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            SetLayout(rowLayout);
            Image rowCheck = Picture("Check", row, check, 48f);
            TextMeshProUGUI rowLabel = Text("Label", row, font, 36, Snow, TextAlignmentOptions.MidlineLeft);
            rowLabel.GetComponent<LayoutElement>().flexibleWidth = 1f;
            rowLabel.text = "???";
            ObjectiveRowView rowView = row.gameObject.AddComponent<ObjectiveRowView>();
            SetRefs(rowView, ("label", rowLabel), ("check", rowCheck));

            RectTransform close = Child("CloseButton", window);
            close.anchorMin = close.anchorMax = new Vector2(0.5f, 0f);
            close.pivot = new Vector2(0.5f, 0f);
            close.anchoredPosition = new Vector2(0f, 80f);
            close.sizeDelta = new Vector2(720f, 144f);
            Image closeBack = close.gameObject.AddComponent<Image>();
            closeBack.color = Wood;
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = closeBack;
            RectTransform closeLabel = Child("Label", close);
            Stretch(closeLabel);
            AddText(closeLabel.gameObject, font, 48, Snow, TextAlignmentOptions.Center);
            AddLocKey(closeLabel.gameObject, "LOC_Back", "Назад");

            // ---------- скрипты ----------
            ObjectivesWindow windowScript = root.AddComponent<ObjectivesWindow>();
            SetRefs(windowScript, ("window", window.gameObject), ("closeButton", closeButton), ("rowTemplate", rowView));

            ObjectivesLine lineScript = root.AddComponent<ObjectivesLine>();
            SetRefs(lineScript,
                ("content", line.gameObject), ("label", lineLabel), ("check", lineCheck.gameObject),
                ("openButton", open), ("window", windowScript), ("audioSource", audio));

            // В префабе всё спрятано: показывают скрипты, когда идёт уровень.
            lineCheck.gameObject.SetActive(false);
            window.gameObject.SetActive(false);
            line.gameObject.SetActive(false);
            openButton.gameObject.SetActive(false);
            titleText.text = "Цели";

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"ObjectivesPrefabBuilder: готово — {PrefabPath}");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        // ---------- помощники ----------

        // Пиксельная картинка: без сглаживания и сжатия, 16 px на клетку — как иконки ICON_.
        private static Sprite LoadPixelSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Point))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // Привязка к правому верхнему углу, точка опоры — тоже правый верх.
        private static void Corner(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetLayout(HorizontalLayoutGroup layout)
        {
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, float size)
        {
            RectTransform rect = Child(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = size;
            element.preferredHeight = size;
            return image;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions alignment)
        {
            RectTransform rect = Child(name, parent);
            rect.gameObject.AddComponent<LayoutElement>();
            return AddText(rect.gameObject, font, size, color, alignment);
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
            text.richText = true; // нужно для зачёркивания <s> в окне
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
            go.GetComponent<TMP_Text>().text = russianText;
        }

        // Заполняет приватные [SerializeField] поля скрипта, как перетаскивание в инспекторе.
        private static void SetRefs(Object target, params (string field, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach ((string field, Object value) in refs)
            {
                so.FindProperty(field).objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
