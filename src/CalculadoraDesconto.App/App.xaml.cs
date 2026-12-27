using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.App.ViewModels;
using CalculadoraDesconto.App.Views;
using CalculadoraDesconto.Core.Modelos;
using CalculadoraDesconto.Data;
using CalculadoraDesconto.Data.Repositorios;

namespace CalculadoraDesconto.App;

public partial class App : Application
{
    private BancoLocal? _banco;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ConfigurarCulturaPtBr(); // CD-07: único ponto onde a cultura é definida

        DispatcherUnhandledException += (_, args) =>
        {
            // Mensagem genérica e log sem dados do usuário (SECURITY A-08).
            RegistroErros.Gravar(args.Exception, BancoLocal.PastaPadrao);
            MessageBox.Show("Ocorreu um erro inesperado. Feche e abra o programa novamente.\n\n" + args.Exception.GetType().Name,
                "Calculadora de Desconto", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            _banco = BancoLocal.Padrao();
            if (!InicializarBanco(_banco))
            {
                Shutdown(1);
                return;
            }

            var precos = new PrecosRepository(_banco);
            var parametros = new ParametroRepository(_banco);
            var simulacoes = new SimulacaoRepository(_banco);
            var dialogo = new DialogoService();
            var navegacao = new Navegacao(precos, simulacoes, parametros, dialogo);
            var tema = new TemaService();

            tema.Aplicar(parametros.Obter(Parametros.Tema));

            var viewModel = new MainViewModel(precos, simulacoes, parametros, navegacao, tema);
            var janela = new MainWindow(viewModel);
            MainWindow = janela;
            janela.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Não foi possível iniciar o programa.\n\n" + ex.Message,
                "Calculadora de Desconto", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <summary>FLOW §4. Retorna false se o usuário desistir.</summary>
    private static bool InicializarBanco(BancoLocal banco)
    {
        try
        {
            banco.Inicializar();
            return true;
        }
        catch (BancoCorrompidoException ex)
        {
            var escolha = MessageBox.Show(
                "O arquivo de dados parece estar corrompido:\n" + ex.Caminho + "\n\n" +
                "Sim: restaurar o backup mais recente.\n" +
                "Não: criar um banco novo com os preços da planilha (o arquivo atual é preservado com a extensão .corrompido).\n" +
                "Cancelar: sair sem alterar nada.",
                "Calculadora de Desconto", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);

            if (escolha == MessageBoxResult.Cancel) return false;

            if (escolha == MessageBoxResult.Yes && !banco.RestaurarUltimoBackup())
            {
                MessageBox.Show("Nenhum backup disponível. Será criado um banco novo (o arquivo atual será preservado).",
                    "Calculadora de Desconto", MessageBoxButton.OK, MessageBoxImage.Information);
                banco.ArquivarArquivoAtual();
            }
            else if (escolha == MessageBoxResult.No)
            {
                banco.ArquivarArquivoAtual();
            }

            banco.Inicializar();
            return true;
        }
    }

    private static void ConfigurarCulturaPtBr()
    {
        var cultura = new CultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _banco?.Dispose();
        base.OnExit(e);
    }
}
