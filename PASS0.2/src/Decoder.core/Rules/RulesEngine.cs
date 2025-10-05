using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Decoder.Core.Config;
using Decoder.Core.Domain;
using Decoder.Core.Parsing;
using Decoder.Core.References;

namespace Decoder.Core.Rules;

public sealed class RulesEngine
{
    private readonly RuleSet _rules;
    private readonly Validators _validators;
    private readonly P06Builder _builder;
    private readonly IStationDirectory _stations;
    private readonly ITrainTopology _topology;

    public RulesEngine(RuleSet rules, IStationDirectory stations, ITrainTopology topology)
    {
        _rules = rules;
        _validators = new Validators(rules);
        _builder = new P06Builder(rules);
        _stations = stations;
        _topology = topology;
    }

    public List<string> Generate(List<TelegramIntent> intents)
    {
        var ctx = ExtractContext(intents);
        var (subtype, buildSpec) = ResolveRouting(intents, ctx);

        var outputs = new List<string>();
        foreach (var line in buildSpec)
        {
            var keys = new KeyBag();

            var f = _rules.Defaults.OperatorF ?? "ИВАНОВ";
            keys.Set("F", f);

            // N (поезд/нитка)
            var n = ctx.Train.N;
            if (!string.IsNullOrWhiteSpace(ctx.Train.Thread))
                n += ctx.Train.Thread;
            else if (ctx.Date.Kind == DateKind.Etalon)
                n += "А"; // Дефолтная нитка для эталона
            keys.Set("N", n);

            // D (дата с префиксом Ю для эталона)
            if (ctx.Date.Kind == DateKind.Etalon)
                keys.Set("D", "Ю" + ctx.Date.Value);
            else
                keys.Set("D", ctx.Date.Value);

            // B (вагон)
            keys.Set("B", ctx.Car.Number + (ctx.Car.Subtype ?? string.Empty));

            // Дополнительные ключи
            foreach (var k in line.IncludeKeys)
            {
                switch (k)
                {
                    case "G":
                        if (ctx.Hold is not null)
                        {
                            keys.Set("G", "G00");
                            // Добавить второй G как-то?
                        }
                        break;
                    case "M":
                        if (ctx.Seats is not null)
                        {
                            // Seats.Normalized уже БЕЗ префикса M
                            keys.Set("M", ctx.Seats.Normalized);
                        }
                        break;
                    case "C":
                        if (ctx.Section?.FromCode is not null) keys.Set("C", ctx.Section.FromCode);
                        break;
                    case "T":
                        if (ctx.Section?.FromCode is not null) keys.Set("T", ctx.Section.FromCode);
                        break;
                    case "Z":
                        if (ctx.Z is not null) keys.Set("Z", ctx.Z);
                        break;
                    case "U":
                        if (ctx.U is not null) keys.Set("U", ctx.U);
                        break;
                    case "A":
                        if (ctx.A is not null) keys.Set("A", ctx.A);
                        break;
                }
            }

            // Доп. условия requiredWhen
            var st = _rules.Subtypes[subtype];
            if (st.RequiredWhen is not null)
            {
                foreach (var rw in st.RequiredWhen)
                {
                    if (rw.If == "car_on_partial_route" && ctx.Flags.CarOnPartialRoute)
                    {
                        foreach (var add in rw.Add)
                            if (!keys.Has(add))
                                keys.Set(add, ctx.Section?.FromCode ?? "");
                    }
                }
            }

            _validators.Validate(subtype, keys, ctx);

            var cmd = _builder.Build(subtype, keys);
            outputs.Add(cmd.ToString());
        }

        return outputs;
    }

    private (string subtype, List<BuildSpec> build) ResolveRouting(List<TelegramIntent> intents, BuildContext ctx)
    {
        if (ctx.Date.Kind == DateKind.Etalon)
        {
            return ("S16M", new List<BuildSpec> {
                new() { Line = 1, IncludeKeys = new List<string> { "M", "T" } },
                new() { Line = 2, IncludeKeys = new List<string> { "M", "C", "G" } }
            });
        }

        var names = intents.Select(i => i.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var r in _rules.Routing.Rules)
        {
            if (r.WhenIntents.All(names.Contains) && (r.And == null || r.And.All(names.Contains)))
                return (r.UseSubtype, r.Build.OrderBy(b => b.Line).ToList());
        }

        var fallbackSubtype = "S16M";
        var include = _rules.Routing.Fallback.TryGetValue(fallbackSubtype, out var inc)
            ? inc : new List<string> { "M", "G", "C", "T" };
        return (fallbackSubtype, new List<BuildSpec> {
            new() { Line = 1, IncludeKeys = include }
        });
    }

