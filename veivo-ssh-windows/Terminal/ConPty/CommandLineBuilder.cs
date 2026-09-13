using System.Collections.Generic;
using System.Text;

namespace VeivoSSH.Terminal.ConPty;

/// <summary>
/// Builds a single Win32 command-line string from an argv-style array, following the
/// quoting/escaping rules CommandLineToArgvW (and therefore every CRT, including
/// OpenSSH's) expects — see
/// https://learn.microsoft.com/archive/blogs/twistylittlepassagesallalike/everyone-quotes-command-line-arguments-the-wrong-way
/// </summary>
internal static class CommandLineBuilder
{
    public static string Build(string executable, IEnumerable<string> args)
    {
        var sb = new StringBuilder();
        AppendArgument(sb, executable);
        foreach (var arg in args)
        {
            sb.Append(' ');
            AppendArgument(sb, arg);
        }
        return sb.ToString();
    }

    private static void AppendArgument(StringBuilder sb, string argument)
    {
        if (argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
        {
            sb.Append(argument);
            return;
        }

        sb.Append('"');
        for (int i = 0; i < argument.Length; i++)
        {
            int backslashCount = 0;
            while (i < argument.Length && argument[i] == '\\')
            {
                backslashCount++;
                i++;
            }

            if (i == argument.Length)
            {
                sb.Append('\\', backslashCount * 2);
                break;
            }
            else if (argument[i] == '"')
            {
                sb.Append('\\', backslashCount * 2 + 1);
                sb.Append('"');
            }
            else
            {
                sb.Append('\\', backslashCount);
                sb.Append(argument[i]);
            }
        }
        sb.Append('"');
    }
}
