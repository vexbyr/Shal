using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Shal
{
    // A45: меню Shal → Role 3 → Build Orlik Ride (A45). Можно запускать повторно.
    //  1. Режет листы «Касым на коне» (SPR_Kasym_Ride_Idle / _Walk) на кадры 40×36, опора внизу по центру,
    //     и стоящего Орлика SPR_Orlik_Idle на кадры 40×32, опора в центре (A65: взрослый конь с itch.io + седло).
    //  2. Собирает префаб Prefabs/Animals/AN_Horse_Orlik: стоящий Орлик + HorseRide («Сесть на коня»).
    //  3. Если открыта SCN_L1_Aul — ставит Орлика рядом с Касымом в начале уровня и сохраняет сцену.
    public static class OrlikRideBuilder
    {
        private const string Characters = "Assets/_Project/Art/Characters/";
        private const string Animals = "Assets/_Project/Art/Animals/";
        private const string PrefabPath = "Assets/_Project/Prefabs/Animals/AN_Horse_Orlik.prefab";
        private const int FrameWidth = 40;   // A65: было 24×26
        private const int FrameHeight = 36;
        private const int HorseWidth = 40;   // стоящий Орлик, A65: было 24×20
        private const int HorseHeight = 32;
        private static readonly Vector3 L1Place = new Vector3(-42.5f, -1.5f, 0f); // справа-снизу от Касыма (-44; 0)

        [MenuItem("Shal/Role 3/Build Orlik Ride (A45)")]
        public static void Build()
        {
            Sprite[] idle = Slice(Characters + "SPR_Kasym_Ride_Idle.png", "SPR_Kasym_Ride_Idle", FrameWidth, FrameHeight, true);
            Sprite[] walk = Slice(Characters + "SPR_Kasym_Ride_Walk.png", "SPR_Kasym_Ride_Walk", FrameWidth, FrameHeight, true);
            Slice(Animals + "SPR_Orlik_Idle.png", "SPR_Orlik_Idle", HorseWidth, HorseHeight, false);
            GameObject prefab = BuildPrefab(idle, walk);
            PlaceInL1(prefab);
            Debug.Log("OrlikRideBuilder: готово — кадры " + idle.Length + "+" + walk.Length + ", префаб " + PrefabPath);
        }

        private static GameObject BuildPrefab(Sprite[] idle, Sprite[] walk)
        {
            var root = new GameObject("AN_Horse_Orlik");
            // Касым не проходит сквозь коня, пока не сел на него.
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.0f, 0.5f);   // A65: конь длиннее (было 1,2×0,4)
            box.offset = new Vector2(0f, 0.25f);

            // Стоящий Орлик: картинка 40×32 с опорой в центре — поднимаем на полвысоты (16 px), ноги на земле.
            var art = new GameObject("Art");
            art.transform.SetParent(root.transform, false);
            art.transform.localPosition = new Vector3(0f, HorseHeight / 2f / 16f, 0f);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Animals + "AN_Horse_Orlik.png");
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.flipX = true; // смотрит налево, к Касыму

            // Орлик живой: опускает голову и машет хвостом.
            Sprite[] idleOrlik = AssetDatabase.LoadAllAssetsAtPath(Animals + "SPR_Orlik_Idle.png").OfType<Sprite>()
                .OrderBy(s => s.name).ToArray();
            var ambient = art.AddComponent<AmbientFrames>();
            var so = new SerializedObject(ambient);
            so.FindProperty("target").objectReferenceValue = sr;
            SetArray(so.FindProperty("frames"), idleOrlik);
            so.FindProperty("frameTime").floatValue = 0.6f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var ride = root.AddComponent<HorseRide>();
            so = new SerializedObject(ride);
            so.FindProperty("promptKey").stringValue = "LOC_Act_Ride";
            SetArray(so.FindProperty("rideIdle"), idle);
            SetArray(so.FindProperty("rideWalk"), walk);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void PlaceInL1(GameObject prefab)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "SCN_L1_Aul")
            {
                Debug.Log("OrlikRideBuilder: SCN_L1_Aul не открыта — Орлика в сцену не ставил.");
                return;
            }
            GameObject old = GameObject.Find("AN_Horse_Orlik");
            if (old != null)
            {
                Object.DestroyImmediate(old);
            }
            var orlik = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            orlik.transform.position = L1Place;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetArray(SerializedProperty array, Sprite[] sprites)
        {
            array.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        // Лист в одну строку → кадры name_0, name_1… Повторный запуск сохраняет ID кадров.
        // bottomPivot: опора внизу по центру (Касым верхом) или в центре (стоящий Орлик).
        private static Sprite[] Slice(string path, string name, int frameWidth, int frameHeight, bool bottomPivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> oldIds = provider.GetSpriteRects()
                .GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int count = texture.width / frameWidth;
            var rects = new List<SpriteRect>();
            for (int i = 0; i < count; i++)
            {
                string frame = name + "_" + i;
                rects.Add(new SpriteRect
                {
                    name = frame,
                    spriteID = oldIds.TryGetValue(frame, out GUID id) ? id : GUID.Generate(),
                    rect = new Rect(i * frameWidth, 0, frameWidth, frameHeight),
                    alignment = bottomPivot ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
                    pivot = bottomPivot ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f)
                });
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
        }
    }
}
