using System.Collections.Generic;
using System;
using System.Text.RegularExpressions;
using Decoder.Core.Config;
using Decoder.Core.Domain;

namespace Decoder.Core.Parsing;

public sealed class TelegramTextParser
{
    private readonly RuleSet _rules;

    public TelegramTextParser(RuleSet rules) => _rules = rules;

    public List<TelegramIntent> Parse(string text)
    {
        var intents = new List<TelegramIntent>();
        foreach (var p in _rules.Lexicon.Patterns)
        {
            var rx = new Regex(p.Regex, RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);
            var m = rx.Match(text);
            if (p.Name == "date_single")
            {
                Console.WriteLine($"[DEBUG] Pattern: {p.Regex}");
                Console.WriteLine($"[DEBUG] Text around 'отпр': {text.Substring(text.IndexOf("отпр"), 20)}");
                Console.WriteLine($"[DEBUG] Match success: {m.Success}");
                if (m.Success)
                {
                    Console.WriteLine($"[DEBUG] Groups: d={m.Groups["d"].Value}, m={m.Groups["m"].Value}");
                }
            }

            
            if (!m.Success) continue;

            foreach (var e in p.Emit)
            {
                // простейшая проверка on/off по when (наличие непустой группы)
                if (!string.IsNullOrWhiteSpace(e.When))
                {
                    if (e.When.Contains("len(") && e.Args != null)
                    {
                        // Примитивно: len($thread)>0
                        var group = ExtractGroupName(e.When);
                        if (group is not null)
                        {
                            var gval = m.Groups[group].Value;
                            if (gval.Length == 0) continue;
                        }
                    }
                }

                var args = new Dictionary<string, string>(StringComparer.Ordinal);
                if (e.Args != null)
                {
                    foreach (var (k, v) in e.Args)
                    {
                        if (v.StartsWith("$"))
                        {
                            var g = v[1..];
                            args[k] = m.Groups[g].Value;
                        }
                        else
                        {
                            args[k] = v;
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(e.Intent))
                    intents.Add(new TelegramIntent(e.Intent!, args));
            }
        }
        return intents;
    }

    private static string? ExtractGroupName(string when)
    {
        // очень простой парсер "len($thread)>0" -> thread
        var rx = new Regex(@"\$([A-Za-z_]\w*)");
        var m = rx.Match(when);
        return m.Success ? m.Groups[1].Value : null;
    }
}
