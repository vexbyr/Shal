using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace Shal
{
    // B6: собирает пролог целиком. Меню: Shal → Role 3 → Build Prologue (B6). Можно запускать снова.
    //   1) катсцены CS_01_Hunters и CS_02_Family — префабы Prefabs/Cutscenes + Timeline в Timelines
    //      (так же, как катсцены роли 4: реплики и облачка — метками Signals, затемнения — экраном поверх игры);
    //   2) сцену SCN_Prologue: аул из уровня 1, дорога, камера, свет, обе катсцены и PrologueController.
    // Касым, внук и джип в прологе — картинки-актёры внутри катсцен: управлять здесь некем.
    public static class PrologueBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/SCN_Prologue.unity";
        private const string Prefabs = "Assets/_Project/Prefabs/Cutscenes/";
        private const string Timelines = "Assets/_Project/Timelines/";
        private const string DialogueFolder = "Assets/_Project/Data/Dialogue/";
        private const string Items = "Assets/_Project/Art/Items/";
        private const string AulScenePath = "Assets/_Project/Scenes/SCN_L1_Aul.unity";
        private const string Characters = "Assets/_Project/Art/Characters/";
        private const string KasymSheet = Characters + "SPR_Kasym_Idle.png";
        private const string GrandsonFront = Characters + "SPR_NPC_Placeholder_Grandson.png";
        private const string GrandsonBack = Characters + "SPR_NPC_Grandson_Back.png";
        private const string GrandsonWalk = Characters + "SPR_NPC_Grandson_Walk.png"; // A70: 4 кадра 14×20, спиной
        private const string JeepPath = Items + "PROP_Jeep.png";
        private const string CameraRigPath = "Assets/_Project/Prefabs/Characters/CameraRig.prefab";

        // Двор пролога — это аул уровня 1, сдвинутый вправо на 38 юнитов (A67).
        private static readonly Vector3 AulShift = new Vector3(38f, 0f, 0f);

        // Где кто стоит. Камера в (4; 3): видны ворота (x = 8), дверь дома и двор. Касым и внук
        // стоят выше окна диалога (на телефоне оно закрывает всё ниже y ≈ 1,25).
        private static readonly Vector2 CameraSpot = new Vector2(4f, 3f);
        private static readonly Vector2 KasymSpot = new Vector2(6.6f, 1.3f);
        private static readonly Vector2 GrandsonSpot = new Vector2(5.3f, 1.4f);
        private static readonly Vector2 HouseDoor = new Vector2(2.5625f, 6.5625f);
        // Дорога из уровня 1 за воротами: где стоят колёса джипа.
        private static readonly Vector2 JeepStop = new Vector2(11f, -1.0625f);
        private static readonly Vector2 JeepMid = new Vector2(14f, 0f);
        private static readonly Vector2 JeepBend = new Vector2(18f, 1.0625f);
        private static readonly Vector2 JeepFar = new Vector2(23f, 0.75f);

        private static readonly Color Sunset = new Color(0.88f, 0.48f, 0.23f); // закат
        private static readonly Color Night = new Color(0.122f, 0.153f, 0.251f); // #1F2740

        [MenuItem("Shal/Role 3/Build Prologue (B6)")]
        public static void Build()
        {
            ImportJeep();
            BuildHunters();
            BuildFamily();
            AssetDatabase.SaveAssets();
            BuildScene();
            Debug.Log("PrologueBuilder: готово — CS_01_Hunters, CS_02_Family и SCN_Prologue");
        }

        // CS_01 (25 с): джип подъезжает → охотник: где волки? → Касым: туда, волки, но волчат нельзя →
        // охотник машет → джип уезжает.
        private static void BuildHunters()
        {
            var cs = new CutsceneBuild("CS_01_Hunters", 25f);
            cs.Screen((0, Color.black), (1.5, Clear(Color.black)), (25, Clear(Color.black)));
            GameObject kasym = cs.Actor("Kasym", KasymSheet, "Side_0", KasymSpot); // смотрит вправо, на дорогу
            GameObject grandson = cs.Actor("Grandson", GrandsonFront, null, GrandsonSpot);
            cs.Active(kasym, 0, 25);
            cs.Active(grandson, 0, 25);

            // Приезжает справа по дороге и встаёт за воротами, уезжает туда же, развернувшись:
            // это две картинки — «приехал» (смотрит влево) и «уезжает» (смотрит вправо).
            GameObject jeep = cs.Mover("Jeep", JeepPath, flipX: true,
                (0, JeepFar), (1.0, JeepFar), (2.3, JeepBend), (3.7, JeepMid), (5.0, JeepStop), (25, JeepStop));
            cs.Active(jeep, 0, 20.5);
            GameObject leaving = cs.Mover("JeepLeaving", JeepPath, flipX: false,
                (0, JeepStop), (20.5, JeepStop), (21.8, JeepMid), (23.0, JeepBend), (24.5, JeepFar), (25, JeepFar));
            cs.Active(leaving, 20.5, 4.5);
            // Голова охотника в окне джипа (джип смотрит влево — переднее окно слева от центра).
            var hunter = new GameObject("HunterHead");
            hunter.transform.SetParent(jeep.transform.GetChild(0), false);
            hunter.transform.localPosition = new Vector2(-0.35f, 1.35f);

            cs.Call(1.0, cs.Cues.PlaySfx, "SFX_Jeep_Engine");
            cs.Dialogue(6.0, "DLG_CS01_Hunters"); // «где волки?» — «в овраге, волчат не трогайте» — смех
            cs.BubbleOver(hunter.transform, 17.0, BubbleType.Say, "SFX_Beep_Hunter", "ICON_Wave");
            cs.Call(20.5, cs.Cues.PlaySfx, "SFX_Jeep_Engine");
            cs.Save();
        }

        // CS_02 (20 с): внук обижен, отворачивается и уходит в дом → Касым вздыхает →
        // закат, ночь → дальше уровень 1.
        private static void BuildFamily()
        {
            var cs = new CutsceneBuild("CS_02_Family", 20f);
            GameObject kasym = cs.Actor("Kasym", KasymSheet, "Down_0", KasymSpot);
            cs.Active(kasym, 0, 20);
            GameObject front = cs.Actor("GrandsonFront", GrandsonFront, null, GrandsonSpot);
            cs.Active(front, 0, 3.5);
            cs.Dialogue(0.5, "DLG_CS02_Family"); // внук: «зачем сказал?» — Касым: «обещали…»

            // A70: идёт к двери шагами (4 кадра SPR_NPC_Grandson_Walk), а не скользит.
            GameObject back = cs.Walker("GrandsonBack", GrandsonBack, GrandsonWalk, 0.15f,
                (0, GrandsonSpot), (3.5, GrandsonSpot), (7.0, HouseDoor));
            cs.Active(back, 3.5, 3.6); // дошёл до двери — скрылся в доме

            cs.BubbleOver(kasym.transform, 8.5, BubbleType.Think, "SFX_Beep_Kasym_Sad", "ICON_Tear");
            cs.Screen((0, Clear(Sunset)), (11, Clear(Sunset)), (12.5, WithAlpha(Sunset, 0.4f)),
                (14, WithAlpha(Night, 0.75f)), (15.5, Color.black), (20, Color.black));
            // A69: заканчиваем в чёрном — уровень 1 грузится под чёрным экраном и проявляется сам
            // (PrologueController). Раньше экран светлел и на секунду снова был виден двор.
            cs.Save();
        }

        // ---------- сцена ----------

        private static void BuildScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }

            // Камера — та же, что в уровнях (Pixel Perfect, Cinemachine); следить ей не за кем — стоит.
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CameraRigPath));
            rig.transform.position = new Vector3(CameraSpot.x, CameraSpot.y, 0f);

            var light = new GameObject("GlobalLight2D", typeof(Light2D));
            Light2D global = light.GetComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.intensity = 0.95f;
            global.color = new Color(1f, 0.95f, 0.88f); // тёплый осенний вечер

            BuildYard();

            foreach (string id in new[] { "CS_01_Hunters", "CS_02_Family" })
            {
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + id + ".prefab"));
            }
            new GameObject("Prologue", typeof(PrologueController));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Тот же аул, что в уровне 1: землю, дом, сарай, забор, ворота и деревья берём прямо из
        // SCN_L1_Aul (её не меняем и не сохраняем). Поменяли аул — пересоберите пролог.
        private static void BuildYard()
        {
            Scene prologue = SceneManager.GetActiveScene();
            Scene aul = EditorSceneManager.OpenScene(AulScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(prologue);

            Transform source = null;
            foreach (GameObject root in aul.GetRootGameObjects())
            {
                if (root.name == "Map")
                {
                    source = root.transform;
                }
            }

            var map = new GameObject("Map", typeof(Grid));
            CopyGround(source.Find("LevelArt/Ground").GetComponent<Tilemap>(), map.transform);
            foreach (Transform item in source.Find("Aul"))
            {
                CopyPicture(item, map.transform);
            }
            foreach (Transform item in source.Find("LevelArt/Decor"))
            {
                Vector3 p = item.position + AulShift;
                if (p.x > -18f && p.x < 23f && p.y > -10f && p.y < 14f)
                {
                    CopyPicture(item, map.transform);
                }
            }
            EditorSceneManager.CloseScene(aul, true);
        }

        private static void CopyGround(Tilemap source, Transform parent)
        {
            var go = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = -10;
            Tilemap ground = go.GetComponent<Tilemap>();
            int shift = (int)AulShift.x;
            for (int x = -18; x < 24; x++)
            {
                for (int y = -12; y < 15; y++)
                {
                    var from = new Vector3Int(x - shift, y, 0);
                    var to = new Vector3Int(x, y, 0);
                    ground.SetTile(to, source.GetTile(from));
                    ground.SetTransformMatrix(to, source.GetTransformMatrix(from));
                }
            }
        }

        // Копия только «картинки»: коллайдеры и игровые скрипты уровня в прологе не нужны.
        private static void CopyPicture(Transform source, Transform parent)
        {
            GameObject copy = Object.Instantiate(source.gameObject);
            copy.name = source.name;
            copy.transform.position = source.position + AulShift;
            copy.transform.SetParent(parent, true);

            foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(script is Light2D) && !(script is AmbientFrames))
                {
                    Object.DestroyImmediate(script);
                }
            }
            foreach (Collider2D collider in copy.GetComponentsInChildren<Collider2D>(true))
            {
                Object.DestroyImmediate(collider);
            }
            foreach (SpriteRenderer renderer in copy.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!renderer.enabled)
                {
                    Object.DestroyImmediate(renderer); // серые заглушки уровня
                }
            }
        }

        // Джип нарезать не надо: одна картинка, 16 px на юнит, опора внизу по центру (на колёсах).
        private static void ImportJeep()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(JeepPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Color Clear(Color color) => WithAlpha(color, 0f);

        // ---------- сборка одной катсцены ----------
        // Так же, как LevelCutscenesBuilder роли 4 (тот класс закрыт внутри её файла, поэтому здесь своя
        // короткая копия) + Mover: актёр, который едет или идёт по точкам.
        private sealed class CutsceneBuild
        {
            public readonly GameObject Root;
            public readonly CutsceneCues Cues;

            private readonly string id;
            private readonly TimelineAsset timeline;
            private readonly PlayableDirector director;
            private readonly SignalReceiver receiver;
            private readonly SignalTrack signals;
            private readonly List<CutsceneCues.BubbleCue> bubbles = new List<CutsceneCues.BubbleCue>();
            private readonly List<DialogueData> dialogues = new List<DialogueData>();
            private int signalCount;

            public CutsceneBuild(string id, float seconds)
            {
                this.id = id;
                string timelinePath = Timelines + id + ".playable";
                AssetDatabase.DeleteAsset(timelinePath);
                timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                timeline.fixedDuration = seconds;
                AssetDatabase.CreateAsset(timeline, timelinePath);

                Root = new GameObject(id);
                director = Root.AddComponent<PlayableDirector>();
                director.playableAsset = timeline;
                director.playOnAwake = false;
                director.extrapolationMode = DirectorWrapMode.None;

                CutsceneDirector cutscene = Root.AddComponent<CutsceneDirector>();
                var so = new SerializedObject(cutscene);
                so.FindProperty("cutsceneId").stringValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();

                Cues = Root.AddComponent<CutsceneCues>();
                receiver = Root.AddComponent<SignalReceiver>();
                signals = timeline.CreateTrack<SignalTrack>(null, "Signals");
                director.SetGenericBinding(signals, Root);
            }

            public void BubbleOver(Transform who, double time, BubbleType type, string beepId, params string[] icons)
            {
                string cueId = "bubble" + bubbles.Count;
                bubbles.Add(new CutsceneCues.BubbleCue { id = cueId, who = who, type = type, icons = icons, beepId = beepId });
                Call(time, Cues.ShowBubble, cueId);
            }

            // Реплики словами: в момент time открывается окно диалога, Timeline ждёт, пока его не закроют.
            public void Dialogue(double time, string dialogueId)
            {
                var dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(DialogueFolder + dialogueId + ".asset");
                if (dialogue == null)
                {
                    Debug.LogError("Нет диалога " + dialogueId + " в " + DialogueFolder);
                    return;
                }
                dialogues.Add(dialogue);
                Call(time, Cues.ShowDialogue, dialogueId);
            }

            private void SaveDialogues()
            {
                var so = new SerializedObject(Cues);
                SerializedProperty list = so.FindProperty("dialogues");
                list.arraySize = dialogues.Count;
                for (int i = 0; i < dialogues.Count; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = dialogues[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            public void Call(double time, UnityAction<string> method, string argument)
            {
                SignalAsset signal = ScriptableObject.CreateInstance<SignalAsset>();
                signal.name = $"{id}_Signal{signalCount++}";
                AssetDatabase.AddObjectToAsset(signal, timeline);
                SignalEmitter emitter = signals.CreateMarker<SignalEmitter>(time);
                emitter.asset = signal;
                emitter.emitOnce = true;
                var reaction = new UnityEvent();
                UnityEventTools.AddStringPersistentListener(reaction, method, argument);
                receiver.AddReaction(signal, reaction);
            }

            // Экран поверх игры: цвет плавно меняется между ключами (затемнение, закат, ночь).
            public void Screen(params (double time, Color color)[] keys)
            {
                var canvasGo = new GameObject("Screen", typeof(RectTransform));
                canvasGo.transform.SetParent(Root.transform, false);
                Canvas canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 19; // под кнопкой «Пропустить» (20)
                var imageGo = new GameObject("Tint", typeof(RectTransform));
                imageGo.transform.SetParent(canvasGo.transform, false);
                var rect = (RectTransform)imageGo.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                Image image = imageGo.AddComponent<Image>();
                image.color = Clear(keys[0].color);
                image.raycastTarget = false;
                Animator animator = imageGo.AddComponent<Animator>();

                var clip = new AnimationClip { name = id + "_Screen" };
                SetCurve(clip, "", typeof(Image), "m_Color.r", Keys(keys, c => c.r));
                SetCurve(clip, "", typeof(Image), "m_Color.g", Keys(keys, c => c.g));
                SetCurve(clip, "", typeof(Image), "m_Color.b", Keys(keys, c => c.b));
                SetCurve(clip, "", typeof(Image), "m_Color.a", Keys(keys, c => c.a));
                AddClip(clip, "Screen", animator);
            }

            // Актёр — картинка. spriteSuffix: нужный кадр листа по концу имени ("Side_0"); null — первый.
            public GameObject Actor(string name, string path, string spriteSuffix, Vector2 position, bool flipX = false)
            {
                var go = new GameObject(name);
                go.transform.SetParent(Root.transform, false);
                go.transform.localPosition = position;
                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = FindSprite(path, spriteSuffix);
                renderer.flipX = flipX;
                renderer.spriteSortPoint = SpriteSortPoint.Pivot; // кто ниже — тот спереди
                return go;
            }

            // Актёр, который движется по точкам (время, позиция). Animator стоит на «держателе»,
            // а двигается картинка внутри него — так Timeline не путает это с перемещением всего префаба.
            public GameObject Mover(string name, string path, bool flipX, params (double time, Vector2 position)[] keys)
            {
                return Move(name, path, flipX, null, 0f, keys);
            }

            // A70: то же, но пока актёр едет между точками, картинка перебирает кадры ходьбы
            // из листа walkSheet (каждые frameTime с). Стоит — кадр path. Кадры ходьбы — в той же
            // анимации, что и движение, поэтому «Пропустить» и перемотка их не ломают.
            public GameObject Walker(string name, string path, string walkSheet, float frameTime, params (double time, Vector2 position)[] keys)
            {
                return Move(name, path, false, walkSheet, frameTime, keys);
            }

            private GameObject Move(string name, string path, bool flipX, string walkSheet, float frameTime, (double time, Vector2 position)[] keys)
            {
                var holder = new GameObject(name);
                holder.transform.SetParent(Root.transform, false);
                Animator animator = holder.AddComponent<Animator>();
                GameObject body = Actor("Body", path, null, keys[0].position, flipX);
                body.transform.SetParent(holder.transform, false);

                var clip = new AnimationClip { name = id + "_" + name };
                SetCurve(clip, "Body", typeof(Transform), "m_LocalPosition.x", Keys(keys, p => p.x));
                SetCurve(clip, "Body", typeof(Transform), "m_LocalPosition.y", Keys(keys, p => p.y));
                if (walkSheet != null)
                {
                    SetWalkFrames(clip, FindSprite(path, null), WalkFrames(walkSheet), frameTime, keys);
                }
                AddClip(clip, name + "_Move", animator);
                return holder;
            }

            // Объект виден только с start до start + duration.
            public void Active(GameObject target, double start, double duration)
            {
                target.SetActive(false);
                ActivationTrack track = timeline.CreateTrack<ActivationTrack>(null, target.name);
                track.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
                TimelineClip clip = track.CreateDefaultClip();
                clip.start = start;
                clip.duration = duration;
                director.SetGenericBinding(track, target);
            }

            public void Save()
            {
                var so = new SerializedObject(Cues);
                SerializedProperty list = so.FindProperty("cues");
                list.arraySize = bubbles.Count;
                for (int i = 0; i < bubbles.Count; i++)
                {
                    SerializedProperty cue = list.GetArrayElementAtIndex(i);
                    cue.FindPropertyRelative("id").stringValue = bubbles[i].id;
                    cue.FindPropertyRelative("who").objectReferenceValue = bubbles[i].who;
                    cue.FindPropertyRelative("type").enumValueIndex = (int)bubbles[i].type;
                    cue.FindPropertyRelative("beepId").stringValue = bubbles[i].beepId;
                    SerializedProperty icons = cue.FindPropertyRelative("icons");
                    icons.arraySize = bubbles[i].icons.Length;
                    for (int k = 0; k < bubbles[i].icons.Length; k++)
                    {
                        icons.GetArrayElementAtIndex(k).stringValue = bubbles[i].icons[k];
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                SaveDialogues();
                EditorUtility.SetDirty(timeline);
                PrefabUtility.SaveAsPrefabAsset(Root, Prefabs + id + ".prefab");
                Object.DestroyImmediate(Root);
            }

            private void AddClip(AnimationClip clip, string trackName, Animator animator)
            {
                AssetDatabase.AddObjectToAsset(clip, timeline);
                AnimationTrack track = timeline.CreateTrack<AnimationTrack>(null, trackName);
                TimelineClip timelineClip = track.CreateClip(clip);
                timelineClip.start = 0;
                timelineClip.duration = timeline.fixedDuration;
                director.SetGenericBinding(track, animator);
            }

            private static (double, float)[] Keys<T>((double time, T value)[] keys, System.Func<T, float> pick)
            {
                var result = new (double, float)[keys.Length];
                for (int i = 0; i < keys.Length; i++)
                {
                    result[i] = (keys[i].time, pick(keys[i].value));
                }
                return result;
            }

            // Прямые линии между ключами: движение и смена цвета равномерные, без «отскоков».
            private static void SetCurve(AnimationClip clip, string path, System.Type type, string property,
                (double time, float value)[] keys)
            {
                var curve = new AnimationCurve();
                foreach ((double time, float value) in keys)
                {
                    curve.AddKey((float)time, value);
                }
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
            }

            // Кадры листа по порядку номера в имени (_0, _1, …).
            private static Sprite[] WalkFrames(string path)
            {
                var frames = new List<Sprite>();
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Sprite sprite)
                    {
                        frames.Add(sprite);
                    }
                }
                frames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                return frames.ToArray();
            }

            // Между точками, где позиция меняется, — кадры ходьбы по кругу; в остальное время — stand.
            private static void SetWalkFrames(AnimationClip clip, Sprite stand, Sprite[] walk, float frameTime,
                (double time, Vector2 position)[] keys)
            {
                var refs = new List<ObjectReferenceKeyframe>();
                void Put(double time, Sprite sprite)
                {
                    if (refs.Count > 0 && refs[refs.Count - 1].time >= (float)time - 0.0001f)
                    {
                        refs.RemoveAt(refs.Count - 1);
                    }
                    refs.Add(new ObjectReferenceKeyframe { time = (float)time, value = sprite });
                }
                Put(0, stand);
                int frame = 0;
                for (int i = 0; i + 1 < keys.Length && walk.Length > 0; i++)
                {
                    if (keys[i].position == keys[i + 1].position)
                    {
                        continue;
                    }
                    for (double time = keys[i].time; time < keys[i + 1].time - 0.001; time += frameTime)
                    {
                        Put(time, walk[frame++ % walk.Length]);
                    }
                    Put(keys[i + 1].time, stand);
                }
                var binding = EditorCurveBinding.PPtrCurve("Body", typeof(SpriteRenderer), "m_Sprite");
                AnimationUtility.SetObjectReferenceCurve(clip, binding, refs.ToArray());
            }

            private static Sprite FindSprite(string path, string suffix)
            {
                Sprite first = null;
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Sprite sprite)
                    {
                        if (suffix == null || sprite.name.EndsWith(suffix))
                        {
                            return sprite;
                        }
                        first = first ?? sprite;
                    }
                }
                if (first == null)
                {
                    Debug.LogWarning("PrologueBuilder: нет спрайтов в " + path);
                }
                return first;
            }
        }
    }
}
