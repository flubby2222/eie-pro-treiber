# Messung 02 – Deskriptoren und Mitschnitte des Originaltreibers

- **Datum:** 2026-12-03
- **Issue:** #12
- **Rechner:** Windows 10 (19045), EIE Pro an einem USB-2.0-Port (High-Speed), Originaltreiber 2.9.64 von Ploytec geladen.
- **Werkzeuge:** USBTreeView (Uwe Sieber), Wireshark 5.0.0 mit USBPcap 1.5.4.
- **Art:** nur passiv. Es wurde nichts an das Gerät gesendet außer dem, was Windows und der Originaltreiber ohnehin senden.

Rohdaten (USBTreeView-Bericht, `.pcapng`-Mitschnitte) bleiben lokal in `original/`, weil sie andere Geräte am Rechner enthalten. Hier stehen nur die Angaben zum EIE Pro.

## Teil 1: Deskriptoren

Quelle: USBTreeView-Bericht, Abschnitt des Geräts `VID_09E8 / PID_0010`, ausgelesen bei laufendem Originaltreiber.

### Gerät

| Feld | Wert | Bedeutung |
|---|---|---|
| `bcdUSB` | `0x0200` | USB 2.0 |
| Geschwindigkeit | High-Speed (480 Mbit/s) | ein Mikroframe = 125 µs |
| `bDeviceClass` / `SubClass` / `Protocol` | `0xFF` / `0xFF` / `0xFF` | herstellerspezifisch |
| `bMaxPacketSize0` | 64 | Steuerkanal (Endpunkt 0) |
| `idVendor` / `idProduct` | `0x09E8` / `0x0010` | wie Messung 01 |
| `bcdDevice` | `0x0200` | Geräte-Version 2.00 (nicht die Firmware-Version) |
| `iManufacturer` / `iProduct` / `iSerialNumber` | 1 / 2 / 3 | Texte konnte USBTreeView nicht lesen („String descriptor not found“); Windows kennt den Produktnamen „EIE pro“ aus dem Einstecken. Seriennummer: keine (`NO_SERIAL_NUMBER`). |
| `bNumConfigurations` | 1 | |

### Konfiguration 1

| Feld | Wert | Bedeutung |
|---|---|---|
| `wTotalLength` | 80 Byte | |
| `bNumInterfaces` | 2 | |
| `bmAttributes` | `0x40` | eigene Stromversorgung. **Bit 7 ist 0, laut USB-Norm muss es 1 sein** – ein Fehler in der Firmware, den Windows offenbar duldet. |
| `MaxPower` | 0 mA | passt zur eigenen Stromversorgung |

### Schnittstellen und Endpunkte

Beide Schnittstellen haben eine *Alternate Setting* 0 ohne Endpunkte und eine *Alternate Setting* 1 mit Endpunkten. Ein Treiber muss also erst auf Setting 1 umschalten, bevor Daten fließen. Der Originaltreiber hat alle fünf Daten-Endpunkte geöffnet.

| Endpunkt | Schnittstelle / Setting | Übertragung | `wMaxPacketSize` | `bInterval` |
|---|---|---|---|---|
| `0x02` | 0 / 1 | isochron OUT, asynchron | 156 Byte | 1 → jeder Mikroframe (125 µs) |
| `0x83` | 0 / 1 | bulk IN | 512 Byte | 4 (bei Bulk nur ein NAK-Hinweis) |
| `0x04` | 0 / 1 | bulk OUT | 512 Byte | 4 (wie oben) |
| `0x81` | 1 / 1 | isochron IN, asynchron | 64 Byte | 4 → alle 8 Mikroframes (1 ms) |
| `0x86` | 1 / 1 | bulk IN | 512 Byte | 1 (wie oben) |

*Asynchron* heißt: Das Gerät läuft mit eigenem Takt (eigene Quarze) und teilt dem Rechner mit, wie viele Daten es braucht.

## Abgleich mit Ozzy

Ozzys Angaben stehen in der [Vorarbeit](vorarbeit.md).

| Aussage laut Ozzy | Ergebnis | Beleg |
|---|---|---|
| `0x02` isochron OUT auf Schnittstelle 0 | **bestätigt** | Endpunkt-Deskriptor oben |
| `0x81` isochron IN auf Schnittstelle 1 | **bestätigt** | Endpunkt-Deskriptor oben |
| `0x86` bulk IN auf Schnittstelle 1 | **bestätigt** | Endpunkt-Deskriptor oben |
| `0x83` bulk IN auf Schnittstelle 0 | **bestätigt** | Endpunkt-Deskriptor oben |
| `0x04` bulk OUT auf Schnittstelle 0 | **bestätigt** | Endpunkt-Deskriptor oben |
| `0x02`: 12 Byte pro Frame, bei 44,1 kHz 60 oder 72 Byte | **verträglich, nicht gezeigt** | Höchstgröße 156 Byte = 13 Frames à 12 Byte; reicht für 44,1 kHz (6 Frames) und 96 kHz (12 Frames). Die echten Längen zeigt erst Mitschnitt B. |
| `0x81`: 3 Byte Rückmeldung pro Mikroframe | **abweichend, zu klären** | Laut Deskriptor fragt der Rechner `0x81` nur einmal pro Millisekunde ab (`bInterval` 4), nicht in jedem Mikroframe. Vermutung: 3 Byte pro Abfrage. Mitschnitt B klärt das. |
| Start mit Herstellerbefehlen `'V'` und `'I'`, Abtastrate per USB-Audio-Klassenbefehl | **nicht gesehen** | braucht Mitschnitt A |

## Teil 2: Mitschnitt A – Einstecken und Start

Noch offen.

## Teil 3: Mitschnitt B – Wiedergabe bei 44,1 kHz

Noch offen.
