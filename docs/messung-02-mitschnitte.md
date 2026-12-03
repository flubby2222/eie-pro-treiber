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
| `iManufacturer` / `iProduct` / `iSerialNumber` | 1 / 2 / 3 | USBTreeView konnte die Texte bei laufendem Treiber nicht lesen („String descriptor not found“). Beim Einstecken liefert das Gerät sie (Mitschnitt A): „Akai Professional, LP“, „EIE pro“, „no serial number“. |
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
| `0x02`: 12 Byte pro Frame, Paketlänge schwankt mit der Rückmeldung | **bestätigt bei 48 kHz** | Mitschnitt A: 72 Byte (6 Frames) pro Mikroframe, gelegentlich ein Paket mit 60 Byte (5 Frames). Die 44,1-kHz-Werte (60/72) zeigt erst Mitschnitt B. |
| `0x81`: 3 Byte Rückmeldung pro Mikroframe | **abweichend** | 3 Byte pro Paket, aber ein Paket pro Millisekunde (`bInterval` 4, Mitschnitt A). Inhalt siehe Teil 2. |
| Start mit Herstellerbefehlen `'V'` und `'I'`, Abtastrate per USB-Audio-Klassenbefehl | **bestätigt** | Mitschnitt A, Pakete 608–642 |

## Teil 2: Mitschnitt A – Einstecken und Start

**Ablauf:** USB-Kabel ab, Wireshark (als Administrator) auf `USBPcap1` starten, Kabel einstecken, etwa 30 Sekunden warten, stoppen. Keine Wiedergabe, kein Programm offen. Das EIE Pro bekam die Geräteadresse 13. Paketnummern unten beziehen sich auf den lokalen Mitschnitt `a-einstecken.pcapng`. USBPcap zeigt die Anfragen der Treiber (*URBs*), nicht die Bits auf der Leitung.

### Startablauf

Zeit relativ zum Beginn des Mitschnitts. Der Originaltreiber braucht vom ersten Deskriptor bis zum Datenstrom etwa 0,37 Sekunden.

| Paket | Zeit (s) | Anfrage | Antwort | Bedeutung |
|---|---|---|---|---|
| 606 | 18,213 | `GET_DESCRIPTOR` Gerät | 18 Byte | Windows liest den Geräte-Deskriptor |
| 608 | 18,267 | Hersteller, IN: `bmRequestType 0xC0`, `bRequest 0x56` (`'V'`), `wValue 0`, `wIndex 0`, `wLength 16` | 3 Byte `31 01 04` | Firmware-Version abfragen. Vermutung: `01 04` = Version 1.04 (Ozzy nennt Firmware 1.04), Bedeutung von `31` offen. |
| 610 | 18,267 | wie 608, aber `wLength 5` | 3 Byte `31 01 04` | dieselbe Abfrage noch einmal |
| 612–619 | 18,267 | `GET_DESCRIPTOR` Texte und Konfiguration | siehe Teil 1 | Windows |
| 622 | 18,269 | `SET_CONFIGURATION` (bei USBPcap: `SELECT_CONFIGURATION`) | – | Konfiguration 1 mit beiden Schnittstellen auf Setting 1; ein eigenes `SET_INTERFACE` erscheint im Mitschnitt nicht |
| 624 | 18,335 | Hersteller, IN: `0xC0`, `bRequest 0x49` (`'I'`), `wValue 0`, `wIndex 0`, `wLength 1` | 1 Byte `32` | Zustand lesen |
| 626 | 18,335 | Klasse, IN: `0xA2`, `bRequest 0x81` (`GET_CUR`), `wValue 0x0100`, `wIndex 0x0000`, `wLength 3` | `80 BB 00` | Abtastrate lesen: 0x00BB80 = **48 000 Hz** |
| 628–636 | 18,367–18,477 | Klasse, OUT: `0x22`, `bRequest 0x01` (`SET_CUR`), `wValue 0x0100`, `wLength 3`, Daten `80 BB 00` | – | Abtastrate 48 000 Hz setzen, fünfmal im Wechsel an `0x86`, `0x02`, `0x86`, `0x02`, `0x86` (`wIndex`), je etwa 27 ms Abstand |
| 638 | 18,505 | `GET_CUR` wie 626, aber `wIndex 0x0086` | `80 BB 00` | Abtastrate zurücklesen |
| 640 | 18,505 | `'I'` lesen wie 624 | 1 Byte `32` | |
| 642 | 18,505 | Hersteller, OUT: `0x40`, `bRequest 0x49` (`'I'`), `wValue 0x0032`, `wIndex 0`, `wLength 0` | – | gelesenen Wert `0x32` zurückschreiben (Handshake) |
| 644–647 | 18,582 | Pipe `0x86` abbrechen und zurücksetzen | – | vor dem Start der Aufnahme |
| ab 648 | 18,582 | Datenstrom auf `0x02`, `0x81`, `0x86` | – | läuft ohne Wiedergabe bis zum Ende des Mitschnitts (46,2 s) |

`SET_CUR` und `GET_CUR` mit `wValue 0x0100` sind Befehle aus der USB-Audio-Klasse („Sampling Frequency Control“ eines Endpunkts), obwohl das Gerät sich als herstellerspezifisch meldet.

### Datenstrom

Gezählt vom ersten bis zum letzten isochronen Paket (27,6 s):

- **`0x02` (Wiedergabe):** 5530 Aufträge des Treibers, jeder mit 40 isochronen Paketen (40 Mikroframes = 5 ms). 5475 Aufträge tragen 40 × 72 Byte = 2880 Byte. 55 Aufträge tragen 2868 Byte: Ein Paket darin hat nur 60 Byte (Beispiel: Paket 695, 25. Paket des Auftrags, Offset 1728 = 24 × 72). Die Audiodaten sind Stille (Nullen). Der Originaltreiber setzt also **die Länge jedes Pakets einzeln** – auch bei 48 kHz, wo rechnerisch genau 6 Frames pro Mikroframe anfallen.
- **`0x81` (Rückmeldung):** ein Paket mit 3 Byte pro Millisekunde. Fast immer `30 30 30` (0x30 = 48, also 48 Frames pro Millisekunde bei 48 kHz). In 165 Paketen steht an einer der drei Stellen `2F` (47). Vermutung: Jedes Byte zählt die Frames, die das Gerät in einem Zeitabschnitt verbraucht hat; das Gerät läuft also ein wenig langsamer als 48 000 Hz. Die 55 kurzen Pakete auf `0x02` (je ein Frame weniger) passen dazu: 55 Frames in 27,6 s ≈ 2 Frames pro Sekunde, rund 40 ppm. Warum es 165 statt 55 `2F`-Bytes sind, ist offen.
- **`0x86` (Aufnahme):** etwa 650 Bulk-Aufträge, läuft ebenfalls ohne Programm.
- **`0x83` (MIDI in):** 5 Aufträge, keine Auswertung.

### Folgerung für unseren Treiber

Auch bei 48 kHz braucht das Gerät gelegentlich ein kürzeres Paket. WinUSB mit gleich langen Paketen reicht also bei keiner Abtastrate; die Frage aus [Versuch 01](versuche/01-winusb-isochron.md) und [ADR 0004](entscheidungen/0004-usb-treiber-fuer-isochrone-wiedergabe.md) bleibt bestehen.

## Teil 3: Mitschnitt B – Wiedergabe bei 44,1 kHz

Noch offen.
