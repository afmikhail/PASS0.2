using System.Collections.Generic;
using System;

namespace Decoder.Core.Domain;

public sealed class P06Command
{
    public required string Subtype { get; init; } // S16M/S15M/S01M/R3...
    public required KeyBag Keys { get; init; }
    public override string ToString() => Keys.BuildOrdered(Order);

    public IReadOnlyList<string> Order { get; init; } = Array.Empty<string>();
}
