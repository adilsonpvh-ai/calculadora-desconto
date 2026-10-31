namespace CalculadoraDesconto.Core.Calculo;

/// <param name="ValorTabela">Acomodação + Educ × (1 − Bolsa) (planilha G9).</param>
/// <param name="DescontoFracao">−(ValorTabela − ValorAcordo) / Acomodação, como fração (−0,0156 = −1,56%) (planilha G11).</param>
/// <param name="Status">Validação do desconto.</param>
public sealed record ResultadoSimulacao(
    decimal ValorTabela,
    decimal DescontoFracao,
    StatusDesconto Status)
{
    /// <summary>Válido quando Desconto% ≤ 0 (Q-01: zero é válido). Só positivo é erro.</summary>
    public bool EhValido => Status is StatusDesconto.Valido or StatusDesconto.Zero;
}
