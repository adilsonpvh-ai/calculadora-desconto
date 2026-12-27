using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;
using Xunit;

namespace CalculadoraDesconto.Tests;

public class FormatacaoTests
{
    [Theory]
    [InlineData("2179,02", "2179.02")]
    [InlineData("2.179,02", "2179.02")]
    [InlineData("R$ 2.179,02", "2179.02")]
    [InlineData("R$2179,5", "2179.5")]
    [InlineData("2179", "2179")]
    [InlineData("2.179", "2179")]
    [InlineData(" 1.234.567,89 ", "1234567.89")]
    [InlineData("0,01", "0.01")]
    [InlineData("9.999.999,99", "9999999.99")]
    [InlineData("1200'", "1200")]
    [InlineData("1200.50", "1200.50")]
    [InlineData("2179.02", "2179.02")]
    [InlineData("2179.2", "2179.2")]
    [InlineData("1200,", "1200")]
    public void ParserMoeda_aceita_formatos_pt_BR(string texto, string esperado)
    {
        Assert.True(ParserMoeda.TentarConverter(texto, out decimal v));
        Assert.Equal(decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData("2,179.02")]
    [InlineData("1.23,45")]      // agrupamento inválido
    [InlineData("-5,00")]
    [InlineData("1e3")]
    [InlineData("12,345")]       // mais de 2 casas
    [InlineData(",50")]
    [InlineData("10.000.000,00")] // acima do máximo técnico
    public void ParserMoeda_rejeita_formatos_invalidos(string? texto)
    {
        Assert.False(ParserMoeda.TentarConverter(texto, out decimal v));
        Assert.Equal(0m, v);
    }

    [Theory]
    [InlineData("1200'", "1200,")]
    [InlineData("1200.50", "1200,50")]
    [InlineData("2179.2", "2179,2")]
    [InlineData("2.179", "2.179")]
    [InlineData("2.179,02", "2.179,02")]
    [InlineData("1.200.50", "1.200,50")]
    public void AjustarSeparador_troca_apostrofo_e_ponto_decimal_e_preserva_milhar(string texto, string esperado)
    {
        Assert.Equal(esperado, ParserMoeda.AjustarSeparador(texto));
    }

    [Fact]
    public void RN11_valor_zero_converte_mas_e_responsabilidade_do_chamador_rejeitar()
    {
        Assert.True(ParserMoeda.TentarConverter("0", out decimal v));
        Assert.Equal(0m, v);
    }

    [Theory]
    [InlineData("2206", "R$ 2.206,00")]
    [InlineData("2179.02", "R$ 2.179,02")]
    [InlineData("1234567.891", "R$ 1.234.567,89")]
    [InlineData("0", "R$ 0,00")]
    public void Moeda_formata_pt_BR(string valor, string esperado) =>
        Assert.Equal(esperado, FormatadorPtBr.Moeda(decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Percentual_preserva_sinal_arredonda_away_from_zero_e_nunca_mostra_menos_zero()
    {
        Assert.Equal("-1,56%", FormatadorPtBr.Percentual(-0.0156315m));
        Assert.Equal("5,45%", FormatadorPtBr.Percentual(0.054461m));
        Assert.Equal("0,00%", FormatadorPtBr.Percentual(0m));
        Assert.Equal("0,00%", FormatadorPtBr.Percentual(-0.00001m));
        Assert.Equal("-0,13%", FormatadorPtBr.Percentual(-0.00125m)); // metade → afasta de zero
        Assert.Equal("-127,70%", FormatadorPtBr.Percentual(-1.277m));
    }

    [Fact]
    public void PercentualInteiro_para_bolsa()
    {
        Assert.Equal("0%", FormatadorPtBr.PercentualInteiro(0m));
        Assert.Equal("50%", FormatadorPtBr.PercentualInteiro(0.5m));
        Assert.Equal("100%", FormatadorPtBr.PercentualInteiro(1m));
    }

    [Fact]
    public void Conversao_centavos_e_basis_points()
    {
        Assert.Equal(172600L, Conversao.ParaCentavos(1726m));
        Assert.Equal(217902L, Conversao.ParaCentavos(2179.02m));
        Assert.Equal(2179.02m, Conversao.DeCentavos(217902));
        Assert.Equal(-156L, Conversao.FracaoParaBp(-0.0156315m));
        Assert.Equal(5000L, Conversao.FracaoParaBp(0.5m));
        Assert.Equal(0.5m, Conversao.BpParaFracao(5000));
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+cmd", "'+cmd")]
    [InlineData("-2", "'-2")]
    [InlineData("@a", "'@a")]
    [InlineData("1º Ano", "1º Ano")]
    public void ExportadorCsv_nao_deixa_texto_virar_formula(string nome, string esperado)
    {
        var s = new Simulacao(1, new DateTime(2026, 1, 2), 2026, Modalidade.Internato, nome, 0m, "—",
            100m, 200m, 300m, 250m, -0.25m, StatusDesconto.Valido);
        string[] campos = ExportadorCsv.Gerar(new[] { s }).Split("\r\n")[1].Split(';');
        Assert.Equal(esperado, campos[2]);
        Assert.StartsWith("-", campos[8]); // desconto negativo continua número
    }

    [Fact]
    public void ExportadorCsv_gera_cabecalho_ponto_e_virgula_e_virgula_decimal()
    {
        var s = new Simulacao(1, new DateTime(2026, 10, 27, 9, 30, 0), 2026, Modalidade.Internato, "5º", 0m,
            "Básico", 480m, 1726m, 2206m, 2179.02m, -0.0156315m, StatusDesconto.Valido);
        var zero = new Simulacao(2, new DateTime(2026, 10, 27, 9, 31, 0), 2026, Modalidade.Escola, "1º E.M", 0.5m,
            Simulacao.AcomodacaoAusente, 698m, 0m, 349m, 349m, 0m, StatusDesconto.Zero);

        string csv = ExportadorCsv.Gerar(new[] { s, zero });
        string[] linhas = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Data/hora;Modalidade;Série;Bolsa;Acomodação;Educacional;Valor de tabela;Valor acordo;Desconto;Status", linhas[0]);
        Assert.Equal("27/10/2026 09:30;Internato;5º;0%;Básico;480,00;2.206,00;2.179,02;-1,56%;Válido", linhas[1]);
        Assert.Equal($"27/10/2026 09:31;Escola;1º E.M;50%;{Simulacao.AcomodacaoAusente};698,00;349,00;349,00;0,00%;Sem desconto (válido)", linhas[2]);
    }

    [Fact]
    public void ValidadorPrecos_aplica_regras_de_edicao()
    {
        Assert.Null(ValidadorPrecos.Validar(new AlteracaoSerie(1, "5º", 480m, 1726m), "5º"));
        Assert.Null(ValidadorPrecos.Validar(new AlteracaoSerie(1, "5º", 0m, 1726m), "5º")); // Educ pode ser 0
        Assert.NotNull(ValidadorPrecos.Validar(new AlteracaoSerie(1, "5º", -1m, 1726m), "5º"));
        Assert.NotNull(ValidadorPrecos.Validar(new AlteracaoSerie(1, "5º", 480m, -1m), "5º"));
        Assert.NotNull(ValidadorPrecos.Validar(new AlteracaoSerie(1, "  ", 480m, 1726m), "5º"));
        Assert.Null(ValidadorPrecos.Validar(new AlteracaoSerieEscola(1, "1º", 450m), "1º"));
        Assert.NotNull(ValidadorPrecos.Validar(new AlteracaoSerieEscola(1, "1º", 0m), "1º"));
        Assert.Null(ValidadorPrecos.Validar(new AlteracaoAcomodacao(1, 0.01m), "Básico"));
        Assert.NotNull(ValidadorPrecos.Validar(new AlteracaoAcomodacao(1, 0m), "Básico"));
    }
}
