using System.Collections.Generic;
using System.Windows;
using Microsoft.Win32;
using VeivoSSH.Models;
using VeivoSSH.Storage;

namespace VeivoSSH.Views;

public partial class ExportWindow : Window
{
    private readonly List<SSHServer> _servers;

    public ExportWindow(IEnumerable<SSHServer> servers)
    {
        InitializeComponent();
        _servers = new List<SSHServer>(servers);
        SummaryText.Text = $"Gera um arquivo .json com os {_servers.Count} servidor(es) cadastrados. Chaves privadas não são incluídas — apenas o caminho que cada servidor referencia.";
    }

    private void OnIncludePasswordsChanged(object sender, RoutedEventArgs e)
    {
        PassphrasePanel.Visibility = IncludePasswordsCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnExport(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        string? passphrase = null;

        if (IncludePasswordsCheck.IsChecked == true)
        {
            if (string.IsNullOrEmpty(PassphraseBox.Password) || PassphraseBox.Password != ConfirmPassphraseBox.Password)
            {
                ErrorText.Text = "As senhas de proteção não coincidem ou estão em branco.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            passphrase = PassphraseBox.Password;
        }

        var document = ExportImportService.MakeBackup(_servers, passphrase);

        var dialog = new SaveFileDialog
        {
            Title = "Salvar backup dos servidores",
            FileName = "veivo-ssh-backup.json",
            Filter = "Arquivo JSON (*.json)|*.json"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            ExportImportService.EncodeToFile(document, dialog.FileName);
            Close();
        }
        catch (System.Exception ex)
        {
            ErrorText.Text = "Falha ao salvar: " + ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
