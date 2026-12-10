using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Shal
{
    // Меню Shal → Import Kasym Sprites: настраивает листы Касыма и вставляет кадры в клипы.
    public static class KasymSpriteImporter
    {
        private const string ArtFolder = "Assets/_Project/Art/Characters/";
        private const string AnimFolder = "Assets/_Project/Animations/Characters/";
        private const int FrameWidth = 16;
        private const int LyingWidth = 24; // лёжа Касым шире: кадры Sleep и Fall — 24×24
        private const int FrameHeight = 24;
        private const int PixelsPerUnit = 16;

        // Порядок строк на листе сверху вниз (GDD «Экспорт в Unity»).
        private static readonly string[] Directions = { "Down", "Up", "Side" };
        // Поклон нарисован только лицом вниз: на листе одна строка.
        private static readonly string[] DownOnly = { "Down" };

        [MenuItem("Shal/Import Kasym Sprites")]
        public static void Import()
        {
            ImportSheet("Idle", 4, 4f, Directions);
            ImportSheet("Walk", 6, 8f, Directions);
            ImportSheet("Kneel", 3, 6f, DownOnly);
            ImportSheet("Swing", 4, 12f, Directions);
            ImportSheet("Dodge", 3, 12f, Directions);
            ImportSheet("Hurt", 2, 10f, Directions);
            // B11 (роль 4): кадры собраны из готовых кадров Касыма, см. DECISIONS 2026-12-10.
            ImportSheet("WalkSlow", 6, 5f, Directions);
            ImportSheet("Cry", 4, 4f, DownOnly);
            ImportSheet("Sleep", 2, 1.5f, DownOnly, LyingWidth);
            ImportSheet("Fall", 4, 6f, DownOnly, LyingWidth, false);
            AssetDatabase.SaveAssets();
            KasymAnimatorSetup.AddB11States();
        }

        private static void ImportSheet(string action, int frames, float frameRate, string[] directions,
            int frameWidth = FrameWidth, bool loop = true)
        {
            string path = ArtFolder + "SPR_Kasym_" + action + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.Log("Касым: файла " + path + " пока нет, пропускаю " + action + ".");
                return;
            }

            ApplyImportSettings(importer);

            // Размер самой картинки, а не импортированной текстуры (та может быть уменьшена).
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != frames * frameWidth || height != directions.Length * FrameHeight)
            {
                Debug.LogWarning("Касым: " + path + " имеет размер " + width + "×" + height +
                    ", а нужен " + frames * frameWidth + "×" + directions.Length * FrameHeight +
                    " (кадров в строке: " + frames + ", строк: " + directions.Length +
                    "). Клипы " + action + " не менялись.");
                return;
            }

            Slice(importer, "SPR_Kasym_" + action, frames, directions, frameWidth);

            Dictionary<string, Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .ToDictionary(s => s.name);

            foreach (string direction in directions)
            {
                // Если направление одно, в имени клипа его нет: ANM_Kasym_Kneel.
                string clipName = "ANM_Kasym_" + action + (directions.Length > 1 ? "_" + direction : "");
                string spriteName = "SPR_Kasym_" + action + "_" + direction + "_";
                FillClip(clipName, spriteName, frames, frameRate, sprites, loop);
            }

            Debug.Log("Касым: " + action + " готов — по " + frames + " кадров на " +
                string.Join(", ", directions) + ".");
        }

        private static void ApplyImportSettings(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            // Иначе Unity растянет картинку до степени двойки и пиксели поплывут.
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        // Режет лист сеткой 16×24, имена кадров: SPR_Kasym_Walk_Down_0 и т.д.
        private static void Slice(TextureImporter importer, string sheetName, int frames, string[] directions,
            int frameWidth)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            // Повторный запуск сохраняет ID кадров, чтобы ссылки на них не ломались.
            Dictionary<string, GUID> oldIds = provider.GetSpriteRects()
                .GroupBy(r => r.name)
                .ToDictionary(g => g.Key, g => g.First().spriteID);

            var rects = new List<SpriteRect>();
            for (int row = 0; row < directions.Length; row++)
            {
                for (int column = 0; column < frames; column++)
                {
                    string name = sheetName + "_" + directions[row] + "_" + column;
                    // В Unity координата y идёт снизу вверх, поэтому верхняя строка — самая высокая.
                    int y = (directions.Length - 1 - row) * FrameHeight;

                    rects.Add(new SpriteRect
                    {
                        name = name,
                        spriteID = oldIds.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                        rect = new Rect(column * frameWidth, y, frameWidth, FrameHeight),
                        alignment = SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f)
                    });
                }
            }

            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }

        // Клип — это список «в момент времени показать этот спрайт».
        private static void FillClip(string clipName, string spriteName, int frames, float frameRate,
            Dictionary<string, Sprite> sprites, bool loop)
        {
            string clipPath = AnimFolder + clipName + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                // Новых клипов (B11) раньше не было — создаём. Повтор задаём только им:
                // у старых клипов он уже настроен (поклон, взмах — один раз).
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop; // Fall не повторяется: Касым остаётся лежать
                AnimationUtility.SetAnimationClipSettings(clip, settings);
            }

            var keys = new ObjectReferenceKeyframe[frames];
            for (int i = 0; i < frames; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / frameRate,
                    value = sprites[spriteName + i]
                };
            }

            clip.frameRate = frameRate;
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            EditorUtility.SetDirty(clip);
        }
    }
}
