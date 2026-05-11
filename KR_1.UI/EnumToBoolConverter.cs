using System.Globalization;
using Avalonia.Data.Converters;

namespace KR_1.UI.ViewModels;

/// <summary>
/// Converts between an enum value and bool for RadioButton IsChecked bindings.
/// ConverterParameter must be the string name of the enum member.
/// </summary>
public class EnumToBoolConverter : IValueConverter
{
    public static readonly EnumToBoolConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || parameter is null) return false;
        return value.ToString() == parameter.ToString();
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true && parameter is not null)
            return Enum.Parse(targetType, parameter.ToString()!);
        return Avalonia.Data.BindingOperations.DoNothing;
    }
}
