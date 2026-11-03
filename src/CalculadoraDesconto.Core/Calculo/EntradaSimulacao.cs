namespace CalculadoraDesconto.Core.Calculo;

/// <summary>
/// Entrada numérica do cálculo. A UI resolve Série e, no Internato, Acomodação para valores antes de chamar o calculador.
/// </summary>
/// <param name="Modalidade">Internato: denominador é a acomodação. Escola: denominador é a mensalidade.</param>
/// <param name="Educacional">Internato: Educ. da série. Escola: mensalidade (coluna Externato da aba Dados).</param>
/// <param name="ValorAcomodacao">Preço da acomodação (R$). Na Escola fica 0 e não entra na fórmula.</param>
/// <param name="Bolsa">Fração de 0 a 1 (0%, 50% = 0,5, 100% = 1). Incide só sobre o educacional.</param>
/// <param name="ValorAcordo">Valor negociado (R$), maior que zero.</param>
public sealed record EntradaSimulacao(
    Modalidade Modalidade,
    decimal Educacional,
    decimal ValorAcomodacao,
    decimal Bolsa,
    decimal ValorAcordo);
