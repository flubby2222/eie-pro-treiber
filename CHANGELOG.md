# Changelog

Alle sichtbaren Änderungen. Format nach [Keep a Changelog](https://keepachangelog.com/de/1.1.0/), Versionen nach [Semantic Versioning](https://semver.org/lang/de/).

## Unveröffentlicht

### Hinzugefügt
- Testprogramm `tools/winusb-test/` für Versuch 01, Teil 2: sendet die Startfolge aus Mitschnitt B über WinUSB und spielt Stille in drei Varianten; Längenplan und Befehlstabelle mit Tests. Noch nicht am Gerät gelaufen.
- Versuch 01, Plan für Teil 2: WinUSB am Gerät – gesendete Befehle mit Beleg im Mitschnitt, drei Varianten, Messung, Umbinden und Rückweg zum Originaltreiber (`docs/versuche/01-winusb-isochron.md`).
- Messung 02: Deskriptoren des EIE Pro und Mitschnitte des Originaltreibers beim Einstecken und bei der Wiedergabe mit 44,1 kHz, Abgleich mit Ozzy (`docs/messung-02-mitschnitte.md`).
- Werkzeug `tools/mitschnitt-auswerten.ps1`: fasst einen USBPcap-Mitschnitt des EIE Pro zusammen (Steuerbefehle, Paketlängen, Rückmeldung) und prüft, ob die Rückmeldewerte lückenlos als gleitendes Fenster weiterrücken.
- Projekt angelegt: Ziel, Arbeitsregeln, Entscheidungen 0001 und 0002, Glossar.
- Erste Gerätemessung: USB-Kennung und installierter Originaltreiber.
- Lizenz GPL-3.0.
- Entscheidung 0004: Vergleich von USB-Treibern für die isochrone Wiedergabe (WinUSB, libusbK, UsbDk, libusb-win32) und Reihenfolge der Prüfungen am Gerät.
- Versuch 01, Teil 1: Auswertung der WinUSB-Doku zu isochronen Übertragungen (`docs/versuche/`).
- Arbeitsregeln an Entscheidung 0003 angepasst: Ozzy als Quelle, Regeln für fremden Code und vertrauliche Herstellerunterlagen; PDF-Dateien werden beim Commit abgewiesen.
- Übersicht der Vorarbeit anderer Projekte (`docs/vorarbeit.md`) und Entscheidung 0003: Ozzy als Protokollquelle.
