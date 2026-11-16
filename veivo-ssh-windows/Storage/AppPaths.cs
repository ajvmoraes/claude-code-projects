using System;
using System.IO;

namespace VeivoSSH.Storage;

internal static class AppPaths
{
    public static string AppDataDir
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VeivoSSH");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string ServersFilePath => Path.Combine(AppDataDir, "servers.json");

    public static string CredentialsDir
    {
        get
        {
            var dir = Path.Combine(AppDataDir, "Credentials");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    /// <summary>
    /// WebView2's own browser profile/cache. Deliberately under LocalAppData (not the
    /// roaming ApplicationData used above, and never wherever the .exe happens to be
    /// running from) — WebView2 defaults to a folder next to the executable, which
    /// fails with a bare "0x8000FFFF (E_UNEXPECTED)" if that location isn't reliably
    /// writable, e.g. because the .exe is being run straight out of a synced OneDrive
    /// folder. A fixed local folder sidesteps that regardless of where the app lives.
    /// </summary>
    public static string WebView2UserDataDir
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VeivoSSH", "WebView2");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
}
