using System.Globalization;

namespace CalculadoraDesconto.Core.Formatacao;

/// <summary>
/// Formatação pt-BR explícita (não depende da cultura do SO nem de ICU). Arredondamento AwayFromZero na exibição (TRD §8).
/// </summary>
public static class FormatadorPtBr
{
    public static readonly NumberFormatInfo Numero = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberGroupSizes = new[] { 3 },
        NumberNegativePattern = 1, // -n
        PercentDecimalSeparator = ",",
        PercentGroupSeparator = ".",
        NegativeSign = "-",
    };

    /// <summary>1234.5 → "1.234,50".</summary>
    public static string Decimal2(decimal valor) =>
        Arredondar(valor, 2).ToString("N2", Numero);

    /// <summary>2206 → "R$ 2.206,00".</summary>
    public static string Moeda(decimal valor) => "R$ " + Decimal2(valor);

    /// <summary>Fração → "-1,56%"; zero → "0,00%". Nunca mostra "-0,00%".</summary>
    public static string Percentual(decimal fracao) =>
        Decimal2(fracao * 100m) + "%";

    /// <summary>Bolsa 0,5 → "50%".</summary>
    public static string PercentualInteiro(decimal fracao) =>
        decimal.Round(fracao * 100m, 2, MidpointRounding.AwayFromZero).ToString("0.##", Numero) + "%";

    public static string DataHora(DateTime dataHora) =>
        dataHora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    private static decimal Arredondar(decimal valor, int casas)
    {
        decimal r = decimal.Round(valor, casas, MidpointRounding.AwayFromZero);
        return r == 0m ? 0m : r; // normaliza zero negativo
    }
}
