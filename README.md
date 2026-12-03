# EIE Pro Treiber

Ziel: Das USB-Audiointerface **Akai EIE Pro** unter Windows 10 und 11 wieder zuverlässig nutzbar machen – Audio (ASIO/WASAPI) und MIDI.

Die offiziellen Treiber sind veraltet: unter Windows 11 laufen sie nicht, unter Windows 10 nur teilweise und fehlerhaft.

## Vorgehen

1. **Messen:** USB-Deskriptoren auslesen. Ist das Gerät *class compliant* (USB Audio Class 1/2), reicht womöglich der Windows-eigene Treiber `usbaudio2.sys`.
2. **Protokoll verstehen:** USB-Verkehr des alten Treibers unter Windows 10 mitschneiden (USBPcap + Wireshark); den Originaltreiber nur gezielt für offene Fragen analysieren (Ghidra).
3. **Neu schreiben im User-Mode:** Gerät an WinUSB binden, eigener ASIO-Treiber als DLL. Kein Kernel-Treiber, damit keine Microsoft-Signatur nötig ist.

## Ordner

| Ordner | Inhalt |
|---|---|
| `docs/` | Protokoll-Beschreibung, Entscheidungen, Notizen |
| `messungen/` | Deskriptoren und Mitschnitte (eigene Aufnahmen) |
| `src/` | eigener Code |

## Rechtliches

Die Analyse dient der Interoperabilität (Art. 6 Richtlinie 2009/24/EG, § 69e UrhG). Originaltreiber und dekompilierter Code werden **nicht** ins Repository aufgenommen – nur eigene Beschreibungen und eigener Code.

Dieses Projekt steht in keiner Verbindung zu Akai Professional oder inMusic.

## Lizenz

Eigener Code und eigene Doku stehen unter der [GNU General Public License v3.0](LICENSE). Wer den Treiber weitergibt oder verändert weitergibt, muss den Quellcode mitliefern – damit das Gerät dauerhaft nutzbar bleibt.

Mitmachen ist willkommen, besonders mit eigenen Mitschnitten und Testberichten von EIE-Pro-Besitzern.
