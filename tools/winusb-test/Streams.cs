using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace EiePro.WinUsbTest;

/// <summary>Counters shared by the stream threads; printed at the end of a run.</summary>
internal sealed class Stats
{
    public long FeedbackTransfers;
    public long FeedbackPackets;
    public readonly long[] FeedbackByte0 = new long[256];
    public long WritesSubmitted;
    public long WritesCompleted;
    public long WriteBytes;
    public long BulkTransfers;
    public long BulkBytes;
    public long BulkTimeouts;
    public readonly ConcurrentDictionary<int, long> WritesByLength = new();
    public readonly ConcurrentDictionary<string, long> Errors = new();
    public string? FirstContinueStreamFailure;

    /// <summary>Frames per millisecond from byte 0 of the latest feedback packet.</summary>
    public volatile int Frames = LengthPlan.DefaultFramesPerMillisecond;

    public void UsbStatus(string what, int status) => Errors.AddOrUpdate($"{what}: USBD_STATUS 0x{status:X8}", 1, (_, n) => n + 1);

    public void Error(string what, int code) => Errors.AddOrUpdate($"{what}: {new Win32Exception(code).Message} ({code})", 1, (_, n) => n + 1);
}

/// <summary>An OVERLAPPED in unmanaged memory with its own manual-reset event.</summary>
internal sealed unsafe class OverlappedSlot : IDisposable
{
    private readonly ManualResetEvent signal = new(false);
    private readonly NativeOverlapped* overlapped = (NativeOverlapped*)NativeMemory.AllocZeroed((nuint)sizeof(NativeOverlapped));

    public bool Pending { get; set; }

    /// <summary>The transfer in this slot was submitted with ContinueStream = true.</summary>
    public bool Continued { get; set; }

    public IntPtr Pointer => (IntPtr)overlapped;

    public IntPtr Prepare()
    {
        signal.Reset();
        *overlapped = default;
        overlapped->EventHandle = signal.SafeWaitHandle.DangerousGetHandle();
        return (IntPtr)overlapped;
    }

    public void Dispose()
    {
        NativeMemory.Free(overlapped);
        signal.Dispose();
    }
}

/// <summary>
/// A ring of isochronous transfers on one pipe: a registered buffer split into slots,
/// one OVERLAPPED per slot. Slots are submitted in order and completed in order.
/// </summary>
internal abstract unsafe class IsoRing : IDisposable
{
    private const int MaxFailures = 100;

    private readonly IntPtr buffer;
    private readonly OverlappedSlot[] slots;
    private int failures;

    protected IsoRing(Log log, Stats stats, IntPtr interfaceHandle, byte pipe, int slotCount, int slotSize)
    {
        Log = log;
        Stats = stats;
        InterfaceHandle = interfaceHandle;
        Pipe = pipe;
        SlotSize = slotSize;
        buffer = (IntPtr)NativeMemory.AllocZeroed((nuint)(slotCount * slotSize));
        slots = Enumerable.Range(0, slotCount).Select(_ => new OverlappedSlot()).ToArray();
        if (!Native.WinUsb_RegisterIsochBuffer(interfaceHandle, pipe, buffer, (uint)(slotCount * slotSize), out IntPtr handle))
        {
            int error = Marshal.GetLastPInvokeError();
            Free();
            throw new Win32Exception(error, $"WinUsb_RegisterIsochBuffer 0x{pipe:X2}");
        }

        BufferHandle = handle;
    }

    protected Log Log { get; }
    protected Stats Stats { get; }
    protected IntPtr InterfaceHandle { get; }
    protected byte Pipe { get; }
    protected int SlotSize { get; }
    protected IntPtr BufferHandle { get; }
    protected bool ContinueStream { get; private set; }

    protected byte* SlotData(int slot) => (byte*)buffer + slot * SlotSize;

    /// <summary>Starts the transfer of one slot; returns false and sets the last error on failure.</summary>
    protected abstract bool Submit(int slot, IntPtr overlapped);

    /// <summary>Called after WinUSB accepted the transfer of one slot.</summary>
    protected virtual void Accepted(int slot)
    {
    }

    /// <summary>Handles a finished transfer of one slot.</summary>
    protected abstract void Completed(int slot, uint transferred);

    protected abstract string Name { get; }

