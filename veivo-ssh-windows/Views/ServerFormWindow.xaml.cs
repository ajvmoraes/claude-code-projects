using System;
using System.Windows;
using Microsoft.Win32;
using VeivoSSH.Models;
using VeivoSSH.Storage;

namespace VeivoSSH.Views;

public partial class ServerFormWindow : Window
{
    private readonly Guid _serverId;
    private readonly bool _isEditing;
    private readonly SSHServer? _original;

    public SSHServer? Result { get; private set; }
    public string? EnteredPassword { get; private set; }

    public ServerFormWindow(SSHServer? existing)
    {
        InitializeComponent();
        _isEditing = existing is not null;
        _original = existing;
        _serverId = existing?.Id ?? Guid.NewGuid();

        HeaderText.Text = _isEditing ? "Editar servidor" : "Novo servidor";
        SaveButton.Content = _isEditing ? "Salvar" : "Adicionar";

        if (existing is not null)
        {
            NameBox.Text = existing.Name;
            GroupBox.Text = existing.Group;
            HostBox.Text = existing.Host;
            UsernameBox.Text = existing.Username;
            PortBox.Text = existing.Port.ToString();
            IdentityPathBox.Text = existing.IdentityFilePath;
            ProxyJumpBox.Text = existing.ProxyJump;
            ExtraArgsBox.Text = existing.ExtraArgs;
            NotesBox.Text = existing.Notes;

            if (existing.AuthMethod == SSHAuthMethod.Password)
            {
                AuthPasswordRadio.IsChecked = true;
            }
        }

        UpdateAuthPanels();
    }

    private void OnAuthMethodChanged(object sender, RoutedEventArgs e) => UpdateAuthPanels();

    private void UpdateAuthPanels()
    {
        if (KeyPanel is null || PasswordPanel is null) return; // Fires once before InitializeComponent finishes.
        bool isKey = AuthKeyRadio.IsChecked == true;
        KeyPanel.Visibility = isKey ? Visibility.Visible : Visibility.Collapsed;
        PasswordPanel.Visibility = isKey ? Visibility.Collapsed : Visibility.Visible;

        if (!isKey && PasswordLabel is not null)
        {
            bool hasExisting = CredentialStore.HasPassword(_serverId);
            PasswordLabel.Text = hasExisting ? "Nova senha (deixe em branco para manter)" : "Senha";
        }
    }

    private void OnBrowseKey(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Selecione o arquivo de chave privada",
            InitialDirectory = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\.ssh"),
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true)
        {
            IdentityPathBox.Text = dialog.FileName;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var host = HostBox.Text.Trim();
        var username = UsernameBox.Text.Trim();

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(host) || string.IsNullOrEmpty(username))
        {
            MessageBox.Show(this, "Preencha nome, host e usuário.", "Campos obrigatórios", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!int.TryParse(PortBox.Text.Trim(), out var port) || port <= 0 || port > 65535)
        {
            MessageBox.Show(this, "Porta inválida.", "Campo inválido", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var server = new SSHServer
        {
            Id = _serverId,
            Name = name,
            Host = host,
            Port = port,
            Username = username,
            AuthMethod = AuthKeyRadio.IsChecked == true ? SSHAuthMethod.Key : SSHAuthMethod.Password,
            IdentityFilePath = IdentityPathBox.Text.Trim(),
            ProxyJump = ProxyJumpBox.Text.Trim(),
            ExtraArgs = ExtraArgsBox.Text.Trim(),
            Group = GroupBox.Text.Trim(),
            Notes = NotesBox.Text,
            IsFavorite = _original?.IsFavorite ?? false
        };

        Result = server;
        EnteredPassword = string.IsNullOrEmpty(PasswordBox.Password) ? null : PasswordBox.Password;

        DialogResult = true;
        Close();
    }
}
