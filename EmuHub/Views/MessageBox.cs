using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace EmuHub.Views;

/// <summary>Caixa de mensagem simples. Fecha com Enter/Esc, ou A/B no controle.</summary>
public sealed class MessageBox : Window
{
    public MessageBox(string title, string text)
    {
        Title = title;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#151821"));

        var ok = new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 90 };
        ok.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 20,
            Children =
            {
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 14 },
                ok,
            },
        };

        KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Escape) Close();
        };
    }

    public static Task Show(Window owner, string title, string text) =>
        new MessageBox(title, text).ShowDialog(owner);
}
