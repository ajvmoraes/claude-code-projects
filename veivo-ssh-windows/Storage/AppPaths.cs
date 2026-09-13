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
}
