using System.IO;
using System;
using System.Text.Json;

namespace Decoder.Core.Config;

public static class RuleSetLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static RuleSet LoadFromFile(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<RuleSet>(json, Options)
               ?? throw new InvalidOperationException("Не удалось загрузить RuleSet");
    }
}
