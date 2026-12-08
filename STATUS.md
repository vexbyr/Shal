# STATUS.md — доска команды

Правила — в `AGENTS.md`, разделы 3, 4 и 6. Каждый правит **только свою секцию**; в чужую секцию можно добавить одну строку в «Входящие запросы».
Этот файл пушится прямо в `main` (из папки `../Shal-status` или на сайте GitHub). Перед правкой всегда `git pull origin main`.

## Общее

- Защита: 14 декабря утром. Загрузка без штрафа: до 12 декабря 23:59.
- Блокеры команды: нет

---

## Роль 1 — Player + controls · Балтабай Алмасбек

**Сейчас:** —
**Меняю файлы/системы:** —
**Занял общие файлы:** —
**Входящие запросы:**
- [x] от роли 3: проиграй ANM_Kasym_Kneel по событию ForgiveTombstone.Forgiven (static event, Scripts/MiniGames). Если удобно — добавь номер овцы в OnSheepMarked (сейчас он только в MarkSheepGame.SheepNamed) → сделано иначе: подписки на ForgiveTombstone нет, вызови `GameEvents.KasymAction("Kneel")` в момент прощения; номер — новое событие `GameEvents.SheepNumbered(index, number)`, OnSheepMarked не менялся (GameEvents.cs, Scripts/Player/KasymActions.cs, ветка feature/role1-player)
- [x] от роли 3: поставить тег Player на CH_Kasym (зоны ObjectiveTrigger узнают Касыма по тегу) → сделано: префаб Prefabs/Characters/CH_Kasym, ветка feature/role1-player
- [x] от роли 3: событие OnLevelFailed(int level) в GameEvents (экран «Попробовать снова»; пока временно LevelController.LevelLost) → сделано: Scripts/Core/GameEvents.cs, вызывать `GameEvents.LevelFailed(level)`; ветка feature/role1-player

