using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using VeivoSSH.Models;
using VeivoSSH.Storage;
using VeivoSSH.Terminal.ConPty;

namespace VeivoSSH.Terminal;

/// <summary>
/// Hosts one embedded, fully interactive SSH session: a real ConPTY running
/// `ssh.exe` (Windows' own bundled OpenSSH client), rendered through xterm.js in a
/// WebView2. One instance per open tab. Mirrors the Mac app's
/// TerminalHostView/LocalProcessTerminalView pairing, just with WebView2+xterm.js
/// standing in for SwiftTerm's native rendering.
/// </summary>
public partial class TerminalHostControl : UserControl, IDisposable
{
    public event Action<string>? TitleChanged;
    public event Action? SessionEnded;

    private readonly SSHServer _server;
    private readonly TerminalAppearance _appearance;
    private ConPtyTerminal? _conPty;
    private bool _sessionStarted;
    private bool _disposed;

    private string? _pendingPassword;
    private readonly StringBuilder _recentOutputText = new();
    private DateTime _sessionStartedAt;

    public TerminalHostControl(SSHServer server, TerminalAppearance appearance)
    {
        InitializeComponent();
        _server = server;
        _appearance = appearance;
        _appearance.PropertyChanged += (_, _) => _ = ApplyAppearanceAsync();

        Loaded += async (_, _) => await InitializeAsync();
        Unloaded += (_, _) => Dispose();
    }

    private async Task InitializeAsync()
    {
        try
        {
            // Shared environment (see App.GetWebView2EnvironmentAsync) pinned to a
            // fixed LocalAppData folder: WebView2 otherwise defaults to a folder next
            // to the .exe, which fails outright when that location isn't reliably
            // writable (e.g. running straight out of a synced OneDrive folder).
            var environment = await App.GetWebView2EnvironmentAsync();
            await WebView.EnsureCoreWebView2Async(environment);
        }
        catch (Exception ex)
        {
            ShowOverlay("WebView2 não encontrado",
                "O Microsoft Edge WebView2 Runtime não foi localizado. Ele já vem instalado no Windows 11 " +
                "por padrão; se este erro persistir, instale o \"Evergreen WebView2 Runtime\" da Microsoft.\n\n" +
                ex.Message);
            return;
        }

        var wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        WebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "veivossh.local", wwwroot, CoreWebView2HostResourceAccessKind.Allow);
        WebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
        WebView.CoreWebView2.Navigate("https://veivossh.local/terminal.html");
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var json = e.TryGetWebMessageAsString();
        if (json is null) return;

        JsonElement root;
        try
        {
            root = JsonDocument.Parse(json).RootElement;
        }
        catch
        {
            return;
        }