    public void Run(CancellationToken token)
    {
        try
        {
            for (int i = 0; i < slots.Length && !token.IsCancellationRequested; i++)
            {
                Start(i);
            }

            int next = 0;
            while (!token.IsCancellationRequested && failures < MaxFailures)
            {
                OverlappedSlot slot = slots[next];
                if (slot.Pending)
                {
                    bool ok = Native.WinUsb_GetOverlappedResult(InterfaceHandle, slot.Pointer, out uint transferred, true);
                    int error = ok ? 0 : Marshal.GetLastPInvokeError();
                    slot.Pending = false;
                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    if (ok)
                    {
                        Completed(next, transferred);
                    }
                    else
                    {
                        if (slot.Continued)
                        {
                            NoteContinueStreamFailure("beim Abschluss", error);
                        }

                        Fail("Auftrag fertig", error);
                    }
                }

                Start(next);
                next = (next + 1) % slots.Length;
            }

            if (failures >= MaxFailures)
            {
                Log.Line($"{Name}: {MaxFailures} Fehlschläge, Strom abgebrochen.");
            }
        }
        catch (Exception e)
        {
            Log.Line($"{Name}: Ausnahme {e.Message}");
        }
        finally
        {
            Stop();
        }
    }

    private void Start(int slot)
    {
        bool continued = ContinueStream;
        bool ok = Submit(slot, slots[slot].Prepare());
        int error = ok ? 0 : Marshal.GetLastPInvokeError();
        if (ok || error == Native.ErrorIoPending)
        {
            slots[slot].Pending = true;
            slots[slot].Continued = continued;
            ContinueStream = true;
            Accepted(slot);
            return;
        }

        if (continued)
        {
            NoteContinueStreamFailure("beim Abgeben", error);
        }

        Fail("Auftrag abgeben", error);
        Thread.Sleep(1);
    }

    private void NoteContinueStreamFailure(string when, int error)
    {
        if (this is IsoWriter && Stats.FirstContinueStreamFailure is null)
        {
            Stats.FirstContinueStreamFailure =
                $"{DateTime.Now:HH:mm:ss.fff} {when}, nach {Stats.WritesSubmitted} angenommenen Aufträgen: {new Win32Exception(error).Message} ({error})";
        }
    }

    private void Fail(string what, int error)
    {
        failures++;
        ContinueStream = false;
        Stats.Error($"{Name} {what}", error);
    }

    private void Stop()
    {
        // AbortPipe only cancels the transfers on the host; nothing goes to the device.
        Native.WinUsb_AbortPipe(InterfaceHandle, Pipe);
        foreach (OverlappedSlot slot in slots.Where(s => s.Pending))
        {
            Native.WinUsb_GetOverlappedResult(InterfaceHandle, slot.Pointer, out _, true);
            slot.Pending = false;
        }
    }

    private void Free()
    {
        foreach (OverlappedSlot slot in slots)
        {
            slot.Dispose();
        }

        NativeMemory.Free((void*)buffer);
    }

    public virtual void Dispose()
    {
        Native.WinUsb_UnregisterIsochBuffer(BufferHandle);
        Free();
    }
}

/// <summary>Reads the feedback on 0x81: one 3-byte packet per millisecond (bInterval 4).</summary>
internal sealed unsafe class FeedbackReader : IsoRing
{
    private const int MaxPacketSize = 64;
    private const int PacketsPerTransfer = 8;
    private const int SlotCount = 4;
    private const int LoggedPackets = 5;

    private readonly Native.IsoPacketDescriptor* descriptors;
    private int logged;

    public FeedbackReader(Log log, Stats stats, Device device)
        : base(log, stats, device.Interface1, Commands.FeedbackPipe, SlotCount, PacketsPerTransfer * MaxPacketSize)
    {
        descriptors = (Native.IsoPacketDescriptor*)NativeMemory.AllocZeroed((nuint)(SlotCount * PacketsPerTransfer * sizeof(Native.IsoPacketDescriptor)));
    }

    protected override string Name => "0x81";

    protected override bool Submit(int slot, IntPtr overlapped) =>
        Native.WinUsb_ReadIsochPipeAsap(BufferHandle, (uint)(slot * SlotSize), (uint)SlotSize, ContinueStream, PacketsPerTransfer, descriptors + slot * PacketsPerTransfer, overlapped);

