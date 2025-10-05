using System.Collections.Generic;
using System;

namespace Decoder.Core.Domain
{
    public sealed class P06Command
    {
        private readonly Dictionary<string, string> _keys;

        public P06Command(Dictionary<string, string> keys)
        {
            _keys = keys;
        }

        public override string ToString()
        {
            var order = new[] { "F", "S", "N", "D", "B", "M", "C", "T", "U", "A", "G", "Z" };
            var sb = new System.Text.StringBuilder("P06");

            foreach (var k in order)
            {
                if (_keys.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v))
                    sb.Append(k).Append(v);
            }

            return sb.ToString();
        }
    }
}