        var type = root.TryGetProperty("type", out var t) ? t.GetString() : null;
        switch (type)
        {
            case "ready":
                if (!_sessionStarted)
                {
                    _sessionStarted = true;
                    int cols = root.TryGetProperty("cols", out var c) ? c.GetInt32() : 80;
                    int rows = root.TryGetProperty("rows", out var r) ? r.GetInt32() : 24;
                    await ApplyAppearanceAsync();
                    StartSession(cols, rows);
                }
                break;

            case "input":
                if (_conPty is not null && root.TryGetProperty("data", out var dataEl))
                {
                    var data = dataEl.GetString() ?? "";
                    var bytes = Encoding.UTF8.GetBytes(data);
                    try
                    {
                        await _conPty.Input.WriteAsync(bytes);
                        await _conPty.Input.FlushAsync();
                    }
                    catch
                    {
                        // Session likely already closing; nothing useful to do.
                    }
                }
                break;

            case "resize":
                if (_conPty is not null &&
                    root.TryGetProperty("cols", out var rc) && root.TryGetProperty("rows", out var rr))
                {
                    _conPty.Resize(rc.GetInt32(), rr.GetInt32());
                }
                break;
        }
    }

    private void StartSession(int cols, int rows)
    {
        var sshExe = Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\OpenSSH\ssh.exe");
        var args = _server.BuildSSHArguments();
        var commandLine = CommandLineBuilder.Build(sshExe, args);

        TitleChanged?.Invoke(_server.Name);
        _sessionStartedAt = DateTime.UtcNow;

        if (_server.AuthMethod == SSHAuthMethod.Password)
        {
            _pendingPassword = CredentialStore.ReadPassword(_server.Id);
        }

        try
        {
            _conPty = ConPtyTerminal.Start(commandLine, cols, rows);
        }
        catch (Exception ex)
        {
            ShowOverlay("Falha ao iniciar sessão", ex.Message);
            return;
        }

        _ = PumpOutputAsync(_conPty);
        _ = WatchForExitAsync(_conPty);
    }

    private async Task PumpOutputAsync(ConPtyTerminal conPty)
    {
        var buffer = new byte[4096];
        try
        {
            while (true)
            {
                int read = await conPty.Output.ReadAsync(buffer.AsMemory(0, buffer.Length));
                if (read <= 0) break;

                var chunk = buffer.AsSpan(0, read).ToArray();
                await WriteToTerminalAsync(chunk);
                MaybeAutoTypePassword(chunk);
            }
        }
        catch
        {
            // Pipe closed because the process exited; WatchForExitAsync handles UI feedback.
        }
    }

    private async Task WriteToTerminalAsync(byte[] chunk)
    {
        var base64 = Convert.ToBase64String(chunk);
        await Dispatcher.InvokeAsync(async () =>
        {
            if (WebView.CoreWebView2 is null) return;
            try
            {
                await WebView.CoreWebView2.ExecuteScriptAsync($"writeToTerminal('{base64}')");
            }
            catch
            {
                // Control may already be tearing down.
            }
        });
    }

    /// <summary>Best-effort convenience, mirroring the Mac app: watches raw output text for
    /// a "password:" style prompt for the first ~20s and types the stored password once.
    /// If it never fires, the user just types it — this is a real interactive terminal.</summary>
    private void MaybeAutoTypePassword(byte[] chunk)
    {
        if (_pendingPassword is null) return;
        if ((DateTime.UtcNow - _sessionStartedAt).TotalSeconds > 20)
        {
            _pendingPassword = null;
            return;
        }

        _recentOutputText.Append(Encoding.UTF8.GetString(chunk));
        if (_recentOutputText.Length > 500)
        {
            _recentOutputText.Remove(0, _recentOutputText.Length - 500);
        }

        var text = _recentOutputText.ToString().ToLowerInvariant();
        if (text.Contains("password:") || text.Contains("senha:"))
        {
            var password = _pendingPassword;
            _pendingPassword = null;
            _ = SendInputAsync(password + "\r");
        }
    }

    private async Task SendInputAsync(string text)
    {
        if (_conPty is null) return;
        try
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            await _conPty.Input.WriteAsync(bytes);
            await _conPty.Input.FlushAsync();
        }
        catch
        {
            // Ignore: session likely closing.
        }
    }

    private async Task WatchForExitAsync(ConPtyTerminal conPty)
    {
        await conPty.WaitForExitAsync();
        await Dispatcher.InvokeAsync(() =>
        {
            ShowOverlay("Sessão encerrada", $"A conexão com {_server.Host} foi finalizada.");
            SessionEnded?.Invoke();
        });
    }

    private async Task ApplyAppearanceAsync()
    {
        if (WebView.CoreWebView2 is null) return;
        var script = $"setTerminalOptions('{EscapeForJs(_appearance.FontName)}', {_appearance.FontSize.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '{_appearance.ForegroundHex}', '{_appearance.BackgroundHex}')";
        try
        {
            await Dispatcher.InvokeAsync(async () => await WebView.CoreWebView2.ExecuteScriptAsync(script));
        }
        catch
        {
            // Ignore if the control is mid-teardown.
        }
    }

    private static string EscapeForJs(string value) => value.Replace("\\", "\\\\").Replace("'", "\\'");

    private void ShowOverlay(string title, string message)
    {
        OverlayTitle.Text = title;
        OverlayMessage.Text = message;
        OverlayGrid.Visibility = Visibility.Visible;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _conPty?.Dispose();
        _conPty = null;
    }
}
