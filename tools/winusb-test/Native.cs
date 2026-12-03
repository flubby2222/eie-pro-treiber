using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace EiePro.WinUsbTest;

/// <summary>P/Invoke declarations for winusb.dll, cfgmgr32.dll and kernel32.dll.</summary>
internal static unsafe class Native
{
    public const int ErrorIoPending = 997;
    public const int ErrorSemTimeout = 121;
    public const int ErrorOperationAborted = 995;

    /// <summary>Device interface GUID that winusb.inf ("WinUsb Device") registers.</summary>
    public static readonly Guid WinUsbDeviceInterface = new("F72FE0D4-CBCB-407d-8814-9ED673D0DD6B");

    public const uint PipeTransferTimeout = 0x03;

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SetupPacket
    {
        public byte RequestType;
        public byte Request;
        public ushort Value;
        public ushort Index;
        public ushort Length;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct IsoPacketDescriptor
    {
        public uint Offset;
        public uint Length;
        public int Status;
    }

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_Initialize(SafeFileHandle deviceHandle, out IntPtr interfaceHandle);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_Free(IntPtr interfaceHandle);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_GetAssociatedInterface(IntPtr interfaceHandle, byte associatedInterfaceIndex, out IntPtr associatedInterfaceHandle);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_ControlTransfer(IntPtr interfaceHandle, SetupPacket setupPacket, byte* buffer, uint bufferLength, out uint lengthTransferred, IntPtr overlapped);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_SetCurrentAlternateSetting(IntPtr interfaceHandle, byte settingNumber);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_AbortPipe(IntPtr interfaceHandle, byte pipeId);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_ResetPipe(IntPtr interfaceHandle, byte pipeId);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_SetPipePolicy(IntPtr interfaceHandle, byte pipeId, uint policyType, uint valueLength, ref uint value);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_ReadPipe(IntPtr interfaceHandle, byte pipeId, byte* buffer, uint bufferLength, out uint lengthTransferred, IntPtr overlapped);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_RegisterIsochBuffer(IntPtr interfaceHandle, byte pipeId, IntPtr buffer, uint bufferLength, out IntPtr bufferHandle);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_UnregisterIsochBuffer(IntPtr bufferHandle);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_WriteIsochPipeAsap(IntPtr bufferHandle, uint offset, uint length, bool continueStream, IntPtr overlapped);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_ReadIsochPipeAsap(IntPtr bufferHandle, uint offset, uint length, bool continueStream, uint numberOfPackets, IsoPacketDescriptor* isoPacketDescriptors, IntPtr overlapped);

    [DllImport("winusb.dll", SetLastError = true)]
    public static extern bool WinUsb_GetOverlappedResult(IntPtr interfaceHandle, IntPtr overlapped, out uint numberOfBytesTransferred, bool wait);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    public static extern int CM_Get_Device_Interface_List_SizeW(out uint length, ref Guid interfaceClassGuid, string? deviceId, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    public static extern int CM_Get_Device_Interface_ListW(ref Guid interfaceClassGuid, string? deviceId, char[] buffer, uint bufferLength, uint flags);

    public const uint CmGetDeviceInterfaceListPresent = 0;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    public const uint GenericRead = 0x80000000;
    public const uint GenericWrite = 0x40000000;
    public const uint FileShareRead = 0x1;
    public const uint FileShareWrite = 0x2;
    public const uint OpenExisting = 3;
    public const uint FileFlagOverlapped = 0x40000000;
}
