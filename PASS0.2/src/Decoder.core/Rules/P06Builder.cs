using Decoder.Core.Config;
using Decoder.Core.Domain;
using System;

namespace Decoder.Core.Rules;

public sealed class P06Builder
{
    private readonly RuleSet _rules;
    public P06Builder(RuleSet rules) => _rules = rules;

    public P06Command Build(string subtype, KeyBag keys)
    {
        if (!_rules.Subtypes.TryGetValue(subtype, out var rule))
            throw new InvalidOperationException($"Неизвестный подвид {subtype}");

        var ordered = rule.Order;
        return new P06Command { Subtype = subtype, Keys = keys, Order = ordered };
    }
}
