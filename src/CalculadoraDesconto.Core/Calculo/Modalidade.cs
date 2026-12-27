namespace CalculadoraDesconto.Core.Calculo;

/// <summary>Internato usa acomodação no denominador. Escola usa a mensalidade.</summary>
public enum Modalidade
{
    Internato = 0,
    Escola = 1,
}

/// <summary>Rótulos de modalidade.</summary>
public static class RotulosModalidade
{
    public static string De(Modalidade modalidade) => modalidade switch
    {
        Modalidade.Internato => "Internato",
        Modalidade.Escola => "Escola",
        _ => throw new ArgumentOutOfRangeException(nameof(modalidade), modalidade, null),
    };
}
