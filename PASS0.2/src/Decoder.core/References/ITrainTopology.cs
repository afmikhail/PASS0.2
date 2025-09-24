namespace Decoder.Core.References;

public interface ITrainTopology
{
    /// <summary>Признак: вагон введён на часть маршрута (нужен C).</summary>
    bool IsCarOnPartialRoute(string trainN, string? thread, string carNumber);
}
