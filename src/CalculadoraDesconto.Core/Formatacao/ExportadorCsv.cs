using System.Text;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Modelos;

namespace CalculadoraDesconto.Core.Formatacao;

/// <summary>CSV do histórico: separador ';', vírgula decimal. Gravar em UTF-8 com BOM (abre com acentos no Excel).</summary>
public static class ExportadorCsv
{
    public static readonly string[] Cabecalho =
    {
        "Data/hora", "Modalidade", "Série", "Bolsa", "Acomodação", "Educacional", "Valor de tabela", "Valor acordo", "Desconto", "Status",
    };

    public static string Gerar(IEnumerable<Simulacao> simulacoes)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(';', Cabecalho)).Append("\r\n");
        foreach (var s in simulacoes)
        {
            string[] campos =
            {
                FormatadorPtBr.DataHora(s.DataHora),
                RotulosModalidade.De(s.Modalidade),
                Texto(s.Serie),
                FormatadorPtBr.PercentualInteiro(s.Bolsa),
                Texto(s.Acomodacao),
                FormatadorPtBr.Decimal2(s.ValorEducacional),
                FormatadorPtBr.Decimal2(s.ValorTabela),
                FormatadorPtBr.Decimal2(s.ValorAcordo),
                FormatadorPtBr.Percentual(s.DescontoFracao),
                RotuloStatus(s.Status),
            };
            sb.Append(string.Join(';', campos.Select(Escapar))).Append("\r\n");
        }
        return sb.ToString();
    }

    public static string RotuloStatus(StatusDesconto status) => status switch
    {
        StatusDesconto.Valido => "Válido",
        StatusDesconto.Zero => "Sem desconto (válido)",
        StatusDesconto.Positivo => "Inválido (positivo)",
        _ => status.ToString(),
    };

    // O Excel executa como fórmula o que começa com = + - @; o apóstrofo força texto. Só nos campos digitados pelo usuário.
    private static string Texto(string valor) =>
        valor.Length > 0 && "=+-@".Contains(valor[0]) ? "'" + valor : valor;

    private static string Escapar(string campo) =>
        campo.IndexOfAny(new[] { ';', '"', '\r', '\n' }) >= 0 ? "\"" + campo.Replace("\"", "\"\"") + "\"" : campo;
}
