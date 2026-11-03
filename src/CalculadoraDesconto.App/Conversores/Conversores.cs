using System.Globalization;
using System.Windows.Data;
using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.Core.Calculo;

namespace CalculadoraDesconto.App.Conversores;

/// <summary>"sistema" → "Sistema", "claro" → "Claro", "escuro" → "Escuro".</summary>
public sealed class RotuloTemaConverter : IValueConverter
{
    public static readonly RotuloTemaConverter Instancia = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        TemaService.Rotulo(value as string ?? TemaService.Sistema);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Internato / Escola no combo da calculadora e da edição de preços.</summary>
public sealed class RotuloModalidadeConverter : IValueConverter
{
    public static readonly RotuloModalidadeConverter Instancia = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Modalidade modalidade ? RotulosModalidade.De(modalidade) : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Texto vazio do filtro vira "Todas".</summary>
public sealed class VazioParaTodasConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.IsNullOrEmpty(value as string) ? "Todas" : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
