using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using VeivoSSH.Storage;

namespace VeivoSSH;

public partial class App : Application
{
    public static ServerStore ServerStore { get; } = new();
    public static TerminalAppearance Appearance { get; } = new();

    private static Task<CoreWebView2Environment>? _webView2EnvironmentTask;

    /// <summary>
    /// One shared environment for every open tab's WebView2 control — the pattern
    /// Microsoft's own multi-instance WebView2 samples use. Each control creating its
    /// own environment against the same user data folder is the wrong pattern: that
    /// folder acts as a Chromium profile lock, so a second independently-created
    /// environment pointed at it can fail or hang while the first is still live.
    /// Safe to call without locking: every caller runs on the WPF UI thread.
    /// </summary>
    public static Task<CoreWebView2Environment> GetWebView2EnvironmentAsync() =>
        _webView2EnvironmentTask ??= CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: AppPaths.WebView2UserDataDir);
}
