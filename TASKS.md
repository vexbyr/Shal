# TASKS.md — задачи по ролям

Порядок сверху вниз. Отмечайте [x], когда задача слита в `main`. Детали каждой задачи — в `docs/GDD.md` (раздел указан в скобках).
Обязательная версия: уровни 1–3. Уровень 4 и всё из раздела «Расширения» — только после 8 декабря, если уровни 1–3 работают на телефонах.

## Общие задачи команды

- [ ] 5 дек — все: установка по SETUP.md (шаг 1); роль 1 — проект, репозиторий и скелет (шаг 2); остальные — клон и `git worktree` (шаг 3)
- [ ] 5 дек — роль 4: эталонный спрайт `SPR_Kasym_Idle` + файл палитры `Art/shal_palette.png` (Арт-гайд)
- [ ] 8 дек — роль 3: первая подписанная сборка, установка на 3 телефона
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

## Роль 2 — Enemies + AI

- [ ] `SheepAgent`: состояния Follow, Graze, Wander, Panic, Enclosed, Dead; имя и номер над головой (Животные) — состояния в main (PR #8), осталась надпись над головой (ждём шрифт с казахскими буквами от роли 4)
- [x] `FlockController`: отара следует за Касымом, учёт отставших → `OnSheepLost/OnSheepReturned`
- [x] Хромая овца (`isLame`): скорость ×0,7, Wander ×2
- [ ] `FireSource`: тепло, Light2D, граница для волков
- [x] `WolfAI`: Lurk, Circle, Telegraph (красный контур 0,6 с), Lunge, Bite, Flee, Dead
- [ ] `WolfPack`: 2–4 волка, атакует не больше одного
- [ ] `CombatSystem`: взмах головнёй (3 взмаха, Flee 3 с), уклон
- [ ] Проверка 30+ FPS на телефоне, Profiler-скриншот
- [ ] (уровень 4) бой 1×1: полоски здоровья, урон головни 1

## Роль 3 — Levels + balance + saves

- [x] `BalanceConfig` со всеми числами из раздела «Баланс»
- [x] `ObjectiveManager` + `LevelController`: цели уровня, победа и поражение, переход между уровнями
- [x] `Checkpoint` + `SaveSystem` (PlayerPrefs, JSON): уровень, чекпоинт, овцы, настройки; битый файл → начать заново без падения
- [x] `MiniGameBase` + `MarkSheepGame` (MG_MarkSheep), `SparkGame` (MG_Spark), удержание у надгробия (MG_Forgive)
- [ ] Каждый день: слить готовые PR после ревью, расставить в сценах префабы других ролей (запросы в своей секции STATUS.md)
- [ ] Сцена `SCN_L2_Mazar` целиком (6–7 дек)
- [ ] Сцены `SCN_L1_Aul` и `SCN_L3_Revenge` (жертва хромой овцы, шкала «Опасность»)
- [ ] Keystore (НЕ в репозиторий), Player Settings: Landscape, IL2CPP, ARM64; APK + AAB
- [ ] Политика конфиденциальности (данные только на телефоне, рекламы нет)
- [ ] (уровень 4) `SCN_L4_FireCircle`, `IgniteGame`

## Роль 4 — Sound + UI + languages

- [ ] Палитра, эталонный спрайт, проверка всех ассетов по чеклисту (Арт-гайд, Генерация ИИ)
- [ ] `UIManager`: `UI_MainMenu`, `UI_HUD`, `UI_Pause`, `UI_Settings`, `UI_Win/UI_Lose`, тач-кнопки 48×48 dp, Safe Area (UI-экраны)
- [ ] `LocalizationManager`: все строки как `LOC_` ключи, kz/ru/en, выбор языка сохраняется
- [ ] `BubbleSystem` + `BubbleLibrary`: рамки Say/Think/Memory, 24 иконки `ICON_`, пиканье
- [ ] `AudioManager`: музыка и SFX, громкость из настроек (Звук и музыка)
- [ ] `CutsceneDirector` и катсцены CS_01–CS_07, CS_10 в Timeline — каждая как префаб `Prefabs/Cutscenes/CS_XX` со своими актёрами; в сцену ставит роль 3 (Катсцены)
- [ ] `UI_Credits` с именами овец
- [ ] Иконка 512×512, скриншоты, черновик страницы магазина, слайды PDF
