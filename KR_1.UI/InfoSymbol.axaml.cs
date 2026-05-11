using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace KR_1.UI.Controls;

public partial class InfoSymbol : UserControl
{
    public static readonly StyledProperty<string> TipProperty =
        AvaloniaProperty.Register<InfoSymbol, string>(nameof(Tip), defaultValue: string.Empty);

    public string Tip
    {
        get => this.GetValue(TipProperty);
        set => this.SetValue(TipProperty, value);
    }

    public InfoSymbol()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
