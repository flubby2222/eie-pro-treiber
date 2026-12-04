using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace EiePro.WinUsbTest;

/// <summary>The EIE Pro opened through WinUSB: one handle per interface.</summary>
internal sealed unsafe class Device : IDeviceControl, IDisposable
{
    private const string HardwareIdPart = "vid_09e8&pid_0010";

    private readonly SafeFileHandle file;

    private Device(SafeFileHandle file, IntPtr interface0, IntPtr interface1)
    {
        this.file = file;
        Interface0 = interface0;
        Interface1 = interface1;
    }

    public IntPtr Interface0 { get; }
    public IntPtr Interface1 { get; }

    /// <summary>Finds exactly one EIE Pro bound to WinUSB; throws otherwise.</summary>
    public static string FindPath()
    {
        Guid guid = Native.WinUsbDeviceInterface;
        int result = Native.CM_Get_Device_Interface_List_SizeW(out uint length, ref guid, null, Native.CmGetDeviceInterfaceListPresent);
        if (result != 0)
        {
            throw new InvalidOperationException($"CM_Get_Device_Interface_List_Size meldet {result}.");
        }

        var buffer = new char[length];
        result = Native.CM_Get_Device_Interface_ListW(ref guid, null, buffer, length, Native.CmGetDeviceInterfaceListPresent);
        if (result != 0)
        {
            throw new InvalidOperationException($"CM_Get_Device_Interface_List meldet {result}.");
        }

        var matches = new string(buffer)
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p.Contains(HardwareIdPart, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new InvalidOperationException(
                "Kein EIE Pro mit WinUSB gefunden. Ist das Gerät angeschlossen und auf „WinUsb Device“ umgebunden?"),
            _ => throw new InvalidOperationException($"{matches.Count} EIE Pro mit WinUSB gefunden; erwartet genau eins."),
        };
    }

    public static Device Open(string path)
    {
        SafeFileHandle file = Native.CreateFileW(
            path,
            Native.GenericRead | Native.GenericWrite,
            Native.FileShareRead | Native.FileShareWrite,
            IntPtr.Zero,
            Native.OpenExisting,
            Native.FileFlagOverlapped,
            IntPtr.Zero);
        if (file.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "CreateFile");
        }

        if (!Native.WinUsb_Initialize(file, out IntPtr interface0))
        {
            int error = Marshal.GetLastPInvokeError();
            file.Dispose();
            throw new Win32Exception(error, "WinUsb_Initialize");
        }

        if (!Native.WinUsb_GetAssociatedInterface(interface0, 0, out IntPtr interface1))
        {
            int error = Marshal.GetLastPInvokeError();
            Native.WinUsb_Free(interface0);
            file.Dispose();
            throw new Win32Exception(error, "WinUsb_GetAssociatedInterface");
        }

        return new Device(file, interface0, interface1);
    }

    public IntPtr Handle(Target target) => target == Target.Interface0 ? Interface0 : Interface1;

    /// <summary>Sends one command from the fixed table and returns the response bytes (IN only).</summary>
    public byte[] Send(ControlCommand command)
    {
        var setup = new Native.SetupPacket
        {
            RequestType = command.RequestType,
            Request = command.Request,
            Value = command.Value,
            Index = command.Index,
            Length = command.Length,
        };

        byte[] buffer = command.IsIn ? new byte[command.Length] : command.Data.ToArray();
        uint transferred;
        bool ok;
        fixed (byte* p = buffer)
        {
            ok = Native.WinUsb_ControlTransfer(Handle(command.Target), setup, buffer.Length > 0 ? p : null, (uint)buffer.Length, out transferred, IntPtr.Zero);
        }

        if (!ok)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"WinUsb_ControlTransfer ({command.Name})");
        }

        return command.IsIn ? buffer[..(int)transferred] : [];
    }

    public void SelectAlternateSetting1()
    {
        Check(Native.WinUsb_SetCurrentAlternateSetting(Interface0, 1), "WinUsb_SetCurrentAlternateSetting (Schnittstelle 0)");
        Check(Native.WinUsb_SetCurrentAlternateSetting(Interface1, 1), "WinUsb_SetCurrentAlternateSetting (Schnittstelle 1)");
    }

    public void AbortAndResetBulkInPipe()
    {
        Check(Native.WinUsb_AbortPipe(Interface1, Commands.BulkInPipe), "WinUsb_AbortPipe 0x86");
        Check(Native.WinUsb_ResetPipe(Interface1, Commands.BulkInPipe), "WinUsb_ResetPipe 0x86");
    }

    public void SetTimeout(IntPtr handle, byte pipe, uint milliseconds) =>
        Check(Native.WinUsb_SetPipePolicy(handle, pipe, Native.PipeTransferTimeout, sizeof(uint), ref milliseconds), $"WinUsb_SetPipePolicy 0x{pipe:X2}");

    private static void Check(bool ok, string what)
    {
        if (!ok)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), what);
        }
    }

    public void Dispose()
    {
        Native.WinUsb_Free(Interface1);
        Native.WinUsb_Free(Interface0);
        file.Dispose();
    }
}
