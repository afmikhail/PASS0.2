using System.Collections.Generic;
using System.Linq;
using System;
using System.Text;

namespace Decoder.Core.References;

public sealed class InMemoryStationDirectory : IStationDirectory
{
    private readonly Dictionary<string, string> _nameToCode = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryStationDirectory(IEnumerable<(string name, string code)> items)
    {
        foreach (var (name, code) in items)
            _nameToCode[Normalize(name)] = code;
    }

    public string? ResolveCode(string name)
    {
        _nameToCode.TryGetValue(Normalize(name), out var code);
        return code;
    }

    public (string? from, string? to) ResolveSection(string fromName, string toName)
        => (ResolveCode(fromName), ResolveCode(toName));

    private static string Normalize(string s)
        => new string(s.Where(ch => !char.IsWhiteSpace(ch) && ch != '–' && ch != '-').ToArray()).ToUpperInvariant();
}
