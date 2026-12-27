using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.App.ViewModels;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Data;
using CalculadoraDesconto.Data.Repositorios;
using Xunit;

namespace CalculadoraDesconto.Tests;

public sealed class AppTests : IDisposable
{
    private readonly BancoLocal _banco = BancoLocal.EmMemoria();
    private readonly PrecosRepository _precos;
    private readonly ParametroRepository _parametros;

    public AppTests()
    {
        _banco.Inicializar(2026);
        _precos = new PrecosRepository(_banco);
        _parametros = new ParametroRepository(_banco);
    }

    public void Dispose() => _banco.Dispose();

    [Theory]
    [InlineData(Modalidade.Internato)]
    [InlineData(Modalidade.Escola)]
    public void Tela_principal_usa_o_preco_do_modo_escolhido(Modalidade modalidade)
    {
        // Mesma série nos dois modos, com preços diferentes: trocar um pelo outro muda o resultado.
        _precos.IncluirInternato(2026, "Teste", 100m, 200m);
        _precos.IncluirEscola(2026, "Teste", 700m);
        var vm = new MainViewModel(_precos, new SimulacaoRepository(_banco), _parametros, new SemNavegacao(), new TemaService());

        vm.ModalidadeSelecionada = modalidade;
        vm.SerieSelecionada = vm.Series.Single(s => s.Nome == "Teste");
        vm.AcomodacaoSelecionada = vm.Acomodacoes[0];
        vm.ValorAcordoTexto = "50,00";

        decimal esperado = modalidade == Modalidade.Internato ? 100m + vm.Acomodacoes[0].Valor : 700m;
        Assert.Equal(FormatadorPtBr.Moeda(esperado), vm.ValorTabelaTexto);
    }

    [Fact]
    public void Editar_precos_so_pergunta_ao_fechar_com_alteracao_nao_salva()
    {
        var dialogo = new DialogoFalso();
        var vm = new EdicaoPrecosViewModel(_precos, _parametros, dialogo);

        Assert.True(vm.PodeFechar());
        Assert.Equal(0, dialogo.Perguntas);

        vm.Series[0].EducInternato.Texto = "999,00";
        Assert.False(vm.PodeFechar()); // usuário respondeu "não"
        Assert.Equal(1, dialogo.Perguntas);

        vm.SalvarCommand.Execute(null);
        Assert.True(vm.PodeFechar());
        Assert.Equal(1, dialogo.Perguntas);
    }

    [Fact]
    public void Log_de_erro_grava_tipo_e_nao_grava_a_mensagem()
    {
        string pasta = Path.Combine(Path.GetTempPath(), "calc-log-" + Guid.NewGuid().ToString("N"));
        try
        {
            RegistroErros.Gravar(new InvalidOperationException("segredo-externo", new FormatException("segredo-interno")), pasta);

            string log = File.ReadAllText(Path.Combine(pasta, RegistroErros.NomeArquivo));
            Assert.Contains(nameof(InvalidOperationException), log);
            Assert.Contains(nameof(FormatException), log);
            Assert.DoesNotContain("segredo", log);
        }
        finally
        {
            Directory.Delete(pasta, recursive: true);
        }
    }

    private sealed class SemNavegacao : INavegacao
    {
        public void AbrirHistorico() { }
        public bool AbrirEdicaoPrecos(Modalidade modalidade) => false;
    }

    private sealed class DialogoFalso : IDialogoService
    {
        public int Perguntas { get; private set; }
        public bool Confirmar(string titulo, string mensagem) { Perguntas++; return false; }
        public void Informar(string titulo, string mensagem) { }
        public void Erro(string titulo, string mensagem) { }
        public string? EscolherArquivoParaSalvar(string nomeSugerido, string filtro) => null;
    }
}
