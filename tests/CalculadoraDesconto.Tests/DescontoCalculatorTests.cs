using System.Globalization;
using CalculadoraDesconto.Core.Calculo;
using Xunit;

namespace CalculadoraDesconto.Tests;

/// <summary>
/// Casos de paridade TC-01…TC-10 (QUALITY §2). Os esperados foram conferidos por tools/verifica_casos.py (decimal exato).
/// Valores entram como texto (InlineData não aceita decimal) e são convertidos com cultura invariável.
/// </summary>
public class DescontoCalculatorTests
{
    private static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    private static EntradaSimulacao Internato(decimal educ, decimal acomod, decimal bolsa, decimal acordo) =>
        new(Modalidade.Internato, educ, acomod, bolsa, acordo);

    private static EntradaSimulacao Escola(decimal mensalidade, decimal bolsa, decimal acordo) =>
        new(Modalidade.Escola, mensalidade, 0m, bolsa, acordo);

    // ---------- Planilha: aba "Calculadora VIP 2" (só Internato) ----------
    //            id       educ    acomod  bolsa  acordo     tabela     desconto(6 casas)  status
    [Theory]
    [InlineData("TC-01", "480", "1726", "0",   "2179.02", "2206.00", "-0.015632", StatusDesconto.Valido)]   // exemplo da planilha
    [InlineData("TC-02", "698", "2242", "0.5", "2500.00", "2591.00", "-0.040589", StatusDesconto.Valido)]
    [InlineData("TC-03", "480", "1984", "0.5", "2100.00", "2224.00", "-0.062500", StatusDesconto.Valido)]
    [InlineData("TC-04", "480", "2242", "1",   "2000.00", "2242.00", "-0.107939", StatusDesconto.Valido)]
    [InlineData("TC-05", "698", "2242", "0",   "2500.00", "2940.00", "-0.196253", StatusDesconto.Valido)]   // N29:S31
    [InlineData("TC-06", "480", "1726", "1",   "1500.00", "1726.00", "-0.130939", StatusDesconto.Valido)]
    [InlineData("TC-07", "698", "1726", "1",   "1726.00", "1726.00", "0.000000",  StatusDesconto.Zero)]     // Q-01: 0% é válido
    [InlineData("TC-08", "480", "1984", "0",   "2464.00", "2464.00", "0.000000",  StatusDesconto.Zero)]     // Q-01: 0% é válido
    [InlineData("TC-09", "480", "1726", "0",   "2300.00", "2206.00", "0.054461",  StatusDesconto.Positivo)] // acréscimo: erro
    [InlineData("TC-10", "698", "1726", "0.5", "2000.00", "2075.00", "-0.043453", StatusDesconto.Valido)]
    public void Calcula_tabela_desconto_e_status(
        string id, string educ, string acomod, string bolsa, string acordo,
        string esperadoTabela, string esperadoDesconto, StatusDesconto esperadoStatus)
    {
        var r = DescontoCalculator.Calcular(Internato(D(educ), D(acomod), D(bolsa), D(acordo)));

        Assert.Equal(D(esperadoTabela), r.ValorTabela);
        Assert.Equal(D(esperadoDesconto), Math.Round(r.DescontoFracao, 6, MidpointRounding.AwayFromZero));
        Assert.Equal(esperadoStatus, r.Status);
        Assert.Equal(-(D(esperadoTabela) - D(acordo)) / D(acomod), r.DescontoFracao); // RN-04: denominador = acomodação
        _ = id;
    }

