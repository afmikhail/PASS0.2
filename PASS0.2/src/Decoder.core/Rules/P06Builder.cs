using Decoder.Core.Config;
using Decoder.Core.Domain;
using System.Collections.Generic;

namespace Decoder.Core.Rules
{
    public sealed class P06Builder
    {
        public P06Builder(RuleSet _rules) { }

        public P06Command Build(string subtype, KeyBag keys)
        {
            var dict = new Dictionary<string, string>(12);

            // Берём только значения из keys, НЕ добавляя префиксы
            if (keys.Has("F")) dict["F"] = keys.Get("F")!;
            dict["S"] = subtype; // Только subtype, без дублирования
            if (keys.Has("N")) dict["N"] = keys.Get("N")!;
            if (keys.Has("D")) dict["D"] = keys.Get("D")!;
            if (keys.Has("B")) dict["B"] = keys.Get("B")!;
            if (keys.Has("M")) dict["M"] = keys.Get("M")!;
            if (keys.Has("C")) dict["C"] = keys.Get("C")!;
            if (keys.Has("T")) dict["T"] = keys.Get("T")!;
            if (keys.Has("U")) dict["U"] = keys.Get("U")!;
            if (keys.Has("A")) dict["A"] = keys.Get("A")!;
            if (keys.Has("G")) dict["G"] = keys.Get("G")!;
            if (keys.Has("Z")) dict["Z"] = keys.Get("Z")!;

            return new P06Command(dict);
        }
    }
}