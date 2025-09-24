using System.Collections.Generic;

namespace Decoder.Core.Domain;

public sealed record TelegramIntent(string Name, Dictionary<string, string> Args);
