# «Шал» — пиксельная 2D-игра для Android

Финальный проект курса Game Development Fundamentals (CSS4008), Narxoz University.
Сюжетная игра-выживание по мотивам казахского фильма «Шал» (2012): старый пастух ведёт отару через степь и спасает её от мести волков.

## Команда

| Роль | Часть | Имя | ИИ-агент | Ветка |
| --- | --- | --- | --- | --- |
| 1 | Player + controls | Балтабай Алмасбек | Claude Code (Claude Pro) | `feature/role1-player` |
| 2 | Enemies + AI | Мейрам Даниял | Claude Code (Claude Pro) | `feature/role2-ai` |
| 3 | Levels + balance + saves | Айтқали Ұлықпан | Claude Code (Claude Pro) | `feature/role3-levels` |
| 4 | Sound + UI + languages | Zhogibek Dariya | Codex + ChatGPT (ChatGPT Plus) | `feature/role4-ui` |

Claude Code сам читает `CLAUDE.md`, Codex сам читает `AGENTS.md` — правила одни и те же.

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
| `CLAUDE.md` | то же для Claude Code (ссылается на AGENTS.md) |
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
| — | — | — | — | — |
