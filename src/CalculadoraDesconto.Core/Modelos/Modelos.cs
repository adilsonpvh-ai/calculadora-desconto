using CalculadoraDesconto.Core.Calculo;

namespace CalculadoraDesconto.Core.Modelos;

/// <summary>
/// Série do ano letivo (aba Dados). A mesma ficha pode ter preço de Internato, de Escola, ou dos dois.
/// O nome é único no ano: renomear vale para os dois modos.
/// </summary>
public sealed record Serie(
    long Id,
    int AnoLetivo,
    string Nome,
    int Ordem,
    decimal? EducInternato,
    decimal? PensInternato,
    decimal? EducExternato)
{
    /// <summary>True quando a série entra na calculadora do modo pedido.</summary>
    public bool PertenceA(Modalidade modalidade) => modalidade switch
    {
        Modalidade.Internato => EducInternato.HasValue,
        Modalidade.Escola => EducExternato.HasValue,
        _ => throw new ArgumentOutOfRangeException(nameof(modalidade), modalidade, RotulosModalidade.NaoTratada(modalidade)),
    };

    public override string ToString() => Nome;
}

public sealed record Acomodacao(long Id, int AnoLetivo, string Nome, int Ordem, decimal Valor)
{
    public override string ToString() => Nome;
}

/// <param name="Percentual">Fração: 0, 0,5 ou 1.</param>
public sealed record Bolsa(long Id, string Rotulo, decimal Percentual)
{
    public override string ToString() => Rotulo;
}

/// <summary>Snapshot de uma simulação salva (RN-15). Não depende dos preços atuais.</summary>
public sealed record Simulacao(
    long Id,
    DateTime DataHora,
    int AnoLetivo,
    Modalidade Modalidade,
    string Serie,
    decimal Bolsa,
    string Acomodacao,
    decimal ValorEducacional,
    decimal ValorAcomodacao,
    decimal ValorTabela,
    decimal ValorAcordo,
    decimal DescontoFracao,
    StatusDesconto Status)
{
    /// <summary>Texto gravado no lugar da acomodação quando a simulação é da Escola.</summary>
    public const string AcomodacaoAusente = "—";

    public bool EhValido => Status is StatusDesconto.Valido or StatusDesconto.Zero;
}

/// <summary>Filtro do histórico. Campo nulo ou texto vazio não restringe.</summary>
public sealed record FiltroSimulacao(DateTime? De, DateTime? Ate, string? Serie, string? Acomodacao)
{
    public bool TemRestricao =>
        De.HasValue || Ate.HasValue || !string.IsNullOrWhiteSpace(Serie) || !string.IsNullOrWhiteSpace(Acomodacao);
}

/// <summary>Chaves da tabela <c>parametro</c>.</summary>
public static class Parametros
{
    public const string AnoLetivoAtivo = "ano_letivo_ativo";
    public const string Tema = "tema";
}
