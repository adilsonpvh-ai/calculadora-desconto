namespace CalculadoraDesconto.Core.Calculo;

/// <summary>
/// Entrada numérica do cálculo. A UI resolve Série/Acomodação para valores antes de chamar o calculador.
/// </summary>
/// <param name="EducInternato">Mensalidade educacional Internato da série (R$), coluna "Educ." da aba Dados.</param>
/// <param name="ValorAcomodacao">Preço da acomodação (R$): Básico, VIP 1 ou VIP 2.</param>
/// <param name="Bolsa">Fração de 0 a 1 (0%, 50% = 0,5, 100% = 1). Incide só sobre o Educacional.</param>
/// <param name="ValorAcordo">Valor negociado (R$), maior que zero.</param>
public sealed record EntradaSimulacao(
    decimal EducInternato,
    decimal ValorAcomodacao,
    decimal Bolsa,
    decimal ValorAcordo);
