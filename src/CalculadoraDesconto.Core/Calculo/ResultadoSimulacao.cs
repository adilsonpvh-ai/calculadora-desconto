namespace CalculadoraDesconto.Core.Calculo;

/// <param name="ValorTabela">Internato: Acomodação + Educ × (1 − Bolsa). Escola: Mensalidade × (1 − Bolsa).</param>
/// <param name="DescontoFracao">−(ValorTabela − ValorAcordo) / denominador, como fração (−0,0156 = −1,56%). Internato: acomodação. Escola: mensalidade.</param>
/// <param name="Status">Validação do desconto.</param>
public sealed record ResultadoSimulacao(
    decimal ValorTabela,
    decimal DescontoFracao,
    StatusDesconto Status)
{
    /// <summary>Válido quando Desconto% ≤ 0 (Q-01: zero é válido). Só positivo é erro.</summary>
    public bool EhValido => Status is StatusDesconto.Valido or StatusDesconto.Zero;
}
