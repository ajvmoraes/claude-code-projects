using System;

namespace VeivoSSH.Terminal.ConPty;

/// <summary>Thin wrapper over the Win32 pseudo console handle (HPCON).</summary>
internal sealed class PseudoConsole : IDisposable
{
    public IntPtr Handle { get; }
    private bool _disposed;

    private PseudoConsole(IntPtr handle) => Handle = handle;

    public static PseudoConsole Create(IntPtr inputReadSide, IntPtr outputWriteSide, int cols, int rows)
    {
        var size = new NativeMethods.COORD { X = (short)Math.Max(1, cols), Y = (short)Math.Max(1, rows) };
        int hr = NativeMethods.CreatePseudoConsole(size, inputReadSide, outputWriteSide, 0, out var handle);
        if (hr != 0)
        {
            throw new InvalidOperationException($"CreatePseudoConsole failed with HRESULT 0x{hr:X8}");
        }
        return new PseudoConsole(handle);
    }

    public void Resize(int cols, int rows)
    {
        var size = new NativeMethods.COORD { X = (short)Math.Max(1, cols), Y = (short)Math.Max(1, rows) };
        NativeMethods.ResizePseudoConsole(Handle, size);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        NativeMethods.ClosePseudoConsole(Handle);
    }
}