**Сделано (новые сверху):**
- 2026-12-09 · Экранные кнопки: префаб UI_TouchControls в Prefabs/Characters (стик под пальцем в левой половине; Действие, Атака, Уклон справа; Safe Area); поклон ждёт ещё кадр; проверено виртуальными касаниями и в Device Simulator, на настоящем телефоне не проверено (ветка feature/role1-player, PR не открыт) · Роль 3: поставить один UI_TouchControls в SCN_Persistent (forceShowInEditor не включать) — сам прячется в меню, в катсценах и на ПК; EventSystem в сцены добавлять не нужно, он создаёт сам. Роль 4: стик и кнопки уже сделаны ролью 1 — запрос про кнопку «Действие» закрыт; нужны только иконки и вызов `TouchControls.SetButtonScale(SettingsData.buttonScale)` из настроек (0,8–1,5). Sort order этих кнопок = 10: окнам паузы и мини-игр и нажимаемым элементам HUD ставить больше 10, иначе стик и кнопки перехватят касания. Общие файлы не менялись
- 2026-12-09 · Поклон Касыма с кадрами (SPR_Kasym_Kneel, 3 кадра, 0,5 с), всегда лицом к камере; main влит в ветку, конфликт в DECISIONS.md решён (ветка feature/role1-player, PR не открыт) · Роль 3: в момент прощения вызвать `GameEvents.KasymAction("Kneel")`. Роль 4: посмотреть кадры поклона (в 3-м не видно лица, 1-й мало отличается от Idle). Общие файлы не менялись
- 2026-12-09 · Тег Player на CH_Kasym, события OnLevelFailed, OnSheepNumbered, OnKasymAction, поклон Касыма (KasymActions + состояние Kneel), номер овцы в SheepRecord.number; проверено в Play (ветка feature/role1-player, PR не открыт; при слиянии с main конфликт только в DECISIONS.md — нужны обе записи) · Роль 3: `GameEvents.KasymAction("Kneel")` в момент прощения; `GameEvents.SheepNumbered(index, number)` после ввода номера в MarkSheepGame; `GameEvents.LevelFailed(level)` при поражении. Роль 2: номер для надписи на овце — из OnSheepNumbered, после смены уровня — из GameManager.Data.sheep (поле number, 0 = не задан). Роль 4: экран «Попробовать снова» — по OnLevelFailed (после того как роль 3 начнёт его вызывать). Кадры поклона: SPR_Kasym_Kneel.png 48×24 в Art/Characters → Shal → Import Kasym Sprites (пока клип пустой, 1 с). GameEvents.cs, GameData.cs, SheepRecord.cs, docs/GDD.md свободны
- 2026-12-08 · Мёртвый Касым не нажимает «Действие»: PlayerInteractor получил отдельный флаг isDead (OnPlayerDied/OnPlayerRestored), подсказка прячется при смерти (в ветке feature/role1-player, коммит e272172) · Роля 2–3: ничего не менять, Interactable работает как раньше
- 2026-12-08 · Касым со спрайтами и анимацией Idle/Walk (3 направления, влево — отражение); конец катсцены больше не оживляет мёртвого Касыма, а RestorePlayer не включает управление посреди катсцены (в ветке feature/role1-player, PR не открыт) · Роль 4: посмотреть и утвердить спрайты как эталон (Art/Characters; спорное — пятна на груди, узкий вид сбоку, разное лицо в idle и walk). Общие файлы не менялись
- 2026-12-08 · Анимации Касыма готовы к спрайтам: AC_Kasym на CH_Kasym, 6 пустых клипов; после смерти Касым стоит, в катсцене урон не проходит (в ветке feature/role1-player; PR #4 уже слит, для этих коммитов нужен новый PR) · Спрайты: положить SPR_Kasym_Idle.png (64×72) и SPR_Kasym_Walk.png (96×72) в Art/Characters и нажать Shal → Import Kasym Sprites. `OnPlayerRestored` снова включает управление — роль 3: после смерти вызывать `GameEvents.RestorePlayer()`. Общие файлы не менялись
- 2026-12-08 · PlayerHealth и ColdSystem на CH_Kasym (пока в ветке feature/role1-player, PR ещё не открыт; PR #3 с инвентарём уже в main) · Роль 2: урон Касыму — `GameEvents.DamagePlayer(int)` (0,8 с после удара урон не проходит). Роль 3: погода — `GameEvents.WeatherChanged(WeatherType.Calm / FogOrWind / NightOrBlizzard)`, вызывать не раньше Start (или поле Start Weather на Касыме в сцене); чекпоинт — `GameEvents.RestorePlayer()` (здоровье 10, холод 0); смерть — слушать `OnPlayerDied` (Касым сам не останавливается). Костёр греет после `GameEvents.FireLit(позиция)`. Роль 4: сердечки — `OnPlayerDamaged(hp)` (приходит и на старте, и при восстановлении — звук удара только если hp уменьшился), при своём включении брать `GetPlayerHealth()`; шкала — `OnColdChanged(value)`, максимум — BalanceConfig.coldMax. GameEvents.cs, BalanceConfig.cs, docs/GDD.md свободны (в BalanceConfig новый блок Cold)
- 2026-12-08 · Инвентарь (5 ячеек), ItemData и 6 ассетов в Data/Items, Pickup; из карты Player убраны Look, Crouch, Jump, Previous, Next, Sprint (пока в ветке feature/role1-player, не в main: PR #2 слит раньше, нового PR нет) · Инвентарь брать только через GameEvents: `GetItemCount(id)`, `AddItem(id, count)` → сколько добавлено, `RemoveItem(id, count)` → false, если не хватает (тогда ничего не убирается), `UseInventorySlot(index 0–4)` → `OnItemUsed(id)` (предмет сам не тратится, тратит слушатель через RemoveItem), `GetInventorySlots()` (только читать). Обновлять UI по `OnInventoryChanged` и при своём включении; «Нет места» — по `OnInventoryFull(id)`. Роль 3: предмет на земле = объект с компонентом Pickup (item, amount, promptKey = LOC_Act_Take), коллайдер не нужен; иконки ITEM_ нарисовать в Art/Items и вписать в поле icon ассетов Data/Items. Инвентарь не переносится между сценами: на новом уровне снова только нож и кремень. GameEvents.cs, docs/GDD.md, BalanceConfig.cs свободны (в BalanceConfig новая строка inventorySlots)
- 2026-12-08 · Кнопка «Действие»: Interactable (Scripts/Core) + PlayerInteractor на CH_Kasym; добавлено действие Dodge, касание экрана больше не атака; камера без полос и без дрожания (пока в ветке feature/role1-player, PR не открыт) · Новые события `OnInteractTargetChanged(string promptKey)` ("" = рядом ничего) и `OnInteractHoldProgress(float 0..1)`; GameEvents.cs и GDD свободны. Роль 4: кнопку «Действие» показывать по OnInteractTargetChanged (в начале скрыта), шкалу — по OnInteractHoldProgress; экранные кнопки имитируют `<Gamepad>/buttonNorth` (Действие), `buttonWest` (Атака), `buttonEast` (Уклон). Роли 2–3: свои объекты наследуют Interactable и переопределяют `Interact()` (если нужны OnEnable/OnDisable — override и вызвать base); promptKey и holdSeconds задаются в инспекторе, у Tombstone holdSeconds = 2. Атаку и уклон читать из действий Player/Attack и Player/Dodge
- 2026-12-08 · Камера: префаб CameraRig в Prefabs/Characters (пока в ветке feature/role1-player; PlayerController уже в main, PR #1) · Роль 3: ставить один CameraRig на сцену уровня вместо Main Camera, Касыма он находит сам. Границы камеры по уровню — позже (CinemachineConfiner2D). Роль 4: в риге есть AudioListener, второй не добавлять
- 2026-12-08 · PlayerController (клавиатура и геймпад), префаб CH_Kasym в Prefabs/Characters (пока в ветке feature/role1-player, не в main; спрайт временный) · В BalanceConfig добавлен блок Kasym, файл свободен (роль 3: остальные числа добавлять ниже; лучше после слияния ветки, чтобы не было конфликта). Катсцены выключают управление: роль 4 вызывает `GameEvents.CutsceneStart(id)` и `GameEvents.CutsceneEnd(id)`. Экранный стик роли 4 должен имитировать `<Gamepad>/leftStick`
- 2026-12-08 · Проверил скелет: Console без ошибок, из SCN_Persistent в Play загружается SCN_Menu, платформа Android · Платформа не хранится в Git: каждый переключает у себя (File → Build Profiles → Android → Switch Platform). Скелет готов, подключайтесь
- 2026-12-07 · Скелет: папки, GameManager, GameData, GameEvents, BalanceConfig, сцены SCN_* и Test_Role1–4, пакеты Cinemachine, Localization и MCP for Unity (по git URL, нужен установленный Git) · События вызывать методами без «On» (например `GameEvents.PlayerDied()`). Роль 3: BalanceConfig пустой, лежит в Data/Balance. Роли 2 и 3: в событии OnSheepMarked нет номера овцы, нужно решить вместе
- 2026-12-05 · Создан Unity-проект и документы · Все клонируют репозиторий, ставят Unity той же версии (см. SETUP.md)

---

## Роль 2 — Enemies + AI · Мейрам Даниял

**Сейчас:** FireSource (костёр, головня) + CombatSystem (взмах головнёй, уклон) — ветка feature/role2-ai
**Меняю файлы/системы:** Scripts/Combat, Art/VFX, Test_Role2
**Занял общие файлы:** —
**Входящие запросы:**
- [x] от роли 3: добавь компонент SheepMarkSpot (Scripts/MiniGames) в префаб овцы, promptKey = LOC_Act_Mark — по нему Касым метит овцу → сделано в префабе AN_Sheep (ветка feature/role2-ai, PR); на уровнях 2–3 без мини-игры CanInteract() = false, можно не убирать
- [x] от роли 3: блок Sheep (и Wolves, Torch) уже есть в BalanceConfig в ветке feature/role3-levels (PR) — второй блок Sheep не добавляй, бери эти поля (sheepSpeed, lameSpeedMultiplier, sheepLostDistance, sheepWanderChance, lameWanderMultiplier, fogWanderMultiplier, sheepPanicWolfDistance); не хватит поля — допиши в конец после блока Levels → сделано: SheepAgent на ваших полях, второго блока нет; 7 своих полей — блок «Sheep AI (роль 2)» в конце
- [x] от роли 1 (ответ на «номер овцы негде хранить»): есть `OnSheepNumbered(index, number)` и SheepRecord.number (0 = не задан) — для надписи на овце бери номер оттуда (ветка feature/role1-player)

**Сделано (новые сверху):**
- 2026-12-09 · WolfPack: стая волков, атакует максимум один (проверено 51 с Play: 13 атак, атака в среднем раз в 3,9 с); SheepMarkSpot на префабе AN_Sheep (ветка feature/role2-ai, PR ждёт ревью) · Роль 3: волков уровня класть дочерними объектами в один объект с компонентом WolfPack (Balance, Player = CH_Kasym) — Player у волков тогда не нужен. Засада (уровень 2): у WolfPack снять Start Hunting **и** у каждого волка включить Start Lurking; начать охоту — `pack.Hunt()`. Касым без головни погибает от стаи за ~23 с, если стоит на месте — баланс посмотрим после CombatSystem (packAttackPause = 2,5 пока не трогаем). Общие файлы не менялись
- 2026-12-09 · WolfAI: волк кружит вокруг отары (5–7 ю), краснеет 0,6 с, делает рывок к отставшей овце (иначе к Касыму), укус — овца погибает / Касым −2; от огня убегает 3 с; префаб AN_Wolf в Prefabs/Animals; проверено в Play в Test_Role2 (ветка feature/role2-ai, PR ждёт ревью) · Роль 3: волк в сцене — префаб AN_Wolf, поле Player = CH_Kasym; для уровня 2 включить Start Lurking (стоит на краю, не нападает), начать охоту — `wolf.Hunt()`. Костры волк узнаёт из `GameEvents.FireLit(позиция)` и к ним ближе 3 ю не подходит. Пока нет WolfPack, все волки атакуют сами (Attack On Own) — WolfPack следующим. Жертвенную овцу — `LevelController.MarkSacrificed(index)` до `Kill()`. Общие файлы не менялись
- 2026-12-09 · FlockController: отара целиком — сам ставит овцам Касыма и центр отары; отставшая дальше 6 ю → `GameEvents.SheepLost(index)` (один раз), вернулась ближе 5 ю → `SheepReturned(index)`; после смены уровня берёт имена и погибших из GameManager.Data.sheep; SheepAgent: паника с запасом 1 ю (без дёрганья), метод `SetName`. Проверено в Play в Test_Role2 (ветка feature/role2-ai, PR ждёт ревью) · Роль 3: на сцену уровня ставить один объект FlockController (Balance = BalanceConfig, Leader = CH_Kasym) — поле Leader у овец тогда можно не задавать; Index овец 1–6 уникальные. Роль 4: значок ICON_Alert показывать по OnSheepLost(index), прятать по OnSheepReturned(index) и OnSheepDied(index). Роли 1 и 3: номер овцы 1–99 из MG_MarkSheep негде хранить (нет в OnSheepMarked и SheepRecord) — давайте решим. Общие файлы не менялись
- 2026-12-09 · SheepAgent: овца с состояниями Follow, Graze, Wander, Panic, Enclosed, Dead, хромая (isLame); префаб AN_Sheep в Prefabs/Animals; Test_Role2 с Касымом, 5 овцами и тестовым волком; проверено в Play (ветка feature/role2-ai, PR ждёт ревью) · BalanceConfig.cs: в конец добавлен блок «Sheep AI (роль 2)» (sheepFollowMin/Max, sheepGrazeDelay, sheepNameShowDistance, sheepWanderSpeedFactor, sheepReturnDistance, sheepSeparation), файл свободен. Роль 3: в сцене у каждой овцы задать Index и поле Leader = CH_Kasym (позже это будет делать FlockController); загон — `sheep.Enclose(центр, радиус)` / `Release()`, убить — `sheep.Kill()` (сама вызовет GameEvents.SheepDied). Волки для паники — компонент ThreatMarker на объекте. Имя над овцой: дочерний TMP-текст в поле Name Label, имя приходит из OnSheepMarked

---

## Роль 3 — Levels + balance + saves · Айтқали Ұлықпан

**Сейчас:** пауза: SCN_L2_Mazar готова (PR ждёт ревью); дальше SCN_L1_Aul и SCN_L3_Revenge; сборка ждёт keystore
**Меняю файлы/системы:** —
**Занял общие файлы:** —
**Входящие запросы** (сюда же — «поставь мой префаб в сцену»):
- [x] от роли 2: открой PR feature/role3-levels → main — я посмотрел ветку, конфликтов нет, сразу солью (после этого переведу SheepAgent на ваши поля Sheep, второго блока не будет)

**Сделано (новые сверху):**
- 2026-12-09 — SCN_L2_Mazar на заглушках (тайлов ещё нет): мазар с дверью, надгробие (MG_Forgive), место костра (MG_Spark), загон `SheepPen`, 8 палок `PROP_Stick` (нужно 6), дерево с местом для Орлика, Касым + CameraRig + 6 овец (№6 хромая) + FlockController, чекпоинт CP_L2_Start, темнеет за 120 с (`DuskLight` на Global Light 2D). LevelController: новое поле endCutscene (PlayableDirector) — уровень ждёт конец катсцены. Роль 4: CS_04_Forbidden и CS_05_Sleep поставлю в сцену, когда будут префабы. Роль 2: FireSource должен слушать OnFireLit — место костра в мазаре.
- 2026-12-09 — мини-игры (ветка feature/role3-levels, PR скоро): `MiniGameBase` (Open/Close, события Opened, Closed, OnSuccess, OnFail; игра на паузе), `MarkSheepGame` (OpenFor(index), RandomName(), Submit(номер, имя) → GameEvents.SheepMarked), `SheepMarkSpot` (ставится на овцу), `SparkGame` (MarkerPosition, ZoneStart/ZoneEnd, Hits, Tap(); 3 попадания → GameEvents.FireLit), `FirePlace` (6 палок → MG_Spark), `ForgiveTombstone` (удержание 2 с, событие ForgiveTombstone.Forgiven). В BalanceConfig новый блок «Mini-games». Там же Editor-меню Shal/Build и Android-настройки (Landscape, com.shalgame.shal).
- 2026-12-09 · Checkpoint + SaveSystem в Scripts/Levels: сохранение в PlayerPrefs (JSON), битое сохранение → игра с нуля и предупреждение в лог; «Попробовать снова» возвращает к последнему чекпоинту (ветка feature/role3-levels, тот же PR) · Роль 4: настройки — `SaveSystem.LoadSettings()` → SettingsData (musicVolume, sfxVolume 0..1, language kz/ru/en, vibration, buttonScale), после изменения `SaveSystem.SaveSettings(settings)`; «Продолжить» в меню — показывать, если `SaveSystem.HasSave`, уровень — `GameManager.Instance.Data.unlockedLevel`; «Новая игра» — `SaveSystem.DeleteGame()`; «С чекпоинта» и «Попробовать снова» — `LevelController.Retry()`. Роль 1: GameManager и GameData не менялись, прохождение подгружается в GameManager.Data само при запуске. Чекпоинт тоже узнаёт Касыма по тегу Player (запрос выше). Общие файлы не менялись
- 2026-12-09 · BalanceConfig: все числа из раздела «Баланс» GDD — блоки Torch, Wolves, Sheep, Levels (ветка feature/role3-levels, PR ждёт ревью) · Роль 2: волки — wolfRunSpeed, wolfLungeSpeed, wolfBiteDamage, wolfTelegraphTime, packAttackPause, wolfCircleRadiusMin/Max, wolfFearTorchRadius/FireRadius, wolfHealth; головня — torchSwings, torchSwingTime, wolfFleeTime, torchDamage; овцы — sheepSpeed, lameSpeedMultiplier (0,7), sheepLostDistance, sheepWanderChance (0,02 = 2%), lameWanderMultiplier, fogWanderMultiplier, sheepPanicWolfDistance. Таймеры уровней — блок Levels. Блоки Kasym и Cold не менялись. BalanceConfig.cs свободен (свои числа дописывать в конец)
- 2026-12-08 · ObjectiveManager + LevelController в Scripts/Levels, компилируется без ошибок (ветка feature/role3-levels, PR ещё не открыт) · Цель продвигать: `ObjectiveManager.AddProgress(id)` / `Complete(id)`; авто-цели сами считают OnSheepMarked, OnFireLit и предметы в инвентаре. Выполненная цель → `GameEvents.ObjectiveDone(id)`, все цели → `GameEvents.LevelComplete(level)` и загрузка следующей сцены. Роль 4: список целей — `ObjectiveManager.Objectives` (id, textKey LOC_, progress/required); поражение пока ловить через `LevelController.LevelLost`, кнопка «Попробовать снова» → `LevelController.Retry()`. Роль 2: перед гибелью жертвенной овцы вызвать `LevelController.MarkSacrificed(index)`. Общие файлы не менялись

---

## Роль 4 — Sound + UI + languages · Zhogibek Dariya

**Сейчас:** —
**Меняю файлы/системы:** —
**Занял общие файлы:** —
**Входящие запросы:**
- [ ] от роли 3: окна UI_NameSheep и UI_MG_Spark — логика готова в Scripts/MiniGames: MarkSheepGame (Opened/Closed, RandomName(), Submit(номер, имя)), SparkGame (MarkerPosition 0–1, ZoneStart/ZoneEnd, Hits/HitsNeeded, Tap(), OnFail = искра погасла). Ссылку на мини-игру — полем в окне; ключи LOC_Act_Mark, LOC_Act_Fire, LOC_Act_Forgive
- [x] от роли 1: кнопку «Действие» прятать с самого начала, показывать по OnInteractTargetChanged (непустой ключ) → сделано ролью 1: Prefabs/Characters/UI_TouchControls (ветка feature/role1-player), тебе делать не нужно
- [ ] от роли 1: «Уклон» = <Gamepad>/buttonEast совпадает с UI/Cancel — учти в меню
- [ ] от роли 1: посмотреть и утвердить спрайты Касыма как эталон (Art/Characters в ветке feature/role1-player)

**Сделано (новые сверху):**
- —

---

Формат строки «Сделано»: `- дата · что сделано · что нужно знать остальным`.
Формат запроса: `- [ ] от роли N: что нужно (зачем)` → выполнивший ставит `[x]` и пишет, где смотреть.
