namespace Decoder.Core.References;

public interface IStationDirectory
{
    /// <summary>Вернёт код станции (7 знаков) по её названию (кейсы и пробелы игнорируются).</summary>
    string? ResolveCode(string name);

    /// <summary>Резолвит участок: пара названий -> пара кодов. Возвращает (from,to) или (null,null).</summary>
    (string? from, string? to) ResolveSection(string fromName, string toName);
}
