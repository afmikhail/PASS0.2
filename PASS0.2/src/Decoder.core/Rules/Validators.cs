using System;
using System.Linq;
using System.Text.RegularExpressions;
using Decoder.Core.Config;
using Decoder.Core.Domain;
using Decoder.Core.Parsing;
using Decoder.Core.References;

namespace Decoder.Core.Rules
{
    /// <summary>
    /// Ошибка бизнес-валидации набора ключей/контекста.
    /// </summary>
    public sealed class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }

    /// <summary>
    /// Выполняет все проверки из rules.ru.json:
    /// - контекст файла (эталон/рабочий и т.п.)
    /// - права терминала
    /// - требования к участку маршрута (секциям)
    /// - проценты/коды Z и U
    /// - формат брони G (сроки)
    /// </summary>
    public sealed class Validators
    {
        private readonly RuleSet _rules;

        public Validators(RuleSet rules) => _rules = rules;

        public void Validate(string subtype, KeyBag keys, BuildContext ctx)
        {
            // ---------- 1) Проверки контекста файла ----------
            foreach (var v in _rules.Validators.FileContext.Where(v => v.IfSubtype == subtype || v.IfSubtype == null))
            {
                if ((v.Rule.Contains("S16M") || v.Rule.Contains("S15M")) && ctx.Date.Kind == DateKind.Etalon)
                {
                    throw new ValidationException(
                        $"Подтип {subtype} недоступен для эталонного файла. Используйте S01M. ({v.Error})"
                    );
                }
            }

            // ---------- 2) Права терминала ----------
            var st = _rules.Subtypes[subtype];

            if (st.Constraints.TerminalFlags is { Count: > 0 })
            {
                foreach (var need in st.Constraints.TerminalFlags)
                {
                    if (!ctx.Flags.TerminalFlags.Contains(need))
                        throw new ValidationException($"Недостаточно прав терминала: нужен признак {need}.");
                }
            }

            if (st.Constraints.TerminalFlagsAnyOf is { Count: > 0 })
            {
                if (!st.Constraints.TerminalFlagsAnyOf.Any(ctx.Flags.TerminalFlags.Contains))
                    throw new ValidationException(
                        $"Недостаточно прав терминала: нужен один из [{string.Join(',', st.Constraints.TerminalFlagsAnyOf)}].");
            }

            // ---------- 3) Участки/секции ----------
            foreach (var v in _rules.Validators.Sections)
            {
                if (v.Rule == "partial_route_requires_C" && ctx.Flags.CarOnPartialRoute)
                {
                    if (!keys.Has("C"))
                    {
                        var fromCode = ctx.Section?.FromCode;
                        if (!string.IsNullOrWhiteSpace(fromCode))
                        {
                            keys.Set("C", fromCode);
                        }
                        else
                        {
                            throw new ValidationException(
                                $"{v.Error} (не удалось определить код станции для ключа C)"
                            );
                        }
                    }
                }

                if (v.Rule == "C_T_must_be_station_codes")
                {
                    var cOk = !keys.Has("C") || Normalizers.IsStationCode(keys.Get("C"));
                    var tOk = !keys.Has("T") || Normalizers.IsStationCode(keys.Get("T"));
                    if (!cOk || !tOk)
                        throw new ValidationException($"{v.Error} (ожидаются коды станций формата 7 цифр)");
                }
            }

            // ---------- 4) Проценты / коды ----------
            if (keys.Has("Z"))
            {
                var z = keys.Get("Z")!;
                if (!Normalizers.IsPercentZ(z))
                    throw new ValidationException("Неверный формат ключа Z (ожидается 00–113 или пара 00/00).");

                foreach (var v in _rules.Validators.Percents.Where(v => v.Rule == "Z_range"))
                {
                    var parts = z.Split('/', StringSplitOptions.None);
                    var ok = parts.All(p =>
                        string.IsNullOrEmpty(p) || (int.TryParse(p, out var val) && val >= 0 && val <= 113));

                    if (!ok) throw new ValidationException($"{v.Error} (Z допускает значения 0–113).");
                }
            }

            if (keys.Has("U"))
            {
                foreach (var v in _rules.Validators.Percents.Where(v => v.Rule == "U_consistency"))
                {
                    var u = keys.Get("U")!;
                    if (!(Normalizers.IsStationCode(u) || u == "0"))
                        throw new ValidationException($"{v.Error} (U должен быть кодом станции или '0').");
                }
            }

            // ---------- 5) Бронь G ----------
            if (keys.Has("G"))
            {
                var g = keys.Get("G")!;
                var m = Regex.Match(g, @"^(G\d{2})(/.*)?$");
                if (!m.Success)
                    throw new ValidationException("Неверный формат ключа G (ожидался Gdd или Gdd/срок).");

                var gcode = m.Groups[1].Value;
                var term = m.Groups[2].Success ? m.Groups[2].Value : null;

                if (!Normalizers.IsHold(gcode) || !Normalizers.IsHoldTerm(term))
                    throw new ValidationException("Неверный формат кода брони или срока действия (ключ G).");
            }
        }
    }
}
