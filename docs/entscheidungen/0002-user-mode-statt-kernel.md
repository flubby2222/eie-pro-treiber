# 0002 – User-Mode statt Kernel-Treiber

- **Status:** angenommen
- **Datum:** 2026-12-03

## Kontext

Der Originaltreiber besteht aus drei Kernel-Treibern (`akaieieu.sys` für USB, `akaieiea.sys` für Audio/WDM, `akaieiem.sys` für MIDI). Ein neuer Kernel-Treiber müsste unter Windows 11 von Microsoft signiert sein. Dafür braucht man ein kostenpflichtiges EV-Zertifikat und ein Partner-Konto; für ein privates Projekt ist das kaum erreichbar. Testsignierte Treiber laufen nur, wenn Windows im Testmodus läuft – das kann man anderen Nutzern nicht zumuten. Außerdem bringt ein Fehler im Kernel den ganzen Rechner zum Absturz (Bluescreen).

Musikprogramme (DAWs) sprechen Audiointerfaces ohnehin meist über **ASIO** an. Ein ASIO-Treiber ist eine gewöhnliche DLL, die im Programm selbst läuft, und braucht keine Signatur von Microsoft.

## Entscheidung

1. **Das Gerät wird an WinUSB gebunden**, den von Microsoft mitgelieferten, signierten USB-Treiber für Programme im User-Mode. Dafür reicht eine INF-Datei; wie sie ohne eigenes Zertifikat installiert wird, klärt ein eigenes Issue.
2. **Audio kommt über einen eigenen ASIO-Treiber** (DLL), der über WinUSB mit dem Gerät spricht.
3. **Der Code ist dreigeteilt:**
   - `Protocol` – reine Logik, ohne Zugriff auf USB oder Windows-APIs, vollständig mit Mitschnitten testbar;
   - `Transport` – WinUSB-Zugriff, keine Protokoll-Regeln;
   - `Asio` (später MIDI) – Schnittstelle zu den Programmen, keine Protokoll-Regeln.
   Ein Hook prüft, dass `Protocol` keine USB- oder Windows-Header einbindet.
4. **Offen, eigene ADRs vor dem ersten Code:** Programmiersprache und Testwerkzeug (ASIO erwartet eine COM-DLL, naheliegend ist C++), Lizenz des ASIO-SDK von Steinberg, Weg für WDM/WASAPI (System-Klänge, Browser) und für MIDI.

## Konsequenzen

- Kein Bluescreen-Risiko durch eigenen Code, keine Signaturkosten.
- Solange das Gerät an WinUSB hängt, ist es **nur über ASIO** nutzbar; Windows-Klänge und Programme ohne ASIO hören nichts, bis der WDM-Weg geklärt ist.
- WinUSB und der Originaltreiber schließen sich aus: Zum Messen muss das Gerät wieder an den Originaltreiber gebunden werden. Das Umschalten wird ein Skript in `tools/`.
- Isochrone Übertragung (siehe Glossar) über WinUSB gibt es erst seit Windows 8.1; Windows 10 und 11 sind damit abgedeckt.
