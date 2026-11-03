using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CalculadoraDesconto.Core.Formatacao;

/// <summary>
/// Converte texto pt-BR em decimal (RN-11, TRD §8). Aceita "2179,02", "2.179,02", "R$ 2.179,02", "2179" e "2.179" (milhar).
/// Apóstrofo e ponto com 1 ou 2 casas viram vírgula ("1200'", "1200.50", "2179.02"). O ponto de milhar ("2.179") permanece.
/// Rejeita sinais, notação científica e valores acima de <see cref="Maximo"/>.
/// </summary>
public static partial class ParserMoeda
{
    /// <summary>Limite técnico (SECURITY §3.3): 9.999.999,99.</summary>
    public const decimal Maximo = 9_999_999.99m;

    private static readonly char[] Apostrofos = { '\'', '\u2019', '`', '\u00B4' };

    [GeneratedRegex(@"^(\d{1,3}(\.\d{3})+|\d+),\d{1,2}$")]
    private static partial Regex ComVirgula();

    [GeneratedRegex(@"^(\d{1,3}(\.\d{3})+|\d+)$")]
    private static partial Regex SemVirgula();

    /// <summary>
    /// Troca apóstrofo por vírgula e o ponto decimal (1 ou 2 casas) por vírgula.
    /// Não altera "2.179" nem "2.179,02".
    /// </summary>
    public static string AjustarSeparador(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return texto ?? "";

        string t = TrocarApostrofo(texto);
        if (t.Contains(',')) return t;

        int ponto = t.LastIndexOf('.');
        if (ponto < 0 || ponto == t.Length - 1) return t;

        string casas = t[(ponto + 1)..];
        if (casas.Length is < 1 or > 2 || !casas.All(char.IsDigit)) return t;
        string prefixo = t[..ponto];
        if (!SemVirgula().IsMatch(prefixo)) return t;

        return prefixo + "," + casas;
    }

    public static bool TentarConverter(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto)) return false;

        string t = AjustarSeparador(texto).Trim();
        if (t.StartsWith("R$", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        t = t.Replace(" ", "").Replace("\u00A0", "");
        if (t.Length == 0) return false;

        // "1200," ainda está sendo digitado: vale o inteiro, sem erro.
        if (t.EndsWith(',') && SemVirgula().IsMatch(t[..^1]))
            t = t[..^1];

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

    private static string TrocarApostrofo(string texto)
    {
        if (texto.IndexOfAny(Apostrofos) < 0) return texto;
        var sb = new StringBuilder(texto.Length);
        foreach (char c in texto)
            sb.Append(Array.IndexOf(Apostrofos, c) >= 0 ? ',' : c);
        return sb.ToString();
    }
}
