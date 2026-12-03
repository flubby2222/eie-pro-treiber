# Vorarbeit anderer Projekte

Recherche vom 2026-12-03. Hier steht, was es schon gibt und was wir davon nutzen. Aus fremden Projekten übernehmen wir **Fakten** mit Quellenangabe; Code nur, wenn die Lizenz es erlaubt und mit Lizenzhinweis ([ADR 0003](entscheidungen/0003-ozzy-als-protokollquelle.md)).

## Ozzy – die wichtigste Quelle

- **Wo:** [github.com/mischa85/Ozzy](https://github.com/mischa85/Ozzy), Autor Marcel Bierling, **MIT-Lizenz**, aktiv gepflegt (letzte Änderung 2026-11).
- **Was:** Offene Treiber für über 30 Geräte mit Ploytec-Chip (Allen & Heath Xone, Tascam, Numark, Reloop, ESI, Akai …) für Linux (ALSA-Kernelmodul), macOS (Kext oder User-Mode-Dienst) und Windows (Kernel-Treiber mit ACX). Ein gemeinsamer Kern (`engine/`), eine gemeinsame Geräteliste (`common/ozzy_devices.def`), Tests ohne Gerät (`tests/`).
- **EIE Pro:** in der Geräteliste als *SUPPORTED*, Familie `PLOYTEC_ISOC`, 4 Ein- und 4 Ausgänge, 44,1 / 48 / 88,2 / 96 kHz. Am echten Gerät getestet hat es ein einzelner Nutzer unter macOS 12 (Intel, Logic): Aufnahme und Wiedergabe bei 44,1 und 96 kHz, MIDI, eine halbe Stunde ohne Fehler. Belegt in den späteren Kommentaren von [Issue #73](https://github.com/mischa85/Ozzy/issues/73) (der Eröffnungstext meldet noch einen Fehler) und im Eintrag in `common/ozzy_devices.def`. Unter Linux und Windows ist das EIE Pro bei Ozzy nicht getestet.
- **Protokoll-Notiz:** `.claude/re/akai_eie_pro.md` im Ozzy-Repository. Sie stammt laut eigener Aussage vor allem aus der Analyse (Dekompilieren) des macOS-Treibers des Herstellers; einen eigenen Mitschnitt hatte Ozzy zu dem Zeitpunkt nicht. Nur Endpunkte und Start-Ablauf gehen auf einen Mitschnitt zurück, nämlich den aus eie-pro-linux (unten). Für uns heißt das: Die Notiz ist eine gute Landkarte, aber kein Beleg – deshalb Regel 2 in ADR 0003. Kurzfassung (Fakten laut Ozzy, **von uns noch nicht am Gerät bestätigt**):

| Endpunkt | Schnittstelle | Übertragung | Inhalt |
|---|---|---|---|
| `0x02` | 0 | isochron OUT | Wiedergabe, 4 Kanäle × 24 Bit, 12 Byte pro Frame, Paketlänge schwankt mit der Rückmeldung |
| `0x81` | 1 | isochron IN | Rückmeldung (*Feedback*): 3 Byte pro Mikroframe, Byte 0 = Frames, die das Gerät verbraucht hat |
| `0x86` | 1 | bulk IN | Aufnahme, 64-Byte-Rahmen in Ploytecs Bit-Ebenen-Format |
| `0x83` | 0 | bulk IN | MIDI in, 9-Byte-Pakete |
| `0x04` | 0 | bulk OUT | MIDI out, 9-Byte-Pakete |

  Start-Ablauf: Herstellerbefehle `'V'` (Firmware lesen) und `'I'` (Handshake) sowie Abtastrate per USB-Audio-Klassenbefehl an die Endpunkte – derselbe Ablauf wie bei den Xone-Mischpulten.

- **Windows-Teil von Ozzy:** Kernel-Treiber, nur Windows 11, nur mit ausgeschaltetem Secure Boot (testsigniert), kein ASIO, mit dem EIE Pro unter Windows nicht getestet. Für unser Ziel (Windows 10 und 11, ohne Eingriff in die Sicherheit, ASIO) also keine Lösung – aber eine Vorlage.
- **Warnung für unsere Architektur:** Ozzys Testprogramm `tools/winusb-harness` (Ozzys Kern über WinUSB im User-Mode) läuft laut seiner README **nicht mit dem EIE Pro**: WinUSB teile isochrone Schreibvorgänge in volle Pakete und nehme keine Längen pro Paket an; das EIE Pro braucht aber je nach Rückmeldung unterschiedlich lange Pakete. Das muss unser erster Versuch klären (siehe ADR 0003).

## eie-pro-linux

- **Wo:** [github.com/mmm444/eie-pro-linux](https://github.com/mmm444/eie-pro-linux) (Fork: MatTaylorSharrow/eie-pro-linux), **GPL-2.0**, ausdrücklich experimentell. Der libusb-Prototyp stammt laut Ozzy von 2016, der letzte Commit vom 2025-04-18.
- **Was:** unfertiger ALSA-Treiber und ein libusb-Prototyp, der laut Ozzy am echten Gerät (Firmware 1.04) 4 Kanäle bei 44,1 kHz abgespielt und aufgenommen hat. Quelle der Endpunkt-Nummern und des Start-Ablaufs (aus einem Mitschnitt des Originaltreibers).
- **Für uns:** nur Fakten. Code nicht übernehmen (GPL-2.0 allein ist mit unserer GPL-3.0 nicht kombinierbar).

## Weitere Ploytec-Projekte

Nennen Ozzy als Quelle; nützlich zum Vergleich, nicht fürs EIE Pro selbst:

- [fvdpol/alsa-jockey3](https://github.com/fvdpol/alsa-jockey3) – ALSA-Treiber Reloop Jockey 3
- [flarkflarkflark/phasex64-linux](https://github.com/flarkflarkflark/phasex64-linux) – Musonik PHASE X64
- [hywaka-services/openv7](https://github.com/hywaka-services/openv7) – Numark V7, User-Mode mit libusb unter macOS
- [clhodapp/open-realiser-a16-driver](https://github.com/clhodapp/open-realiser-a16-driver) – Smyth Realiser A16, User-Mode mit libusb unter Linux

## Hersteller

Akai Pro führt das EIE Pro nicht in seiner Liste der Windows-11-kompatiblen Geräte ([Akai Pro Support](https://support.akaipro.com/en/support/solutions/articles/69000802493-akai-pro-windows-11-compatibility)). Treiber gibt es nur noch auf Seiten Dritter; die nutzen wir nicht.
