using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace EmuHub.Views;

/// <summary>Simple message box. Closes with Enter/Esc, or A/B on the controller.</summary>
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

/// <summary>Yes/No question dialog. Returns true when the user picks the first button.</summary>
public sealed class ConfirmBox : Window
{
    bool _result;

    ConfirmBox(string title, string text, string yes, string no)
    {
        Title = title;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#151821"));

        var yesBtn = new Button { Content = yes, MinWidth = 140, Classes = { "accent" } };
        var noBtn = new Button { Content = no, MinWidth = 100 };
        yesBtn.Click += (_, _) => { _result = true; Close(); };
        noBtn.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 20,
            Children =
            {
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 14 },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { noBtn, yesBtn },
                },
            },
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { _result = true; Close(); }
            else if (e.Key == Key.Escape) Close();
        };
    }

    public static async Task<bool> Ask(Window owner, string title, string text, string yes, string no)
    {
        var box = new ConfirmBox(title, text, yes, no);
        await box.ShowDialog(owner);
        return box._result;
    }
}
