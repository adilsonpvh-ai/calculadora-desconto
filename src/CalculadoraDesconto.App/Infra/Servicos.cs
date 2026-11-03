using System.Windows;
using CalculadoraDesconto.Core.Calculo;
using Microsoft.Win32;

namespace CalculadoraDesconto.App.Infra;

/// <summary>Diálogos do sistema, isolados para manter os ViewModels sem referência a janelas.</summary>
public interface IDialogoService
{
    void Informar(string titulo, string mensagem);
    void Erro(string titulo, string mensagem);
    bool Confirmar(string titulo, string mensagem);

    /// <summary>Retorna o caminho escolhido ou null se cancelado (RULES §2.4: só grava onde o usuário escolher).</summary>
    string? EscolherArquivoParaSalvar(string nomeSugerido, string filtro);
}

/// <summary>Abre as telas secundárias.</summary>
public interface INavegacao
{
    void AbrirHistorico();

    /// <summary>Abre "Editar preços" no modo pedido. Retorna true se o usuário salvou alterações ou trocou o ano.</summary>
    bool AbrirEdicaoPrecos(Modalidade modalidade);
}

public sealed class DialogoService : IDialogoService
{
    private static Window? Dono => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                                   ?? Application.Current?.MainWindow;

    public void Informar(string titulo, string mensagem) =>
        MessageBox.Show(Dono!, mensagem, titulo, MessageBoxButton.OK, MessageBoxImage.Information);

    public void Erro(string titulo, string mensagem) =>
        MessageBox.Show(Dono!, mensagem, titulo, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirmar(string titulo, string mensagem) =>
        MessageBox.Show(Dono!, mensagem, titulo, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
        == MessageBoxResult.Yes;

    public string? EscolherArquivoParaSalvar(string nomeSugerido, string filtro)
    {
        var dialogo = new SaveFileDialog { FileName = nomeSugerido, Filter = filtro, AddExtension = true, OverwritePrompt = true };
        return dialogo.ShowDialog(Dono) == true ? dialogo.FileName : null;
    }
}