    protected override void Completed(int slot, uint transferred)
    {
        Interlocked.Increment(ref Stats.FeedbackTransfers);
        for (int p = 0; p < PacketsPerTransfer; p++)
        {
            Native.IsoPacketDescriptor d = descriptors[slot * PacketsPerTransfer + p];
            if (d.Status != 0)
            {
                Stats.UsbStatus("0x81 Paketstatus", d.Status);
                continue;
            }

            if (d.Length == 0)
            {
                continue;
            }

            // Assumption: Offset counts from the start of this transfer, as in a URB.
            if (d.Offset + d.Length > SlotSize)
            {
                Stats.Error("0x81 Offset außerhalb des Auftrags", (int)d.Offset);
                continue;
            }

            var packet = new ReadOnlySpan<byte>(SlotData(slot) + d.Offset, (int)d.Length);
            Interlocked.Increment(ref Stats.FeedbackPackets);
            Interlocked.Increment(ref Stats.FeedbackByte0[packet[0]]);
            Stats.Frames = LengthPlan.NextFrames(Stats.Frames, packet);
            if (logged < LoggedPackets)
            {
                logged++;
                Log.Line($"0x81 Paket: {ControlCommand.Hex(packet.ToArray())}");
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        NativeMemory.Free(descriptors);
    }
}

/// <summary>Writes silence on 0x02: variant 1 (576 bytes per millisecond) or variant 2 (one 60/72-byte transfer per microframe).</summary>
internal sealed class IsoWriter : IsoRing
{
    /// <summary>Variant 1: 8 x 72 bytes per transfer, 16 transfers queued (16 ms).</summary>
    public const int Variant1Length = 576;
    private const int Variant1Slots = 16;

    /// <summary>Variant 2: one microframe per transfer, 64 transfers queued (8 ms).</summary>
    private const int Variant2Slots = 64;
    private const int Variant2SlotSize = 72;

    private readonly int variant;
    private int[] plan = LengthPlan.PacketLengths(LengthPlan.DefaultFramesPerMillisecond);
    private long position;
    private int length;

    public IsoWriter(Log log, Stats stats, Device device, int variant)
        : base(log, stats, device.Interface0, Commands.IsoOutPipe,
               variant == 1 ? Variant1Slots : Variant2Slots,
               variant == 1 ? Variant1Length : Variant2SlotSize)
    {
        this.variant = variant;
    }

    protected override string Name => "0x02";

    protected override bool Submit(int slot, IntPtr overlapped)
    {
        // The microframe position only moves on when WinUSB accepts the transfer
        // (see Accepted), so a rejected transfer does not shift the length pattern.
        length = SlotSize;
        if (variant == 2)
        {
            int microframe = (int)(position % LengthPlan.MicroframesPerMillisecond);
            if (microframe == 0)
            {
                plan = LengthPlan.PacketLengths(Stats.Frames);
            }

            length = plan[microframe];
        }

        return Native.WinUsb_WriteIsochPipeAsap(BufferHandle, (uint)(slot * SlotSize), (uint)length, ContinueStream, overlapped);
    }

    protected override void Accepted(int slot)
    {
        position++;
        Interlocked.Increment(ref Stats.WritesSubmitted);
        Stats.WritesByLength.AddOrUpdate(length, 1, (_, n) => n + 1);
    }

    protected override void Completed(int slot, uint transferred)
    {
        Interlocked.Increment(ref Stats.WritesCompleted);
        Interlocked.Add(ref Stats.WriteBytes, transferred);
    }
}

/// <summary>Reads 0x86 (bulk IN) and only counts what arrives.</summary>
internal sealed unsafe class BulkReader(Log log, Stats stats, Device device)
{
    private const int BufferSize = 8 * 512;
    private const uint TimeoutMilliseconds = 500;

    public void Run(CancellationToken token)
    {
        try
        {
            device.SetTimeout(device.Interface1, Commands.BulkInPipe, TimeoutMilliseconds);
            var buffer = new byte[BufferSize];
            bool loggedFirst = false;
            int failures = 0;
            fixed (byte* p = buffer)
            {
                while (!token.IsCancellationRequested && failures < 100)
                {
                    if (Native.WinUsb_ReadPipe(device.Interface1, Commands.BulkInPipe, p, BufferSize, out uint n, IntPtr.Zero))
                    {
                        Interlocked.Increment(ref stats.BulkTransfers);
                        Interlocked.Add(ref stats.BulkBytes, n);
                        if (!loggedFirst && n > 0)
                        {
                            loggedFirst = true;
                            log.Line($"0x86 erster Auftrag, {n} Byte: {ControlCommand.Hex(buffer.Take(16))} …");
                        }

                        continue;
                    }

                    int error = Marshal.GetLastPInvokeError();
                    if (error == Native.ErrorSemTimeout)
                    {
                        Interlocked.Increment(ref stats.BulkTimeouts);
                        continue;
                    }

                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    failures++;
                    stats.Error("0x86 lesen", error);
                }
            }
        }
        catch (Exception e)
        {
            log.Line($"0x86: Ausnahme {e.Message}");
        }
    }
}
