using Decoder.Core.References;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

sealed class InMemoryStationDirectory : IStationDirectory
{
    private readonly Dictionary<string, string> _codeToName;
    private readonly Dictionary<string, string> _nameToCode; // с нормализацией и защитой от дублей

    public InMemoryStationDirectory(Dictionary<string, string> codeToName,
                                    Dictionary<string, string> nameToCode)
    {
        // Сохраняем «как есть»
        _codeToName = codeToName;

        // Строим name->code с нормализацией имён и защитой от коллизий
        _nameToCode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in nameToCode)
        {
            var norm = NormalizeKey(kv.Key);
            if (!_nameToCode.ContainsKey(norm))
                _nameToCode[norm] = kv.Value;
        }
    }

    // ===== Реализация IStationDirectory =====

    public bool TryGetCodeByName(string name, out string code)
    {
        name = NormalizeKey(name);

        if (_nameToCode.TryGetValue(name, out code))
            return true;

        // Частичное совпадение (например, "ВОЛГОГРАД" для "ВОЛГОГР 1")
        var hit = _nameToCode.Keys.FirstOrDefault(k =>
               k.Equals(name, StringComparison.OrdinalIgnoreCase)
            || k.Contains(name, StringComparison.OrdinalIgnoreCase)
            || name.Contains(k, StringComparison.OrdinalIgnoreCase));

        if (hit != null)
        {
            code = _nameToCode[hit];
            return true;
        }

        code = default!;
        return false;
    }

    public bool TryGetNameByCode(string code, out string name)
        => _codeToName.TryGetValue(code, out name);

    // ⚠️ Требуемый интерфейсом метод
    public string ResolveCode(string name)
    {
        if (TryGetCodeByName(name, out var code))
            return code;

        throw new KeyNotFoundException($"Не найден код станции для «{name}».");
    }

    // Удобный helper: одна строка “FROM — TO”
    public (string from, string to) ResolveSection(string rawFromTo)
    {
        var parts = Regex.Split(rawFromTo, @"\s*[–—-]\s*");
        if (parts.Length >= 2
            && TryGetCodeByName(parts[0], out var from)
            && TryGetCodeByName(parts[1], out var to))
        {
            return (from, to);
        }

        throw new KeyNotFoundException(
            $"Не удалось распознать участок «{rawFromTo}». " +
            $"Проверьте, что обе станции есть в таблице расписания.");
    }

    // Helper с двумя именами
    public (string from, string to) ResolveSection(string fromName, string toName)
    {
        if (TryGetCodeByName(fromName, out var from) &&
            TryGetCodeByName(toName, out var to))
            return (from, to);

        throw new KeyNotFoundException(
            $"Не удалось распознать участок «{fromName} — {toName}».");
    }

    // ===== Нормализация ключа имени =====

    static string NormalizeKey(string s)
    {
        s = (s ?? "").ToUpperInvariant();
        s = s.Replace('_', ' ').Replace('.', ' ').Trim();
        s = Regex.Replace(s, @"\s{2,}", " ");
        s = Regex.Replace(s, @"\s+(\d+)$", "");            // убираем хвостовые номера « 1»
        s = Regex.Replace(s, @"\bВОЛГОГР\b", "ВОЛГОГРАД"); // алиас
        return s;
    }
}
