using System.Collections.Generic;

namespace Decoder.Core.Domain;

public enum DateKind { Working, Etalon }

public sealed record TrainRef(string N, string? Thread);
public sealed record DateRef(DateKind Kind, string Value); // "DDMM" | "DDMM-DDMM" | "Ю" | "ЮDDMM"
public sealed record CarRef(string Number, string? Subtype);
public sealed record SectionRef(string? FromCode, string? ToCode);
public sealed record SeatsInterval(string Normalized); // "M18-18,20-24"
public sealed record HoldSpec(string Code, string? Term); // "G09", "/2Д4Ч"...

public sealed class ContextFlags
{
    public bool CarOnPartialRoute { get; set; }
    public HashSet<string> TerminalFlags { get; } = new();
}

public sealed class BuildContext
{
    public required TrainRef Train { get; init; }
    public required DateRef Date { get; init; }
    public required CarRef Car { get; init; }
    public SectionRef? Section { get; init; }
    public SeatsInterval? Seats { get; init; }
    public HoldSpec? Hold { get; init; }

    public string? Z { get; init; }  // "80" | "70/50"
    public string? U { get; init; }  // "2014720" | "0"
    public string? A { get; init; }  // brand
    public ContextFlags Flags { get; set; } = new();
}
