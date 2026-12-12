# «Қарт» (QART) — пиксельная 2D-игра для Android

Внутреннее имя проекта, репозитория и namespace в коде — `Shal` (не меняли, чтобы ничего не сломать).

Финальный проект курса Game Development Fundamentals (CSS4008), Narxoz University.
Сюжетная игра-выживание по мотивам казахского фильма «Шал» (2012): старый пастух ведёт отару через степь и спасает её от мести волков.

## Команда

| Роль | Часть | Имя | ИИ-агент | Ветка |
| --- | --- | --- | --- | --- |
| 1 | Player + controls | Балтабай Алмасбек | ИИ-агент | `feature/role1-player` |
| 2 | Enemies + AI | Мейрам Даниял | ИИ-агент | `feature/role2-ai` |
| 3 | Levels + balance + saves | Айтқали Ұлықпан | ИИ-агент | `feature/role3-levels` |
| 4 | Sound + UI + languages | Zhogibek Dariya | Codex + ChatGPT (ChatGPT Plus) | `feature/role4-ui` |


Капитан: Балтабай Алмасбек. Команда: Daniel Game Corporation.

## Версия и платформа

- **Unity 6.3 LTS, точная версия: `6000.3.30f1`** — у всех должна быть ровно эта версия
- Шаблон Universal 2D (URP), платформа Android
- Пакеты: Input System, Cinemachine, Timeline, Localization, 2D Pixel Perfect
- Разрешение игры 320×180, Pixel Perfect Camera; ориентация Landscape

## Как начать

Пошагово — в `SETUP.md`. Порядок работы для людей и ИИ-агентов — в `AGENTS.md`.

## Файлы в корне

| Файл | Зачем |
| --- | --- |
| `SETUP.md` | пошаговая настройка: от нуля до параллельной работы |
| `AGENTS.md` | правила работы для любого ИИ-агента и человека |
| `STATUS.md` | кто что делает сейчас, занятые файлы, запросы, сделанное |
| `TASKS.md` | задачи по ролям |
| `DECISIONS.md` | решения и заметки о работе с ИИ |
| `docs/GDD.md` | дизайн-документ: сюжет, ID, размеры, баланс, события |
| `.gitignore`, `.gitattributes` | что не попадает в Git; одинаковые переводы строк на Windows и Mac |

## Сборка

Собирает роль 3. Keystore и пароль **не хранятся в репозитории** (см. `.gitignore`). Выход: `Shal.apk` для установки на телефоны, `Shal.aab` для сдачи.

## Лицензии ассетов

Каждый, кто добавил ассет, сразу пишет строку сюда.

| Файл / ID | Источник (сервис, автор, сайт) | Лицензия | Кто добавил | Дата |
| --- | --- | --- | --- | --- |
| SPR_Kasym_Idle.png, SPR_Kasym_Walk.png, SPR_Kasym_Kneel.png | PixelLab (pixellab.ai), доработано скриптом | Права у автора, коммерческое использование разрешено (ToS PixelLab, п. 3.3) | Алмасбек (роль 1) | 2026-12-08 (Kneel — 2026-12-09) |
| SPR_Kasym_Swing.png, SPR_Kasym_Dodge.png, SPR_Kasym_Hurt.png | PixelLab (pixellab.ai), доработано скриптом | Права у автора, коммерческое использование разрешено (ToS PixelLab, п. 3.3) | Алмасбек (роль 1) | 2026-12-09 |
| Art/UI/Fonts/PressStart2P.ttf (+ PressStart2P SDF) | Press Start 2P, The Press Start 2P Project Authors (cody@zone38.net), скачано из github.com/google/fonts | SIL Open Font License 1.1 (Art/UI/Fonts/PressStart2P_OFL.txt) | Алмасбек (роль 1) | 2026-12-09 |
| ITEM_Paint/Knife/Flint/Stick/Brand/Brush.png (Art/Items), UI_Heart_Full.png, UI_Heart_Empty.png, UI_Snowflake.png (Art/UI) | PixelLab (pixellab.ai) + доработка вручную | Права у автора, коммерческое использование разрешено (ToS PixelLab, п. 3.3) | Алмасбек (роль 1) | 2026-12-09 |
| Art/Icons/ICON_*.png (25 иконок облачков) | Нарисованы вручную по пикселям (роль 2), без генератора | Авторские, лицензии не нужны | Даниял (роль 2) | 2026-12-09 |
| SPR_NPC_*.png, SPR_Lamb_Placeholder.png (жители аула и ягнёнок) | Нарисованы ИИ попиксельно скриптом по палитре Арт-гайда, без генераторов картинок | Авторские, лицензии не нужны | Алмасбек (роль 1) | 2026-12-10 |
| docs/store/icon_512.png (иконка игры) | Основа портрета — PixelLab (pixellab.ai), доработано в команде | по условиям PixelLab | Алмасбек (роль 1) | 2026-12-10 |
| Art/Characters/Portraits/SPR_Portrait_*.png (5 портретов диалога) | PixelLab (pixellab.ai), переведены в палитру Арт-гайда, пиксели подправлены | Права у автора, коммерческое использование разрешено (ToS PixelLab, п. 3.3) | Даниял (роль 2) | 2026-12-12 |
| SPR_Wolf_*.png, AN_Wolf.png, SPR_Orlik_Idle.png, AN_Horse_Orlik.png | Эскизы PixelLab (pixellab.ai), кадры нарисованы попиксельно по эскизам | Права у автора, коммерческое использование разрешено (ToS PixelLab, п. 3.3) | Даниял (роль 2) | 2026-12-12 |
| SPR_Lamb_Idle.png, SPR_Lamb_Walk.png | Нарисованы попиксельно по образцу овцы, без генератора | Авторские, лицензии не нужны | Даниял (роль 2) | 2026-12-12 |
| Assets/TextMesh Pro | TMP Essential Resources из пакета Unity uGUI (в нём шрифт Liberation Sans и эмодзи EmojiOne, см. Sprites/EmojiOne Attribution.txt) | Unity Companion License; Liberation Sans — SIL OFL | Алмасбек (роль 1) | 2026-12-09 |
| Audio/Clips/SFX_* (звуки и пиканье) | Звуковые эффекты: ElevenLabs (elevenlabs.io), бесплатный тариф — только некоммерческое использование. Пиканье персонажей — собственный синтез. | ElevenLabs Free — некоммерческое использование; пиканье — авторское | Алмасбек (роль 1) | 2026-12-10 |
