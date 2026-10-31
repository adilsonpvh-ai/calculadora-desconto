using System.Windows;
using CalculadoraDesconto.App.ViewModels;

namespace CalculadoraDesconto.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) => CampoSerie.Focus();
    }

    // Formata "2179,02" como "2.179,02" ao sair do campo (a lógica fica no ViewModel).
    private void CampoValorAcordo_LostFocus(object sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.FormatarValorAcordo();
}
