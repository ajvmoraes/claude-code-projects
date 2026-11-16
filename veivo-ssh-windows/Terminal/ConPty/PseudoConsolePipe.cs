using System;

namespace VeivoSSH.Terminal.ConPty;

/// <summary>A single anonymous pipe (one end). Disposing closes the handle.</summary>
internal sealed class PseudoConsolePipe : IDisposable
{
    public IntPtr Handle { get; }
    private bool _disposed;

    public PseudoConsolePipe(IntPtr handle) => Handle = handle;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (Handle != IntPtr.Zero)
        {
            NativeMethods.CloseHandle(Handle);
        }
    }
}

/// <summary>The read/write ends of one anonymous pipe pair.</summary>
internal sealed class PipePair : IDisposable
{
    public PseudoConsolePipe ReadSide { get; }
    public PseudoConsolePipe WriteSide { get; }

    public PipePair()
    {
        if (!NativeMethods.CreatePipe(out var readHandle, out var writeHandle, IntPtr.Zero, 0))
        {
            throw new InvalidOperationException("Failed to create pipe: " + System.Runtime.InteropServices.Marshal.GetLastWin32Error());
        }
        ReadSide = new PseudoConsolePipe(readHandle);
        WriteSide = new PseudoConsolePipe(writeHandle);
    }

    public void Dispose()
    {
        ReadSide.Dispose();
        WriteSide.Dispose();
    }
}
