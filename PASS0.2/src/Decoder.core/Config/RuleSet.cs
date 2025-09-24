using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Decoder.Core.Config;

public sealed class RuleSet
{
    [JsonPropertyName("version")] public string Version { get; set; } = "1.0.0";
    [JsonPropertyName("language")] public string Language { get; set; } = "ru-RU";

    [JsonPropertyName("lexicon")] public Lexicon Lexicon { get; set; } = new();
    [JsonPropertyName("entities")] public EntitiesConfig Entities { get; set; } = new();
    [JsonPropertyName("intents")] public IntentsConfig Intents { get; set; } = new();
    [JsonPropertyName("subtypes")] public Dictionary<string, SubtypeRule> Subtypes { get; set; } = new();
    [JsonPropertyName("routing")] public RoutingConfig Routing { get; set; } = new();
    [JsonPropertyName("validators")] public ValidatorsConfig Validators { get; set; } = new();
    [JsonPropertyName("defaults")] public Defaults Defaults { get; set; } = new();
}

public sealed class Lexicon
{
    [JsonPropertyName("patterns")] public List<Pattern> Patterns { get; set; } = new();
}

public sealed class Pattern
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("regex")] public string Regex { get; set; } = "";
    [JsonPropertyName("emit")] public List<EmitSpec> Emit { get; set; } = new();
}

public sealed class EmitSpec
{
    [JsonPropertyName("intent")] public string? Intent { get; set; }
    [JsonPropertyName("args")] public Dictionary<string, string>? Args { get; set; }
    [JsonPropertyName("when")] public string? When { get; set; } // простое условие, опционально
}

public sealed class EntitiesConfig
{
    [JsonPropertyName("normalizers")] public Dictionary<string, object> Normalizers { get; set; } = new();
}

public sealed class IntentsConfig
{
    [JsonPropertyName("catalog")] public List<string> Catalog { get; set; } = new();
    [JsonPropertyName("composition")] public List<IntentComposition> Composition { get; set; } = new();
}

public sealed class IntentComposition
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("normalize")] public object? Normalize { get; set; } // string | string[]
}

public sealed class SubtypeRule
{
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("requiredKeys")] public List<string> RequiredKeys { get; set; } = new();
    [JsonPropertyName("requiredWhen")] public List<ConditionalKeys>? RequiredWhen { get; set; }
    [JsonPropertyName("optionalKeys")] public List<string> OptionalKeys { get; set; } = new();
    [JsonPropertyName("order")] public List<string> Order { get; set; } = new();

    [JsonPropertyName("constraints")] public SubtypeConstraints Constraints { get; set; } = new();
}

public sealed class ConditionalKeys
{
    [JsonPropertyName("if")] public string If { get; set; } = ""; // например: "car_on_partial_route"
    [JsonPropertyName("add")] public List<string> Add { get; set; } = new();
}

public sealed class SubtypeConstraints
{
    [JsonPropertyName("workingFileOnly")] public bool WorkingFileOnly { get; set; }
    [JsonPropertyName("etalonAllowed")] public bool EtalonAllowed { get; set; }
    [JsonPropertyName("cascadeToVariants")] public List<string>? CascadeToVariants { get; set; }
    [JsonPropertyName("noWrite")] public bool NoWrite { get; set; }
    [JsonPropertyName("terminalFlags")] public List<string>? TerminalFlags { get; set; }
    [JsonPropertyName("terminalFlagsAnyOf")] public List<string>? TerminalFlagsAnyOf { get; set; }
}

public sealed class RoutingConfig
{
    [JsonPropertyName("rules")] public List<RoutingRule> Rules { get; set; } = new();
    [JsonPropertyName("fallback")] public Dictionary<string, List<string>> Fallback { get; set; } = new();
}

public sealed class RoutingRule
{
    [JsonPropertyName("whenIntents")] public List<string> WhenIntents { get; set; } = new();
    [JsonPropertyName("and")] public List<string>? And { get; set; }
    [JsonPropertyName("useSubtype")] public string UseSubtype { get; set; } = "";
    [JsonPropertyName("build")] public List<BuildSpec> Build { get; set; } = new();
}

public sealed class BuildSpec
{
    [JsonPropertyName("line")] public int Line { get; set; }
    [JsonPropertyName("includeKeys")] public List<string> IncludeKeys { get; set; } = new();
    [JsonPropertyName("notes")] public string? Notes { get; set; }
}

public sealed class ValidatorsConfig
{
    [JsonPropertyName("fileContext")] public List<ValidatorRule> FileContext { get; set; } = new();
    [JsonPropertyName("terminals")] public List<ValidatorRule> Terminals { get; set; } = new();
    [JsonPropertyName("sections")] public List<ValidatorRule> Sections { get; set; } = new();
    [JsonPropertyName("percents")] public List<ValidatorRule> Percents { get; set; } = new();
    [JsonPropertyName("holds")] public List<ValidatorRule> Holds { get; set; } = new();
}

public sealed class ValidatorRule
{
    [JsonPropertyName("rule")] public string Rule { get; set; } = "";
    [JsonPropertyName("ifSubtype")] public string? IfSubtype { get; set; }
    [JsonPropertyName("ifKeys")] public List<string>? IfKeys { get; set; }
    [JsonPropertyName("ifKeysAnyOf")] public List<string>? IfKeysAnyOf { get; set; }
    [JsonPropertyName("when")] public string? When { get; set; }
    [JsonPropertyName("assert")] public string Assert { get; set; } = "";
    [JsonPropertyName("error")] public string Error { get; set; } = "";
}

public sealed class Defaults
{
    [JsonPropertyName("operatorF")] public string OperatorF { get; set; } = "ИВАНОВ";

    [JsonPropertyName("terminal")] public List<string> Terminal { get; set; } = new() { "04", "18", "24" };

    [JsonPropertyName("vcW")] public string? VcW { get; set; }

    [JsonPropertyName("culture")] public string Culture { get; set; } = "ru-RU";

    [JsonPropertyName("dateAssumptions")] public DateAssumptions DateAssumptions { get; set; } = new();
}

public sealed class DateAssumptions
{
    [JsonPropertyName("year")] public string Year { get; set; } = "current";

    [JsonPropertyName("padZeros")] public bool PadZeros { get; set; } = true;
}

