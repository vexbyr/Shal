using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Shal
{
    // Переводчик: читает таблицу Resources/Localization.csv (key,kz,ru,en) и отдаёт тексты в LocKey.
    // Создаётся сам до загрузки первой сцены. Менять язык: GameEvents.LanguageChanged("kz"/"ru"/"en").
    public static class LocalizationManager
    {
        private static readonly string[] Languages = { "kz", "ru", "en" };

        // key → строки [kz, ru, en]; пустая ячейка = null
        private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
        private static readonly HashSet<string> warned = new HashSet<string>();

        public static string CurrentLanguage { get; private set; } = "ru";
        public static int KeyCount => table.Count;
        public static int MissingKeyCount => warned.Count;
        public static IReadOnlyCollection<string> MissingKeys => warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            warned.Clear(); // Domain Reload выключен: статические поля живут между запусками Play
            Load();
            CurrentLanguage = SaveSystem.LoadSettings().language;
            LocKey.Translator = Get;
            // Подписываемся раньше всех LocKey (они подписываются при включении сцены),
            // поэтому язык уже новый, когда они перерисуют текст.
            GameEvents.OnLanguageChanged -= HandleLanguageChanged;
            GameEvents.OnLanguageChanged += HandleLanguageChanged;
        }

        private static void HandleLanguageChanged(string language)
        {
            CurrentLanguage = language;
        }

        // Перевод ключа. Нет ключа или ячейки → null (LocKey покажет русский запасной текст).
        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key) || !table.TryGetValue(key, out string[] row))
            {
                Warn(key);
                return null;
            }

            int index = System.Array.IndexOf(Languages, CurrentLanguage);
            string text = index >= 0 ? row[index] : null;
            if (string.IsNullOrEmpty(text))
            {
                text = row[1]; // нет перевода → русский
            }

            if (string.IsNullOrEmpty(text))
            {
                Warn(key);
                return null;
            }
            return text;
        }

        private static void Warn(string key)
        {
            if (warned.Add(key ?? ""))
            {
                Debug.LogWarning("Localization: нет перевода для ключа '" + key + "'");
            }
        }

        private static void Load()
        {
            table.Clear();
            TextAsset asset = Resources.Load<TextAsset>("Localization");
            if (asset == null)
            {
                Debug.LogWarning("Localization: файл Resources/Localization.csv не найден");
                return;
            }

            List<List<string>> rows = ParseCsv(asset.text);
            for (int i = 1; i < rows.Count; i++) // строка 0 — заголовок
            {
                List<string> cells = rows[i];
                if (cells.Count == 0 || string.IsNullOrWhiteSpace(cells[0]))
                {
                    continue;
                }

                string[] values = new string[3];
                for (int c = 0; c < 3; c++)
                {
                    string cell = c + 1 < cells.Count ? cells[c + 1] : "";
                    values[c] = string.IsNullOrEmpty(cell) ? null : cell.Replace("\\n", "\n");
                }
                table[cells[0].Trim()] = values;
            }
        }

        // Маленький разбор CSV: запятые и кавычки внутри "...", "" = одна кавычка.
        public static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (quoted)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else { quoted = false; }
                    }
                    else { cell.Append(ch); }
                }
                else if (ch == '"') { quoted = true; }
                else if (ch == ',') { row.Add(cell.ToString()); cell.Length = 0; }
                else if (ch == '\n' || ch == '\r')
                {
                    if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') { i++; }
                    row.Add(cell.ToString()); cell.Length = 0;
                    rows.Add(row); row = new List<string>();
                }
                else { cell.Append(ch); }
            }

            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                rows.Add(row);
            }
            return rows;
        }

        // Все ключи таблицы (для проверки в редакторе).
        public static IEnumerable<string> AllKeys() { if (table.Count == 0) Load(); return table.Keys; }
        public static string[] Row(string key) { if (table.Count == 0) Load(); return table.TryGetValue(key, out var r) ? r : null; }
    }
}
