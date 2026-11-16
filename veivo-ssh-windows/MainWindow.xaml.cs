using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using VeivoSSH.Models;
using VeivoSSH.Storage;
using VeivoSSH.Terminal;
using VeivoSSH.Views;

namespace VeivoSSH;

public partial class MainWindow : Window
{
    private sealed class OpenSession
    {
        public required Guid Id { get; init; }
        public required SSHServer Server { get; init; }
        public required TerminalHostControl Control { get; init; }
        public required Border TabChip { get; init; }
        public required TextBlock TabLabel { get; init; }
    }

    private readonly ServerStore _store = App.ServerStore;
    private readonly TerminalAppearance _appearance = App.Appearance;
    private readonly List<OpenSession> _sessions = new();
    private Guid? _selectedSessionId;
    private string _searchText = "";

    private static readonly Brush SelectedTabBrush = new SolidColorBrush(Color.FromArgb(0x30, 0x00, 0x78, 0xD4));
    private static readonly Brush RowHoverBrush = new SolidColorBrush(Color.FromArgb(0x18, 0x00, 0x00, 0x00));

    public MainWindow()
    {
        InitializeComponent();
        _store.Servers.CollectionChanged += (_, _) => RefreshSidebar();
        RefreshSidebar();
    }

    // MARK: - Sidebar

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        _searchText = SearchBox.Text;
        RefreshSidebar();
    }

    private IEnumerable<SSHServer> FilteredServers()
    {
        if (string.IsNullOrWhiteSpace(_searchText)) return _store.Servers;
        var q = _searchText.Trim().ToLowerInvariant();
        return _store.Servers.Where(s =>
            s.Name.ToLowerInvariant().Contains(q) ||
            s.Host.ToLowerInvariant().Contains(q) ||
            s.Username.ToLowerInvariant().Contains(q) ||
            s.Group.ToLowerInvariant().Contains(q));
    }

    private void RefreshSidebar()
    {
        SidebarList.Children.Clear();
        var filtered = FilteredServers().ToList();

        var favorites = filtered.Where(s => s.IsFavorite).OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (favorites.Count > 0)
        {
            SidebarList.Children.Add(BuildSectionHeader("Favoritos"));
            foreach (var server in favorites) SidebarList.Children.Add(BuildServerRow(server));
        }

        var groups = filtered.Where(s => !s.IsFavorite)
            .GroupBy(s => string.IsNullOrWhiteSpace(s.Group) ? "Servidores" : s.Group.Trim())
            .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase);

        foreach (var group in groups)
        {
            SidebarList.Children.Add(BuildSectionHeader(group.Key));
            foreach (var server in group.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                SidebarList.Children.Add(BuildServerRow(server));
            }
        }

        if (_store.Servers.Count == 0)
        {
            SidebarList.Children.Add(new TextBlock
            {
                Text = "Nenhum servidor cadastrado ainda.",
                Foreground = Brushes.Gray,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12, 12, 12, 0)
            });
        }
    }

    private static UIElement BuildSectionHeader(string text) => new TextBlock
    {
        Text = text,
        FontWeight = FontWeights.SemiBold,
        Foreground = Brushes.Gray,
        FontSize = 11,
        Margin = new Thickness(12, 14, 12, 4)
    };

    private UIElement BuildServerRow(SSHServer server)
    {
        var isOpen = _sessions.Any(s => s.Server.Id == server.Id);

        var nameText = new TextBlock { Text = server.Name, FontWeight = FontWeights.Medium };
        var subtitleText = new TextBlock { Text = server.Subtitle, FontSize = 11, Foreground = Brushes.Gray };
        var textStack = new StackPanel();
        textStack.Children.Add(nameText);
        textStack.Children.Add(subtitleText);

        var statusDot = new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = isOpen ? Brushes.MediumSeaGreen : Brushes.Transparent,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(statusDot, 0);
        Grid.SetColumn(textStack, 1);
        grid.Children.Add(statusDot);
        grid.Children.Add(textStack);

        if (server.IsFavorite)
        {
            var star = new TextBlock { Text = "★", Foreground = Brushes.Goldenrod, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(star, 2);
            grid.Children.Add(star);
        }

        var border = new Border
        {
            Child = grid,
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(6, 1, 6, 1),
            CornerRadius = new CornerRadius(6),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand
        };
        border.MouseEnter += (_, _) => border.Background = RowHoverBrush;
        border.MouseLeave += (_, _) => border.Background = Brushes.Transparent;
        border.MouseLeftButtonUp += (_, _) => Connect(server);
        border.ContextMenu = BuildContextMenu(server);

        return border;
    }

    private ContextMenu BuildContextMenu(SSHServer server)
    {
        var menu = new ContextMenu();

        var connectItem = new MenuItem { Header = "Conectar" };
        connectItem.Click += (_, _) => Connect(server);
        menu.Items.Add(connectItem);

        var newSessionItem = new MenuItem { Header = "Abrir nova sessão" };
        newSessionItem.Click += (_, _) => OpenNewSession(server);
        menu.Items.Add(newSessionItem);

        menu.Items.Add(new Separator());

        var favoriteItem = new MenuItem { Header = server.IsFavorite ? "Remover dos favoritos" : "Marcar como favorito" };
        favoriteItem.Click += (_, _) => _store.ToggleFavorite(server);
        menu.Items.Add(favoriteItem);

        var editItem = new MenuItem { Header = "Editar…" };
        editItem.Click += (_, _) => EditServer(server);
        menu.Items.Add(editItem);

        var duplicateItem = new MenuItem { Header = "Duplicar" };
        duplicateItem.Click += (_, _) => _store.Duplicate(server);
        menu.Items.Add(duplicateItem);

        var copyItem = new MenuItem { Header = "Copiar comando SSH" };
        copyItem.Click += (_, _) => Clipboard.SetText(server.ShellCommandDescription());
        menu.Items.Add(copyItem);

        menu.Items.Add(new Separator());

        var deleteItem = new MenuItem { Header = "Excluir…" };
        deleteItem.Click += (_, _) => DeleteServer(server);
        menu.Items.Add(deleteItem);

        return menu;
    }

    private void DeleteServer(SSHServer server)
    {
        var result = MessageBox.Show(this,
            $"Isso remove \"{server.Name}\" e a senha salva (se houver). Não afeta sessões já abertas.",
            "Excluir servidor?", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            _store.Delete(server);
        }
    }

    private void EditServer(SSHServer server)
    {
        var dialog = new ServerFormWindow(server) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } updated)
        {
            _store.Update(updated);
            if (dialog.EnteredPassword is { } password)
            {
                CredentialStore.SavePassword(updated.Id, password);
            }
        }
    }

    // MARK: - Toolbar actions

    private void OnAddServer(object sender, RoutedEventArgs e)
    {
        var dialog = new ServerFormWindow(null) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } server)
        {
            _store.Add(server);
            if (dialog.EnteredPassword is { } password)
            {
                CredentialStore.SavePassword(server.Id, password);
            }
        }
    }

    private void OnPreferences(object sender, RoutedEventArgs e)
    {
        var dialog = new PreferencesWindow(_appearance) { Owner = this };
        dialog.ShowDialog();
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        if (_store.Servers.Count == 0)
        {
            MessageBox.Show(this, "Cadastre ao menos um servidor antes de exportar.", "Nada para exportar", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new ExportWindow(_store.Servers) { Owner = this };
        dialog.ShowDialog();
    }

    private void OnImport(object sender, RoutedEventArgs e)
    {
        var dialog = new ImportWindow { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } result)
        {
            _store.Merge(result.Imported);
            MessageBox.Show(this,
                $"{result.Imported.Count} servidor(es) importado(s). Senhas restauradas: {result.PasswordsRestored}.",
                "Importação concluída", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void OnZoomIn(object sender, RoutedEventArgs e) => _appearance.ZoomIn();
    private void OnZoomOut(object sender, RoutedEventArgs e) => _appearance.ZoomOut();
    private void OnZoomReset(object sender, RoutedEventArgs e) => _appearance.ResetToDefault();

    // MARK: - Session management

    private void Connect(SSHServer server)
    {
        var existing = _sessions.FirstOrDefault(s => s.Server.Id == server.Id);
        if (existing is not null)
        {
            SelectSession(existing.Id);
            return;
        }
        OpenNewSession(server);
    }

    private void OpenNewSession(SSHServer server)
    {
        var control = new TerminalHostControl(server, _appearance) { Visibility = Visibility.Collapsed };
        var sessionId = Guid.NewGuid();

        var label = new TextBlock { Text = server.Name, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        var closeButton = new Button
        {
            Content = "✕",
            FontSize = 10,
            Padding = new Thickness(4, 0, 4, 0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var chipContent = new StackPanel { Orientation = Orientation.Horizontal };
        chipContent.Children.Add(label);
        chipContent.Children.Add(closeButton);

        var chip = new Border
        {
            Child = chipContent,
            Padding = new Thickness(10, 5, 6, 5),
            Margin = new Thickness(2, 0, 2, 0),
            CornerRadius = new CornerRadius(6),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand
        };

        var session = new OpenSession { Id = sessionId, Server = server, Control = control, TabChip = chip, TabLabel = label };
        _sessions.Add(session);

        chip.MouseLeftButtonUp += (_, _) => SelectSession(sessionId);
        closeButton.Click += (_, _) => CloseSession(sessionId);

        control.TitleChanged += title => Dispatcher.Invoke(() => label.Text = title);
        control.SessionEnded += () => Dispatcher.Invoke(() => CloseSession(sessionId));

        TabStripPanel.Children.Add(chip);
        SessionHost.Children.Add(control);
        RefreshSidebar();

        SelectSession(sessionId);
    }

    private void SelectSession(Guid sessionId)
    {
        _selectedSessionId = sessionId;
        WelcomePanel.Visibility = Visibility.Collapsed;

        foreach (var session in _sessions)
        {
            bool isSelected = session.Id == sessionId;
            session.Control.Visibility = isSelected ? Visibility.Visible : Visibility.Collapsed;
            session.TabChip.Background = isSelected ? SelectedTabBrush : Brushes.Transparent;
        }
    }

    private void CloseSession(Guid sessionId)
    {
        var session = _sessions.FirstOrDefault(s => s.Id == sessionId);
        if (session is null) return;

        SessionHost.Children.Remove(session.Control);
        TabStripPanel.Children.Remove(session.TabChip);
        session.Control.Dispose();
        _sessions.Remove(session);
        RefreshSidebar();

        if (_selectedSessionId == sessionId)
        {
            var next = _sessions.LastOrDefault();
            if (next is not null)
            {
                SelectSession(next.Id);
            }
            else
            {
                _selectedSessionId = null;
                WelcomePanel.Visibility = Visibility.Visible;
            }
        }
    }
}
