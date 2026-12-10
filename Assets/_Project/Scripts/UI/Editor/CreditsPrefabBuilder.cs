using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Инструмент редактора роли 4 (задача B9): собирает префаб титров Prefabs/UI/Resources/UI_Credits.
    // Меню: Shal → Role 4 → Build UI_Credits prefab. В сцены его ставить не нужно — Credits создаёт его сам
    // после катсцены CS_10_Found. Строки титров собираются в игре (имена овец у каждого игрока свои).
    public static class CreditsPrefabBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/Resources/UI_Credits.prefab";
        private const string FontPath = "Assets/_Project/Art/UI/Fonts/PressStart2P SDF.asset";

        private static readonly Color Night = new Color(0.106f, 0.086f, 0.129f, 1f);  // #1B1621
        private static readonly Color Snow = new Color(0.957f, 0.965f, 0.973f, 1f);   // #F4F6F8
        private static readonly Color Wood = new Color(0.353f, 0.227f, 0.165f, 1f);   // #5A3A2A

        [MenuItem("Shal/Role 4/Build UI_Credits prefab")]
        public static void Build()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Debug.LogError("CreditsPrefabBuilder: нет шрифта " + FontPath);
                return;
            }

            // Корень. Сортировка 25 — поверх всего, даже кнопки «Пропустить» (20).
            var root = new GameObject("UI_Credits", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            // Тёмный фон на весь экран: закрывает игру и не пропускает нажатия к ней.
            RectTransform background = Child("Background", root.transform);
            Stretch(background);
            background.gameObject.AddComponent<Image>().color = Night;

            // Окно, в котором едут строки (всё, что выше и ниже, обрезается).
            RectTransform viewport = Child("Viewport", root.transform);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            // Столбик строк: верхним краем прицеплен к низу окна, растёт вниз по числу строк.
            RectTransform content = Child("Content", viewport);
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(1f, 0f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(160, 160, 0, 0);
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Образец строки — Credits копирует его для каждой строки.
            RectTransform template = Child("LineTemplate", content);
            TextMeshProUGUI line = template.gameObject.AddComponent<TextMeshProUGUI>();
            line.font = font;
            line.fontSize = 44;
            line.color = Snow;
            line.alignment = TextAlignmentOptions.Center;
            line.textWrappingMode = TextWrappingModes.Normal; // длинное имя переносится, а не вылезает
            line.raycastTarget = false;
            line.text = "Касым";

            // Кнопка «В меню» справа внизу. Отступ справа 128 — запас на вырез камеры:
            // в альбомной ориентации он бывает только слева или справа.
            // (SafeAreaFitter тут не берём: в окне Game редактора он уносил кнопку за экран.)
            RectTransform buttonRect = Child("MenuButton", root.transform);
            buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(1f, 0f);
            buttonRect.anchoredPosition = new Vector2(-128f, 48f);
            buttonRect.sizeDelta = new Vector2(440f, 112f);
            Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = Wood;
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;

            RectTransform labelRect = Child("Label", buttonRect);
            Stretch(labelRect);
            TextMeshProUGUI label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = 40;
            label.color = Snow;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = "В меню";
            LocKey loc = labelRect.gameObject.AddComponent<LocKey>();
            var locSo = new SerializedObject(loc);
            locSo.FindProperty("key").stringValue = "LOC_Pause_Menu";
            locSo.FindProperty("russianText").stringValue = "В меню";
            locSo.ApplyModifiedPropertiesWithoutUndo();

            Credits credits = root.AddComponent<Credits>();
            var so = new SerializedObject(credits);
            so.FindProperty("viewport").objectReferenceValue = viewport;
            so.FindProperty("content").objectReferenceValue = content;
            so.FindProperty("lineTemplate").objectReferenceValue = line;
            so.FindProperty("menuButton").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); // поверх старого — GUID тот же
            Object.DestroyImmediate(root);
            Debug.Log("CreditsPrefabBuilder: готово — " + PrefabPath);
        }

        // Показать титры прямо сейчас (только в Play) — проверить без прохождения игры, показать на защите.
        [MenuItem("Shal/Role 4/Show credits (Play mode)")]
        private static void ShowInPlay() => Credits.Show();

        [MenuItem("Shal/Role 4/Show credits (Play mode)", true)]
        private static bool CanShowInPlay() => Application.isPlaying;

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
    }
}
