using System.Collections.Generic;
using System;
using System.Text;

namespace Decoder.Core.Domain;

public sealed class KeyBag
{
    private readonly Dictionary<string, string> _kv = new(StringComparer.Ordinal);

    public void Set(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        _kv[key] = value;
    }

    public bool Has(string key) => _kv.ContainsKey(key);
    public string? Get(string key) => _kv.TryGetValue(key, out var v) ? v : null;
    public IEnumerable<string> Keys => _kv.Keys;

    public string BuildOrdered(IEnumerable<string> order)
    {
        var sb = new StringBuilder();
        foreach (var k in order)
        {
            if (_kv.TryGetValue(k, out var v))
            {
                if (k is "P" or "S" or "R") // эти печатаем как есть (без префикса)
                    sb.Append($"{k}{v} ");
                else
                    sb.Append($"{k}{v} ");
            }
        }
        return sb.ToString().TrimEnd();
    }
}
