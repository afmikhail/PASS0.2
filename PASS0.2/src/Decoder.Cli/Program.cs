using System.IO;
using System;
using System.Text.Json;
using Decoder.Core.Config;
using Decoder.Core.Parsing;
using Decoder.Core.References;
using Decoder.Core.Rules;

var cfgPath = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "rules.ru.json");
var ruleSet = RuleSetLoader.LoadFromFile(cfgPath);

// Заглушечный справочник станций — подмените на реальный источник/парсер «справки 18»
var stations = new InMemoryStationDirectory(new[]
{
    ("Каменск-Уральский","2030240"),
    ("Сургут","2030900"),
    ("Волгоград1","2020500"),
    ("Анапа","2064000"),
    ("2014720","2014720") // для U
});

// Заглушка топологии: по умолчанию считаем, что вагон на части маршрута, если есть Section.FromCode (упрощение)
var topology = new FakeTopology();

var text = ReadAllFromStdin();
var parser = new TelegramTextParser(ruleSet);
var intents = parser.Parse(text);

var engine = new RulesEngine(ruleSet, stations, topology);
var lines = engine.Generate(intents);

foreach (var l in lines) Console.WriteLine(l);

static string ReadAllFromStdin()
{
    using var sr = new StreamReader(Console.OpenStandardInput());
    return sr.ReadToEnd();
}

sealed class FakeTopology : ITrainTopology
{
    public bool IsCarOnPartialRoute(string trainN, string? thread, string carNumber) => true;
}
