using System.Windows;
using CalculadoraDesconto.App.ViewModels;
using CalculadoraDesconto.App.Views;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Contratos;

namespace CalculadoraDesconto.App.Infra;

/// <summary>Cria e exibe as telas secundárias (composição manual, sem container de DI).</summary>
public sealed class Navegacao : INavegacao
{
    private readonly IPrecosRepository _precos;
    private readonly ISimulacaoRepository _simulacoes;
    private readonly IParametroRepository _parametros;
    private readonly IDialogoService _dialogo;

    public Navegacao(
        IPrecosRepository precos,
        ISimulacaoRepository simulacoes,
        IParametroRepository parametros,
        IDialogoService dialogo)
    {
        _precos = precos;
        _simulacoes = simulacoes;
        _parametros = parametros;
        _dialogo = dialogo;
    }

    private static Window? Dono => Application.Current.MainWindow;

    public void AbrirHistorico()
    {
        var janela = new HistoricoWindow(new HistoricoViewModel(_simulacoes, _dialogo)) { Owner = Dono };
        janela.ShowDialog();
    }

    public bool AbrirEdicaoPrecos(Modalidade modalidade)
    {
        var vm = new EdicaoPrecosViewModel(_precos, _parametros, _dialogo, modalidade);
        var janela = new EdicaoPrecosWindow(vm) { Owner = Dono };
        janela.ShowDialog();
        return vm.Salvou || vm.AnoAtivoMudou;
    }
}
