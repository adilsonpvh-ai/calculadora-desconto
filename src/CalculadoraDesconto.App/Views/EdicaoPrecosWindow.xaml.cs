using System.Windows;
using CalculadoraDesconto.App.ViewModels;

namespace CalculadoraDesconto.App.Views;

public partial class EdicaoPrecosWindow : Window
{
    public EdicaoPrecosWindow(EdicaoPrecosViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.SolicitouFechar += (_, _) => DialogResult = true;
    }
}
