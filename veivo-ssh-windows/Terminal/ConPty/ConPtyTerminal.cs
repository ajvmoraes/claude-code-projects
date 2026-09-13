using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace VeivoSSH.Terminal.ConPty;

/// <summary>
/// A real interactive Windows pseudo-console (ConPTY) running one child process
/// (here, always the OS's own OpenSSH client, `ssh.exe`). This is the Windows
/// equivalent of the Mac app's `LocalProcess`/forkpty: the OS grants desktop apps
/// the ability to spawn arbitrary processes, so there's no need for an in-process
/// SSH protocol implementation the way the iOS app requires.
/// </summary>
internal sealed class ConPtyTerminal : IDisposable
{
    public Stream Input { get; }
    public Stream Output { get; }

    private readonly PseudoConsole _pseudoConsole;
    private readonly PseudoConsoleProcess _process;
    private bool _disposed;

    private ConPtyTerminal(PseudoConsole pseudoConsole, PseudoConsoleProcess process, Stream input, Stream output)
    {
        _pseudoConsole = pseudoConsole;
        _process = process;
        Input = input;
        Output = output;
    }

    public static ConPtyTerminal Start(string commandLine, int cols, int rows, string? workingDirectory = null)
    {
        var inputPipe = new PipePair();   // ReadSide -> console's stdin, WriteSide -> ours (we write here)
        var outputPipe = new PipePair();  // WriteSide -> console's stdout, ReadSide -> ours (we read here)

        var pseudoConsole = PseudoConsole.Create(inputPipe.ReadSide.Handle, outputPipe.WriteSide.Handle, cols, rows);

        // The pseudo console duplicates what it needs internally; the parent process
        // doesn't need these ends once the console exists.
        inputPipe.ReadSide.Dispose();
        outputPipe.WriteSide.Dispose();

        PseudoConsoleProcess process;
        try
        {
            process = PseudoConsoleProcess.Start(commandLine, pseudoConsole, workingDirectory);
        }
        catch
        {
            pseudoConsole.Dispose();
            inputPipe.WriteSide.Dispose();
            outputPipe.ReadSide.Dispose();
            throw;
        }

        var inputStream = new FileStream(new SafeFileHandle(inputPipe.WriteSide.Handle, ownsHandle: true), FileAccess.Write);
        var outputStream = new FileStream(new SafeFileHandle(outputPipe.ReadSide.Handle, ownsHandle: true), FileAccess.Read);

        return new ConPtyTerminal(pseudoConsole, process, inputStream, outputStream);
    }

    public void Resize(int cols, int rows) => _pseudoConsole.Resize(cols, rows);

    /// <summary>Polls for process exit without blocking the caller; intended to run on a background task.</summary>
    public async Task WaitForExitAsync()
    {
        while (!_process.HasExited(out _))
        {
            await Task.Delay(250).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Input.Dispose();
        Output.Dispose();
        _pseudoConsole.Dispose();
        _process.Dispose();
    }
}
