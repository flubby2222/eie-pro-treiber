namespace EiePro.WinUsbTest;

/// <summary>What the start sequence needs from the device; lets the tests use a fake.</summary>
public interface IDeviceControl
{
    byte[] Send(ControlCommand command);

    void SelectAlternateSetting1();

    void AbortAndResetBulkInPipe();
}

/// <summary>
/// Runs steps 1 to 8. Stops before the next step when a response differs from the
/// capture or Ctrl+C was pressed; a failing transfer throws and also ends the sequence.
/// </summary>
public sealed class StartSequenceRunner(IDeviceControl device, Action<string> log)
{
    public bool Run(IEnumerable<Step> steps, CancellationToken token)
    {
        foreach (Step step in steps)
        {
            if (token.IsCancellationRequested)
            {
                return false;
            }

            switch (step)
            {
                case ControlStep c:
                    byte[] response = device.Send(c.Command);
                    log($"Schritt {c.Number}: {c.Command}" + (c.Command.IsIn ? $" -> {ControlCommand.Hex(response)}" : string.Empty));
                    if (!c.Command.Accepts(response))
                    {
                        log($"Antwort weicht vom Mitschnitt ab, erwartet {ControlCommand.Hex(c.Command.ExpectedResponse!)}.");
                        return false;
                    }

                    break;
                case SelectAlternateSettingsStep s:
                    device.SelectAlternateSetting1();
                    log($"Schritt {s.Number}: Setting 1 an Schnittstelle 0 und 1 gewählt.");
                    break;
                case ResetBulkInPipeStep r:
                    device.AbortAndResetBulkInPipe();
                    log($"Schritt {r.Number}: 0x86 abgebrochen und zurückgesetzt.");
                    break;
                default:
                    throw new InvalidOperationException($"Unbekannter Schritt {step}.");
            }
        }

        return true;
    }
}
