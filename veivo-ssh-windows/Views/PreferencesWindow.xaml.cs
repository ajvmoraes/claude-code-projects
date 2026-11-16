using System;
using System.Windows;
using System.Windows.Media;
using VeivoSSH.Storage;

namespace VeivoSSH.Views;

public partial class PreferencesWindow : Window
{
    private readonly TerminalAppearance _appearance;
    private bool _loaded;

    public PreferencesWindow(TerminalAppearance appearance)
    {
        InitializeComponent();
        _appearance = appearance;

        FontCombo.ItemsSource = TerminalAppearance.AvailableFonts;
        FontCombo.SelectedItem = _appearance.FontName;
        FontSizeSlider.Value = _appearance.FontSize;
        ForegroundHexBox.Text = _appearance.ForegroundHex;
        BackgroundHexBox.Text = _appearance.BackgroundHex;

        _loaded = true;
        UpdatePreview();
    }

    private void OnFontChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!_loaded) return;
        if (FontCombo.SelectedItem is string font)
        {
            _appearance.FontName = font;
            UpdatePreview();
        }
    }

    private void OnFontSizeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        FontSizeLabel.Text = $"Tamanho: {(int)FontSizeSlider.Value} pt";
        if (!_loaded) return;
        _appearance.FontSize = FontSizeSlider.Value;
        UpdatePreview();
    }

    private void OnForegroundHexChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (!_loaded) return;
        if (TryParseColor(ForegroundHexBox.Text, out _))
        {
            _appearance.ForegroundHex = ForegroundHexBox.Text;
        }
        UpdatePreview();
    }

    private void OnBackgroundHexChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (!_loaded) return;
        if (TryParseColor(BackgroundHexBox.Text, out _))
        {
            _appearance.BackgroundHex = BackgroundHexBox.Text;
        }
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (TryParseColor(ForegroundHexBox.Text, out var fg))
        {
            PreviewText.Foreground = new SolidColorBrush(fg);
            ForegroundSwatch.Background = new SolidColorBrush(fg);
        }
        if (TryParseColor(BackgroundHexBox.Text, out var bg))
        {
            PreviewBorder.Background = new SolidColorBrush(bg);
            BackgroundSwatch.Background = new SolidColorBrush(bg);
        }
        PreviewText.FontSize = FontSizeSlider.Value;
    }

    private static bool TryParseColor(string hex, out Color color)
    {
        try
        {
            var converted = ColorConverter.ConvertFromString(hex);
            if (converted is Color c)
            {
                color = c;
                return true;
            }
        }
        catch
        {
            // Fall through to default.
        }
        color = Colors.Black;
        return false;
    }

    private void OnResetDefault(object sender, RoutedEventArgs e)
    {
        _appearance.ResetToDefault();
        FontCombo.SelectedItem = _appearance.FontName;
        FontSizeSlider.Value = _appearance.FontSize;
        ForegroundHexBox.Text = _appearance.ForegroundHex;
        BackgroundHexBox.Text = _appearance.BackgroundHex;
        UpdatePreview();
    }

    private void OnDone(object sender, RoutedEventArgs e) => Close();
}
