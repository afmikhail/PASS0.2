using System.Collections.Generic;
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Decoder.Core.Parsing;

public static class Normalizers
{
    public static string DateToDdMm(string d, string m)
    {
        var dd = int.Parse(d, CultureInfo.InvariantCulture).ToString("00");
        var mm = int.Parse(m, CultureInfo.InvariantCulture).ToString("00");
        return $"{dd}{mm}";
    }

    public static string DateRangeToDdMm(string d1, string m1, string d2, string m2)
        => $"{DateToDdMm(d1, m1)}-{DateToDdMm(d2, m2)}";

    public static string NormalizeSeats(string raw)
    {
        var cleaned = Regex.Replace(raw, @"\s+", "");

        var parts = cleaned.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var norm = new List<string>(parts.Length);

        foreach (var p in parts)
        {
            var range = p.Split('-');
            if (range.Length == 2)
            {
                var from = int.Parse(range[0]).ToString();
                var to = int.Parse(range[1]).ToString();
                norm.Add($"{from}-{to}");
            }
            else
            {
                var num = int.Parse(p).ToString();
                norm.Add($"{num}-{num}");
            }
        }
        // Возвращаем БЕЗ префикса M - он добавится в P06Command
        return string.Join(",", norm);
    }

    public static bool IsStationCode(string? s) => !string.IsNullOrWhiteSpace(s) && Regex.IsMatch(s, @"^\d{7}$");
    public static bool IsPercentZ(string s) => Regex.IsMatch(s, @"^(\d{1,3})(\/\d{1,3})?$") || Regex.IsMatch(s, @"^(\d{1,3}\/|\/\d{1,3})$");
    public static bool IsHold(string s) => Regex.IsMatch(s, @"^G\d{2}$");
    public static bool IsHoldTerm(string? s) => string.IsNullOrEmpty(s) || Regex.IsMatch(s!, @"^\/(\d+(Д|Ч|М)|0|99999|\-\d+(Д|Ч))$");
}