namespace CalculadoraDesconto.Core.Calculo;

/// <summary>Mensagens de negócio em um único lugar (CD-08). As duas primeiras são idênticas às da planilha (H11).</summary>
public static class Mensagens
{
    public const string DescontoCorreto = "Parabéns, Desconto correto!";
    public const string DescontoPositivo = "Desconto não pode ser Positivo, Favor Corrigir!";
    public const string SemDesconto = "Sem desconto aplicado";
    public const string InformeValorAcordo = "Informe o Valor Acordo";

    public static string Para(StatusDesconto status) => status switch
    {
        StatusDesconto.Valido => DescontoCorreto,
        StatusDesconto.Zero => SemDesconto,
        StatusDesconto.Positivo => DescontoPositivo,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
