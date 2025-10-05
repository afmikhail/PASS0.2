namespace Decoder.Core.References
{
    public interface IStationDirectory
    {
        // Бросает исключение, если не нашли станцию
        string ResolveCode(string name);

        // Возвращает пару кодов (from, to), тоже с исключением при отсутствии
        (string from, string to) ResolveSection(string fromName, string toName);

        // Try-варианты (на них удобно опираться внутри реализации)
        bool TryGetCodeByName(string name, out string code);
        bool TryGetNameByCode(string code, out string name);
    }
}
