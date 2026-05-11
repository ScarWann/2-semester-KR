using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace KR_1.UI.Views.Dialogs;

public partial class ErrorDialog : Window
{
    public ErrorDialog()
    {
        AvaloniaXamlLoader.Load(this);
        this.TitleText = this.FindControl<TextBlock>("TitleText")!;
        this.MessageText = this.FindControl<TextBlock>("MessageText")!;
    }

    public static void ShowAsync(string title, string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var dialog = new ErrorDialog();
            dialog.TitleText.Text = title;
            dialog.MessageText.Text = message;
            dialog.Show();
        });
    }

    public static async Task ShowAsyncModal(string title, string message, Window owner)
    {
        var dialog = new ErrorDialog();
        dialog.TitleText.Text = title;
        dialog.MessageText.Text = message;
        await dialog.ShowDialog(owner);
    }

    private void OnOkClicked(object? sender, RoutedEventArgs e) => this.Close();
}
