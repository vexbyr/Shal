# Правила агента

Перед любой работой прочитай и выполняй правила из этих файлов:

@AGENTS.md
@TASKS.md

`STATUS.md` читай свежим в начале каждой сессии (из папки `../Shal-status` после `git pull`), а не из этой ветки — здесь он может быть устаревшим.
Дизайн-документ с ID, размерами, балансом и событиями: `docs/GDD.md` — читай нужные разделы перед каждой задачей.

Коротко:
1. Спроси роль (1–4) и имя, если их не назвали.
2. Проверь, что `git status` чистый; `git fetch` и влей `origin/main` в свою ветку.
3. Прочитай свежий `STATUS.md`: не занято ли то, что ты будешь менять.
4. Объяви начало в своей секции `STATUS.md` и запушь его в `main` (из `../Shal-status`).
5. Работай только в своих папках и своей ветке. Сцены `SCN_*` — только роль 3.
6. В конце: push ветки, Pull Request, своя секция `STATUS.md` («Сделано» + что нужно знать остальным), запись в `DECISIONS.md`, короткое сообщение для чата команды.
7. Объясняй код просто: человеку его защищать.

## Навыки (skills) — используй их

Навыки Unity подключены к агенту автоматически. Перед задачей из таблицы прочитай нужный навык и делай по нему, а не по памяти: они новее твоих знаний. Если подключён UnityMCP — проверяй результат в редакторе через него (Console, Play).

| Задача | Навык |
| --- | --- |
| Pixel Perfect Camera, размытые или дрожащие пиксели | `2d-pixel-perfect` |
| Rigidbody2D, коллайдеры, триггеры | `create-2d-physics` |
| Нарезка спрайт-листов, pivot | `sprite-editor`, `sprite-segment-3x3grid` |
| Sprite Atlas | `manage-sprite-atlas` |
| Тайлсеты, Tile Palette, Rule Tile | `create-tile-palette-or-rule-tiles` |
| Любой UI: меню, HUD, кнопки | сначала `ui`, затем `ui-ugui` или `ui-uitk` |
| Шрифты TextMeshPro, казахские буквы | `optimize-text-mesh-pro` |
| Языки kz/ru/en, Unity Localization | `localize-unity-project` |
| Audio Mixer, громкость | `audio-setup-mixers`, `optimize-audio` |
| Свет и эффекты URP (Volume, bloom) | `urp-postprocessing` |
| Полировка: «сочность», звук, меню, сохранения | `craft-game-floors` |
| Пакеты Unity | `unity-package-management` |
| Найти объекты и ассеты в редакторе | `generate-editor-search-query` |
| Сборка, тесты, команды Unity из терминала | `unity-cli` |
| Проверка проекта перед сборкой (Project Auditor) | `project-auditor-fixes` |

Полный каталог навыков Unity — плагин `unity@unity-agent-plugin` (агент предложит установить его при первом запуске в этой папке; соглашайся).
