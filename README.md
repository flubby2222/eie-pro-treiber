# EIE Pro Treiber

Ziel: Das USB-Audiointerface **Akai EIE Pro** unter Windows 10 und 11 wieder zuverlässig nutzbar machen – Audio (ASIO/WASAPI) und MIDI.

Die offiziellen Treiber sind veraltet: unter Windows 11 laufen sie nicht, unter Windows 10 nur teilweise und fehlerhaft.

## Vorgehen

1. **Messen:** Das Gerät ist nicht *class compliant* (USB-Klasse `0xFF`, herstellerspezifisch); der Windows-eigene Audiotreiber reicht also nicht.
2. **Protokoll übernehmen und bestätigen:** Das offene Projekt [Ozzy](https://github.com/mischa85/Ozzy) (MIT-Lizenz) unterstützt das EIE Pro bereits (am Gerät getestet unter macOS) und beschreibt sein Protokoll. Wir übernehmen diese Erkenntnisse und bestätigen jede davon mit einem eigenen Mitschnitt des Originaltreibers (USBPcap + Wireshark). Den Originaltreiber analysieren wir nur noch für Lücken. Siehe [Vorarbeit](docs/vorarbeit.md) und [ADR 0003](docs/entscheidungen/0003-ozzy-als-protokollquelle.md).
3. **Neu schreiben im User-Mode:** Gerät an WinUSB binden, eigener ASIO-Treiber als DLL. Kein Kernel-Treiber, damit keine Microsoft-Signatur nötig ist. Ein erster Versuch klärt, ob WinUSB die isochrone Wiedergabe des EIE Pro schafft.

Dank an Marcel Bierling und alle Mitwirkenden von Ozzy sowie an das Projekt eie-pro-linux – ohne ihre Vorarbeit wäre dieser Treiber ein Vielfaches an Arbeit.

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
