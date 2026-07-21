using System.Diagnostics;
using System.Runtime.InteropServices;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Security;

public enum ProcessIntegrityLevel
{
    Unknown = -1,
    Untrusted = 0,
    Low = 1,
    Medium = 2,
    High = 3,
    System = 4
}

public sealed record ProcessIntegritySnapshot(
    int ProcessId,
    string ProcessName,
    ProcessIntegrityLevel IntegrityLevel);

public sealed class ProcessIntegrityService
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x0008;
    private const int TokenIntegrityLevel = 25;
    private const int SecurityMandatoryLowRid = 0x1000;
    private const int SecurityMandatoryMediumRid = 0x2000;
    private const int SecurityMandatoryHighRid = 0x3000;
    private const int SecurityMandatorySystemRid = 0x4000;

    public ProcessIntegrityLevel GetCurrentProcessLevel() =>
        GetProcessLevel(Environment.ProcessId);

    public bool IsHigherIntegrityProcess(int processId) =>
        processId > 0 && IsHigherIntegrity(GetCurrentProcessLevel(), GetProcessLevel(processId));

    public bool TryGetHigherIntegrityForegroundProcess(out ProcessIntegritySnapshot? snapshot)
    {
        snapshot = null;
        var foregroundWindow = NativeMethods.GetForegroundWindow();
        if (foregroundWindow == IntPtr.Zero)
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(foregroundWindow, out var processId);
        if (processId == 0 || processId == Environment.ProcessId)
        {
            return false;
        }

        var currentLevel = GetCurrentProcessLevel();
        var targetLevel = GetProcessLevel(unchecked((int)processId));
        if (!IsHigherIntegrity(currentLevel, targetLevel))
        {
            return false;
        }

        snapshot = new ProcessIntegritySnapshot(
            unchecked((int)processId),
            GetProcessName(unchecked((int)processId)),
            targetLevel);
        return true;
    }

    internal static bool IsHigherIntegrity(
        ProcessIntegrityLevel current,
        ProcessIntegrityLevel target) =>
        current != ProcessIntegrityLevel.Unknown &&
        target != ProcessIntegrityLevel.Unknown &&
        target > current;

    private static ProcessIntegrityLevel GetProcessLevel(int processId)
    {
        var processHandle = NativeMethods.OpenProcess(
            ProcessQueryLimitedInformation,
            false,
            unchecked((uint)processId));
        if (processHandle == IntPtr.Zero)
        {
            return ProcessIntegrityLevel.Unknown;
        }

        try
        {
            if (!NativeMethods.OpenProcessToken(processHandle, TokenQuery, out var tokenHandle))
            {
                return ProcessIntegrityLevel.Unknown;
            }

            try
            {
                return GetTokenLevel(tokenHandle);
            }
            finally
            {
                NativeMethods.CloseHandle(tokenHandle);
            }
        }
        finally
        {
            NativeMethods.CloseHandle(processHandle);
        }
    }

    private static ProcessIntegrityLevel GetTokenLevel(IntPtr tokenHandle)
    {
        NativeMethods.GetTokenInformation(
            tokenHandle,
            TokenIntegrityLevel,
            IntPtr.Zero,
            0,
            out var bufferLength);
        if (bufferLength <= 0)
        {
            return ProcessIntegrityLevel.Unknown;
        }

        var buffer = Marshal.AllocHGlobal(bufferLength);
        try
        {
            if (!NativeMethods.GetTokenInformation(
                    tokenHandle,
                    TokenIntegrityLevel,
                    buffer,
                    bufferLength,
                    out _))
            {
                return ProcessIntegrityLevel.Unknown;
            }

            var sid = Marshal.ReadIntPtr(buffer);
            var authorityCountPointer = NativeMethods.GetSidSubAuthorityCount(sid);
            if (authorityCountPointer == IntPtr.Zero)
            {
                return ProcessIntegrityLevel.Unknown;
            }

            var authorityCount = Marshal.ReadByte(authorityCountPointer);
            if (authorityCount == 0)
            {
                return ProcessIntegrityLevel.Unknown;
            }

            var authorityPointer = NativeMethods.GetSidSubAuthority(sid, (uint)(authorityCount - 1));
            var integrityRid = Marshal.ReadInt32(authorityPointer);
            return integrityRid switch
            {
                < SecurityMandatoryLowRid => ProcessIntegrityLevel.Untrusted,
                < SecurityMandatoryMediumRid => ProcessIntegrityLevel.Low,
                < SecurityMandatoryHighRid => ProcessIntegrityLevel.Medium,
                < SecurityMandatorySystemRid => ProcessIntegrityLevel.High,
                _ => ProcessIntegrityLevel.System
            };
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static string GetProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return $"PID {processId}";
        }
        catch (InvalidOperationException)
        {
            return $"PID {processId}";
        }
    }
}
