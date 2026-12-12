using UnityEditor;
using UnityEngine;

namespace Shal
{
    // A34: единый стиль всех окон. Меню: Shal → Role 3 → Apply UI Theme (A34).
    // Что делает (можно запускать повторно — результат тот же):
    //  - все кнопки, переключатели и ячейки инвентаря получают пиксельную «выпуклую» кнопку UI_Button
    //    (9-slice: углы не растягиваются). Цвет кнопки остаётся прежним — картинка светлая
    //    и красится цветом Image, поэтому золотые, красные и зелёные кнопки так и остаются;
    //  - карточки окон (объекты Card) получают рамку UI_Frame с золотым бордюром и завитками;
    //  - фон главного меню — картинка UI_MenuBackground (степь, аул, отара), растянута на весь экран
    //    без искажения пропорций (лишнее обрезается по краям).
    // Шрифт во всех окнах уже один — Press Start 2P, его не трогаем.
    // Картинки нарисованы в PixelLab; 1 пиксель картинки = 6 единиц холста (1920×1080 / 320×180),
    // поэтому пиксели кнопок того же размера, что пиксели игры.
    public static class UiThemeBuilder
    {
        private const string Art = "Assets/_Project/Art/UI/";
        private const float PixelSize = 6f; // единиц холста на 1 пиксель картинки

        [MenuItem("Shal/Role 3/Apply UI Theme (A34)")]
        public static void Apply()
        {
            Sprite button = Import(Art + "UI_Button.png", new Vector4(4, 4, 4, 4));
            Sprite frame = Import(Art + "UI_Frame.png", new Vector4(8, 8, 8, 8));
            Sprite background = Import(Art + "UI_MenuBackground.png", Vector4.zero);

            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                int n = Theme(root, button, frame, background);
                if (root.name == "UI_MainMenu")
                {
                    n += AddTitlePlate(root, frame);
                }
                if (n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed += n;
                }
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("UiThemeBuilder: обновлено элементов — " + changed);
        }

        private static int Theme(GameObject root, Sprite button, Sprite frame, Sprite background)
        {
            int n = 0;
            foreach (UnityEngine.UI.Image image in root.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                // MenuArt пересоздаётся ниже; вложенный префаб правим в его собственном файле.
                if (image == null || image.name == "MenuArt" || image.name == "TitlePlate" || PrefabUtility.IsPartOfPrefabInstance(image))
                {
                    continue;
                }
                GameObject go = image.gameObject;
                bool isButton = go.GetComponent<UnityEngine.UI.Button>() != null
                    || go.name == "Toggle"
                    || go.GetComponent<InventorySlotView>() != null;

                if (isButton)
                {
                    Slice(image, button);
                    RemoveOutline(go); // выпуклость кнопки заменяет старую обводку
                    n++;
                }
                else if (go.name == "Card")
                {
                    Slice(image, frame);
                    image.color = Color.white; // цвета уже в картинке рамки
                    n++;
                }
                else if (go.name == "Background" && root.name == "UI_MainMenu" && go.transform.parent == root.transform)
                {
                    // Background — контейнер всего меню (в нём кнопки), его размер не трогаем.
                    // Картинка — отдельный первый ребёнок MenuArt: рисуется позади кнопок.
                    AddMenuArt(go.transform, background);
                    n++;
                }
            }
            return n;
        }

        // Название «ҚАРТ» большое и светлое — на светлом небе фона его плохо видно.
        // Ставим под него тёмную табличку с той же рамкой UI_Frame, что у окон.
        // (Обводка через материал шрифта не подошла: атлас шрифта динамический, текст рисовался квадратами.)
        private static int AddTitlePlate(GameObject root, Sprite frame)
        {
            foreach (TMPro.TMP_Text text in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (text.name != "Title" || text.fontSize < 100)
                {
                    continue;
                }
                Transform parent = text.transform.parent;
                Transform old = parent.Find("TitlePlate");
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject, true);
                }
                var title = (RectTransform)text.transform;
                var go = new GameObject("TitlePlate", typeof(RectTransform), typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.LayoutElement));
                var rect = (RectTransform)go.transform;
                rect.SetParent(parent, false);
                rect.SetSiblingIndex(title.GetSiblingIndex()); // сразу позади названия
                rect.anchorMin = title.anchorMin;
                rect.anchorMax = title.anchorMax;
                rect.pivot = title.pivot;
                rect.anchoredPosition = title.anchoredPosition;
                rect.sizeDelta = new Vector2(960f, title.sizeDelta.y);
                go.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                var image = go.GetComponent<UnityEngine.UI.Image>();
                Slice(image, frame);
                image.raycastTarget = false;
                return 1;
            }
            return 0;
        }

        private static void AddMenuArt(Transform container, Sprite background)
        {
            Transform old = container.Find("MenuArt");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject, true);
            }
            var go = new GameObject("MenuArt", typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.AspectRatioFitter));
            var rect = (RectTransform)go.transform;
            rect.SetParent(container, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = background;
            image.raycastTarget = false;
            // Заполнить экран целиком без искажения: на 20:9 обрежется немного неба и травы.
            var fitter = go.GetComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)background.texture.width / background.texture.height;
        }

        private static void Slice(UnityEngine.UI.Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.fillCenter = true;
            // Спрайт 100 px на единицу, холст тоже 100 — значит 1 пиксель = 1 единица.
            // Делим на 6, чтобы пиксель рамки стал 6 единиц, как пиксель игры.
            image.pixelsPerUnitMultiplier = 1f / PixelSize;
        }

        private static void RemoveOutline(GameObject go)
        {
            var outline = go.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null)
            {
                Object.DestroyImmediate(outline, true);
            }
        }

        // Пиксель-арт: Point, без сжатия, полная сетка (нужна для 9-slice), рамка 9-slice по border.
        private static Sprite Import(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
