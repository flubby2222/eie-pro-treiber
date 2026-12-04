# winusb-test – Testprogramm für Versuch 01, Teil 2

Wegwerf-Werkzeug für [Versuch 01](../../docs/versuche/01-winusb-isochron.md), Teil 2: Kann WinUSB die isochrone Wiedergabe des EIE Pro mit wechselnden Paketlängen (60 und 72 Byte) leisten? **Kein Treiber-Code**, kein Code von Ozzy oder aus dem Originaltreiber.

## Bevor es ans Gerät geht

Das Programm spricht nur mit einem EIE Pro, das auf **WinUSB umgebunden** ist (Ablauf und Rückweg im Versuchsdokument). Vor dem ersten Lauf braucht es das Okay des Menschen für:

1. das Umbinden,
2. `SET_INTERFACE` auf Setting 1 (Schritt 2, steht so nicht im Mitschnitt),
3. Variante 1 (zu große Pakete und zu viele Frames für den Puffer des Geräts).

Solange das Gerät beim Originaltreiber ist, findet das Programm es nicht und bricht ab, ohne etwas zu senden.

## Bauen und testen

Braucht nur das .NET SDK 10 (kein weiterer Download; die Testpakete xUnit 2.9.3, xunit.runner.visualstudio 3.1.4 und Microsoft.NET.Test.Sdk 17.14.1 lagen schon im lokalen NuGet-Zwischenspeicher).

```powershell
dotnet test tools\winusb-test\tests
```

```powershell
dotnet run --project tools\winusb-test -- plan
```

`plan` zeigt die Startfolge und den Längenplan, ohne das Gerät anzufassen.

## Ein Lauf am Gerät

Vorher in Wireshark einen USBPcap-Mitschnitt starten (eine Datei pro Variante, lokal in `original/mitschnitte/`). Kopfhörer leise.

```powershell
dotnet run --project tools\winusb-test -- lauf --variante 0
```

| Variante | Was auf dem Bus passiert (je 10 s, nur Stille) |
|---|---|
| `0` | Startfolge, dann `0x81` (Rückmeldung) und `0x86` lesen; nichts auf `0x02` |
| `1` | wie 0, dazu auf `0x02` ein Auftrag mit 576 Byte pro Millisekunde |
| `2` | wie 0, dazu auf `0x02` ein Auftrag pro Mikroframe mit 60 oder 72 Byte, Länge nach Byte 0 der Rückmeldung |

Abbrechen mit Strg+C (notfalls USB-Kabel ziehen). Das erste Strg+C beendet geordnet mit Zusammenfassung, ein zweites sofort; nach Ablauf der 10 s beendet schon das erste sofort. Das Protokoll landet in `%TEMP%\eie-winusb-test-v<variante>-<zeit>.log`, mit `--log <datei>` woanders. **Protokolle bleiben lokal.**

## Was das Programm sendet

Nur die Befehle aus [`Commands.cs`](Commands.cs), in der Reihenfolge der Tabelle „Was an das Gerät geht“ im Versuchsdokument, jeder mit Paketnummer aus [Messung 02](../../docs/messung-02-mitschnitte.md). Es gibt keine Eingabe, über die man andere Bytes vorgeben könnte. Weicht eine Antwort vom Mitschnitt ab (`'V'`, `'I'`, `GET_CUR` an `0x86`) oder schlägt ein Steuerbefehl fehl, hört das Programm sofort auf.

Auf `0x02` gehen nur Nullen (Stille). `0x83` (MIDI) wird nicht gelesen. Am Ende hebt das Programm laufende Aufträge nur auf dem Rechner auf (`WinUsb_AbortPipe`), es setzt kein Setting zurück.

## Aufbau

| Datei | Inhalt |
|---|---|
| [`LengthPlan.cs`](LengthPlan.cs) | Reine Regel: Frames pro Millisekunde → acht Paketlängen; Rückmeldung → Frames. Getestet gegen die Auszählung aus Mitschnitt B. |
| [`Commands.cs`](Commands.cs) | Feste Befehlstabelle und Startfolge. Jeder Steuerbefehl wird Zeile für Zeile gegen Mitschnitt B getestet (Setup-Bytes, Daten, erwartete Antwort, Handle). |
| [`StartSequenceRunner.cs`](StartSequenceRunner.cs) | Arbeitet die Startfolge ab und bricht bei abweichender Antwort, Fehler oder Strg+C sofort ab. Getestet mit einem nachgebildeten Gerät. |
| [`Device.cs`](Device.cs) | Gerät finden (Geräteschnittstelle aus `winusb.inf`), öffnen, Steuerbefehle senden. |
| [`Streams.cs`](Streams.cs) | Isochrone Aufträge im Ring (`0x81` lesen, `0x02` schreiben) und Bulk-Lesen auf `0x86`. |
| [`Native.cs`](Native.cs) | *P/Invoke*-Deklarationen für `winusb.dll`. |
| [`tests/`](tests/) | xUnit-Tests für Längenplan, Befehlstabelle und Abbruch der Startfolge. |

## Grenzen (bekannt)

- **Reihenfolge bei 45 Frames:** Der Längenplan verteilt die Frames gleichmäßig (`72 72 60 72 72 60 72 60`). Mitschnitt B zeigt dieselbe Anzahl, aber die Reihenfolge `72 72 60 72 60 72 60 72`. Vermutung: Das Gerät zählt nur die Frames. Bei 44 Frames stimmt die Reihenfolge mit dem Mitschnitt überein.
- **Offset der Rückmeldepakete:** Das Programm nimmt an, dass der `Offset` im Paket-Deskriptor vom Anfang des Auftrags zählt. Liegt er außerhalb, zählt das Programm einen Fehler, statt falsch zu lesen.
- **Nicht am Gerät erprobt.** Ob WinUSB die Aufrufe so annimmt, zeigt erst der Versuch; genau das ist die Frage.
