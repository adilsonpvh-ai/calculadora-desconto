namespace CalculadoraDesconto.Core.Modelos;

/// <summary>Alteração de nome e preços Internato de uma série (Educ. e Pens.). Não mexe na mensalidade da Escola.</summary>
public sealed record AlteracaoSerie(long Id, string Nome, decimal EducInternato, decimal PensInternato);

/// <summary>Alteração de nome e mensalidade da Escola. Não mexe em Educ. nem Pens. do Internato.</summary>
public sealed record AlteracaoSerieEscola(long Id, string Nome, decimal Mensalidade);

public sealed record AlteracaoAcomodacao(long Id, decimal Valor);

/// <summary>Regras de edição de preços (RULES §1.5), usadas pela UI e pelo repositório.</summary>
public static class ValidadorPrecos
{
    public static string? ValidarNome(string? nome) =>
        string.IsNullOrWhiteSpace(nome) ? "Informe o nome da série." : null;

    /// <summary>Retorna a mensagem de erro, ou null se válido.</summary>
    public static string? Validar(AlteracaoSerie a, string nomeSerie)
    {
        if (ValidarNome(a.Nome) is string erroNome) return erroNome;
        return a.EducInternato < 0 || a.PensInternato < 0 ? $"{nomeSerie}: valores não podem ser negativos." : null;
    }

    public static string? Validar(AlteracaoSerieEscola a, string nomeSerie)
    {
        if (ValidarNome(a.Nome) is string erroNome) return erroNome;
        return a.Mensalidade > 0 ? null : $"{nomeSerie}: a mensalidade deve ser maior que zero.";
    }

    public static string? Validar(AlteracaoAcomodacao a, string nomeAcomodacao) =>
        a.Valor > 0 ? null : $"{nomeAcomodacao}: o valor deve ser maior que zero.";
}
