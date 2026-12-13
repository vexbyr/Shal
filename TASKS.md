# TASKS.md — доска задач

С 9 декабря работаем по **доске**: любую свободную задачу берёт любой, никто никого не ждёт. Как брать, вести и сдавать задачу — `AGENTS.md`, раздел 9. Ниже доски — старые списки по ролям (история и «своя система» каждого для защиты).

**Статусы:** `свободна` → `в работе: Имя` → `PR #N` → `готово`. «Нужно до» — номера задач, которые должны быть `готово` (или хотя бы в `PR`), прежде чем начинать. «Файлы» — что задача меняет: пока задача в работе, эти файлы и сцены больше никто не трогает.
**Порядок:** сверху вниз. Бери первую `свободную`, у которой всё из «Нужно до» готово. Срочное — блок А.

## А. До заморозки (11 дек) — без этого игру не сдать

| № | Задача | Нужно до | Файлы | Статус |
| --- | --- | --- | --- | --- |
| A1 | Слить PR #23; поставить UI_NameSheep в SCN_L1, UI_MG_Spark в SCN_L2, UI_DangerBar и UI_Choice в SCN_L3; выключить MiniGameTester и showDebugGui | — | SCN_L1, SCN_L2, SCN_L3 | готово (PR #24) |
| A2 | Тестовая сборка всех уровней для телефонов: Development APK без подписи (keystore не нужен), вне репозитория. Решение капитана: делаем 11 дек утром, после того как готово всё из блока А | A1 | — | свободна — решение капитана 10 дек: тестовый APK только после того, как закрыты все задачи; затем подписанная сборка (C3) |
| A3 | Пройти игру от меню до конца на 3 телефонах; каждый баг — строкой в «Блокеры» STATUS.md | A2 | — | свободна |
| A4 | Замер FPS на телефоне + скриншот Profiler (требование курса) | A2 | — | свободна |
| A5 | Исправление багов из A3 (берёт тот, чья система; иначе любой) | A3 | по багу | свободна |
| A6 | `LocalizationManager` kz/ru/en: подключить к `LocKey.Translator`, таблица всех LOC_ ключей (ключи — в префабах и STATUS.md), выбор языка из настроек | — | Scripts/UI/Localization*, Localization/ | готово (PR #28) |
| A7 | `BubbleSystem` + `BubbleLibrary`: рамки Say/Think/Memory, слушает `GameEvents.OnShowBubble` | — | Scripts/UI/Bubble*, Prefabs/UI/UI_Bubble* (+ Prefabs/UI/Resources/UI_BubbleSystem, Data/Icons/BubbleLibrary, Art/UI/Bubbles) | готово (PR #26) |
| A8 | 24 иконки `ICON_` 12×12 (PixelLab, по Арт-гайду) для облачков | — | Art/Icons (+ Data/Icons/BubbleLibrary) | готово (PR #29; все 25, вкл. ICON_Blizzard) |
| A9 | `AudioManager`: музыка и SFX, громкость из SettingsData (SaveSystem) | — | Scripts/UI/Audio*, Audio/ (+ звуки волка в Scripts/Animals/WolfAI) | готово (PR #40) |
| A10 | Звуки: пиканье SFX_Beep_* и основные SFX (ElevenLabs), музыка MUS_* — сколько успеем | — | Audio/ (+ Audio/AudioLibrary, README) | готово (PR #40) ; музыка не нужна — решение капитана|
| A11 | Политика конфиденциальности (данные только на телефоне, рекламы нет) — страница/PDF | — | docs/ | готово (PR #25) |
| A12 | Имя и номер над овцой (шрифт Press Start 2P уже есть) | B3 | Scripts/Animals/SheepAgent, Prefabs/Animals/AN_Sheep | готово (PR #27) |
| A13 | Название «Қарт» / QART в том, что видит игрок: Product Name (имя приложения на телефоне), заголовок в UI_MainMenu, README, заголовок docs/GDD.md. Package name, репозиторий, namespace `Shal`, папки и ID НЕ менять | — | ProjectSettings (только Product Name), Prefabs/UI/UI_MainMenu, README.md, docs/GDD.md | готово (PR #37) |
| A14 | `UI_Objectives`: на экране — только ТЕКУЩАЯ цель (одна строка, правый верх, место в HUD оставлено); выполнена → галочка, звук SFX_UI_Objective (когда будет), через 1–2 с появляется следующая. Кнопка-значок «цели» → окно со списком всех целей уровня (выполненные зачёркнуты, будущие скрыты «???»), игра на паузе. Данные — ObjectiveManager роли 3 (только читать) и GameEvents.OnObjectiveDone | — | Scripts/UI/Objectives*, Prefabs/UI/UI_Objectives (+ Scripts/UI/ObjectiveRowView, UIScreenId, Scripts/UI/Editor/ObjectivesPrefabBuilder, Art/UI/UI_Check, UI_ObjectivesIcon, Localization.csv) | готово (PR #34) |
| A15 | Вступление к каждому уровню «что происходит»: титр главы (UI_ChapterTitle уже есть) + 2–3 облачка с иконками (кто, где, зачем) по сюжету GDD. Точный текст сцен — после списка моментов фильма от капитана | A7, A8 | Prefabs/Cutscenes/Resources/CS_Intro_L1–L3, Timelines (+ Scripts/Cutscenes/LevelIntro, Editor/LevelCutscenesBuilder); сцены не менялись | PR #43 |
| A16 | Спрайты NPC аула: CH_Grandson (Idle + поворот спиной), CH_Neighbor, CH_Elder (Idle 2 кадра), AN_Lamb (Idle 2, Walk 4) (ICON_Blizzard уже сделан в A8); GDD «NPC в ауле» | — | Art/Characters, Art/Animals, Art/Icons | готово (PR #42) |
| A17 | Скрипты NPC: NpcTalker (наследник Interactable; облачко через GameEvents.ShowBubble, у внука 2-й раз — отворачивается), просьба соседки: AN_Lamb идёт за Касымом после «Действие», у соседки остаётся, ICON_Heart, необязательная цель OBJ_L1_Lamb; GDD «NPC в ауле» | — | Scripts/NPC, Prefabs/Characters/CH_*, Prefabs/Animals/AN_Lamb | готово (PR #37) |
| A18 | Расставить NPC и ягнёнка в SCN_L1_Aul (внук у дома, соседка у двора, старик у ворот, ягнёнок за аулом) | A16, A17 | SCN_L1_Aul | готово (PR #42) |
| A19 | Касым: оставить старый облик (шапка с открытым лбом, чапан, борода) и сделать опрятным — решение капитана 10 дек; новый CH_Kasym_v3 отклонён | — | Art/Characters | готово (PR #31) |
| A20 | Подсказка у кнопки «Действие»: текст цели из `GameEvents.OnInteractTargetChanged` (promptKey → `LocKey.Get`) над/рядом с кнопкой, прятать, когда цели нет (запрос роли 2) | — | Scripts/UI/HudController или новый Scripts/UI/InteractPrompt*, Prefabs/UI/UI_HUD | готово (PR #38) |
| A21 | Главное меню: по центру на 2160×1080, с 4 кнопками «Выход» не обрезается (запрос роли 3) | — | Prefabs/UI/UI_MainMenu, Scripts/UI/MainMenu* | готово (PR #39) |
| A22 | Сортировка спрайтов по высоте (кто ниже на экране — тот спереди): сейчас у персонажей, овец, волков и NPC одинаковый порядок 0 и они рисуются как попало — Касым «проходит сквозь» NPC. Renderer2D: Transparency Sort = Custom Axis (0,1,0); Sorting Group на овце (цифры номера не вылезают поверх других) | — | Assets/Settings/Renderer2D, Prefabs/Animals/AN_Sheep, CH_Kasym (Sort Point), NPC-префабы | готово (PR #37) |
| A23 | Расставить в сценах готовое (запросы роли 2 и 4 к роли 3; роль 3 нет 17 ч, взял капитан): UI_Objectives в SCN_Persistent; CS_03_Weather в SCN_L1_Aul; CS_04_Forbidden и CS_05_Sleep в SCN_L2_Mazar (+ endCutscene у LevelController); проверить высокие постройки при сортировке по высоте (A22); в docs/PRIVACY_POLICY.md «ShalTeam» → «Daniel Game Corporation», «Шал» → «Қарт» | — | SCN_Persistent, SCN_L1_Aul, SCN_L2_Mazar, docs/PRIVACY_POLICY.md | готово (PR #41/#42) |
| A24 | Окно целей: заголовок «Objectives» наезжает на первую строку списка (2400×1080) | — | Prefabs/UI/UI_Objectives | готово (PR #42) |
| A25 | Снег сильнее, видна погода: в тумане/ветре — густой косой снег, в буран — метель (больше снежинок, сильный ветер, порывы). Только скрипт SnowFall, сцены не трогать | — | Scripts/Levels/SnowFall.cs | готово к PR (feature/role3-levels) |
| A26 | Деревья качаются на ветру: кадры PROP_Tree_Sway (gen_art) + AmbientFrames на деревьях в L1–L3 | — | Art/Items/PROP_Tree*, Art/Tilesets/Source~/gen_art.py, Scripts/Levels/Editor/LevelArtBuilder.cs, SCN_L1_Aul, SCN_L2_Mazar, SCN_L3_Revenge | готово к PR (feature/role3-levels) |
| A27 | Волк похож на волка: перерисовать все кадры SPR_Wolf_* в том же размере 20×12 (длинные ноги, узкая талия, вытянутая морда, стоячие уши, пушистый хвост, тёмная спина) | — | Art/Animals/SPR_Wolf_*, AN_Wolf.png, Art/Tilesets/Source~/gen_art.py | готово к PR (feature/role3-levels) |
| A28 | Следы Касыма на снегу: отпечатки остаются только на снежных тайлах и через несколько секунд заметаются. Код Касыма не трогать — отдельный скрипт уровня | — | Scripts/Levels/SnowTrail.cs, Art/Tilesets/SPR_Footprint, gen_art.py, LevelArtBuilder.cs, SCN_L1_Aul, SCN_L2_Mazar, SCN_L3_Revenge | готово к PR (feature/role3-levels) |
| A29 | Рывок волка точный: во время Lunge волк доворачивает к цели (наведение), промах — только если Касым уклонился или отогнал. Только WolfAI.cs, BalanceConfig не трогать. Система роли 2 — Даниял разрешил (11 дек) | — | Scripts/Animals/WolfAI.cs | готово к PR (feature/role3-levels) |
| A30 | Овцы не отстают: догоняют Касыма (×1,4, если дальше sheepFollowMax), Wander длится 2–4 с и овца сама возвращается; потеряться может только в тумане/ветре (и хромая — из-за скорости). Только SheepAgent.cs, BalanceConfig не трогать. Система роли 2 — Даниял разрешил (11 дек) | — | Scripts/Animals/SheepAgent.cs | готово к PR (feature/role3-levels) |
| A31 | Звуки волка похожи на волка: заменить SFX_Wolf_Howl/Growl/Bite/Yelp синтезированными (вой, рык, укус, визг); те же имена и GUID — AudioLibrary и код не меняются. Папка роли 4 — Дария разрешила (11 дек) | — | Audio/Clips/SFX_Wolf_* (+ Audio/Source~/wolf_sfx.py) | готово к PR (feature/role3-levels) |
| A32 | Уровень 3 проходим (баг роли 2, найден 12 дек): взмах головнёй во время предупреждения (красный контур) или рывка отгоняет волка, даже если он дальше 2 ю (в радиусе кружения от Касыма); доворот рывка на овцу слабее (было 360°/с); волки не нападают на хромую овцу — она доживает до прощания (решение Данияла 12 дек, капитану сообщено) | — | Scripts/Animals/WolfAI, Scripts/Combat/CombatSystem | готово (PR #52) |
| B5 | `CutsceneDirector` (запуск по CS_ ID, CutsceneStart/End, кнопка «Пропустить») | — | Scripts/Cutscenes (+ Prefabs/Cutscenes/Resources/UI_CutsceneSkip, Localization.csv) | готово (PR #35) |
| B6 | Катсцены пролога CS_01, CS_02 (префабы Prefabs/Cutscenes) + сцена SCN_Prologue | B5 | Prefabs/Cutscenes, Timelines, SCN_Prologue (+ Scripts/Levels/PrologueController, Editor/PrologueBuilder, Scripts/UI/MainMenuScreen, Art/Items/PROP_Jeep, gen_art.py) | готово к PR (feature/role3-levels) |
| B7 | Катсцены CS_03, CS_04, CS_05 | B5 | Prefabs/Cutscenes, Timelines (+ Scripts/Cutscenes/CutsceneTrigger, CutsceneCues, Editor/LevelCutscenesBuilder, Art/UI/Cutscenes) | готово (PR #36) |
| B8 | Катсцены CS_06, CS_07 + финал CS_10 | B5 | Prefabs/Cutscenes, Timelines (+ Scripts/Cutscenes/CutsceneAnchor, CutsceneCues, LevelIntro, Editor/LevelCutscenesBuilder, Art/UI/Cutscenes) | готово (PR #44) |
| A34 | UI красивее: фон главного меню из наших ассетов (степь, аул, овцы — без спойлеров) + рамки, кнопки и шрифт всех окон в одном стиле (решение капитана 12 дек, прохождение) | — | Prefabs/UI, Art/UI | готово (PR #53) |
| A35 | Аул: у забора слева и справа отдельный вертикальный тайл (сейчас стоит горизонтальный TS_Aul_2); у дома внука труба и дым из неё; окно со ставнями — одно окно, без «сплющивания» в кадре 2 | — | Art/Tilesets/Source~/gen_art.py, Scripts/Levels/Editor/LevelArtBuilder.cs, Art/Tilesets, Art/Items, SCN_L1_Aul | готово (PR #53) |
| A36 | Окно диалога как в Stardew Valley: портрет, имя, текст, «Дальше», кнопки ответа (Принять/Отказать); слушает событие показа реплики. Заменяет облачки-эмодзи у NPC и в катсценах (решение капитана 12 дек) | — | Scripts/UI/Dialogue*, Prefabs/UI/UI_Dialogue, Localization.csv | готово (PR #54) |
| A37 | Портреты для окна диалога 32×32: Касым, внук, соседка, старик, охотник (по Арт-гайду) | — | Art/Characters/Portraits | готово (PR #54) |
| A38 | NPC аула говорят текстом kz/ru/en через окно диалога: внук, соседка, старик (что говорят — по новому сюжету, A46) | A36, A37 | Scripts/NPC, Localization.csv | готово (PR #56) |
| A39 | Квест соседки: она просит найти ягнёнка, кнопки «Принять / Отказать»; привёл ягнёнка — награда ITEM_Baursak (+3 здоровья, съесть из инвентаря) | A36 | Scripts/NPC, Data/Items/ITEM_Baursak, Art/Items | готово (PR #56) |
| A40 | Инвентарь: выбрать предмет нажатием на ячейку (съесть баурсак, взять головню) | — | Scripts/Player/Inventory*, Prefabs/UI/UI_HUD | готово (PR #53) |
| A41 | Овцы: перегон вместо следования — отара идёт впереди Касыма и уходит от него туда, куда он идёт; отставшую он подгоняет, подходя сзади (сейчас бегут к Касыму, как к матке). Проверить загон L2 и овраг L3 | — | Scripts/Animals/SheepAgent, Scripts/Animals/FlockController | готово (PR #54) |
| A42 | Уклон Касыма короче: dodgeDistance 1,5 → ~0,7 ю (сейчас прыжок на целый рост — «супергерой») | — | BalanceConfig (общий файл) | готово (PR #54) |
| A43 | MG_Spark: попадание засчитывается так, как видит игрок (сейчас — только центр бегунка, а на экране он широкий); искры и звук удара кремня, вспышка огня при успехе | — | Scripts/MiniGames/SparkGame, Scripts/UI/SparkWindow, Audio | готово (PR #53) |
| A44 | Перерисовать волка, Орлика и ягнёнка — сейчас не похожи (PixelLab, по Арт-гайду, размеры GDD) | — | Art/Animals | готово (PR #54) |
| A45 | Орлик верхом в L1: Касым садится на Орлика, скорость +20% (3 → 3,6), спрайт Касыма на коне | A44 | Scripts/Player, Art/Characters, Prefabs/Animals/AN_Horse_Orlik | готово (PR #55) |
| A46 | Новый сюжет в docs/GDD.md (решение капитана 12 дек, см. DECISIONS.md) + тексты целей LOC_Obj_*: L1 «Выгони отару на пастбище», L3 «Доведи отару домой» | — | docs/GDD.md (общий файл), Localization.csv | готово (PR #56) |
| A47 | L1 шире: аул → открытая степь → пастбище у камня («Собери отару у камня») → погода портится постепенно по мере пути (земля осень → оттепель → снег, гуще снег, темнее свет, ближе туман), а не мгновенно в зоне | A35, A46 | SCN_L1_Aul, Scripts/Levels (WeatherZone, FogOverlay, SnowFall, LevelMood) | готово (PR #55) |
| A48 | Переход L1 → L2 только когда мазар виден: силуэт мазара в тумане, камера на 2 с показывает его, Касым «Переждём там», дойти до мазара | A47 | SCN_L1_Aul | готово (PR #57) |
| A49 | Мазар закрыт снаружи: крыша прячет интерьер, исчезает, когда Касым вошёл | — | SCN_L2_Mazar, Scripts/Levels, Art/Items | готово (PR #53) |
| A50 | L2: цель «Привязать Орлика к дереву»; дерево у самого входа в мазар (сейчас Орлик слишком далеко). После — перестроить камеру CS_05 | A45, A49 | SCN_L2_Mazar, Prefabs/Cutscenes/CS_05 | готово (PR #55) |
| A51 | Понятно, почему нельзя ночевать в мазаре: CS_04 текстом («потревожишь духов предков, но иначе овцы замёрзнут»); у надгробия «Простите, аруахи…» + свечение | A36 | Prefabs/Cutscenes/CS_04, Scripts/MiniGames/ForgiveTombstone | готово (PR #57) |
| A52 | CS_05: видно, что Касым ложится у огня и засыпает («Касым уснул…»), затемнение, далёкий вой. Атаку на Орлика НЕ показываем — узнаём утром | A50 | Prefabs/Cutscenes/CS_05, Timelines | готово (PR #55) |
| A53 | L3 начинается в мазаре: Касым просыпается, выходит, у дерева порванная верёвка и следы («Орлика забрали волки»); цель «Доведи отару домой»; сначала спокойно идём по степи, потом нападают волки | A46 | SCN_L3_Revenge, Prefabs/Cutscenes/CS_06 | готово (PR #59) |
| A54 | Брошенный джип охотников на пути в L3 (открытая дверь, следы в снег) + реплика Касыма про волчат | A53 | Art/Items/PROP_Jeep, SCN_L3_Revenge | готово (PR #59) |
| A55 | Волчица на холме: воспоминание с подписями — охотники стреляют → волчата → гнев (понятно, за что месть) | A36, A53 | Prefabs/Cutscenes/CS_06 | готово (PR #59) |
| A56 | Пролог текстом через окно диалога: охотник «Где волки?», Касым «Туда. Только волчат не трогайте», охотник смеётся | A36, B6 | Prefabs/Cutscenes/CS_01, CS_02 | готово (PR #56) |
| A57 | Остальные катсцены через окно диалога: CS_03, CS_07, CS_10 | A36 | Prefabs/Cutscenes, Timelines | готово (PR #56) |
| A58 | Погода между уровнями без скачков: L2 — вечер и буран, L3 — утро после бурана, снег по колено | A47 | Scripts/Levels, SCN_L2_Mazar, SCN_L3_Revenge | готово (PR #57) |
| A59 | Овцы снова следуют за Касымом (вместо перегона A41): идут за ним, отставшая догоняет; в тумане/ветре может потеряться. Проверить загон L2 и овраг L3 | — | Scripts/Animals/SheepAgent, Scripts/Animals/FlockController | готово (PR #59) |
| A60 | Баг (нашёл Даниял 13 дек): при переходе на следующий уровень инвентарь сбрасывается на стартовые предметы (баурсак, палки и т. п. пропадают). Пройденный уровень записывает инвентарь в GameData (сохраняется с игрой), новый уровень берёт его оттуда; «Попробовать снова» — инвентарь начала уровня; «Новая игра» — стартовые предметы | — | Scripts/Core/GameData.cs (общий файл), Scripts/Player/Inventory.cs (система роли 1) | готово (PR #58) |
| A61 | Баг (нашёл Даниял 13 дек): верхом на Орлике при «влево + вверх/вниз» конь едет влево, а смотрит вправо (брал зеркало у спрайта Касыма, а тот при диагонали смотрит вверх/вниз). Конь смотрит туда, куда едет по горизонтали | — | Scripts/Player/HorseRide.cs (A45 роли 3 — маленькая правка) | готово (PR #58) |
| A62 | Кнопка «Пропустить», окно диалога и HUD не уезжают за край экрана: SafeAreaFitter обрезает безопасную зону по границам экрана (редактор на 2160×1080 давал зону 2566×960 — кнопка пропуска катсцены пропадала) | — | Scripts/Player/SafeAreaFitter.cs | готово (PR #59) |
| A63 | L3: когда волки выходят из засады (WolfAmbush), Касым говорит «Волки! Головню из костра!» — подсказка, что делать (идея роли 2 из ветки feature/role2-l3-draft) | A53 | Scripts/Levels/WolfAmbush.cs, Data/Dialogue, Localization.csv, Scripts/Levels/Editor/LevelArtBuilder.cs, SCN_L3_Revenge | свободна |
| A64 | Исправления перед сборкой: название и компания в AndroidBuild, параметр Slow у Касыма, расходники квестов не переносятся на следующий уровень, оформление DECISIONS.md | — | Scripts/Levels/Editor/AndroidBuild.cs, Scripts/Player/PlayerController.cs, Scripts/Player/Inventory.cs, DECISIONS.md | в работе: Алмасбек |

## Б. Арт — делаем параллельно, сколько успеем до 11 дек (катсцены B5–B8 подняты в блок А)

| № | Задача | Нужно до | Файлы | Статус |
| --- | --- | --- | --- | --- |
| B1 | Тайлсеты TS_Steppe_Snow, TS_Steppe_Autumn, TS_Aul, TS_Mazar (PixelLab) | — | Art/Tilesets | готово (PR #25) |
| B2 | Заменить заглушки земли в сценах на тайлы | B1 | одна сцена за раз (SCN_L1 / L2 / L3) | готово (PR #25) |
| B3 | Спрайты животных: AN_Sheep, AN_Sheep_Lame, AN_Wolf (+ анимации), AN_Horse_Orlik | — | Art/Animals, Animations/Animals, Prefabs/Animals | готово (PR #25; анимации кадров нет — один кадр, поворот flipX) |
| B4 | Спрайты объектов: сарай, ворота, камень, мазар, надгробие, костёр, дерево, палка, куст | — | Art/Items, Prefabs/Props | готово (PR #25; огонь костра — FX_Fire роли 2, не трогал) |
| B9 | `UI_Credits` с именами овец | — | Prefabs/UI/UI_Credits, Scripts/UI/Credits* (+ Prefabs/UI/Resources/UI_Credits, Scripts/UI/Editor/CreditsPrefabBuilder, UIScreenId, Localization.csv) | готово (PR #45) |
| B10 | Спрайт CH_Hunter (охотник, для пролога) | — | Art/Characters | свободна — делает капитан (охотник в камуфляже, файл у него; Даниял вернул 12 дек) |
| B11 | Анимации Касыма WalkSlow, Cry, Sleep, Fall | — | Art/Characters, Animations/Characters (+ Editor/KasymSpriteImporter, Editor/KasymAnimatorSetup, Scripts/Player/KasymActions) | готово (PR #46) |
| B12 | Анимации животных по таблице «Животные» GDD: овца (Idle 2, Walk 4, Graze 2, Panic 4), хромая (Walk с прихрамыванием), волк (Idle 2, Run 4, Crouch 2, Lunge 3, Bite 2, Hurt 2, Dead 1), Орлик (Idle 2); оживить уровни: двери дома и сарая открываются рядом с Касымом, ставни на ветру, свет в окне, дым из трубы, ворота аула распахиваются (а не исчезают), сугроб тает | B3 | Art/Animals, Art/Items, Scripts/Animals/FrameAnimator, SheepAnimator, WolfAnimator (новые), Scripts/Levels, Prefabs/Animals (AN_Sheep, AN_Wolf), SCN_L1_Aul, SCN_L2_Mazar, SCN_L3_Revenge | готово (PR #32) |

## В. Сдача (11–12 дек)

| № | Задача | Нужно до | Файлы | Статус |
| --- | --- | --- | --- | --- |
| C1 | Иконка 512×512, скриншоты, черновик страницы магазина (PDF) | B3 | docs/ | иконка готово (PR #47); скриншоты — свободна, после всех задач |
| C2 | Слайды PDF, 8–10 штук | A3 | docs/ | свободна |
| C3 | Финальная подписанная сборка AAB + APK (keystore только у капитана) — после заморозки; выключить Unity Analytics/Services и сбор данных: в политике (A11) обещано, что данные не собираются | все A | ProjectSettings | капитан |
| C4 | ZIP в Canvas (капитан) | C1, C2, C3 | — | свободна |
| — | Личное видео 2–3 мин и доказательство своей части — каждый сам, не с доски | — | — | — |

## Г. Расширения — только если блок А готов и есть время до 11 дек

| № | Задача | Нужно до | Файлы | Статус |
| --- | --- | --- | --- | --- |
| A33 | Головня горит в руке Касыма: взял у костра — в руке горящий факел (пламя мигает) и тёплый свет вокруг, при взмахе вспыхивает, догорела — пропадает. Отдельный скрипт уровня, сам создаётся при запуске; код Касыма, CombatSystem, префабы и сцены не трогать | — | Scripts/Levels/KasymTorch.cs, Art/Items/Resources/PROP_TorchFlame, gen_art.py, LevelArtBuilder.cs | готово (PR #55) |

Уровень 4 «Огненный круг» и остальное из раздела «Расширения» в `docs/GDD.md`. Добавлять на доску строкой, когда блок А закрыт.

---

# Старые списки по ролям (история)


Порядок сверху вниз. Отмечайте [x], когда задача слита в `main`. Детали каждой задачи — в `docs/GDD.md` (раздел указан в скобках).
Обязательная версия: уровни 1–3. Уровень 4 и всё из раздела «Расширения» — только после 8 декабря, если уровни 1–3 работают на телефонах.

## Общие задачи команды

- [ ] 5 дек — все: установка по SETUP.md (шаг 1); роль 1 — проект, репозиторий и скелет (шаг 2); остальные — клон и `git worktree` (шаг 3)
- [ ] 5 дек — роль 4: эталонный спрайт `SPR_Kasym_Idle` + файл палитры `Art/shal_palette.png` (Арт-гайд)
- [ ] 8 дек — роль 1 (передано от роли 3, решение 9 дек): первая подписанная сборка, установка на 3 телефона
- [ ] 11 дек — все: заморозка, только исправления; личные видео
- [ ] 12 дек — капитан: ZIP в Canvas; каждый: свои файлы

## Роль 1 — Player + controls

- [ ] 5 дек, первым делом, прямо в `main` (см. SETUP.md, шаг 2): скелет — папки, `GameManager`, `GameData`, `GameEvents` (все события из таблицы «События»), пустой `BalanceConfig`, пустые сцены `SCN_*`
- [ ] `PlayerController`: движение по Input System, тач-стик + WASD, Rigidbody2D, анимации Down/Up/Side (Персонажи)
- [ ] Камера: Cinemachine + Pixel Perfect Camera 320×180
- [ ] `Interactable` + `PlayerInteractor`: кнопка «Действие» у ближайшего объекта
- [ ] `Inventory` + `ItemData` (5 ячеек, стаки) и все `ITEM_` из раздела «Предметы»
- [ ] `PlayerHealth`: здоровье 10, урон, неуязвимость 0,8 с, событие `OnPlayerDied`
- [ ] `ColdSystem`: шкала холода по разделу «Баланс», тепло от `FireSource`
- [ ] Спрайты и анимации Касыма (вместе с ролью 4 по Арт-гайду)
- [ ] Передано от роли 4 (9 дек): тач-кнопки и UI_HUD (готово), `UI_MainMenu`, `UI_Pause`, `UI_Settings`, `UI_Win/UI_Lose`
- [ ] Передано от роли 3 (9 дек): keystore и подписанная сборка APK + AAB
- [ ] Окна мини-игр `UI_NameSheep`, `UI_MG_Spark` (передано от роли 2, 9 дек; логика — Scripts/MiniGames роли 3)
- [ ] `UI_DangerBar` и `UI_Choice` для уровня 3 (шкала «Опасность», кнопка «Оставить [имя]»; логика — LameSheepSacrifice роли 3)

## Роль 2 — Enemies + AI

- [ ] `SheepAgent`: состояния Follow, Graze, Wander, Panic, Enclosed, Dead; имя и номер над головой (Животные) — состояния в main (PR #8), осталась надпись над головой (ждём шрифт с казахскими буквами от роли 4)
- [x] `FlockController`: отара следует за Касымом, учёт отставших → `OnSheepLost/OnSheepReturned`
- [x] Хромая овца (`isLame`): скорость ×0,7, Wander ×2
- [x] `FireSource`: тепло, Light2D, граница для волков
- [x] `WolfAI`: Lurk, Circle, Telegraph (красный контур 0,6 с), Lunge, Bite, Flee, Dead
- [x] `WolfPack`: 2–4 волка, атакует не больше одного
- [x] `CombatSystem`: взмах головнёй (3 взмаха, Flee 3 с), уклон
- [ ] Проверка 30+ FPS на телефоне, Profiler-скриншот
- [ ] (уровень 4) бой 1×1: полоски здоровья, урон головни 1
- Окна мини-игр переданы роли 1 (решение капитана, 9 дек вечером). Роль 2 делает облачка BubbleSystem и замер FPS

## Роль 3 — Levels + balance + saves

- [x] `BalanceConfig` со всеми числами из раздела «Баланс»
- [x] `ObjectiveManager` + `LevelController`: цели уровня, победа и поражение, переход между уровнями
- [x] `Checkpoint` + `SaveSystem` (PlayerPrefs, JSON): уровень, чекпоинт, овцы, настройки; битый файл → начать заново без падения
- [x] `MiniGameBase` + `MarkSheepGame` (MG_MarkSheep), `SparkGame` (MG_Spark), удержание у надгробия (MG_Forgive)
- [ ] Каждый день: слить готовые PR после ревью, расставить в сценах префабы других ролей (запросы в своей секции STATUS.md)
- [x] Сцена `SCN_L2_Mazar` целиком (6–7 дек)
- [x] Сцены `SCN_L1_Aul` и `SCN_L3_Revenge` (жертва хромой овцы, шкала «Опасность»)
- [ ] Keystore (НЕ в репозиторий), Player Settings: Landscape, IL2CPP, ARM64; APK + AAB — передано роли 1 (9 дек)
- [ ] Политика конфиденциальности (данные только на телефоне, рекламы нет)
- [ ] (уровень 4) `SCN_L4_FireCircle`, `IgniteGame`

## Роль 4 — Sound + UI + languages

- [ ] Палитра, эталонный спрайт, проверка всех ассетов по чеклисту (Арт-гайд, Генерация ИИ)
- [ ] `UIManager`: `UI_MainMenu`, `UI_HUD`, `UI_Pause`, `UI_Settings`, `UI_Win/UI_Lose`, тач-кнопки 48×48 dp, Safe Area (UI-экраны) — передано роли 1 (9 дек); тач-кнопки и UI_HUD уже готовы
- [ ] `LocalizationManager`: все строки как `LOC_` ключи, kz/ru/en, выбор языка сохраняется
- [ ] `BubbleSystem` + `BubbleLibrary`: рамки Say/Think/Memory, 24 иконки `ICON_`, пиканье — код передан роли 2 (9 дек); иконки ICON_ и пиканье — роль 4
- [ ] `AudioManager`: музыка и SFX, громкость из настроек (Звук и музыка)
- [ ] `CutsceneDirector` и катсцены CS_01–CS_07, CS_10 в Timeline — каждая как префаб `Prefabs/Cutscenes/CS_XX` со своими актёрами; в сцену ставит роль 3 (Катсцены)
- [ ] `UI_Credits` с именами овец
- [ ] Иконка 512×512, скриншоты, черновик страницы магазина, слайды PDF
