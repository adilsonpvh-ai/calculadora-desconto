using System.Windows.Input;

namespace CalculadoraDesconto.App.Infra;

/// <summary>Comando simples (sem dependência externa). CanExecute é reavaliado pelo CommandManager.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _executar;
    private readonly Func<object?, bool>? _podeExecutar;

    public RelayCommand(Action executar, Func<bool>? podeExecutar = null)
        : this(_ => executar(), podeExecutar is null ? null : _ => podeExecutar())
    {
    }

    public RelayCommand(Action<object?> executar, Func<object?, bool>? podeExecutar = null)
    {
        _executar = executar ?? throw new ArgumentNullException(nameof(executar));
        _podeExecutar = podeExecutar;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parametro) => _podeExecutar?.Invoke(parametro) ?? true;

    public void Execute(object? parametro) => _executar(parametro);

    public static void Reavaliar() => CommandManager.InvalidateRequerySuggested();
}
