using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace Shal
{
    // Инструмент редактора роли 4 (задача B7): собирает катсцены уровней 1–2 по таблице «Катсцены» GDD.
    // Меню: Shal → Role 4 → Build cutscenes CS_03, CS_04, CS_05. Можно запускать снова — пересоберёт.
    //
    // Каждая катсцена = префаб Prefabs/Cutscenes/CS_XX + Timeline Timelines/CS_XX.playable.
    // Касым в катсценах настоящий (он и так замирает по CutsceneStart), облачка — над ним.
    // Дорожки Timeline:
    //   Signals    — облачка, погода, «Kneel» (CutsceneCues);
    //   Screen     — полупрозрачный экран поверх игры: серое небо, ночь, затемнение;
    //   Activation — камера на Орлика и глаза волков (CS_05).
    public static class LevelCutscenesBuilder
    {
        private const string Prefabs = "Assets/_Project/Prefabs/Cutscenes/";
        private const string Timelines = "Assets/_Project/Timelines/";
        private const string EyesPath = "Assets/_Project/Art/UI/Cutscenes/SPR_CS_WolfEyes.png";
        private const string UnlitMaterial =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const float CameraSize = 5.625f; // как у CM_Follow в CameraRig: 320×180 при 16 px на юнит

        // Цвета палитры GDD.
        private static readonly Color Gray = new Color(0.435f, 0.525f, 0.627f);  // #6F86A0, снег и лёд
        private static readonly Color Night = new Color(0.122f, 0.153f, 0.251f); // #1F2740, ночь

        [MenuItem("Shal/Role 4/Build cutscenes CS_03, CS_04, CS_05")]
        public static void BuildAll()
        {
            BuildWeather();
            BuildForbidden();
            BuildSleep();
            AssetDatabase.SaveAssets();
            Debug.Log("LevelCutscenesBuilder: готово — CS_03_Weather, CS_04_Forbidden, CS_05_Sleep в " + Prefabs);
        }

        // Уровень 1, после камня (12 с): небо темнеет и сереет → туман и снег → Касым: ICON_ArrowsAll.
        // Ставить в SCN_L1_Aul в точку Zone_Fog (x = 18): полоса-триггер поперёк дороги.
        private static void BuildWeather()
        {
            var cs = new CutsceneBuild("CS_03_Weather", 12f);
            cs.Trigger(Vector2.zero, new Vector2(1.5f, 40f));
            cs.Screen((0, Clear(Gray)), (4, WithAlpha(Gray, 0.35f)), (10.5, WithAlpha(Gray, 0.35f)), (12, Clear(Gray)));
            cs.Call(4.0, cs.Cues.SetWeather, nameof(WeatherType.FogOrWind));
            cs.Bubble(8.0, BubbleType.Say, "SFX_Beep_Kasym", "ICON_ArrowsAll");
            cs.Save();
        }

        // Уровень 2, у входа в мазар (8 с): Касым останавливается → мысль: мазар, луна, постель, крест.
        // Ставить в SCN_L2_Mazar в (0, 0) — триггер сам стоит в дверном проёме (0, −1,5).
        private static void BuildForbidden()
        {
            var cs = new CutsceneBuild("CS_04_Forbidden", 8f);
            cs.Trigger(new Vector2(0f, -1.5f), new Vector2(3f, 1f));
            cs.Bubble(0.5, BubbleType.Think, "SFX_Beep_Kasym_Sad", "ICON_Mazar", "ICON_Moon", "ICON_Bed", "ICON_Cross");
            cs.Save();
        }

        // Уровень 2, конец (15 с): Касым ложится у огня → ночь, буран, камера на Орлика у дерева →
        // глаза в темноте → затемнение. Ставить в SCN_L2_Mazar в (0, 0) и указать в поле endCutscene у LevelController.
        private static void BuildSleep()
        {
            var cs = new CutsceneBuild("CS_05_Sleep", 15f);
            cs.Call(0.3, cs.Cues.KasymAction, "Kneel");
            cs.Call(3.0, cs.Cues.SetWeather, nameof(WeatherType.NightOrBlizzard));
            cs.Screen((0, Clear(Night)), (3, Clear(Night)), (5, WithAlpha(Night, 0.45f)), (12, WithAlpha(Night, 0.45f)),
                (14.5, Color.black), (15, Color.black));

            // Камера едет к Орлику (Orlik_Placeholder в SCN_L2_Mazar стоит в 10,6; 10,2).
            GameObject camera = cs.AddCamera("CM_Orlik", new Vector2(10.6f, 10.2f));
            cs.Active(camera, 3.0, 9.5);

            // Глаза волков вокруг Орлика.
            Sprite eyes = LoadPixelSprite(EyesPath);
            Material unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            var eyesRoot = new GameObject("WolfEyes");
            eyesRoot.transform.SetParent(cs.Root.transform, false);
            AddEyes(eyesRoot.transform, eyes, unlit, new Vector2(8.6f, 11.4f));
            AddEyes(eyesRoot.transform, eyes, unlit, new Vector2(12.8f, 11.8f));
            AddEyes(eyesRoot.transform, eyes, unlit, new Vector2(12.2f, 8.6f));
            cs.Active(eyesRoot, 8.5, 6.5);
            cs.Save();
        }

        // A15: вступления к уровням. Лежат в Resources — LevelIntro сам запускает их при загрузке SCN_L1/L2/L3,
        // в сцены ставить не нужно. Первые 2 с идёт титр главы (ChapterTitle), потом 2 облачка над Касымом.
        [MenuItem("Shal/Role 4/Build level intros CS_Intro_L1-L3")]
        public static void BuildIntros()
        {
            // Уровень 1: «я и отара» → «идём в степь».
            BuildIntro(1, "SFX_Beep_Kasym", new[] { "ICON_Person", "ICON_Sheep" }, new[] { "ICON_Arrow", "ICON_Steppe" });
            // Уровень 2: «буран, ночь» → «отаре нужен огонь».
            BuildIntro(2, "SFX_Beep_Kasym", new[] { "ICON_Blizzard", "ICON_Moon" }, new[] { "ICON_Sheep", "ICON_Fire" });
            // Уровень 3: «волки идут за отарой» → «с огнём — вперёд».
            BuildIntro(3, "SFX_Beep_Kasym_Sad", new[] { "ICON_Wolf", "ICON_Sheep" }, new[] { "ICON_Fire", "ICON_Arrow" });
            AssetDatabase.SaveAssets();
            Debug.Log("LevelCutscenesBuilder: готово — CS_Intro_L1, L2, L3 в " + IntroFolder);
        }

        private const string IntroFolder = "Assets/_Project/Prefabs/Cutscenes/Resources/";

        private static void BuildIntro(int level, string beepId, string[] who, string[] why)
        {
            var cs = new CutsceneBuild("CS_Intro_L" + level, 9.5f, IntroFolder);
            cs.Root.AddComponent<LevelIntro>();
            cs.Bubble(2.3, BubbleType.Think, beepId, who);  // кто и где (мысль)
            cs.Bubble(5.8, BubbleType.Say, beepId, why);    // что делать
            cs.Save();
        }

        private static void AddEyes(Transform parent, Sprite sprite, Material unlit, Vector2 position)
        {
            var go = new GameObject("Eyes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 100;
            if (unlit != null)
            {
                renderer.sharedMaterial = unlit; // светятся в темноте: ночной свет их не гасит
            }
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Color Clear(Color color) => WithAlpha(color, 0f);

        // Пиксельная картинка: без сглаживания и сжатия, 16 px на юнит — как остальной арт.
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

        // ---------- сборка одной катсцены ----------

        private sealed class CutsceneBuild
        {
            public readonly GameObject Root;
            public readonly CutsceneCues Cues;

            private readonly string id;
            private readonly string prefabPath;
            private readonly TimelineAsset timeline;
            private readonly PlayableDirector director;
            private readonly SignalReceiver receiver;
            private readonly SignalTrack signals;
            private readonly List<CutsceneCues.BubbleCue> bubbles = new List<CutsceneCues.BubbleCue>();
            private int signalCount;

            public CutsceneBuild(string id, float seconds, string folder = Prefabs)
            {
                this.id = id;
                prefabPath = folder + id + ".prefab";
                string timelinePath = Timelines + id + ".playable";
                AssetDatabase.DeleteAsset(prefabPath);   // пересборка: старое удаляем
                AssetDatabase.DeleteAsset(timelinePath);

                // Фиксированная длина: катсцена идёт ровно столько секунд, сколько в GDD.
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

            // Облачко над Касымом в момент time.
            public void Bubble(double time, BubbleType type, string beepId, params string[] icons)
            {
                string cueId = "bubble" + bubbles.Count;
                bubbles.Add(new CutsceneCues.BubbleCue { id = cueId, who = null, type = type, icons = icons, beepId = beepId });
                Call(time, Cues.ShowBubble, cueId);
            }

            // Метка на дорожке Signals → метод CutsceneCues со строкой.
            public void Call(double time, UnityAction<string> method, string argument)
            {
                SignalAsset signal = ScriptableObject.CreateInstance<SignalAsset>();
                signal.name = $"{id}_Signal{signalCount++}";
                AssetDatabase.AddObjectToAsset(signal, timeline); // хранится внутри .playable, без лишних файлов

                SignalEmitter emitter = signals.CreateMarker<SignalEmitter>(time);
                emitter.asset = signal;
                emitter.emitOnce = true;

                var reaction = new UnityEvent();
                UnityEventTools.AddStringPersistentListener(reaction, method, argument);
                receiver.AddReaction(signal, reaction);
            }

            // Экран поверх игры, цвет меняется плавно между ключами (время, цвет).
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
                image.color = keys[0].color;
                image.raycastTarget = false;
                Animator animator = imageGo.AddComponent<Animator>();

                var clip = new AnimationClip { name = id + "_Screen" };
                SetCurve(clip, "m_Color.r", keys, c => c.r);
                SetCurve(clip, "m_Color.g", keys, c => c.g);
                SetCurve(clip, "m_Color.b", keys, c => c.b);
                SetCurve(clip, "m_Color.a", keys, c => c.a);
                AssetDatabase.AddObjectToAsset(clip, timeline);

                AnimationTrack track = timeline.CreateTrack<AnimationTrack>(null, "Screen");
                TimelineClip timelineClip = track.CreateClip(clip);
                timelineClip.start = 0;
                timelineClip.duration = timeline.fixedDuration;
                director.SetGenericBinding(track, animator);
            }

            private static void SetCurve(AnimationClip clip, string property, (double time, Color color)[] keys,
                System.Func<Color, float> channel)
            {
                var curve = new AnimationCurve();
                foreach ((double time, Color color) in keys)
                {
                    curve.AddKey((float)time, channel(color));
                }
                // Прямые линии между ключами: цвет меняется равномерно, без «отскоков».
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Image), property), curve);
            }

            // Камера катсцены: пока она включена, Cinemachine плавно (2 с) переезжает к ней.
            public GameObject AddCamera(string name, Vector2 position)
            {
                var go = new GameObject(name);
                go.transform.SetParent(Root.transform, false);
                go.transform.localPosition = new Vector3(position.x, position.y, -10f);
                CinemachineCamera camera = go.AddComponent<CinemachineCamera>();
                camera.Priority.Enabled = true;
                camera.Priority.Value = 10; // выше, чем у CM_Follow
                LensSettings lens = camera.Lens;
                lens.OrthographicSize = CameraSize;
                camera.Lens = lens;
                go.AddComponent<CinemachinePixelPerfect>();
                return go;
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

            // Невидимая зона-триггер: Касым зашёл → катсцена.
            public void Trigger(Vector2 offset, Vector2 size)
            {
                var go = new GameObject("Trigger");
                go.transform.SetParent(Root.transform, false);
                go.transform.localPosition = offset;
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = size;
                CutsceneTrigger trigger = go.AddComponent<CutsceneTrigger>();
                var so = new SerializedObject(trigger);
                so.FindProperty("cutscene").objectReferenceValue = Root.GetComponent<CutsceneDirector>();
                so.ApplyModifiedPropertiesWithoutUndo();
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
                    cue.FindPropertyRelative("who").objectReferenceValue = null;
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

                EditorUtility.SetDirty(timeline);
                PrefabUtility.SaveAsPrefabAsset(Root, prefabPath);
                Object.DestroyImmediate(Root);
            }
        }
    }
}
