using System.Windows;
using Microsoft.Win32;
using VeivoSSH.Storage;

namespace VeivoSSH.Views;

public partial class ImportWindow : Window
{
    private BackupDocument? _document;

    public ImportResult? Result { get; private set; }

    public ImportWindow()
    {
        InitializeComponent();
    }

    private void OnPickFile(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Selecione o arquivo de backup",
            Filter = "Arquivo JSON (*.json)|*.json"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            _document = ExportImportService.DecodeFromFile(dialog.FileName);
            FoundText.Text = $"{_document.Entries.Count} servidor(es) encontrados.";
            FoundText.Visibility = Visibility.Visible;
            PassphrasePanel.Visibility = _document.KdfSaltBase64 is not null ? Visibility.Visible : Visibility.Collapsed;
            ErrorText.Visibility = Visibility.Collapsed;
            ImportButton.IsEnabled = true;
        }
        catch (System.Exception ex)
        {
            _document = null;
            ImportButton.IsEnabled = false;
            FoundText.Visibility = Visibility.Collapsed;
            ErrorText.Text = "Arquivo inválido: " + ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnImport(object sender, RoutedEventArgs e)
    {
        if (_document is null) return;
        var passphrase = string.IsNullOrEmpty(PassphraseBox.Password) ? null : PassphraseBox.Password;
        Result = ExportImportService.Restore(_document, passphrase);
        DialogResult = true;
        Close();
    }
}
