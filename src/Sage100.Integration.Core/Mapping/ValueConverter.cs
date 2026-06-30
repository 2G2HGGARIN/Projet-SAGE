using System;
using System.Globalization;

namespace Sage100.Integration.Core.Mapping;

/// <summary>Erreur de conversion d'une valeur source vers le type Sage attendu.</summary>
public sealed class ValueConversionException : Exception
{
    public ValueConversionException(string message) : base(message) { }
}

/// <summary>
/// Convertit une valeur source (texte issu d'un fichier, ou objet typé d'Excel/SQL)
/// vers le type CLR attendu par la propriété Objet Métier. Accepte les conventions
/// françaises (virgule décimale, dates jj/MM/aaaa) en plus de l'invariant.
/// </summary>
public static class ValueConverter
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static object? Convert(object? raw, SageValueType type)
    {
        if (raw is null) return null;
        if (raw is string s && string.IsNullOrWhiteSpace(s)) return null;

        return type switch
        {
            SageValueType.String => System.Convert.ToString(raw, CultureInfo.InvariantCulture),
            SageValueType.Integer => ToInteger(raw),
            SageValueType.Decimal => ToDecimal(raw),
            SageValueType.Boolean => ToBoolean(raw),
            SageValueType.DateTime => ToDateTime(raw),
            _ => raw
        };
    }

    private static int ToInteger(object raw)
    {
        if (raw is int i) return i;
        if (raw is double d) return checked((int)Math.Round(d));
        var text = raw.ToString()!.Trim();
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)) return v;
        if (int.TryParse(text, NumberStyles.Integer, Fr, out v)) return v;
        throw new ValueConversionException($"« {text} » n'est pas un entier valide.");
    }

    private static decimal ToDecimal(object raw)
    {
        if (raw is decimal m) return m;
        if (raw is double d) return (decimal)d;
        if (raw is int i) return i;
        var text = raw.ToString()!.Trim();
        var normalized = NormalizeDecimalSeparators(text);
        if (decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var v))
            return v;
        throw new ValueConversionException($"« {text} » n'est pas un nombre décimal valide.");
    }

    /// <summary>
    /// Rend le séparateur décimal déterministe quelle que soit la convention source
    /// (française « 1,50 » ou invariante « 1.50 ») : le séparateur décimal est celui
    /// le plus à droite ; l'autre, s'il existe, est traité comme séparateur de milliers
    /// et supprimé. Résultat exprimé avec un point pour parsing invariant.
    /// </summary>
    private static string NormalizeDecimalSeparators(string text)
    {
        text = text.Replace(" ", string.Empty).Replace(" ", string.Empty);
        int lastComma = text.LastIndexOf(',');
        int lastDot = text.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            // Les deux présents : le plus à droite est le séparateur décimal.
            char decimalSep = lastComma > lastDot ? ',' : '.';
            char groupSep = decimalSep == ',' ? '.' : ',';
            return text.Replace(groupSep.ToString(), string.Empty).Replace(decimalSep, '.');
        }
        if (lastComma >= 0)
            return text.Replace(',', '.');
        return text;
    }

    private static bool ToBoolean(object raw)
    {
        if (raw is bool b) return b;
        var text = raw.ToString()!.Trim().ToLowerInvariant();
        return text switch
        {
            "1" or "true" or "vrai" or "oui" or "o" or "x" or "yes" or "y" => true,
            "0" or "false" or "faux" or "non" or "n" or "no" or "" => false,
            _ => throw new ValueConversionException($"« {text} » n'est pas un booléen valide.")
        };
    }

    private static DateTime ToDateTime(object raw)
    {
        if (raw is DateTime dt) return dt;
        var text = raw.ToString()!.Trim();
        if (DateTime.TryParse(text, Fr, DateTimeStyles.None, out var v)) return v;
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out v)) return v;
        string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "ddMMyyyy", "yyyyMMdd" };
        if (DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out v)) return v;
        throw new ValueConversionException($"« {text} » n'est pas une date valide.");
    }
}
