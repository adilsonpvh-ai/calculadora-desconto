using System.Windows;
using Microsoft.Win32;

namespace CalculadoraDesconto.App.Infra;

/// <summary>Troca o ResourceDictionary de tema (Claro.xaml / Escuro.xaml, mesmas chaves; DESIGN-SYSTEM §8).</summary>
public sealed class TemaService
{
    public const string Sistema = "sistema";
    public const string Claro = "claro";
    public const string Escuro = "escuro";

    public static readonly IReadOnlyList<string> Opcoes = new[] { Sistema, Claro, Escuro };

    public static string Rotulo(string tema) => tema switch
    {
        Claro => "Claro",
        Escuro => "Escuro",
        _ => "Sistema",
    };

    public static string Normalizar(string? tema) =>
        tema is Claro or Escuro ? tema : Sistema;

    public void Aplicar(string? tema)
    {
        bool escuro = Normalizar(tema) switch
        {
            Escuro => true,
            Claro => false,
            _ => SistemaUsaTemaEscuro(),
        };

        var novo = new ResourceDictionary
        {
            Source = new Uri(escuro ? "Temas/Escuro.xaml" : "Temas/Claro.xaml", UriKind.Relative),
        };

        var recursos = Application.Current.Resources.MergedDictionaries;
        var atual = recursos.FirstOrDefault(d => d.Source?.OriginalString is "Temas/Claro.xaml" or "Temas/Escuro.xaml");
        if (atual is null) recursos.Insert(0, novo);
        else recursos[recursos.IndexOf(atual)] = novo;
    }

    private static bool SistemaUsaTemaEscuro()
    {
        try
        {
            using var chave = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return chave?.GetValue("AppsUseLightTheme") is int claro && claro == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
