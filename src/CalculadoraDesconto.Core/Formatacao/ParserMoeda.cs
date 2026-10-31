using System.Globalization;
using System.Text.RegularExpressions;

namespace CalculadoraDesconto.Core.Formatacao;

/// <summary>
/// Converte texto pt-BR em decimal (RN-11, TRD §8). Aceita "2179,02", "2.179,02", "R$ 2.179,02", "2179" e "2.179" (milhar).
/// Rejeita ponto decimal ambíguo ("2179.02"), sinais, notação científica e valores acima de <see cref="Maximo"/>.
/// </summary>
public static partial class ParserMoeda
{
    /// <summary>Limite técnico (SECURITY §3.3): 9.999.999,99.</summary>
    public const decimal Maximo = 9_999_999.99m;

    [GeneratedRegex(@"^(\d{1,3}(\.\d{3})+|\d+),\d{1,2}$")]
    private static partial Regex ComVirgula();

    [GeneratedRegex(@"^(\d{1,3}(\.\d{3})+|\d+)$")]
    private static partial Regex SemVirgula();

    public static bool TentarConverter(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto)) return false;

        string t = texto.Trim();
        if (t.StartsWith("R$", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        t = t.Replace(" ", "").Replace("\u00A0", "");
        if (t.Length == 0) return false;

        if (t.Contains(','))
        {
            if (!ComVirgula().IsMatch(t)) return false;
        }
        else if (!SemVirgula().IsMatch(t))
        {
            return false;
        }

        string normalizado = t.Replace(".", "").Replace(',', '.');
        if (!decimal.TryParse(normalizado, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal v))
            return false;
        if (v > Maximo) return false;

        valor = v;
        return true;
    }
}
