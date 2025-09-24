using Decoder.Core.Config;
using Decoder.Core.Parsing;
using Decoder.Core.References;
using Decoder.Core.Rules;
using System.IO;
using System;
using Xunit;

public class BasicFlowTests
{
    private readonly RuleSet _rules;
    private readonly InMemoryStationDirectory _stations;

    public BasicFlowTests()
    {
        _rules = RuleSetLoader.LoadFromFile(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Decoder.Cli/rules.ru.json"));
        _stations = new InMemoryStationDirectory(new[]
        {
            ("Каменск-Уральский","2030240"),
            ("Сургут","2030900"),
            ("Волгоград1","2020500"),
            ("Анапа","2064000"),
            ("2014720","2014720")
        });
    }

    [Fact]
    public void RemoveHold_OpenSeats_BySection()
    {
        var text = "Прошу снять бронь 09. Поезд 147ЖА, отпр 11/4, вагон 21, места 18,20-24 в свободную продажу на участке Каменск-Уральский — Сургут.";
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
        Assert.Contains("C2030240", lines[0]);
        Assert.Contains("T2030900", lines[1]);
    }

    private sealed class TopologyAlwaysPartial : ITrainTopology
    {
        public bool IsCarOnPartialRoute(string trainN, string? thread, string carNumber) => true;
    }
}
