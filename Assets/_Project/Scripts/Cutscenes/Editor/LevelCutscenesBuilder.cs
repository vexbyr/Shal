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
    //   Activation — подпись «Касым уснул…» (CS_05, A52).
    public static class LevelCutscenesBuilder
    {
        private const string Prefabs = "Assets/_Project/Prefabs/Cutscenes/";
        private const string Timelines = "Assets/_Project/Timelines/";
        private const string DialogueFolder = "Assets/_Project/Data/Dialogue/";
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

        // Уровень 1, после камня (12 с): небо темнеет и сереет → туман и снег → Касым: «надо собрать отару».
        // Ставить в SCN_L1_Aul в точку Zone_Fog (x = 18): полоса-триггер поперёк дороги.
        private static void BuildWeather()
        {
            var cs = new CutsceneBuild("CS_03_Weather", 12f);
            cs.Trigger(Vector2.zero, new Vector2(1.5f, 40f));
            cs.Screen((0, Clear(Gray)), (4, WithAlpha(Gray, 0.35f)), (10.5, WithAlpha(Gray, 0.35f)), (12, Clear(Gray)));
            cs.Call(4.0, cs.Cues.SetWeather, nameof(WeatherType.FogOrWind));
            cs.Dialogue(8.0, "DLG_CS03_Weather"); // «погода портится, надо собрать отару»
            cs.Save();
        }

        // Уровень 2, у входа в мазар (8 с), A51: Касым останавливается → словами: «ночевать в мазаре нельзя —
        // потревожишь духов предков» → «но иначе овцы замёрзнут». Timeline ждёт, пока окно диалога закроют.
        // Ставить в SCN_L2_Mazar в (0, 0) — триггер сам стоит в дверном проёме (0, −1,5).
        private static void BuildForbidden()
        {
            var cs = new CutsceneBuild("CS_04_Forbidden", 8f);
            cs.Trigger(new Vector2(0f, -1.5f), new Vector2(3f, 1f));
            cs.Dialogue(0.5, "DLG_CS04_Forbidden");
            cs.Save();
        }

        // Уровень 2, конец (12 с), A52: Касым ложится у огня и засыпает → «Касым уснул…» →
        // экран темнеет, вдали воет волк → затемнение. Атаку на Орлика НЕ показываем: о ней узнаём утром (CS_06).
        // Ставить в SCN_L2_Mazar в (0, 0) и указать в поле endCutscene у LevelController.
        private static void BuildSleep()
        {
            var cs = new CutsceneBuild("CS_05_Sleep", 12f);
            cs.Call(0.3, cs.Cues.KasymAction, "Sleep");
            cs.Call(1.5, cs.Cues.SetWeather, nameof(WeatherType.NightOrBlizzard));
            cs.Screen((0, Clear(Night)), (2, Clear(Night)), (5, WithAlpha(Night, 0.45f)), (8, WithAlpha(Night, 0.75f)),
                (10, Color.black), (12, Color.black));
            cs.Call(8.0, cs.Cues.PlaySfx, "SFX_Wolf_Howl");

            // Подпись по центру экрана, поверх затемнения (на том же холсте Screen).
            var caption = new GameObject("Caption", typeof(RectTransform));
            caption.transform.SetParent(cs.Root.transform.Find("Screen"), false);
            var rect = (RectTransform)caption.transform;
            rect.anchorMin = new Vector2(0.1f, 0.42f);
            rect.anchorMax = new Vector2(0.9f, 0.58f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var text = caption.AddComponent<TMPro.TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/Art/UI/Fonts/PressStart2P SDF.asset");
            text.fontSize = 56;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = new Color(0.957f, 0.965f, 0.973f); // #F4F6F8, как текст окон
            text.raycastTarget = false;
            text.text = "Касым уснул…";
            var captionText = caption.AddComponent<CutsceneCaption>();
            var so = new SerializedObject(captionText);
            so.FindProperty("textKey").stringValue = "LOC_CS05_Asleep";
            so.FindProperty("fallback").stringValue = "Касым уснул…";
            so.ApplyModifiedPropertiesWithoutUndo();
            cs.Active(caption, 4.0, 4.5);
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
            BuildIntro(3, "SFX_Beep_Kasym_Sad", new[] { "ICON_Wolf", "ICON_Sheep" }, new[] { "ICON_Fire", "ICON_Arrow" },
                "CS_06_Revenge");
            AssetDatabase.SaveAssets();
            Debug.Log("LevelCutscenesBuilder: готово — CS_Intro_L1, L2, L3 в " + IntroFolder);
        }

        // ---------- B8: уровень 3 и финал ----------

        private const string Animals = "Assets/_Project/Art/Animals/";
        private const string RopePath = "Assets/_Project/Art/UI/Cutscenes/SPR_CS_Rope.png";
        private const string GrandsonPath = "Assets/_Project/Art/Characters/SPR_NPC_Placeholder_Grandson.png";
        private const string SheWolfPath = "Assets/_Project/Art/UI/Cutscenes/SPR_CS_SheWolf.png"; // волк, перекрашенный в белый

        [MenuItem("Shal/Role 4/Build cutscenes CS_06, CS_07, CS_10")]
        public static void BuildFinal()
        {
            LoadPixelSprite(RopePath);
            LoadPixelSprite(SheWolfPath);
            BuildRevenge();
            BuildFarewell();
            BuildFound();
            BuildIntros(); // вступление уровня 3 запускает CS_06 перед собой
            AssetDatabase.SaveAssets();
            Debug.Log("LevelCutscenesBuilder: готово — CS_06_Revenge (Resources), CS_07_Farewell, CS_10_Found");
        }

        // Уровень 3, начало (25 с). Ставить никуда не надо: лежит в Resources, его запускает CS_Intro_L3.
        // Координаты — как в SCN_L3_Revenge: Касым у CP_L3_Start (−55; 0) в дверях мазара, дерево (−53,75; −1,44),
        // холм Hill_SheWolf (−40; 15).
        // A53: утро, Касым просыпается у мазара → у дерева порванная верёвка и следы: «Орлика забрали волки».
        // A55: камера на холм → стая и белая волчица → её воспоминание с подписями:
        // охотники стреляют → волчата погибли → волчица мстит.
        private static void BuildRevenge()
        {
            var cs = new CutsceneBuild("CS_06_Revenge", 25f, IntroFolder);
            cs.Screen((0, Color.black), (2.0, Clear(Color.black)), (25, Clear(Color.black))); // утро
            GameObject rope = cs.Actor("Rope", RopePath, null, new Vector2(-53.1f, -1.2f));
            cs.Active(rope, 0, 25);
            cs.Call(0.0, cs.Cues.KasymAction, "Sleep");   // спал в мазаре
            cs.Call(2.0, cs.Cues.KasymAction, "Stand");   // проснулся, вышел
            cs.Dialogue(3.0, "DLG_CS06_Orlik");           // «Верёвка порвана… Волчьи следы.» → «Орлика забрали волки.»
            cs.Call(3.5, cs.Cues.KasymAction, "Kneel");
            cs.Bubble(4.0, BubbleType.Think, "SFX_Beep_Kasym_Sad", "ICON_Horse", "ICON_Tear");

            // Камера на холм: стая и белая волчица впереди.
            GameObject camera = cs.AddCamera("CM_Hill", new Vector2(-40f, 14.5f));
            cs.Active(camera, 7.0, 12.0);
            var pack = new GameObject("Pack");
            pack.transform.SetParent(cs.Root.transform, false);
            cs.Actor("Wolf", Animals + "SPR_Wolf_Idle.png", "SPR_Wolf_Idle_0", new Vector2(-42.2f, 15.8f)).transform.SetParent(pack.transform, true);
            cs.Actor("Wolf", Animals + "SPR_Wolf_Idle.png", "SPR_Wolf_Idle_1", new Vector2(-37.6f, 15.6f), true).transform.SetParent(pack.transform, true);
            cs.Actor("Wolf", Animals + "SPR_Wolf_Idle.png", "SPR_Wolf_Idle_0", new Vector2(-39.2f, 16.6f), true).transform.SetParent(pack.transform, true);
            GameObject sheWolf = cs.Actor("SheWolf", SheWolfPath, null, new Vector2(-40f, 14.4f));
            sheWolf.transform.SetParent(pack.transform, true);
            cs.Active(pack, 6.0, 14.0);
            cs.Call(8.0, cs.Cues.PlaySfx, "SFX_Wolf_Howl");

            // A55: воспоминание волчицы — картинки в облачке и подписи внизу экрана, по одной на картинку.
            cs.BubbleOver(sheWolf.transform, 10.0, BubbleType.Memory, "", "ICON_Gun", "ICON_WolfCub+ICON_DeadMark", "ICON_RedEye");
            Caption(cs, "LOC_CS06_Memory1", "Охотники стреляли в логово…", 10.0, 3.0);
            Caption(cs, "LOC_CS06_Memory2", "…её волчата погибли.", 13.0, 3.0);
            Caption(cs, "LOC_CS06_Memory3", "Теперь волчица мстит.", 16.0, 3.0);
            cs.Call(16.5, cs.Cues.PlaySfx, "SFX_Wolf_Growl");
            cs.Save();
        }

        // Подпись внизу экрана (на холсте Screen катсцены) по LOC_ ключу: видна с start в течение duration секунд.
        private static void Caption(CutsceneBuild cs, string key, string fallback, double start, double duration)
        {
            var caption = new GameObject("Caption_" + key, typeof(RectTransform));
            caption.transform.SetParent(cs.Root.transform.Find("Screen"), false);
            var rect = (RectTransform)caption.transform;
            rect.anchorMin = new Vector2(0.08f, 0.08f);
            rect.anchorMax = new Vector2(0.92f, 0.22f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var text = caption.AddComponent<TMPro.TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/Art/UI/Fonts/PressStart2P SDF.asset");
            text.fontSize = 44;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = new Color(0.957f, 0.965f, 0.973f); // #F4F6F8, как текст окон
            text.outlineWidth = 0.25f;                      // читается и на белом снегу
            text.outlineColor = new Color32(26, 22, 33, 255);
            text.raycastTarget = false;
            text.text = fallback;
            var so = new SerializedObject(caption.AddComponent<CutsceneCaption>());
            so.FindProperty("textKey").stringValue = key;
            so.FindProperty("fallback").stringValue = fallback;
            so.ApplyModifiedPropertiesWithoutUndo();
            cs.Active(caption, start, duration);
        }

        // Уровень 3, после «Оставить» (15 с): поставить в SCN_L3_Revenge в любое место и указать в поле
        // farewellCutscene у LameSheepSacrifice — катсцена сама переедет к Касыму.
        private static void BuildFarewell()
        {
            var cs = new CutsceneBuild("CS_07_Farewell", 15f);
            cs.AnchorToKasym();
            GameObject lame = cs.Actor("LameSheep", Animals + "SPR_SheepLame_Idle.png", "SPR_SheepLame_Idle_0", new Vector2(0.9f, -0.1f), true);
            cs.Active(lame, 0, 12.5);
            cs.Call(0.3, cs.Cues.KasymAction, "Kneel"); // гладит овцу
            cs.Dialogue(1.2, "DLG_CS07_Farewell"); // «прости меня, родная»
            cs.Call(5.5, cs.Cues.PlaySfx, "SFX_Sheep_Bleat");
            cs.Screen((0, Clear(Color.black)), (9, Clear(Color.black)), (11, Color.black), (13, Color.black), (15, Clear(Color.black)));
            cs.Save();
        }

        // Финал (30 с): поставить в SCN_L3_Revenge в любое место и указать в поле endCutscene у LevelController.
        // Касым падает в снег → темнота и ветер → внук раскапывает → сердце → затемнение (дальше — титры B9).
        private static void BuildFound()
        {
            var cs = new CutsceneBuild("CS_10_Found", 30f);
            cs.AnchorToKasym();
            cs.Call(0.5, cs.Cues.KasymAction, "Kneel"); // падает (анимации Fall пока нет — B11)
            cs.Call(1.5, cs.Cues.PlaySfx, "SFX_Wind_Blizzard");
            cs.Screen((0, Clear(Color.black)), (2, Clear(Color.black)), (5, Color.black), (10, Color.black),
                (13, Clear(Color.black)), (24, Clear(Color.black)), (28, Color.black), (30, Color.black));
            GameObject grandson = cs.Actor("Grandson", GrandsonPath, null, new Vector2(1.0f, 0f), true);
            cs.Active(grandson, 9.0, 21.0);
            cs.Call(10.0, cs.Cues.PlaySfx, "SFX_Dig_Snow");
            cs.Call(12.5, cs.Cues.PlaySfx, "SFX_Dig_Snow");
            cs.Dialogue(15.0, "DLG_CS10_Found"); // «ата, проснись» — «отара дома?» — «все дома, прости»
            cs.BubbleOver(grandson.transform, 19.0, BubbleType.Say, "SFX_Beep_Grandson", "ICON_Heart"); // без слов
            cs.Save();
        }

        private const string IntroFolder = "Assets/_Project/Prefabs/Cutscenes/Resources/";

        private static void BuildIntro(int level, string beepId, string[] who, string[] why, string playBefore = "")
        {
            var cs = new CutsceneBuild("CS_Intro_L" + level, 9.5f, IntroFolder);
            LevelIntro intro = cs.Root.AddComponent<LevelIntro>();
            var so = new SerializedObject(intro);
            so.FindProperty("playBefore").stringValue = playBefore;
            so.ApplyModifiedPropertiesWithoutUndo();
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
            private readonly List<DialogueData> dialogues = new List<DialogueData>();
            private int signalCount;

            public CutsceneBuild(string id, float seconds, string folder = Prefabs)
            {
                this.id = id;
                prefabPath = folder + id + ".prefab";
                string timelinePath = Timelines + id + ".playable";
                // Пересборка: Timeline создаём заново, а префаб перезаписываем на месте —
                // GUID не меняется, и ссылки из сцен (endCutscene, farewellCutscene) не ломаются.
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
            public void Bubble(double time, BubbleType type, string beepId, params string[] icons) =>
                BubbleOver(null, time, type, beepId, icons);

            // Облачко над актёром катсцены (who = null — над настоящим Касымом).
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
                canvas.sortingOrder = 19; // под кнопкой «Пропустить» (22)

                var imageGo = new GameObject("Tint", typeof(RectTransform));
                imageGo.transform.SetParent(canvasGo.transform, false);
                var rect = (RectTransform)imageGo.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                Image image = imageGo.AddComponent<Image>();
                image.color = Clear(keys[0].color); // вне катсцены экран прозрачный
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

            // Актёр катсцены — просто картинка (копия волка, овцы, внука), стоит в позиции position.
            public GameObject Actor(string name, string spritePath, string spriteName, Vector2 position,
                bool flipX = false, Color? tint = null, float scale = 1f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(Root.transform, false);
                go.transform.localPosition = position;
                go.transform.localScale = Vector3.one * scale;
                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = FindSprite(spritePath, spriteName);
                renderer.flipX = flipX;
                renderer.color = tint ?? Color.white;
                if (renderer.sprite == null)
                {
                    Debug.LogWarning($"LevelCutscenesBuilder: нет спрайта {spriteName} в {spritePath}");
                }
                return go;
            }

            private static Sprite FindSprite(string path, string spriteName)
            {
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Sprite sprite && (spriteName == null || sprite.name == spriteName))
                    {
                        return sprite;
                    }
                }
                return null;
            }

            // Катсцена начнётся там, где сейчас Касым (CutsceneAnchor).
            public void AnchorToKasym() => Root.AddComponent<CutsceneAnchor>();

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
                PrefabUtility.SaveAsPrefabAsset(Root, prefabPath);
                Object.DestroyImmediate(Root);
            }
        }
    }
}
