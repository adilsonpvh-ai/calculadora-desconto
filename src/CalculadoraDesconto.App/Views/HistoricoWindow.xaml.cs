using System.Windows;
using System.Windows.Controls;
using CalculadoraDesconto.App.ViewModels;

namespace CalculadoraDesconto.App.Views;

public partial class HistoricoWindow : Window
{
    public HistoricoWindow(HistoricoViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    // DataGrid.SelectedItems não é vinculável: repassa a seleção ao ViewModel.
    private void Grade_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        (DataContext as HistoricoViewModel)?.DefinirSelecionadas(Grade.SelectedItems.OfType<LinhaHistorico>());
}
