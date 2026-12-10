# Қарт (QART) — Құпиялылық саясаты · Политика конфиденциальности · Privacy Policy

Күні / Дата / Date: 2026-12-09
Әзірлеуші / Разработчик / Developer: Daniel Game Corporation (студенттік жоба / студенческий проект / student project)

---

## Қазақша

**Қысқасы: ойын сіз туралы ешқандай деректі жинамайды және ешқайда жібермейді.**

1. **Не сақталады.** Ойын тек телефонның ішінде (Unity PlayerPrefs) мыналарды сақтайды:
   - қай деңгейге дейін жеткеніңіз және соңғы бақылау нүктесі;
   - қойларға өзіңіз берген аттар мен нөмірлер, қай қойлар тірі қалғаны;
   - баптаулар: тіл, дыбыс қаттылығы, батырмалардың өлшемі.
2. **Ешқайда жіберілмейді.** Ойын интернетке қосылмайды. Сервер, аккаунт, жарнама, аналитика, қателер туралы есептер жоқ.
3. **Рұқсаттар.** Ойын камераны, микрофонды, контактілерді, орналасуды, файлдарды сұрамайды.
4. **Балалар.** Ойын жеке деректерді жинамайтындықтан, кез келген жастағы ойыншыға қауіпсіз.
5. **Деректерді өшіру.** Бас мәзірдегі «Ойнау» → «Иә» сақталған ойынды өшіреді. Барлығын өшіру үшін — қолданбаны жойыңыз немесе телефон баптауларында оның деректерін тазалаңыз.
6. **Өзгерістер.** Саясат өзгерсе, жаңа нұсқа осы бетте жаңа күнімен жарияланады.

---

## Русский

**Коротко: игра не собирает о вас никаких данных и никуда их не отправляет.**

1. **Что хранится.** Игра хранит только на самом телефоне (Unity PlayerPrefs):
   - до какого уровня вы дошли и последний чекпоинт;
   - имена и номера, которые вы сами дали овцам, и какие овцы живы;
   - настройки: язык, громкость, размер кнопок.
2. **Ничего не отправляется.** Игра не подключается к интернету. Нет серверов, аккаунтов, рекламы, аналитики и отчётов о сбоях.
3. **Разрешения.** Игра не запрашивает камеру, микрофон, контакты, местоположение и доступ к файлам.
4. **Дети.** Игра не собирает персональные данные, поэтому безопасна для игроков любого возраста.
5. **Удаление данных.** В главном меню «Играть» → «Да» удаляет сохранённую игру. Чтобы удалить всё — удалите приложение или очистите его данные в настройках телефона.
6. **Изменения.** Если политика изменится, новая версия появится на этой странице с новой датой.

---

## English

**In short: the game collects no data about you and sends nothing anywhere.**

1. **What is stored.** The game stores only on your phone (Unity PlayerPrefs):
   - the level you reached and the last checkpoint;
   - the names and numbers you gave the sheep, and which sheep are alive;
   - settings: language, volume, button size.
2. **Nothing is sent.** The game does not connect to the internet. There are no servers, accounts, ads, analytics or crash reports.
3. **Permissions.** The game does not ask for camera, microphone, contacts, location or file access.
4. **Children.** The game collects no personal data, so it is safe for players of any age.
5. **Deleting data.** In the main menu, "Play" → "Yes" deletes the saved game. To delete everything, uninstall the app or clear its data in the phone settings.
6. **Changes.** If this policy changes, the new version will be published on this page with a new date.

---

### Для команды: на чём основан текст (проверено 2026-12-09)

| Что написано | Где проверить |
| --- | --- |
| Сохранение только в PlayerPrefs | `Scripts/Levels/SaveSystem.cs` |
| Аналитика, Crash Reporting, Performance Reporting выключены | `ProjectSettings/UnityConnectSettings.asset` (`m_Enabled: 0`) |
| Интернет не нужен | `ProjectSettings.asset`: `ForceInternetPermission: 0`; в коде нет сетевых запросов |
| Нет рекламы и покупок | пакетов Ads / IAP нет в `Packages/manifest.json` (встроенный модуль `unityanalytics` там есть, но выключен в UnityConnectSettings) |

Если кто-то добавит сеть, рекламу или аналитику — этот файл нужно обновить до сборки.
Для Google Play: опубликовать этот текст как страницу (например, GitHub Pages или Google Docs «доступ по ссылке») и вставить ссылку в Play Console → Политика конфиденциальности. В анкете «Безопасность данных» отвечать: данные не собираются и не передаются.
