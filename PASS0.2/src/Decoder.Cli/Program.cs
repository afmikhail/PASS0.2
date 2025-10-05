using System;
using System.IO;
using System.Text.RegularExpressions;
using Decoder.Core.Config;
using Decoder.Core.Parsing;
using Decoder.Core.References;
using Decoder.Core.Rules;

var cfgPath = args.Length >= 2 && (args[0] == "--rules" || args[0] == "-r")
    ? args[1]
    : Path.Combine(AppContext.BaseDirectory, "rules.ru.json");

var inputPath = args.Length >= 4 && (args[2] == "--input" || args[2] == "-i")
    ? args[3]
    : null;

var raw = inputPath != null ? File.ReadAllText(inputPath) : ReadAllFromStdin();

// 1) Режем вход: верх — сама телега, низ — справка/расписание
var (telegramText, scheduleText) = SplitInput(raw);

// 2) Грузим правила 8
var ruleSet = RuleSetLoader.LoadFromFile(cfgPath);

// 3) Строим справочник станций ТОЛЬКО по расписанию
var stations = ScheduleDirectory.FromText(scheduleText);

// 4) Парсим ТОЛЬКО текст телеграммы
var parser = new TelegramTextParser(ruleSet);
var intents = parser.Parse(telegramText);

// 5) Запускаем генератор
var engine = new RulesEngine(ruleSet, stations, new FakeTopology());
var lines = engine.Generate(intents);

foreach (var l in lines) Console.WriteLine(l);

// --- helpers ---------------------------------------------------------------

static (string telegram, string schedule) SplitInput(string src)
{
// Пытаемся найти явный маркер начала справки
var m1 = Regex.Match(src, @"^\s*РАСПИСАНИЕ ДВИЖЕНИЯ ПОЕЗДА\b.*$", RegexOptions.Multiline);
if (m1.Success) return (src[..m1.Index].Trim(), src[m1.Index..]);

// Фолбэк: первая строка с 7-значным кодом станции — начало таблицы
var m2 = Regex.Match(src, @"^\s*\d{7}\s+[A-ZА-ЯЁ]", RegexOptions.Multiline);
if (m2.Success) return (src[..m2.Index].Trim(), src[m2.Index..]);

// Если справки нет — парсим весь текст как телеграмму
return (src, "");
}

static string ReadAllFromStdin()
{
using var sr = new StreamReader(Console.OpenStandardInput());
return sr.ReadToEnd();
}

sealed class FakeTopology : ITrainTopology
{
    public bool IsCarOnPartialRoute(string trainN, string? thread, string carNumber) => true;
}

// Делает справочник из блока расписания (оставь как у тебя было)
static class ScheduleDirectory
{
    public static IStationDirectory FromText(string source)
    {
        var byCode = new Dictionary<string, string>();
        var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Берём ТОЛЬКО строки таблицы с кодом станции
        var rxRow = new Regex(@"^\s*(?<code>\d{7})\s+(?<name>[A-ZА-ЯЁ0-9\-\s\.]+?)\s+\d", RegexOptions.Multiline);
        foreach (Match m in rxRow.Matches(source))
        {
            var code = m.Groups["code"].Value;
            var name = NormalizeName(m.Groups["name"].Value);
            if (!byCode.ContainsKey(code)) byCode[code] = name;
            if (!byName.ContainsKey(name)) byName[name] = code;
        }
        return new InMemoryStationDirectory(byCode, byName);
    }

    static string NormalizeName(string s)
    {
        s = s.Replace("_", " ").Trim();
        s = Regex.Replace(s, @"\s{2,}", " ");
        return s;
    }





/// <summary>
/// Локальная реализация IStationDirectory, полностью реализующая интерфейс.
/// Хранит двунаправленные словари "код→имя" и "имя→код".
/// </summary>
private sealed class RuntimeStationDirectory : IStationDirectory
    {
        private readonly Dictionary<string, string> _codeToName;
        private readonly Dictionary<string, string> _nameToCode;

        public RuntimeStationDirectory(
            Dictionary<string, string> codeToName,
            Dictionary<string, string> nameToCode)
        {
            _codeToName = codeToName;
            _nameToCode = nameToCode;
        }

        // --- обязательные члены интерфейса ---

        public string ResolveCode(string name)
        {
            var key = NormalizeKey(name);
            if (_nameToCode.TryGetValue(key, out var code))
                return code;

            throw new KeyNotFoundException($"Не найден код станции для «{name}».");
        }

        public (string from, string to) ResolveSection(string fromName, string toName)
            => (ResolveCode(fromName), ResolveCode(toName));

        public bool TryGetCodeByName(string name, out string code)
            => _nameToCode.TryGetValue(NormalizeKey(name), out code!);

        public bool TryGetNameByCode(string code, out string name)
            => _codeToName.TryGetValue(code, out name!);

        // --- нормализация ключа имени для словаря ---
        static string NormalizeKey(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            s = s.Replace('ё', 'е').Replace('Ё', 'Е');
            s = s.Replace("_", " ").Replace("-", " ");
            s = Regex.Replace(s, @"\s{2,}", " ").Trim();
            return s;
        }
    }
}
