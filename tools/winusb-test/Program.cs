using System.Diagnostics;
using EiePro.WinUsbTest;

// Test program for Versuch 01, part 2 (docs/versuche/01-winusb-isochron.md).
// Sends only the fixed commands from Commands.cs and only silence on 0x02.

const int RunSeconds = 10;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args.Length >= 1 && args[0] == "plan")
{
    PrintPlan();
    return 0;
}

if (args.Length >= 3 && args[0] == "lauf" && args[1] == "--variante" && int.TryParse(args[2], out int variant) && variant is >= 0 and <= 2)
{
    string? logPath = args.Length == 5 && args[3] == "--log" ? args[4] : args.Length == 3 ? null : "";
    if (logPath == "")
    {
        return Usage();
    }

    return Run(variant, logPath ?? Path.Combine(Path.GetTempPath(), $"eie-winusb-test-v{variant}-{DateTime.Now:yyyyMMdd-HHmmss}.log"));
}

return Usage();

static int Usage()
{
    Console.WriteLine("""
        Aufruf:
          winusb-test plan                              Befehlstabelle und Längenplan zeigen (ohne Gerät)
          winusb-test lauf --variante <0|1|2> [--log <datei>]
        Varianten (je 10 s, nur Stille):
          0  nur 0x81 und 0x86 lesen
          1  dazu 576 Byte pro Millisekunde auf 0x02
          2  dazu ein Auftrag mit 60/72 Byte pro Mikroframe auf 0x02
        """);
    return 2;
}

static void PrintPlan()
{
    Console.WriteLine("Startfolge (kein Gerätezugriff):");
    foreach (Step step in Commands.StartSequence)
    {
        Console.WriteLine(step switch
        {
            ControlStep c => $"  {c.Number}. {c.Command} über {c.Command.Target}" +
                             (c.Command.ExpectedResponse is { } e ? $", erwartet {ControlCommand.Hex(e)}" : string.Empty),
            SelectAlternateSettingsStep s => $"  {s.Number}. SET_INTERFACE Setting 1 an Schnittstelle 0 und 1 (nicht im Mitschnitt)",
            PauseStep p => $"  {p.Number}. Pause {p.Milliseconds} ms",
            ResetBulkInPipeStep r => $"  {r.Number}. WinUsb_AbortPipe und WinUsb_ResetPipe an 0x86",
            _ => throw new UnreachableException(),
        });
    }

    Console.WriteLine();
    Console.WriteLine("Längenplan (Frames pro ms -> acht Paketlängen auf 0x02):");
    for (int frames = LengthPlan.MinFramesPerMillisecond; frames <= LengthPlan.MaxFramesPerMillisecond; frames++)
    {
        Console.WriteLine($"  {frames} (0x{frames:X2}): {string.Join(" ", LengthPlan.PacketLengths(frames))}");
    }
}

static int Run(int variant, string logPath)
{
    using var log = new Log(logPath);
    using var cancel = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        log.Line("Strg+C: Abbruch.");
        cancel.Cancel();
    };

    log.Line($"Variante {variant}, Protokoll: {logPath}");
    try
    {
        string path = Device.FindPath();
        log.Line($"Gerät: {path}");
        using Device device = Device.Open(path);
        if (!RunStartSequence(device, log, cancel.Token))
        {
            log.Line("Startfolge abgebrochen, es wird nichts mehr gesendet. Gerät aus- und wieder einschalten.");
            return 1;
        }

        Stream(device, log, variant, cancel);
        return 0;
    }
    catch (Exception e)
    {
        log.Line($"Abbruch: {e.Message}");
        return 1;
    }
}

static bool RunStartSequence(Device device, Log log, CancellationToken token)
{
    foreach (Step step in Commands.StartSequence)
    {
        if (token.IsCancellationRequested)
        {
            return false;
        }

        switch (step)
        {
            case ControlStep c:
                byte[] response = device.Send(c.Command);
                log.Line($"Schritt {c.Number}: {c.Command}" + (c.Command.IsIn ? $" -> {ControlCommand.Hex(response)}" : string.Empty));
                if (!c.Command.Accepts(response))
                {
                    log.Line($"Antwort weicht vom Mitschnitt ab, erwartet {ControlCommand.Hex(c.Command.ExpectedResponse!)}.");
                    return false;
                }

                break;
            case SelectAlternateSettingsStep s:
                device.SelectAlternateSetting1();
                log.Line($"Schritt {s.Number}: Setting 1 an Schnittstelle 0 und 1 gewählt.");
                break;
            case PauseStep p:
                Thread.Sleep(p.Milliseconds);
                break;
            case ResetBulkInPipeStep r:
                device.AbortAndResetPipe(device.Interface1, Commands.BulkInPipe);
                log.Line($"Schritt {r.Number}: 0x86 abgebrochen und zurückgesetzt.");
                break;
        }
    }

    return true;
}

static void Stream(Device device, Log log, int variant, CancellationTokenSource cancel)
{
    var stats = new Stats();
    using var feedback = new FeedbackReader(log, stats, device);
    using IsoWriter? writer = variant == 0 ? null : new IsoWriter(log, stats, device, variant);
    var bulk = new BulkReader(log, stats, device);

    var threads = new List<Thread>
    {
        new(() => feedback.Run(cancel.Token)) { Name = "0x81", Priority = ThreadPriority.Highest },
        new(() => bulk.Run(cancel.Token)) { Name = "0x86" },
    };
    if (writer is not null)
    {
        threads.Add(new Thread(() => writer.Run(cancel.Token)) { Name = "0x02", Priority = ThreadPriority.Highest });
    }

    log.Line($"Schritt 9: Datenstrom für {RunSeconds} s.");
    var clock = Stopwatch.StartNew();
    threads.ForEach(t => t.Start());
    cancel.CancelAfter(TimeSpan.FromSeconds(RunSeconds));
    threads.ForEach(t => t.Join());
    log.Line($"Datenstrom beendet nach {clock.Elapsed.TotalSeconds:F2} s.");

    log.Line($"0x81: {stats.FeedbackTransfers} Aufträge, {stats.FeedbackPackets} Pakete mit Daten.");
    for (int value = 0; value < stats.FeedbackByte0.Length; value++)
    {
        if (stats.FeedbackByte0[value] > 0)
        {
            log.Line($"  Byte 0 = 0x{value:X2} ({value}): {stats.FeedbackByte0[value]}-mal");
        }
    }

    log.Line($"0x86: {stats.BulkTransfers} Aufträge, {stats.BulkBytes} Byte, {stats.BulkTimeouts} Zeitüberschreitungen.");
    if (writer is not null)
    {
        log.Line($"0x02: {stats.WritesSubmitted} Aufträge abgegeben, {stats.WritesCompleted} fertig, {stats.WriteBytes} Byte.");
        foreach (var (length, count) in stats.WritesByLength.OrderBy(kv => kv.Key))
        {
            log.Line($"  Länge {length}: {count}-mal abgegeben");
        }

        log.Line($"Erstes Fehlschlagen von ContinueStream: {stats.FirstContinueStreamFailure ?? "keins"}");
    }

    foreach (var (what, count) in stats.Errors.OrderBy(kv => kv.Key))
    {
        log.Line($"Fehler {what}: {count}-mal");
    }
}
