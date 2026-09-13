using System.Windows;
using VeivoSSH.Storage;

namespace VeivoSSH;

public partial class App : Application
{
    public static ServerStore ServerStore { get; } = new();
    public static TerminalAppearance Appearance { get; } = new();
}
