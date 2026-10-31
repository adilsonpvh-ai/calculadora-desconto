using CalculadoraDesconto.Core.Calculo;

namespace CalculadoraDesconto.Core.Modelos;

/// <summary>
/// Série com os preços do ano letivo (aba Dados). A calculadora usa só o Internato: séries com <see cref="EducInternato"/>
/// (5º a 3º E.M). <see cref="EducExternato"/> e as séries 1º–4º são apenas dados de referência da aba Dados, não usados no cálculo.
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
    /// <summary>True para as séries da calculadora (têm Educ. Internato).</summary>
    public bool UsadaNaCalculadora => EducInternato.HasValue;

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
