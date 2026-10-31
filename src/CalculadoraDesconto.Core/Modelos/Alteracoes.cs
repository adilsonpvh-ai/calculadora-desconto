namespace CalculadoraDesconto.Core.Modelos;

/// <summary>Alteração dos preços Internato de uma série (Educ. e Pens.). Os dados de Externato não são editáveis.</summary>
public sealed record AlteracaoSerie(long Id, decimal EducInternato, decimal PensInternato);

public sealed record AlteracaoAcomodacao(long Id, decimal Valor);

/// <summary>Regras de edição de preços (RULES §1.5), usadas pela UI e pelo repositório.</summary>
public static class ValidadorPrecos
{
    /// <summary>Retorna a mensagem de erro, ou null se válido.</summary>
    public static string? Validar(AlteracaoSerie a, string nomeSerie) =>
        a.EducInternato < 0 || a.PensInternato < 0 ? $"{nomeSerie}: valores não podem ser negativos." : null;

    public static string? Validar(AlteracaoAcomodacao a, string nomeAcomodacao) =>
        a.Valor > 0 ? null : $"{nomeAcomodacao}: o valor deve ser maior que zero.";
}
