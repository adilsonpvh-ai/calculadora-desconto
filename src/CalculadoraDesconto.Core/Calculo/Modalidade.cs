namespace CalculadoraDesconto.Core.Calculo;

/// <summary>Internato usa acomodação no denominador. Escola usa a mensalidade.</summary>
public enum Modalidade
{
    Internato = 0,
    Escola = 1,
}

/// <summary>Rótulos de modalidade. O ramo sem descarte falha ao compilar se surgir um valor novo.</summary>
public static class RotulosModalidade
{
    public static string De(Modalidade modalidade) => modalidade switch
    {
        Modalidade.Internato => "Internato",
        Modalidade.Escola => "Escola",
        _ => NaoTratada(modalidade),
    };

    /// <summary>Chamado só no ramo que já deveria ser impossível. Cada valor conhecido lança; um valor novo do enum precisa de um ramo aqui.</summary>
    public static string NaoTratada(Modalidade modalidade) => modalidade switch
    {
        Modalidade.Internato => throw new InvalidOperationException("Internato já foi tratado."),
        Modalidade.Escola => throw new InvalidOperationException("Escola já foi tratada."),
        _ => throw new ArgumentOutOfRangeException(nameof(modalidade), modalidade, "Modalidade desconhecida."),
    };
}
