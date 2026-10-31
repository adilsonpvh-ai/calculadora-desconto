namespace CalculadoraDesconto.Core.Formatacao;

/// <summary>Conversões entre decimal e as unidades inteiras do banco (centavos e centésimos de ponto percentual).</summary>
public static class Conversao
{
    public static long ParaCentavos(decimal reais) =>
        (long)decimal.Round(reais * 100m, 0, MidpointRounding.AwayFromZero);

    public static decimal DeCentavos(long centavos) => centavos / 100m;

    /// <summary>Fração → centésimos de ponto percentual: −0,0156315 → −156 (−1,56%).</summary>
    public static long FracaoParaBp(decimal fracao) =>
        (long)decimal.Round(fracao * 10000m, 0, MidpointRounding.AwayFromZero);

    public static decimal BpParaFracao(long bp) => bp / 10000m;
}