    // ---------- Regras ----------
    [Fact]
    public void RN01_exemplo_ancora_da_planilha_5o_bolsa0_basico()
    {
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 2179.02m));

        Assert.Equal(2206m, r.ValorTabela);
        Assert.Equal(-1.56m, Math.Round(r.DescontoFracao * 100m, 2, MidpointRounding.AwayFromZero));
        Assert.True(r.EhValido);
    }

    [Fact]
    public void RN02_bolsa_incide_so_no_educacional_e_nunca_na_acomodacao()
    {
        // Bolsa 100% zera apenas o Educacional (CA-02): tabela = acomodação.
        var r = DescontoCalculator.Calcular(Internato(698m, 1726m, 1m, 1500m));
        Assert.Equal(1726m, r.ValorTabela);
    }

    [Fact]
    public void RN04_denominador_e_a_acomodacao_nao_o_total()
    {
        // Dividir pelo total daria 26,98/2206 = 1,22% (armadilha 1 do MEMORY).
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 2179.02m));
        Assert.NotEqual(-0.0122m, Math.Round(r.DescontoFracao, 4));
    }

    [Fact]
    public void Q07_formula_exata_sem_arredondamento_intermediario()
    {
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 2179.02m));
        Assert.Equal(-(2206m - 2179.02m) / 1726m, r.DescontoFracao);
    }

    [Fact]
    public void Q01_desconto_zero_e_valido_com_mensagem_sem_desconto()
    {
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 2206m));

        Assert.Equal(StatusDesconto.Zero, r.Status);
        Assert.True(r.EhValido);
        Assert.Equal("Sem desconto aplicado", Mensagens.Para(r.Status));
    }

    [Fact]
    public void Q01_desconto_positivo_e_invalido()
    {
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 2206.01m));

        Assert.Equal(StatusDesconto.Positivo, r.Status);
        Assert.False(r.EhValido);
    }

    [Fact]
    public void Q01_centavo_abaixo_da_tabela_ja_e_desconto_valido()
    {
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 2205.99m));
        Assert.Equal(StatusDesconto.Valido, r.Status);
    }

    [Fact]
    public void CA04_mensagens_identicas_as_da_planilha()
    {
        Assert.Equal("Parabéns, Desconto correto!", Mensagens.Para(StatusDesconto.Valido));
        Assert.Equal("Desconto não pode ser Positivo, Favor Corrigir!", Mensagens.Para(StatusDesconto.Positivo));
    }

    [Fact]
    public void Acordo_muito_baixo_calcula_e_pode_passar_de_menos_100_por_cento()
    {
        // QUALITY §8 (Q-08 em aberto): 5º, bolsa 0%, Básico, acordo 1 → ≈ −127,8%.
        var r = DescontoCalculator.Calcular(Internato(480m, 1726m, 0m, 1m));
        Assert.Equal(-127.8m, Math.Round(r.DescontoFracao * 100m, 1, MidpointRounding.AwayFromZero));
        Assert.Equal(StatusDesconto.Valido, r.Status);
    }

    [Theory]
    [InlineData("-0.01", "1726", "480", "2000")]   // bolsa negativa
    [InlineData("1.01", "1726", "480", "2000")]    // bolsa > 1
    [InlineData("0", "0", "480", "2000")]          // acomodação 0 (denominador)
    [InlineData("0", "-1", "480", "2000")]         // acomodação negativa
    [InlineData("0", "1726", "-1", "2000")]        // educ negativo
    [InlineData("0", "1726", "480", "0")]          // RN-11: acordo 0
    [InlineData("0", "1726", "480", "-5")]         // acordo negativo
    public void Entradas_invalidas_lancam_ArgumentOutOfRange(string bolsa, string acomod, string educ, string acordo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DescontoCalculator.Calcular(Internato(D(educ), D(acomod), D(bolsa), D(acordo))));
    }

    [Fact]
    public void Calculo_e_deterministico_e_nao_usa_ponto_flutuante()
    {
        // 0,1 + 0,2 em decimal = 0,3 exato; garante ausência de erros de centavos (armadilha 8).
        var r = DescontoCalculator.Calcular(Internato(0.1m, 0.2m, 0m, 0.3m));
        Assert.Equal(0.3m, r.ValorTabela);
        Assert.Equal(StatusDesconto.Zero, r.Status);
    }

    // ---------- Escola: denominador = mensalidade (RN-16) ----------
    [Theory]
    [InlineData("450", "0", "400", "450", "-0.111111", StatusDesconto.Valido)]
    [InlineData("450", "0.5", "200", "225", "-0.055556", StatusDesconto.Valido)]
    [InlineData("480", "0", "480", "480", "0.000000", StatusDesconto.Zero)]
    [InlineData("698", "0", "700", "698", "0.002865", StatusDesconto.Positivo)]
    public void Escola_calcula_tabela_sobre_a_mensalidade(
        string mensalidade, string bolsa, string acordo, string esperadoTabela, string esperadoDesconto, StatusDesconto esperadoStatus)
    {
        var r = DescontoCalculator.Calcular(Escola(D(mensalidade), D(bolsa), D(acordo)));

        Assert.Equal(D(esperadoTabela), r.ValorTabela);
        Assert.Equal(D(esperadoDesconto), Math.Round(r.DescontoFracao, 6, MidpointRounding.AwayFromZero));
        Assert.Equal(esperadoStatus, r.Status);
        Assert.Equal(-(D(esperadoTabela) - D(acordo)) / D(mensalidade), r.DescontoFracao);
    }

    [Fact]
    public void Escola_bolsa_100_deixa_tabela_zero_e_acordo_positivo_e_erro()
    {
        var r = DescontoCalculator.Calcular(Escola(450m, 1m, 100m));
        Assert.Equal(0m, r.ValorTabela);
        Assert.Equal(StatusDesconto.Positivo, r.Status);
    }

    [Theory]
    [InlineData("0", "0", "200")]
    [InlineData("0", "-1", "200")]
    [InlineData("0", "450", "0")]
    public void Escola_mensalidade_invalida_ou_acordo_zero_lanca(string bolsa, string mensalidade, string acordo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DescontoCalculator.Calcular(Escola(D(mensalidade), D(bolsa), D(acordo))));
    }
}
