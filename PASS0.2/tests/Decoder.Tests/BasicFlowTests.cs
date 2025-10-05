using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Decoder.Core.Config;
using Decoder.Core.Parsing;
using Decoder.Core.References;
using Decoder.Core.Rules;
using Xunit;

public class BasicFlowTests
{
    private readonly RuleSet _rules;
    private readonly IStationDirectory _stations;

    public BasicFlowTests()
    {
        _rules = RuleSetLoader.LoadFromFile(
            Path.Combine(AppContext.BaseDirectory, "../../../../../src/Decoder.Cli/rules.ru.json"));

        // пары (Название станции, Код)
        var pairs = new (string name, string code)[]
        {
            ("Каменск-Уральский","2030240"),
            ("Сургут","2030900"),
            ("Волгоград1","2020500"),
            ("Анапа","2064000"),
            ("2014720","2014720") // служебная запись для U
        };

        // Готовим словари для InMemoryStationDirectory( codeToName, nameToCode )
        var codeToName = pairs.ToDictionary(p => p.code, p => p.name);
        var nameToCode = pairs.ToDictionary(p => NormalizeName(p.name), p => p.code,
            StringComparer.OrdinalIgnoreCase);

        _stations = new InMemoryStationDirectory(codeToName, nameToCode);
    }

    [Fact]
    public void RemoveHold_OpenSeats_BySection()
    {
        var text =
            "Прошу снять бронь 09. Поезд 147ЖА, отпр 11/4, вагон 21, места 18,20-24 в свободную продажу на участке Каменск-Уральский — Сургут.";

        var parser = new TelegramTextParser(_rules);
        var intents = parser.Parse(text);

        var engine = new RulesEngine(_rules, _stations, new TopologyAlwaysPartial());
        var lines = engine.Generate(intents);

        Assert.Collection(lines,
            s => Assert.StartsWith("P06 S16M F", s),
            s => Assert.StartsWith("P06 S16M F", s));

        Assert.Contains("N147ЖА D1104 B21", lines[0]);
        Assert.Contains("G09 G00", lines[0]);
        Assert.Contains("M18-18,20-24", lines[0]);
        Assert.Contains("C2030240", lines[0]); // Каменск-Уральский
        Assert.Contains("T2030900", lines[1]); // Сургут
    }

    private sealed class TopologyAlwaysPartial : ITrainTopology
    {
        public bool IsCarOnPartialRoute(string trainN, string? thread, string carNumber) => true;
    }

    // Нормализация имени так же, как в InMemoryStationDirectory
    private static string NormalizeName(string s)
    {
        s = s.Replace("_", " ").Trim();
        s = Regex.Replace(s, @"\s{2,}", " ");
        return s;
    }
}
