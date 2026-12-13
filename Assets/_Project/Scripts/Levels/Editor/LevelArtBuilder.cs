using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Shal
{
    // Инструмент редактора роли 3: одевает уровни в арт вместо серых заглушек.
    // Меню: Shal → Role 3 → Build Level Art (open scene).
    //
    // Что делает (можно запускать сколько угодно раз — старый арт сначала удаляется):
    // 1. Земля: Grid + Tilemap «Ground», тайлы выбираются по правилам уровня
    //    (аул, тропа, осень → снег, овраг). Разнообразие — хеш от координат клетки:
    //    одна и та же клетка всегда получает один и тот же тайл.
    // 2. Заглушки со стенами и постройками не удаляются (у них коллайдеры и скрипты),
    //    у них только выключается серый спрайт и появляется дочерний «_Art» с картинкой.
    // 3. Декор (кусты, деревья, кострища) — отдельные спрайты без коллайдеров.
    // 4. Снегопад SnowFall, живой огонь FireFlicker, тени под объектами.
    // 5. Мрачная атмосфера: тусклый холодный Global Light 2D и пост-обработка
    //    (Volume: приглушённые цвета, контраст, виньетка) — палитра спрайтов не меняется.
    // Объекты y-сортируются (Renderer2D: Transparency Sort Axis = Y), поэтому
    // у построек точка опоры внизу: Касым за сараем — за сараем, перед ним — перед.
    public static class LevelArtBuilder
    {
        private const string Tiles = "Assets/_Project/Art/Tilesets/Tiles/";
        private const string Items = "Assets/_Project/Art/Items/";
        private const string Animals = "Assets/_Project/Art/Animals/";
        private const string GloomProfile = "Assets/_Project/Scenes/Profiles/VP_Gloom.asset";
        private const string ArtRootName = "LevelArt";
        private const string DressName = "_Art";
        private const string ShadowName = "_Shadow";
        private static readonly Color ShadowColor = new Color(0.106f, 0.086f, 0.129f, 0.4f); // цвет контура палитры, полупрозрачный

        // ---------- меню ----------

        [MenuItem("Shal/Role 3/Build Level Art (open scene)")]
        public static void BuildOpenScene()
        {
            string scene = EditorSceneManager.GetActiveScene().name;
            switch (scene)
            {
                case "SCN_L1_Aul": BuildL1(); break;
                case "SCN_L2_Mazar": BuildL2(); break;
                case "SCN_L3_Revenge": BuildL3(); break;
                default:
                    Debug.LogWarning("LevelArtBuilder: открой SCN_L1_Aul, SCN_L2_Mazar или SCN_L3_Revenge");
                    return;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("LevelArtBuilder: арт собран в " + scene + " — сохрани сцену (Ctrl+S)");
        }

        // Импорт по арт-гайду (PPU 16, Point, без сжатия), нарезка листов TS_ по 16x16
        // и Tile-ассеты для каждого тайла в Art/Tilesets/Tiles.
        [MenuItem("Shal/Role 3/Import Level Art")]
        public static void FixImportSettings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Tilesets", Items, Animals }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileName(path);
                // Только арт этого инструмента: у тумана, заглушки и иконок ITEM_ свои настройки.
                if (!IsOurArt(file))
                {
                    continue;
                }
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; // нужно для режима Tiled
                if (System.IO.Path.GetFileName(path).StartsWith("PROP_"))
                {
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                }
                importer.SetTextureSettings(settings);
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                int frameWidth = FrameWidth(file);
                if (frameWidth > 0)
                {
                    // Лист кадров: TS_ — тайлы 16x16 (опора в центре), анимации животных —
                    // опора в центре как у Body в префабе, накладки построек — внизу по центру.
                    Vector2 pivot = file.StartsWith("PROP_Gate_Swing") ? new Vector2(5f / 56f, 0f)
                                  : file.StartsWith("PROP_") ? new Vector2(0.5f, 0f)
                                  : new Vector2(0.5f, 0.5f);
                    Slice(importer, path, frameWidth, pivot);
                }
                importer.SaveAndReimport();
                if (System.IO.Path.GetFileName(path).StartsWith("TS_"))
                {
                    MakeTiles(path);
                }
            }
            AssetDatabase.SaveAssets();
            ApplyAnimalSprites();
        }

        // B3: настоящие спрайты овцы и волка в префабах роли 2 (только объект Body:
        // спрайт, масштаб 1, белый цвет). Логику, коллайдеры и скрипты не трогаем.
        // Волк краснеет перед рывком через body.color — на белом спрайте это видно.
        private static void ApplyAnimalSprites()
        {
            SetBody("Assets/_Project/Prefabs/Animals/AN_Sheep.prefab", Animals + "AN_Sheep.png");
            SetBody("Assets/_Project/Prefabs/Animals/AN_Wolf.prefab", Animals + "AN_Wolf.png");

            // B12: покадровая анимация. Скрипт ставится на корень префаба, кадры — из листов SPR_.
            AddAnimator<SheepAnimator>("Assets/_Project/Prefabs/Animals/AN_Sheep.prefab", new[]
            {
                ("idle", "SPR_Sheep_Idle"), ("walk", "SPR_Sheep_Walk"), ("graze", "SPR_Sheep_Graze"), ("panic", "SPR_Sheep_Panic"),
                ("lameIdle", "SPR_SheepLame_Idle"), ("lameWalk", "SPR_SheepLame_Walk"),
                ("lameGraze", "SPR_SheepLame_Graze"), ("lamePanic", "SPR_SheepLame_Panic"),
            });
            AddAnimator<WolfAnimator>("Assets/_Project/Prefabs/Animals/AN_Wolf.prefab", new[]
            {
                ("idle", "SPR_Wolf_Idle"), ("run", "SPR_Wolf_Run"), ("crouch", "SPR_Wolf_Crouch"), ("lunge", "SPR_Wolf_Lunge"),
                ("bite", "SPR_Wolf_Bite"), ("hurt", "SPR_Wolf_Hurt"), ("dead", "SPR_Wolf_Dead"),
            });
        }

        private static void AddAnimator<T>(string prefabPath, (string field, string sheet)[] clips) where T : FrameAnimator
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (!root.TryGetComponent(out T animator))
            {
                animator = root.AddComponent<T>();
            }
            var so = new SerializedObject(animator);
            so.FindProperty("body").objectReferenceValue = root.transform.Find("Body").GetComponent<SpriteRenderer>();
            foreach ((string field, string sheet) in clips)
            {
                SetFrames(so.FindProperty(field), Frames(Animals + sheet + ".png"));
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Кадры листа по порядку номеров (_0, _1, …).
        private static Sprite[] Frames(string path)
        {
            var list = new List<Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    list.Add(sprite);
                }
            }
            list.Sort((a, b) => FrameNumber(a.name).CompareTo(FrameNumber(b.name)));
            return list.ToArray();
        }

        private static int FrameNumber(string name) => int.Parse(name.Substring(name.LastIndexOf('_') + 1));

        private static void SetFrames(SerializedProperty list, Sprite[] frames)
        {
            list.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            }
        }

        private static void SetBody(string prefabPath, string spritePath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform body = root.transform.Find("Body");
            if (body != null && body.TryGetComponent(out SpriteRenderer sr))
            {
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                sr.color = Color.white;
                body.localScale = Vector3.one;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Только картинки из gen_art.py. У тумана, заглушек, цифр овцы и иконок ITEM_
        // свои настройки импорта — их трогать нельзя (однажды уже сбили PPU тумана).
        private static bool IsOurArt(string file)
        {
            if (file.Contains("Placeholder") || file.StartsWith("SPR_SheepDigits") || file.StartsWith("SPR_Fog"))
            {
                return false;
            }
            return file.StartsWith("TS_") || file.StartsWith("PROP_") || file.StartsWith("AN_")
                || file.StartsWith("SPR_Shadow_") || file.StartsWith("SPR_Smoke") || file.StartsWith("SPR_Snowflake") || file.StartsWith("SPR_Footprint") || file.StartsWith("SPR_KneeSnow") || file.StartsWith("SPR_WolfPaw")
                || file.StartsWith("SPR_Sheep_") || file.StartsWith("SPR_SheepLame_")
                || file.StartsWith("SPR_Wolf_") || file.StartsWith("SPR_Orlik_");
        }

        // Ширина одного кадра в листе; 0 — картинка одна, резать не нужно.
        private static int FrameWidth(string file)
        {
            if (file.StartsWith("TS_")) return 16;
            if (file.StartsWith("SPR_Sheep_") || file.StartsWith("SPR_SheepLame_")) return 16;
            if (file.StartsWith("SPR_Wolf_")) return 20;
            if (file.StartsWith("SPR_Orlik_")) return 40; // A65: взрослый Орлик, кадр 40×32 (как в OrlikRideBuilder)
            if (file.StartsWith("PROP_House_Door")) return 10;
            if (file.StartsWith("PROP_House_Window") || file.StartsWith("PROP_Barn_Door")) return 16;
            if (file.StartsWith("PROP_Gate_Swing")) return 56;
            if (file.StartsWith("PROP_Tree_Sway")) return 40;
            if (file.StartsWith("PROP_TorchFlame")) return 7;
            if (file.StartsWith("SPR_WolfPaw")) return 6; // A53: два отпечатка лапы 6×6 // A33: пламя головни, 3 кадра 7×13
            return 0;
        }

        private static void Slice(TextureImporter importer, string path, int frameWidth, Vector2 pivot)
        {
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            string baseName = System.IO.Path.GetFileNameWithoutExtension(path);
            var cells = new SpriteMetaData[width / frameWidth];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = new SpriteMetaData
                {
                    name = baseName + "_" + i,
                    rect = new Rect(i * frameWidth, 0, frameWidth, height),
                    alignment = pivot == new Vector2(0.5f, 0.5f) ? (int)SpriteAlignment.Center
                              : pivot == new Vector2(0.5f, 0f) ? (int)SpriteAlignment.BottomCenter
                              : (int)SpriteAlignment.Custom,
                    pivot = pivot,
                };
            }
            importer.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 618 // старый, но рабочий способ нарезки из кода
            importer.spritesheet = cells;
#pragma warning restore 618
        }

        private static void MakeTiles(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset is not Sprite sprite)
                {
                    continue;
                }
                string tilePath = Tiles + sprite.name + ".asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, tilePath);
                }
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
            }
        }

        // ---------- уровни ----------

        private static void BuildL1()
        {
            WidenL1();
            Transform map = Begin(out Tilemap ground);
            // A47: аул слева → открытая степь → пастбище у камня (x = 28) → оттепель → снег.
            // Земля портится постепенно: от x = 4 в осенней траве всё больше пятен снега,
            // за камнем — 6 колонок оттепели, дальше сплошной снег.
            Paint(ground, -74, 94, -36, 36, (x, y) =>
            {
                float h = Hash(x, y);
                if (x >= -50 && x < -30 && y >= -12 && y < 12)
                {
                    return T("TS_Aul_0");
                }
                if (x >= -30 && x <= L1StoneX && Mathf.Abs(y + 0.5f - 1.5f * Mathf.Sin(x * 0.25f)) < 1f)
                {
                    return T("TS_Steppe_Autumn_4");
                }
                // Плавный переход: 6 колонок TS_Steppe_Thaw (снега всё больше слева направо,
                // градиент внутри тайла по пикселям — ступенек нет). 2 варианта, чтобы не повторялось.
                int band = x - (L1StoneX + 4);
                if (band >= 6) return Snow(h, x, y);
                if (band >= 0) return T("TS_Steppe_Thaw_" + (band + (h < 0.5f ? 0 : 6)));
                // До оттепели — островки первого снега: шум Перлина даёт пятна, а не отдельные клетки.
                // Ближе к камню порог ниже — островков больше и они крупнее. Край островка — трава из-под снега.
                float start = Mathf.InverseLerp(0f, L1StoneX + 4f, x);
                if (start > 0f)
                {
                    float noise = Mathf.PerlinNoise(x * 0.17f + 31.7f, y * 0.17f + 12.3f);
                    float threshold = Mathf.Lerp(0.82f, 0.5f, start);
                    if (noise > threshold + 0.07f) return Snow(h, x, y);
                    if (noise > threshold) return T("TS_Steppe_Snow_3");
                }
                return Autumn(h, x, y);
            });

            DressTiled("Fence_Top", "TS_Aul_2");
            DressTiled("Fence_Bottom", "TS_Aul_2");
            // A35: боковые стороны забора — вертикальный тайл (столбики и жердь сверху вниз).
            DressFenceSide("Fence_Left");
            DressFenceSide("Fence_Right_N");
            DressFenceSide("Fence_Right_S");
            DressGate("Gate");
            DressProp("Barn", "PROP_Barn");
            DressProp("House", "PROP_House");
            LiveHouse("House");
            LiveBarn("Barn");
            DressProp("Stone_Landmark", "PROP_Stone");
            DressTiled("Snowdrift_Barrier", "TS_Steppe_Snow_4");
            DressProp("Mazar_Far", "PROP_Mazar");
            DressCenter("ITEM_Paint_Pickup", Items + "ITEM_Paint.png");

            var avoid = new List<Rect>
            {
                new Rect(-51, -13, 22, 26),          // аул
                new Rect(-31, -3, 60, 6),            // тропа до камня
                new Rect(L1StoneX - 7, -6, 14, 12),  // пастбище у камня — открытое место для отары
                new Rect(60, -4, 10, 8),             // мазар
            };
            Scatter(map, "PROP_Bush", 40, new Rect(-49, -19, 80, 38), avoid, 101);
            Scatter(map, "PROP_Tree", 8, new Rect(-49, -19, 80, 38), avoid, 102);
            Scatter(map, "PROP_Tree", 10, new Rect(40, -19, 29, 38), avoid, 103);
            AddSnowFall(map);
            AddWeatherGradient(map);
            AddMazarReveal();
            DressCreatures();
            AnimateTrees();
            AddSnowTrail();
            // Поздняя осень, пасмурно: свет тусклый и холодный.
            AddMood(map, 0.72f, new Color(0.86f, 0.84f, 0.93f));
        }

        private static void BuildL2()
        {
            Transform map = Begin(out Tilemap ground);
            Paint(ground, -44, 44, -36, 36, (x, y) =>
            {
                // Пол — все клетки, которые хоть немного заходят под стены мазара
                // (стены от x −5,5 до 5,5 и от y 0 до 8,5), чтобы у стен не было щелей со снегом.
                if (x >= -5 && x <= 4 && y >= 0 && y <= 7)
                {
                    return T("TS_Mazar_1");
                }
                return Snow(Hash(x, y), x, y);
            });
            HideRenderer("Floor");
            foreach (string wall in new[] { "Wall_Top", "Wall_Left", "Wall_Right", "Wall_Bottom_L", "Wall_Bottom_R" })
            {
                DressTiled(wall, "TS_Mazar_0");
            }
            DressProp("Tombstone", "PROP_Tombstone");
            AddForgiveLine();
            // A50: дерево для Орлика — у самого входа в мазар, справа от двери (было далеко, в (9; 11)).
            Transform tieTree = GameObject.Find("Tree")?.transform;
            if (tieTree != null)
            {
                tieTree.position = TieTreePosition;
            }
            DressProp("Tree", "PROP_Tree");
            DressProp("FirePlace", "PROP_FirePit");

            var avoid = new List<Rect> { new Rect(-7, -3, 14, 13) };
            Scatter(map, "PROP_Tree", 7, new Rect(-19, -19, 38, 38), avoid, 201);
            Scatter(map, "PROP_Bush", 10, new Rect(-19, -19, 38, 38), avoid, 202);
            AddSnowFall(map);
            AddTieOrlik(tieTree);
            // Костёр у мазара: раньше после искры огня не было видно.
            // FX_Fire роли 2 загорается сам, когда SparkGame шлёт GameEvents.FireLit у FirePlace.
            GameObject firePlace = GameObject.Find("FirePlace");
            Transform pit = firePlace != null ? firePlace.transform.Find(DressName) : null;
            if (pit != null)
            {
                // Как в L3: огонь на 0,4 выше низа кострища — пламя стоит на поленьях.
                AddFire(map, pit.position + new Vector3(0f, 0.4f, 0f));
            }
            DressFires();
            DressCreatures();
            AnimateTrees();
            AddSnowTrail();
            AddMazarRoof(map);
            // A58: вечер и буран — свет такой же, каким кончился уровень 1 (WeatherGradient: 0,5 и синеватый),
            // дальше DuskLight ведёт его к ночи за 120 с. Погода с первого кадра — буран.
            AddMood(map, L1EndLight, L1EndColor);
            SetDusk(L1EndLight, 0.2f, new Color(0.45f, 0.52f, 0.8f));
            SetStartWeather(WeatherType.NightOrBlizzard);
        }

        // A47: камень (пастбище) уровня 1 после расширения степи.
        private const int L1StoneX = 28;
        private const float L1Widen = 20f; // на столько степь между аулом и камнем стала длиннее

        // A47: степь между аулом и камнем длиннее на 20 юнитов. Всё, что за аулом (камень, сугроб,
        // зоны, туман, катсцена CS_03, мазар), сдвигается вправо; восточная граница — тоже.
        // Сдвиг делается один раз: признак — камень ещё стоит в старом месте (x = 8).
        private static void WidenL1()
        {
            GameObject stone = GameObject.Find("Stone_Landmark");
            if (stone == null || stone.transform.position.x > L1StoneX - 1)
            {
                return;
            }
            foreach (string name in new[] { "Stone_Landmark", "Snowdrift_Barrier", "Mazar_Far", "Zone_Stone", "Zone_Fog",
                         "Trigger_MazarVisible", "CS_03_Weather", "Border_E" })
            {
                GameObject go = GameObject.Find(name);
                if (go != null)
                {
                    go.transform.position += new Vector3(L1Widen, 0f, 0f);
                }
            }
            // Северная и южная границы — длинные полосы по центру карты: удлиняем вправо.
            foreach (string name in new[] { "Border_N", "Border_S" })
            {
                GameObject go = GameObject.Find(name);
                if (go != null)
                {
                    go.transform.position += new Vector3(L1Widen / 2f, 0f, 0f);
                    go.transform.localScale += new Vector3(L1Widen, 0f, 0f);
                }
            }
        }

        // A47: погода портится постепенно от ворот аула (x = −28) до полосы тумана (Zone_Fog).
        private static void AddWeatherGradient(Transform root)
        {
            var go = new GameObject("WeatherGradient", typeof(WeatherGradient));
            go.transform.SetParent(root, false);
            GameObject fogZone = GameObject.Find("Zone_Fog");
            var so = new SerializedObject(go.GetComponent<WeatherGradient>());
            so.FindProperty("fromX").floatValue = -28f;
            so.FindProperty("toX").floatValue = fogZone != null ? fogZone.transform.position.x : 38f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Где стоит дерево для Орлика (A50). Камера CS_05 смотрит сюда же (LevelCutscenesBuilder).
        public static readonly Vector3 TieTreePosition = new Vector3(3.5f, -1.8f, 0f);

        // A50: Касым въезжает в уровень 2 верхом на Орлике (префаб A45, startMounted)
        // и привязывает его к дереву у мазара (HorseTie на дереве, цель OBJ_L2_TieOrlik — первой в списке).
        // A48: мазар виден только в конце пути. Зона Mazar_Reveal (x = 50): камера 2 с показывает мазар,
        // Касым «Переждём там» → цель «Увидеть мазар». Trigger_MazarVisible переезжает к самому мазару
        // и даёт новую последнюю цель «Дойти до мазара» — после неё уровень 2.
        private const float MazarRevealX = 50f;

        // Компонент есть — вернуть его, нет — добавить. (Оператор ?? с компонентами Unity не работает.)
        private static T Need<T>(GameObject go) where T : Component
        {
            T found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        private static void AddMazarReveal()
        {
            GameObject mazar = GameObject.Find("Mazar_Far");
            GameObject reach = GameObject.Find("Trigger_MazarVisible");
            var objectives = Object.FindAnyObjectByType<ObjectiveManager>();
            var follow = GameObject.Find("CM_Follow");
            if (mazar == null || reach == null || objectives == null || follow == null)
            {
                Debug.LogWarning("LevelArtBuilder: для A48 нет Mazar_Far, Trigger_MazarVisible, ObjectiveManager или CM_Follow");
                return;
            }
            Scene scene = mazar.scene;
            Vector3 mazarPos = mazar.transform.position;

            // Силуэт: тёмная копия картинки мазара поверх тумана (туман — порядок 50).
            Transform art = mazar.transform.Find("_Art");
            Transform sil = mazar.transform.Find("_Silhouette");
            if (sil == null)
            {
                sil = new GameObject("_Silhouette").transform;
                sil.SetParent(mazar.transform, false);
            }
            var silRenderer = Need<SpriteRenderer>(sil.gameObject);
            if (art != null)
            {
                sil.localPosition = art.localPosition;
                sil.localScale = art.localScale;
                silRenderer.sprite = art.GetComponent<SpriteRenderer>().sprite;
            }
            silRenderer.sortingOrder = 51;
            silRenderer.color = new Color(0.2f, 0.22f, 0.3f, 0f);

            // Камера на мазар: включается скриптом, CinemachineBrain сам плавно переводит кадр.
            GameObject camObject = GameObject.Find("CM_Mazar");
            if (camObject == null)
            {
                camObject = new GameObject("CM_Mazar");
                SceneManager.MoveGameObjectToScene(camObject, scene);
            }
            camObject.transform.position = new Vector3(mazarPos.x, mazarPos.y, -10f);
            var cam = Need<CinemachineCamera>(camObject);
            cam.Lens = follow.GetComponent<CinemachineCamera>().Lens;
            cam.Priority.Value = 10;
            if (camObject.GetComponent<CinemachinePixelPerfect>() == null)
            {
                camObject.AddComponent<CinemachinePixelPerfect>();
            }

            // Диалог «Переждём там».
            var dialogue = MakeKasymLine("DLG_L1_Mazar", "LOC_Dlg_L1_Mazar");

            // Зона, где мазар показывают.
            GameObject zone = GameObject.Find("Mazar_Reveal");
            if (zone == null)
            {
                zone = new GameObject("Mazar_Reveal");
                SceneManager.MoveGameObjectToScene(zone, scene);
            }
            zone.transform.position = new Vector3(MazarRevealX, 0f, 0f);
            var box = Need<BoxCollider2D>(zone);
            box.isTrigger = true;
            box.size = new Vector2(4f, 40f);
            var reveal = Need<MazarReveal>(zone);
            var so = new SerializedObject(reveal);
            so.FindProperty("objectives").objectReferenceValue = objectives;
            so.FindProperty("objectiveId").stringValue = "OBJ_L1_SeeMazar";
            so.FindProperty("mazarCamera").objectReferenceValue = cam;
            so.FindProperty("line").objectReferenceValue = dialogue;
            so.FindProperty("silhouette").objectReferenceValue = silRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Старая зона «мазар виден» становится «дошёл до мазара»: прямоугольник вокруг мазара.
            reach.transform.position = mazarPos + new Vector3(0f, 1f, 0f);
            var reachBox = reach.GetComponent<BoxCollider2D>();
            reachBox.size = new Vector2(10f, 9f);
            so = new SerializedObject(reach.GetComponent<ObjectiveTrigger>());
            so.FindProperty("objectiveId").stringValue = "OBJ_L1_ReachMazar";
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(objectives);
            SerializedProperty list = so.FindProperty("objectives");
            bool has = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                has |= list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "OBJ_L1_ReachMazar";
            }
            if (!has)
            {
                int last = list.arraySize;
                list.InsertArrayElementAtIndex(last);
                SerializedProperty o = list.GetArrayElementAtIndex(last);
                o.FindPropertyRelative("id").stringValue = "OBJ_L1_ReachMazar";
                o.FindPropertyRelative("textKey").stringValue = "LOC_Obj_L1_ReachMazar";
                o.FindPropertyRelative("source").enumValueIndex = (int)ObjectiveSource.Manual;
                o.FindPropertyRelative("itemId").stringValue = "";
                o.FindPropertyRelative("required").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddTieOrlik(Transform tree)
        {
            GameObject placeholder = GameObject.Find("Orlik_Placeholder"); // старая картинка Орлика у дальнего дерева
            if (placeholder != null)
            {
                Object.DestroyImmediate(placeholder);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Animals/AN_Horse_Orlik.prefab");
            GameObject kasym = GameObject.Find("CH_Kasym");
            var objectives = Object.FindAnyObjectByType<ObjectiveManager>();
            if (tree == null || prefab == null || kasym == null || objectives == null)
            {
                Debug.LogWarning("LevelArtBuilder: для Орлика нет дерева, префаба AN_Horse_Orlik (Build Orlik Ride), Касыма или ObjectiveManager");
                return;
            }

            GameObject horse = GameObject.Find("AN_Horse_Orlik");
            if (horse == null)
            {
                horse = (GameObject)PrefabUtility.InstantiatePrefab(prefab, kasym.scene);
            }
            horse.transform.position = kasym.transform.position;
            var ride = horse.GetComponent<HorseRide>();
            var so = new SerializedObject(ride);
            so.FindProperty("startMounted").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var tie = tree.GetComponent<HorseTie>();
            if (tie == null)
            {
                tie = tree.gameObject.AddComponent<HorseTie>();
            }
            so = new SerializedObject(tie);
            so.FindProperty("promptKey").stringValue = "LOC_Act_Tie";
            so.FindProperty("horse").objectReferenceValue = ride;
            so.FindProperty("objectives").objectReferenceValue = objectives;
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(objectives);
            SerializedProperty list = so.FindProperty("objectives");
            bool has = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                has |= list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "OBJ_L2_TieOrlik";
            }
            if (!has)
            {
                list.InsertArrayElementAtIndex(0);
                SerializedProperty o = list.GetArrayElementAtIndex(0);
                o.FindPropertyRelative("id").stringValue = "OBJ_L2_TieOrlik";
                o.FindPropertyRelative("textKey").stringValue = "LOC_Obj_L2_TieOrlik";
                o.FindPropertyRelative("source").enumValueIndex = (int)ObjectiveSource.Manual;
                o.FindPropertyRelative("itemId").stringValue = "";
                o.FindPropertyRelative("required").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildL3()
        {
            Transform map = Begin(out Tilemap ground);
            Paint(ground, -84, 84, -36, 36, (x, y) =>
            {
                if (x >= -45 && x < -35 && y >= 13 && y < 17)
                {
                    return T("TS_Steppe_Snow_10"); // холм волчицы — глубокий снег
                }
                if (x > 54 && x < 60)
                {
                    return T("TS_Steppe_Snow_6"); // дно оврага
                }
                return Snow(Hash(x, y), x, y);
            });
            // Берега оврага: тайл «край» повёрнут так, чтобы снег был снаружи.
            for (int y = -36; y < 36; y++)
            {
                SetRotated(ground, new Vector3Int(54, y, 0), T("TS_Steppe_Snow_5"), 90f);
                SetRotated(ground, new Vector3Int(60, y, 0), T("TS_Steppe_Snow_5"), -90f);
            }
            HideRenderer("Hill_SheWolf");
            HideRenderer("Ravine");
            DressTiled("Snowdrift_Barrier", "TS_Steppe_Snow_4");

            foreach (FireSource fire in Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None))
            {
                Vector3 p = fire.transform.position;
                Decor(map, "PROP_FirePit", new Vector3(p.x, p.y - 0.4f, 0f), -2);
            }
            var avoid = new List<Rect> { new Rect(52, -21, 10, 42), new Rect(43, -21, 4, 42),
                new Rect(-60, -6, 12, 13),                                      // A53: мазар, дерево, отара на старте
                new Rect(L3Jeep.x - 4, L3Jeep.y - 3, 8, 6),                     // A54: джип
                new Rect(-46, 11, 12, 8) };                                     // холм волчицы (CS_06)
            AddL3Start(map);
            AddJeep(map);
            Scatter(map, "PROP_Tree", 18, new Rect(-59, -19, 110, 38), avoid, 301);
            Scatter(map, "PROP_Bush", 14, new Rect(-59, -19, 110, 38), avoid, 302);
            AddSnowFall(map);
            DressFires();
            DressCreatures();
            AnimateTrees();
            AddSnowTrail();
            // A58: утро после бурана — светло, чуть тёплый свет; снег почти кончился, ветер остался
            // (погода уровня FogOrWind: холод растёт, костры нужны). Снег по колено — сугробы у ног.
            AddMood(map, 0.9f, new Color(1f, 0.95f, 0.88f));
            SetStartWeather(WeatherType.FogOrWind);
            AddMorningSnow();
            AddWolfAmbush();
            PutObjectiveFirst("OBJ_L3_Ravine"); // A53: на экране сразу «Доведи отару домой»
        }

        // ---------- A53, A54: начало уровня 3 у мазара, брошенный джип, засада волков ----------

        private static readonly Vector2 L3Mazar = new Vector2(-55f, 0.8f);      // Касым (−55; 0) стоит в дверях
        private static readonly Vector2 L3TieTree = new Vector2(-53.75f, -1.44f); // здесь был привязан Орлик (верёвка CS_06)
        private static readonly Vector2 L3Hill = new Vector2(-40f, 14f);        // холм волчицы
        private static readonly Vector2 L3Jeep = new Vector2(-36f, -2f);        // брошенный джип у дороги
        private const float L3AmbushX = -28f;                                   // дальше — нападают волки

        // Цепочка следов «откуда → куда»: отпечаток каждые step юнитов, левый-правый по очереди.
        // Картинки не поворачиваем (пиксели остались бы ровными), только чередуем кадры.
        private static void Tracks(Transform root, string name, Sprite[] prints, Vector2 from, Vector2 to, float step)
        {
            var parent = new GameObject(name).transform;
            parent.SetParent(root, false);
            Vector2 line = to - from;
            Vector2 side = new Vector2(-line.y, line.x).normalized * 0.12f;
            int count = Mathf.FloorToInt(line.magnitude / step);
            for (int i = 1; i < count; i++)
            {
                Vector2 p = from + line * (i / (float)count) + (i % 2 == 0 ? side : -side);
                var go = new GameObject("Print", typeof(SpriteRenderer));
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = prints[i % prints.Length];
                sr.sortingOrder = -3; // на земле, под предметами
            }
        }

        // Предмет, сквозь который нельзя пройти: коллайдер только у основания (как у построек).
        // Капсула, а не прямоугольник: о скруглённые края овцы соскальзывают и обходят предмет,
        // а не застревают в углу (A59 — овцы идут за Касымом напрямую).
        private static void SolidDecor(Transform root, string propName, Vector2 position, Vector2 baseSize)
        {
            Decor(root, propName, position);
            Transform prop = root.Find("Decor").GetChild(root.Find("Decor").childCount - 1);
            var capsule = prop.gameObject.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Horizontal;
            capsule.size = baseSize;
            capsule.offset = new Vector2(0f, baseSize.y / 2f);
        }

        // A53: уровень начинается у мазара — Касым вышел из дверей; рядом дерево, где был привязан Орлик,
        // от дерева к холму волчицы — волчьи следы (SPR_WolfPaw, PixelLab).
        private static void AddL3Start(Transform map)
        {
            SolidDecor(map, "PROP_Mazar", L3Mazar, new Vector2(5f, 2.4f));
            Decor(map, "PROP_Tree", L3TieTree);
            Sprite[] paws = AssetDatabase.LoadAllAssetsAtPath(Items + "SPR_WolfPaw.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            Tracks(map, "WolfTracks", paws, L3TieTree + new Vector2(0.6f, 0f), L3Hill, 0.45f);
        }

        // A54: брошенный джип охотников (открытая дверь); подошёл — Касым вспоминает про волчат.
        private static void AddJeep(Transform map)
        {
            // Без коллайдера, как деревья и кусты: овцы идут за Касымом напрямую и застревали бы у джипа.
            Decor(map, "PROP_Jeep_Abandoned", L3Jeep);
            // От открытой двери к холму ушли охотники — следы сапог (тот же отпечаток, что у Касыма).
            var boot = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/SPR_Footprint.png");
            Tracks(map, "HunterTracks", new[] { boot }, L3Jeep + new Vector2(0.2f, 0.3f), L3Hill, 0.5f);
            var zone = new GameObject("Zone_Jeep", typeof(BoxCollider2D), typeof(DialogueZone));
            zone.transform.SetParent(map, false);
            zone.transform.position = L3Jeep + new Vector2(0f, 0.5f);
            var box = zone.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(7f, 6f);
            var so = new SerializedObject(zone.GetComponent<DialogueZone>());
            so.FindProperty("dialogue").objectReferenceValue = MakeKasymLine("DLG_L3_Jeep", "LOC_Dlg_L3_Jeep_1", "LOC_Dlg_L3_Jeep_2");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A53: сначала спокойно — стая ждёт в засаде, охота начинается, когда Касым прошёл x = −28.
        private static void AddWolfAmbush()
        {
            var pack = Object.FindAnyObjectByType<WolfPack>();
            if (pack == null)
            {
                return;
            }
            var so = new SerializedObject(pack);
            so.FindProperty("startHunting").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (WolfAI wolf in pack.GetComponentsInChildren<WolfAI>(true))
            {
                var wolfSo = new SerializedObject(wolf);
                wolfSo.FindProperty("startLurking").boolValue = true; // стоит в засаде, пока стая не позовёт
                wolfSo.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform root = GameObject.Find("Map").transform.Find(ArtRootName);
            var zone = new GameObject("Zone_WolfAmbush", typeof(BoxCollider2D), typeof(WolfAmbush));
            zone.transform.SetParent(root, false);
            zone.transform.position = new Vector3(L3AmbushX, 0f, 0f);
            var box = zone.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2f, 40f);
            so = new SerializedObject(zone.GetComponent<WolfAmbush>());
            so.FindProperty("pack").objectReferenceValue = pack;
            // A63: «Волки! Головню из костра!» — подсказка, что делать.
            so.FindProperty("line").objectReferenceValue = MakeKasymLine("DLG_L3_Wolves", "LOC_Dlg_L3_Wolves");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Цель с этим id — первой в списке (на экране показывается первая невыполненная).
        private static void PutObjectiveFirst(string id)
        {
            var objectives = Object.FindAnyObjectByType<ObjectiveManager>();
            if (objectives == null)
            {
                return;
            }
            var so = new SerializedObject(objectives);
            SerializedProperty list = so.FindProperty("objectives");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id)
                {
                    list.MoveArrayElement(i, 0);
                    break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- правила выбора тайла ----------

        private static TileBase Autumn(float h, int x, int y)
        {
            if (h < 0.03f) return T("TS_Steppe_Autumn_5");                         // камешки
            if (h < 0.07f) return T("TS_Steppe_Autumn_6");                         // сухой куст
            if (h < 0.15f) return T("TS_Steppe_Autumn_7");                         // ковыль
            return T("TS_Steppe_Autumn_" + (int)(h * 100 % 3));
        }

        private static TileBase Snow(float h, int x, int y)
        {
            if (h < 0.04f) return T("TS_Steppe_Snow_3");                           // трава из-под снега
            if (h < 0.055f) return T("TS_Steppe_Snow_7");                          // следы
            return T("TS_Steppe_Snow_" + (int)(h * 100 % 3));
        }

        // Псевдослучайное число 0..1 от координат: без Random, всегда одинаковое.
        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // ---------- помощники ----------

        private static Transform Begin(out Tilemap ground)
        {
            Transform map = GameObject.Find("Map").transform;
            Transform old = map.Find(ArtRootName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }
            // Арт и тени прошлой сборки — по всей сцене (тени есть и у овец, волков, Касыма).
            foreach (GameObject sceneRoot in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (Transform t in sceneRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && (t.name == DressName || t.name == ShadowName))
                    {
                        Object.DestroyImmediate(t.gameObject);
                    }
                }
            }
            // Старые серые плиты земли больше не нужны.
            foreach (string name in new[] { "Ground", "Ground_Autumn", "Ground_Snow" })
            {
                Transform g = map.Find(name);
                if (g != null)
                {
                    Object.DestroyImmediate(g.gameObject);
                }
            }

            var root = new GameObject(ArtRootName, typeof(Grid));
            root.transform.SetParent(map, false);
            var groundGo = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            groundGo.transform.SetParent(root.transform, false);
            groundGo.GetComponent<TilemapRenderer>().sortingOrder = -10;
            ground = groundGo.GetComponent<Tilemap>();
            var decor = new GameObject("Decor");
            decor.transform.SetParent(root.transform, false);
            return root.transform;
        }

        // Область покраски = граница карты (Borders) + запас на полэкрана камеры
        // (на телефоне 2400x1080 камера видит ≈ 19 юнитов вбок и ≈ 6 вверх).
        // Дальше камера не заглядывает, лишние тайлы только раздувают сцену.
        private static void Paint(Tilemap map, int x0, int x1, int y0, int y1, System.Func<int, int, TileBase> pick)
        {
            var positions = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    positions.Add(new Vector3Int(x, y, 0));
                    tiles.Add(pick(x, y));
                }
            }
            map.SetTiles(positions.ToArray(), tiles.ToArray()); // одним вызовом — быстро
        }

        private static void SetRotated(Tilemap map, Vector3Int cell, TileBase tile, float angle)
        {
            map.SetTile(cell, tile);
            map.SetTransformMatrix(cell, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle)));
        }

        private static TileBase T(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(Tiles + name + ".asset");
            if (tile == null)
            {
                Debug.LogError("LevelArtBuilder: нет тайла " + name);
            }
            return tile;
        }

        private static Sprite Prop(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Items + name + ".png");

        private static Sprite TileSprite(string name) => ((Tile)T(name)).sprite;

        private static void HideRenderer(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            if (go != null && go.TryGetComponent(out SpriteRenderer sr))
            {
                sr.enabled = false;
            }
        }

        // Ребёнок «_Art» с обратным масштабом: картинка в пикселях 1:1,
        // а коллайдер и скрипты заглушки остаются как были.
        private static SpriteRenderer Dress(string objectName, Sprite sprite)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null)
            {
                Debug.LogWarning("LevelArtBuilder: нет объекта " + objectName);
                return null;
            }
            var placeholder = go.GetComponent<SpriteRenderer>();
            int order = placeholder != null ? placeholder.sortingOrder : 0;
            if (placeholder != null)
            {
                placeholder.enabled = false;
            }
            Vector3 s = go.transform.localScale;
            var art = new GameObject(DressName, typeof(SpriteRenderer));
            art.transform.SetParent(go.transform, false);
            art.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
            var sr = art.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order > 0 ? 0 : order; // стены и постройки — в общей y-сортировке
            return sr;
        }

        private static void DressTiled(string objectName, string tileName)
        {
            SpriteRenderer sr = Dress(objectName, TileSprite(tileName));
            if (sr == null)
            {
                return;
            }
            Vector3 s = sr.transform.parent.localScale;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(s.x, s.y);
            sr.transform.localPosition = Vector3.zero;
        }

        // A35: боковая сторона забора. Заглушка узкая (0,5 ю), а столбики нарисованы в середине
        // тайла 16x16 — поэтому картинку растягиваем на полный тайл в ширину, иначе виден только край.
        private static void DressFenceSide(string objectName)
        {
            DressTiled(objectName, "TS_Aul_6");
            Transform art = GameObject.Find(objectName)?.transform.Find(DressName);
            if (art != null && art.TryGetComponent(out SpriteRenderer sr))
            {
                Vector3 s = art.parent.localScale;
                sr.size = new Vector2(1f, s.y);
            }
        }

        private static void DressProp(string objectName, string propName)
        {
            SpriteRenderer sr = Dress(objectName, Prop(propName));
            if (sr != null)
            {
                sr.transform.localPosition = new Vector3(0f, -0.5f, 0f); // низ картинки = низ заглушки
                AddShadow(sr.transform, sr.sprite, Vector3.zero);
            }
        }

        private static void DressCenter(string objectName, string spritePath)
        {
            SpriteRenderer sr = Dress(objectName, AssetDatabase.LoadAssetAtPath<Sprite>(spritePath));
            if (sr != null)
            {
                sr.sortingOrder = 1;
            }
        }

        private static void Decor(Transform root, string propName, Vector3 position, int order = 0)
        {
            var go = new GameObject(propName, typeof(SpriteRenderer));
            go.transform.SetParent(root.Find("Decor"), false);
            go.transform.position = position;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = Prop(propName);
            sr.sortingOrder = order;
            if (order == 0)
            {
                AddShadow(go.transform, sr.sprite, Vector3.zero);
            }
        }

        // Раскидать декор в области, обходя важные места. Random с seed — результат одинаковый.
        private static void Scatter(Transform root, string propName, int count, Rect area, List<Rect> avoid, int seed)
        {
            var random = new System.Random(seed);
            int placed = 0;
            for (int tries = 0; placed < count && tries < count * 20; tries++)
            {
                var p = new Vector2(area.x + (float)random.NextDouble() * area.width,
                                    area.y + (float)random.NextDouble() * area.height);
                bool blocked = false;
                foreach (Rect r in avoid)
                {
                    if (r.Contains(p))
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked)
                {
                    // целые пиксели: позиция кратна 1/16 юнита
                    Decor(root, propName, new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0f));
                    placed++;
                }
            }
        }

        // ---------- тени, огонь, животные, настроение ----------

        // Тень — тёмный полупрозрачный овал у основания: объект «стоит» на земле.
        // Размер по ширине картинки: S до 20 px, M до 40 px, L больше.
        private static void AddShadow(Transform parent, Sprite sprite, Vector3 localPosition)
        {
            float width = sprite != null ? sprite.rect.width : 16f;
            AddShadow(parent, width <= 20f ? "S" : width <= 40f ? "M" : "L", localPosition);
        }

        private static void AddShadow(Transform parent, string size, Vector3 localPosition)
        {
            var go = new GameObject(ShadowName, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            Vector3 s = parent.lossyScale;
            go.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
            go.transform.localPosition = localPosition;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/SPR_Shadow_" + size + ".png");
            sr.color = ShadowColor;
            sr.sortingOrder = -5; // над землёй (−10), под всеми объектами (0)
        }

        // Заглушка без коллайдера (Орлик): картинка по центру + тень у ног.
        private static void DressCenterArt(string objectName, Sprite sprite, string shadow)
        {
            SpriteRenderer sr = Dress(objectName, sprite);
            if (sr != null)
            {
                sr.sortingOrder = 0;
                AddShadow(sr.transform, shadow, new Vector3(0f, -sprite.rect.height / 32f + 0.1f, 0f));
            }
        }

        // Овцы, хромая овца, волки, Касым: тени у ног. Хромой овце — свой спрайт (с повязкой).
        private static void DressCreatures()
        {
            Sprite lame = AssetDatabase.LoadAssetAtPath<Sprite>(Animals + "AN_Sheep_Lame.png");
            foreach (SheepAgent sheep in Object.FindObjectsByType<SheepAgent>(FindObjectsSortMode.None))
            {
                AddShadow(sheep.transform, "S", new Vector3(0f, -0.33f, 0f));
                if (sheep.IsLame && sheep.transform.Find("Body") is Transform body
                    && body.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.sprite = lame;
                    EditorUtility.SetDirty(sr);
                }
            }
            foreach (WolfAI wolf in Object.FindObjectsByType<WolfAI>(FindObjectsSortMode.None))
            {
                AddShadow(wolf.transform, "M", new Vector3(0f, -0.33f, 0f));
            }
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                AddShadow(player.transform, "S", new Vector3(0f, 0.03f, 0f)); // опора спрайта Касыма — у ног
            }
        }

        // Костёр роли 2 (FX_Fire) в сцене уровня. Брать головню тут не нужно.
        private static void AddFire(Transform root, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/VFX/FX_Fire.prefab");
            var fire = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene);
            fire.transform.SetParent(root, false);
            fire.transform.position = position;
            var so = new SerializedObject(fire.GetComponent<FireSource>());
            so.FindProperty("startLit").boolValue = false;
            so.FindProperty("giveBrand").boolValue = false;
            so.FindProperty("catchRadius").floatValue = 1.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Оранжевый квадрат-заглушка → пламя из 2 кадров (FireFlicker) + дрожащий свет.
        private static void DressFires()
        {
            Sprite[] frames =
            {
                Prop("PROP_Flame_0"),
                Prop("PROP_Flame_1"),
            };
            foreach (FireSource fire in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform lit = fire.transform.Find("Lit");
                if (lit == null || !lit.TryGetComponent(out SpriteRenderer flame))
                {
                    continue;
                }
                flame.sprite = frames[0];
                flame.color = Color.white;
                flame.sortingOrder = 0;
                lit.localScale = Vector3.one;
                lit.localPosition = new Vector3(0f, 0.3f, 0f);
                if (lit.TryGetComponent(out Light2D glow))
                {
                    glow.pointLightOuterRadius = 4.5f; // ночью круг тепла и света виден издалека
                    glow.intensity = 1.2f;
                    EditorUtility.SetDirty(glow);
                }
                if (!fire.TryGetComponent(out FireFlicker flicker))
                {
                    flicker = fire.gameObject.AddComponent<FireFlicker>();
                }
                var so = new SerializedObject(flicker);
                so.FindProperty("flame").objectReferenceValue = flame;
                SerializedProperty list = so.FindProperty("frames");
                list.arraySize = frames.Length;
                for (int i = 0; i < frames.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(flame);
                EditorUtility.SetDirty(lit);
            }
        }

        // Свет и пост-обработка. Global Light 2D задаёт общую яркость и оттенок,
        // Volume (VP_Gloom) — приглушённые цвета, контраст, виньетку, свечение огня.
        private static void AddMood(Transform root, float intensity, Color color)
        {
            Light2D global = null;
            foreach (Light2D l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (l.lightType == Light2D.LightType.Global)
                {
                    global = l;
                }
            }
            if (global == null)
            {
                var go = new GameObject("GlobalLight2D", typeof(Light2D));
                go.transform.SetParent(root, false);
                global = go.GetComponent<Light2D>();
                global.lightType = Light2D.LightType.Global;
            }
            global.intensity = intensity;
            global.color = color;
            EditorUtility.SetDirty(global);

            var mood = new GameObject("Mood", typeof(Volume), typeof(LevelMood));
            mood.transform.SetParent(root, false);
            var volume = mood.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = GloomProfileAsset();
        }

        // A58: каким светом кончается уровень 1 (как в WeatherGradient) — с него начинается уровень 2.
        private const float L1EndLight = 0.5f;
        private static readonly Color L1EndColor = new Color(0.72f, 0.76f, 0.9f);

        private static void SetStartWeather(WeatherType weather)
        {
            var level = Object.FindAnyObjectByType<LevelController>();
            if (level == null)
            {
                return;
            }
            var so = new SerializedObject(level);
            so.FindProperty("startWeather").enumValueIndex = (int)weather;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A58, уровень 3: снегопад слабый (SnowAmount) и сугробы по колено (KneeSnow).
        private static void AddMorningSnow()
        {
            var snow = Object.FindAnyObjectByType<SnowFall>();
            if (snow != null && snow.GetComponent<SnowAmount>() == null)
            {
                snow.gameObject.AddComponent<SnowAmount>();
            }
            Transform root = GameObject.Find("Map").transform.Find(ArtRootName);
            var go = new GameObject("KneeSnow", typeof(KneeSnow));
            go.transform.SetParent(root, false);
            var so = new SerializedObject(go.GetComponent<KneeSnow>());
            so.FindProperty("mound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Items/SPR_KneeSnow.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A51: реплика Касыма у надгробия «Простите, аруахи…» — диалог DLG_L2_Forgive для ForgiveTombstone.
        private static void AddForgiveLine()
        {
            var tomb = Object.FindAnyObjectByType<ForgiveTombstone>();
            if (tomb == null)
            {
                Debug.LogWarning("LevelArtBuilder: нет ForgiveTombstone в сцене");
                return;
            }
            var dialogue = MakeKasymLine("DLG_L2_Forgive", "LOC_Dlg_L2_Forgive");
            var so = new SerializedObject(tomb);
            so.FindProperty("line").objectReferenceValue = dialogue;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Диалог из реплик Касыма (Data/Dialogue/<id>.asset). Есть — обновляет, нет — создаёт.
        private static DialogueData MakeKasymLine(string id, params string[] textKeys)
        {
            string path = "Assets/_Project/Data/Dialogue/" + id + ".asset";
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (dialogue == null)
            {
                dialogue = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(dialogue, path);
            }
            var so = new SerializedObject(dialogue);
            so.FindProperty("id").stringValue = id;
            SerializedProperty lines = so.FindProperty("lines");
            var kasym = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>("Assets/_Project/Data/Dialogue/Speakers/CH_Kasym.asset");
            lines.arraySize = textKeys.Length;
            for (int i = 0; i < textKeys.Length; i++)
            {
                lines.GetArrayElementAtIndex(i).FindPropertyRelative("speaker").objectReferenceValue = kasym;
                lines.GetArrayElementAtIndex(i).FindPropertyRelative("textKey").stringValue = textKeys[i];
            }
            so.FindProperty("choiceKeys").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dialogue);
            AssetDatabase.SaveAssets();
            return dialogue;
        }

        private static void SetDusk(float day, float night, Color nightColor)
        {
            DuskLight dusk = Object.FindAnyObjectByType<DuskLight>();
            if (dusk == null)
            {
                return;
            }
            var so = new SerializedObject(dusk);
            so.FindProperty("dayIntensity").floatValue = day;
            so.FindProperty("nightIntensity").floatValue = night;
            so.FindProperty("nightColor").colorValue = nightColor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Профиль один на все уровни: Scenes/Profiles/VP_Gloom.asset.
        private static VolumeProfile GloomProfileAsset()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GloomProfile);
            if (profile != null)
            {
                return profile;
            }
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(GloomProfile));
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, GloomProfile);

            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(-0.15f);
            color.contrast.Override(18f);      // глубже тени
            color.saturation.Override(-28f);   // выцветшие, «холодные» цвета
            color.colorFilter.Override(new Color(0.93f, 0.96f, 1f));

            var split = profile.Add<SplitToning>();
            split.shadows.Override(new Color(0.35f, 0.42f, 0.6f));     // тени в синеву
            split.highlights.Override(new Color(0.62f, 0.56f, 0.48f)); // блики чуть тёплые
            split.balance.Override(-15f);

            var vignette = profile.Add<Vignette>();
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.45f);

            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.95f);   // светится только огонь
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.6f);

            foreach (VolumeComponent c in profile.components)
            {
                AssetDatabase.AddObjectToAsset(c, profile); // эффекты хранятся внутри файла профиля
            }
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------- оживление построек (B12) ----------

        // Ворота: картинка — кадр 0 листа PROP_Gate_Swing (опора у петли), ObjectiveGate
        // по выполнении цели листает кадры и ворота распахиваются, а не пропадают.
        private static void DressGate(string objectName)
        {
            Sprite[] frames = Frames(Items + "PROP_Gate_Swing.png");
            SpriteRenderer sr = Dress(objectName, frames[0]);
            if (sr == null)
            {
                return;
            }
            sr.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            AddShadow(sr.transform, "S", Vector3.zero);
            ObjectiveGate gate = sr.GetComponentInParent<ObjectiveGate>();
            if (gate != null)
            {
                var so = new SerializedObject(gate);
                so.FindProperty("swing").objectReferenceValue = sr;
                SetFrames(so.FindProperty("swingFrames"), frames);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Дом: дверь открывается рядом с Касымом, в окне тёплый свет и хлопает ставня, из трубы дым.
        // Координаты накладок — в пикселях картинки PROP_House (48x42, опора внизу по центру).
        private static void LiveHouse(string objectName)
        {
            Transform art = GameObject.Find(objectName)?.transform.Find(DressName);
            if (art == null)
            {
                return;
            }
            art.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>(); // дом с накладками сортируется как одно целое
            Sprite[] door = Frames(Items + "PROP_House_Door.png");
            SpriteRenderer doorSr = Overlay(art, "Door", door[0], new Vector2(9f, 1f));
            var doorAnim = doorSr.gameObject.AddComponent<ProximityDoor>();
            var so = new SerializedObject(doorAnim);
            so.FindProperty("target").objectReferenceValue = doorSr;
            SetFrames(so.FindProperty("frames"), door);
            so.ApplyModifiedPropertiesWithoutUndo();

            Sprite[] window = Frames(Items + "PROP_House_Window.png");
            SpriteRenderer windowSr = Overlay(art, "Window", window[0], new Vector2(-12f, 13f));
            // Свет мигает (0/1), иногда ставня хлопает (2).
            Ambient(windowSr.gameObject, windowSr, new[] { window[0], window[1], window[0], window[1], window[2], window[0] }, 0.2f, 1.5f, 4f);
            var glow = new GameObject("WindowLight", typeof(Light2D));
            glow.transform.SetParent(windowSr.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var light = glow.GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.7f, 0.35f);
            light.intensity = 0.7f;
            light.pointLightOuterRadius = 1.8f;
            light.pointLightInnerRadius = 0.2f;

            // Дым идёт из верха трубы (труба — пиксели 35–40 по x, верх — y 42 от низа).
            AddSmoke(art, new Vector3(13.5f / 16f, 42f / 16f, 0f));
        }

        // Сарай: двустворчатая дверь распахивается, внутри темно и сено.
        private static void LiveBarn(string objectName)
        {
            Transform art = GameObject.Find(objectName)?.transform.Find(DressName);
            if (art == null)
            {
                return;
            }
            art.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            Sprite[] door = Frames(Items + "PROP_Barn_Door.png");
            SpriteRenderer doorSr = Overlay(art, "Door", door[0], new Vector2(0f, 1f));
            var doorAnim = doorSr.gameObject.AddComponent<ProximityDoor>();
            var so = new SerializedObject(doorAnim);
            so.FindProperty("target").objectReferenceValue = doorSr;
            SetFrames(so.FindProperty("frames"), door);
            so.FindProperty("radius").floatValue = 3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Накладка поверх постройки: offsetPixels — от опоры постройки (низ по центру) до опоры накладки.
        private static SpriteRenderer Overlay(Transform art, string name, Sprite sprite, Vector2 offsetPixels)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(art, false);
            go.transform.localPosition = offsetPixels / 16f;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 1; // внутри SortingGroup — поверх стены
            return sr;
        }

        // A49: крыша мазара (PROP_Mazar_Roof, PixelLab). Лежит на стенах от x −5,5 до 5,5 и от y 0,5
        // до 8,5 — передняя стена с проёмом двери остаётся видна. Зона-триггер — комната внутри стен:
        // Касым вошёл — MazarRoof прячет крышу.
        private static void AddMazarRoof(Transform map)
        {
            Sprite sprite = Prop("PROP_Mazar_Roof");
            if (sprite == null)
            {
                Debug.LogWarning("LevelArtBuilder: нет PROP_Mazar_Roof — запусти Import Level Art");
                return;
            }
            var zone = new GameObject("MazarRoof", typeof(BoxCollider2D), typeof(MazarRoof));
            zone.transform.SetParent(map, false);
            zone.transform.position = new Vector3(0f, 4f, 0f);
            var box = zone.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(9f, 7f); // внутри стен, как SheepPen

            var art = new GameObject("Roof", typeof(SpriteRenderer));
            art.transform.SetParent(zone.transform, false);
            art.transform.position = new Vector3(0f, 0.5f, 0f); // опора картинки — низ по центру
            var sr = art.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 20; // над всем внутри мазара, но под снегом (50)

            var so = new SerializedObject(zone.GetComponent<MazarRoof>());
            so.FindProperty("roof").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A28: следы Касыма на снегу. Один объект SnowTrail в LevelArt; повторный запуск его заменяет.
        [MenuItem("Shal/Role 3/Add Snow Trail (open scene)")]
        public static void AddSnowTrailMenu()
        {
            AddSnowTrail();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("LevelArtBuilder: следы на снегу добавлены. Сохрани сцену (Ctrl+S)");
        }

        private static void AddSnowTrail()
        {
            Transform root = GameObject.Find("Map")?.transform.Find(ArtRootName);
            Tilemap ground = root != null ? root.Find("Ground")?.GetComponent<Tilemap>() : null;
            if (ground == null)
            {
                Debug.LogWarning("LevelArtBuilder: нет LevelArt/Ground — сначала Build Level Art");
                return;
            }
            Transform old = root.Find("SnowTrail");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }
            var go = new GameObject("SnowTrail", typeof(SnowTrail));
            go.transform.SetParent(root, false);
            var so = new SerializedObject(go.GetComponent<SnowTrail>());
            so.FindProperty("ground").objectReferenceValue = ground;
            so.FindProperty("footprint").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/SPR_Footprint.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A26: деревья качаются на ветру. Можно запускать отдельно на открытой сцене —
        // весь арт уровня заново собирать не нужно. Повторный запуск ничего не дублирует.
        [MenuItem("Shal/Role 3/Animate Trees (open scene)")]
        public static void AnimateTreesMenu()
        {
            int count = AnimateTrees();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("LevelArtBuilder: деревьев на ветру — " + count + ". Сохрани сцену (Ctrl+S)");
        }

        // Каждому дереву — AmbientFrames: качнулось влево и обратно, постояло, снова качнулось.
        // Паузы случайные, поэтому деревья качаются не хором.
        private static int AnimateTrees()
        {
            Sprite[] sway = Frames(Items + "PROP_Tree_Sway.png");
            if (sway.Length == 0)
            {
                Debug.LogWarning("LevelArtBuilder: нет PROP_Tree_Sway — запусти Import Level Art");
                return 0;
            }
            int count = 0;
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr.sprite == null || sr.sprite.name != "PROP_Tree" || sr.GetComponent<AmbientFrames>() != null)
                {
                    continue;
                }
                Ambient(sr.gameObject, sr, sway, 0.2f, 0.3f, 2.5f);
                count++;
            }
            return count;
        }

        private static void Ambient(GameObject go, SpriteRenderer target, Sprite[] frames, float frameTime, float minPause, float maxPause)
        {
            var ambient = go.AddComponent<AmbientFrames>();
            var so = new SerializedObject(ambient);
            so.FindProperty("target").objectReferenceValue = target;
            SetFrames(so.FindProperty("frames"), frames);
            so.FindProperty("frameTime").floatValue = frameTime;
            so.FindProperty("minPause").floatValue = minPause;
            so.FindProperty("maxPause").floatValue = maxPause;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Дым из трубы: серые клубы поднимаются, ветер сносит влево, тают.
        private static void AddSmoke(Transform parent, Vector3 localPosition)
        {
            var go = new GameObject("Smoke", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 4f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.45f);
            main.startColor = new Color(0.55f, 0.55f, 0.6f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 30;
            var emission = ps.emission;
            emission.rateOverTime = 3f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.05f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.35f, -0.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/SPR_Smoke.png"));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            renderer.sortingOrder = 2;
        }

        private static void AddSnowFall(Transform root)
        {
            var go = new GameObject("SnowFall", typeof(ParticleSystem), typeof(SnowFall));
            go.transform.SetParent(root, false);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 7f;
            main.startSpeed = 0f;
            main.startSize = 3f / 16f;                     // снежинка 3x3 px
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 800;

            var emission = ps.emission;
            emission.rateOverTime = 70f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 1f, 1f);         // шире экрана (≈ 20 юнитов)

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.6f, -0.2f); // ветер влево
            velocity.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.4f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.3f;

            var sheetAnimation = ps.textureSheetAnimation;
            sheetAnimation.enabled = true;
            sheetAnimation.mode = ParticleSystemAnimationMode.Sprites;
            sheetAnimation.AddSprite(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/SPR_Snowflake.png"));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            renderer.sortingOrder = 50;                     // поверх всего, кроме UI
        }
    }
}
