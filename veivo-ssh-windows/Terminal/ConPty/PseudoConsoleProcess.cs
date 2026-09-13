using System;
using System.Runtime.InteropServices;
using System.Text;

namespace VeivoSSH.Terminal.ConPty;

/// <summary>Launches a child process attached to a pseudo console (ConPTY).</summary>
internal sealed class PseudoConsoleProcess : IDisposable
{
    public NativeMethods.PROCESS_INFORMATION ProcessInfo { get; }
    private readonly IntPtr _attributeList;
    private bool _disposed;

    private PseudoConsoleProcess(NativeMethods.PROCESS_INFORMATION processInfo, IntPtr attributeList)
    {
        ProcessInfo = processInfo;
        _attributeList = attributeList;
    }

    public static PseudoConsoleProcess Start(string commandLine, PseudoConsole pseudoConsole, string? workingDirectory = null)
    {
        IntPtr attributeListSize = IntPtr.Zero;
        NativeMethods.InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref attributeListSize);

        IntPtr attributeList = Marshal.AllocHGlobal(attributeListSize);
        try
        {
            if (!NativeMethods.InitializeProcThreadAttributeList(attributeList, 1, 0, ref attributeListSize))
            {
                throw new InvalidOperationException("InitializeProcThreadAttributeList failed: " + Marshal.GetLastWin32Error());
            }

            if (!NativeMethods.UpdateProcThreadAttribute(
                    attributeList,
                    0,
                    (IntPtr)NativeMethods.PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE,
                    pseudoConsole.Handle,
                    (IntPtr)IntPtr.Size,
                    IntPtr.Zero,
                    IntPtr.Zero))
            {
                throw new InvalidOperationException("UpdateProcThreadAttribute failed: " + Marshal.GetLastWin32Error());
            }

            var startupInfo = new NativeMethods.STARTUPINFOEX
            {
                StartupInfo = new NativeMethods.STARTUPINFO(),
                lpAttributeList = attributeList
            };
            startupInfo.StartupInfo.cb = Marshal.SizeOf<NativeMethods.STARTUPINFOEX>();

            var commandLineBuffer = new StringBuilder(commandLine, Math.Max(commandLine.Length + 32, 512));

            bool created = NativeMethods.CreateProcess(
                lpApplicationName: null,
                lpCommandLine: commandLineBuffer,
                lpProcessAttributes: IntPtr.Zero,
                lpThreadAttributes: IntPtr.Zero,
                bInheritHandles: false,
                dwCreationFlags: NativeMethods.EXTENDED_STARTUPINFO_PRESENT,
                lpEnvironment: IntPtr.Zero,
                lpCurrentDirectory: workingDirectory,
                lpStartupInfo: ref startupInfo,
                lpProcessInformation: out var processInfo);

            if (!created)
            {
                throw new InvalidOperationException("CreateProcess failed: " + Marshal.GetLastWin32Error());
            }

            return new PseudoConsoleProcess(processInfo, attributeList);
        }
        catch
        {
            Marshal.FreeHGlobal(attributeList);
            throw;
        }
    }

    public bool HasExited(out uint exitCode)
    {
        exitCode = 0;
        return NativeMethods.GetExitCodeProcess(ProcessInfo.hProcess, out exitCode) && exitCode != 259; // STILL_ACTIVE = 259
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        NativeMethods.DeleteProcThreadAttributeList(_attributeList);
        Marshal.FreeHGlobal(_attributeList);
        if (ProcessInfo.hThread != IntPtr.Zero) NativeMethods.CloseHandle(ProcessInfo.hThread);
        if (ProcessInfo.hProcess != IntPtr.Zero) NativeMethods.CloseHandle(ProcessInfo.hProcess);
    }
}