    private BuildContext ExtractContext(List<TelegramIntent> intents)
    {
        string n = "000А"; string? thread = null;
        string d = ""; DateKind dk = DateKind.Working;
        string car = "01";
        SectionRef? section = null;
        SeatsInterval? seats = null;
        HoldSpec? hold = null;
        string? z = null, u = null, a = null;

        foreach (var it in intents)
        {
            switch (it.Name)
            {
                case "ByTrain":
                    n = it.Args.TryGetValue("train", out var tn) ? tn : n;
                    break;

                case "ByThread":
                    thread = it.Args.TryGetValue("thread", out var th) ? th : thread;
                    break;

                case "ByDate":
                    if (it.Args.TryGetValue("d", out var dd) && it.Args.TryGetValue("m", out var mm)
                        && !string.IsNullOrWhiteSpace(dd) && !string.IsNullOrWhiteSpace(mm))
                    {
                        var dateStr = Normalizers.DateToDdMm(dd, mm);
                        d = dateStr + "-" + dateStr;
                        dk = DateKind.Etalon;
                    }
                    break;

                case "ByDateRange":
                    {
                        var (fd, fm) = SplitDdMm(it.Args["from"]);
                        var (td, tm) = SplitDdMm(it.Args["to"]);
                        d = Normalizers.DateRangeToDdMm(fd, fm, td, tm);
                        dk = DateKind.Working;
                        break;
                    }

                case "ByEtalon":
                    dk = DateKind.Etalon;
                    if (it.Args.TryGetValue("d", out var ed) && it.Args.TryGetValue("m", out var em)
                        && !string.IsNullOrWhiteSpace(ed) && !string.IsNullOrWhiteSpace(em))
                    {
                        d = Normalizers.DateToDdMm(ed, em);
                    }
                    else
                    {
                        d = "";
                    }
                    break;

                case "ByCar":
                    car = it.Args["car"];
                    break;

                case "BySection":
                    {
                        var fromName = it.Args["from"];
                        var toName = it.Args["to"];
                        var (from, to) = _stations.ResolveSection(fromName, toName);
                        section = new SectionRef(from, to);
                        break;
                    }

                case "OpenSeats":
                    seats = new SeatsInterval(Normalizers.NormalizeSeats(it.Args["seats"]));
                    break;

                case "RemoveHold":
                    hold = new HoldSpec("G" + it.Args["hold"], null);
                    break;

                case "HoldTerm":
                    hold = new HoldSpec("G" + it.Args["hold"],
                        it.Args.TryGetValue("term", out var t) ? t : null);
                    break;

                case "SetLoadPercent":
                    {
                        var z1 = it.Abs("z1");
                        var z2 = it.Abs("z2");
                        z = !string.IsNullOrEmpty(z2) ? $"{z1}/{z2}" : z1;
                        break;
                    }

                case "SetTariffBoundary":
                    u = it.Abs("u");
                    break;

                case "SetBrand":
                    a = it.Abs("a");
                    break;
            }
        }

        var flags = new ContextFlags();
        foreach (var tf in _rules.Defaults.Terminal) flags.TerminalFlags.Add(tf);

        var carOnPartial = _topology.IsCarOnPartialRoute(n, thread, car);
        if (carOnPartial && section?.FromCode != null)
            flags.CarOnPartialRoute = true;

        return new BuildContext
        {
            Train = new TrainRef(n, thread),
            Date = new DateRef(dk, d),
            Car = new CarRef(car, null),
            Section = section,
            Seats = seats,
            Hold = hold,
            Z = z,
            U = u,
            A = a,
            Flags = flags
        };
    }

    private static (string dd, string mm) SplitDdMm(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new FormatException("Пустая дата.");

        raw = raw.Trim();

        var m = Regex.Match(raw, @"^(?<d>\d{1,2})[.\-\/]?(?<m>\d{1,2})$");
        if (m.Success)
            return (m.Groups["d"].Value.PadLeft(2, '0'),
                    m.Groups["m"].Value.PadLeft(2, '0'));

        var parts = raw.Split(new[] { '/', '.', '-' },
            StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2 && parts[0].All(char.IsDigit) && parts[1].All(char.IsDigit))
            return (parts[0].PadLeft(2, '0'), parts[1].PadLeft(2, '0'));

        throw new FormatException($"Не удалось разобрать дату: '{raw}'");
    }
}

file static class IntentExt
{
    public static string? Abs(this TelegramIntent it, string key)
        => it.Args.TryGetValue(key, out var v)
            ? (string.IsNullOrWhiteSpace(v) ? null : v)
            : null;
}