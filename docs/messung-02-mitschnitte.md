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
| `0x83` | 0 / 1 | bulk IN | 512 Byte | 4 (wird bei Bulk-IN nicht verwendet) |
| `0x04` | 0 / 1 | bulk OUT | 512 Byte | 4 (bei Bulk-OUT höchstens ein NAK pro 4 Mikroframes; für uns ohne Bedeutung) |
| `0x81` | 1 / 1 | isochron IN, asynchron | 64 Byte | 4 → alle 8 Mikroframes (1 ms) |
| `0x86` | 1 / 1 | bulk IN | 512 Byte | 1 (wird bei Bulk-IN nicht verwendet) |

*Asynchron* heißt: Das Gerät läuft mit eigenem Takt (eigene Quarze) und teilt dem Rechner mit, wie viele Daten es braucht.

## Abgleich mit Ozzy

Ozzys Angaben stehen in der [Vorarbeit](vorarbeit.md). Jede Angabe ist eingestuft als **bestätigt**, **abweichend** oder **nicht gesehen** (im Mitschnitt nicht vorgekommen oder noch nicht ausgewertet). Paketnummern beziehen sich auf Mitschnitt A (Teil 2), wenn nicht anders angegeben.

| Aussage laut Ozzy | Ergebnis | Beleg |
|---|---|---|
| `0x02` isochron OUT auf Schnittstelle 0 | **bestätigt** | USBTreeView-Bericht; Konfigurations-Deskriptor in Paket 619 |
| `0x81` isochron IN auf Schnittstelle 1 | **bestätigt** | wie oben, Paket 619 |
| `0x86` bulk IN auf Schnittstelle 1 | **bestätigt** | wie oben, Paket 619 |
| `0x83` bulk IN auf Schnittstelle 0 | **bestätigt** | wie oben, Paket 619 |
| `0x04` bulk OUT auf Schnittstelle 0 | **bestätigt** | wie oben, Paket 619 |
| `0x02`: 12 Byte pro Frame | **bestätigt** | Paketlängen sind Vielfache von 12: 72 = 6 × 12 und 60 = 5 × 12 (Paket 695; Mitschnitt B, Teil 3) |
| `0x02`: Paketlänge schwankt mit der Rückmeldung | **bestätigt** | 55 kurze Aufträge folgen je 25 ms auf eine `2F`-Meldung (Teil 3); in A erste Meldung Paket 673, erster kurzer Auftrag Paket 695 |
| `0x02`: 4 Kanäle × 24 Bit | **nicht gesehen** | 12 Byte pro Frame passen dazu (4 × 3 Byte), aber die Lage der Kanäle im Frame ist nicht ausgewertet: In A ist alles Stille, der Testton in B ist nicht zerlegt. |
| `0x81`: 3 Byte Rückmeldung pro Mikroframe | **abweichend** | 3 Byte pro Paket, aber ein Paket pro Millisekunde (`bInterval` 4); erstes Paket mit Daten: 673 |
| `0x81`: Byte 0 = Frames, die das Gerät verbraucht hat | **bestätigt** | Byte 0 ist der Wert der jüngsten Millisekunde (`30` = 48 bei 48 kHz, `2C`/`2D` = 44/45 bei 44,1 kHz), ab Paket 673. Bytes 1 und 2 wiederholen ältere Millisekunden (Teil 3). Dass der Wert die verbrauchten Frames zählt, ist eine Vermutung (Teil 3). |
| `0x86`: Aufnahme in 64-Byte-Rahmen im Bit-Ebenen-Format | **nicht gesehen** | Der Treiber holt Bulk-Aufträge mit 131 072 Byte ab (erste Antwort Paket 704). Der Inhalt ist nicht ausgewertet. |
| `0x83`/`0x04`: MIDI in 9-Byte-Paketen | **nicht gesehen** | Auf `0x83` liegen nur 5 leere Aufträge (Pakete 667–671), auf `0x04` kein Verkehr. Es wurde kein MIDI gespielt. |
| Start mit Herstellerbefehlen `'V'` und `'I'`, Abtastrate per USB-Audio-Klassenbefehl | **bestätigt** | Pakete 608–642; in Mitschnitt B 98613–99045 |

## Teil 2: Mitschnitt A – Einstecken und Start

**Ablauf:** USB-Kabel ab, Wireshark (als Administrator) auf `USBPcap1` starten, Kabel einstecken, etwa 30 Sekunden warten, stoppen. Keine Wiedergabe, kein Programm offen. Das EIE Pro bekam die Geräteadresse 13. Paketnummern unten beziehen sich auf den lokalen Mitschnitt `a-einstecken.pcapng`. USBPcap zeigt die Anfragen der Treiber (*URBs*), nicht die Bits auf der Leitung.

### Startablauf

Zeit relativ zum Beginn des Mitschnitts. Der Originaltreiber braucht vom ersten Deskriptor bis zum Datenstrom etwa 0,37 Sekunden.

| Paket | Zeit (s) | Anfrage | Antwort | Bedeutung |
|---|---|---|---|---|
| 606 | 18,213 | `GET_DESCRIPTOR` Gerät | 18 Byte | Geräte-Deskriptor lesen (vermutlich durch den Originaltreiber, siehe Teil 3) |
| 608 | 18,267 | Hersteller, IN: `bmRequestType 0xC0`, `bRequest 0x56` (`'V'`), `wValue 0`, `wIndex 0`, `wLength 16` | 3 Byte `31 01 04` | Firmware-Version abfragen. Vermutung: `01 04` = Version 1.04 (Ozzy nennt Firmware 1.04), Bedeutung von `31` offen. |
| 610 | 18,267 | wie 608, aber `wLength 5` | 3 Byte `31 01 04` | dieselbe Abfrage noch einmal |
| 612–619 | 18,267 | `GET_DESCRIPTOR` Texte und Konfiguration | siehe Teil 1 | wie 606 |
| 622 | 18,269 | `SET_CONFIGURATION` (bei USBPcap: `SELECT_CONFIGURATION`) | – | Konfiguration 1. USBPcap zeigt hier nur `bConfigurationValue 1`. Dass beide Schnittstellen auf Setting 1 stehen, ist ein Schluss: Setting 0 hat keine Endpunkte, trotzdem fließen danach Daten, und ein `SET_INTERFACE` (`bRequest 11`) erscheint im Mitschnitt nicht. |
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
- **`0x81` (Rückmeldung):** ein Paket mit 3 Byte pro Millisekunde. Fast immer `30 30 30` (0x30 = 48, also 48 Frames pro Millisekunde bei 48 kHz). In 167 Paketen steht an einer der drei Stellen `2F` (47). Das Gerät läuft also ein wenig langsamer als 48 000 Hz. Die 55 kurzen Pakete auf `0x02` (je ein Frame weniger) passen dazu: 55 Frames in 27,6 s ≈ 2 Frames pro Sekunde, rund 40 ppm. Warum es so viel mehr `2F`-Pakete als kurze Pakete sind, steht in Teil 3: Jede Abweichung erscheint in drei aufeinanderfolgenden Paketen, und der Treiber reagiert nur auf die erste.
- **`0x86` (Aufnahme):** etwa 650 Bulk-Aufträge, läuft ebenfalls ohne Programm.
- **`0x83` (MIDI in):** 5 Aufträge, keine Auswertung.

### Folgerung für unseren Treiber

Auch bei 48 kHz braucht das Gerät gelegentlich ein kürzeres Paket. WinUSB mit gleich langen Paketen reicht also bei keiner Abtastrate; die Frage aus [Versuch 01](versuche/01-winusb-isochron.md) und [ADR 0004](entscheidungen/0004-usb-treiber-fuer-isochrone-wiedergabe.md) bleibt bestehen.

## Teil 3: Mitschnitt B – Wiedergabe bei 44,1 kHz

**Ablauf:** Gerät steckt, Treiber läuft bei 48 kHz. Wireshark (als Administrator) auf `USBPcap1` gestartet. In der Windows-Systemsteuerung (`mmsys.cpl` → Lautsprecher Akai EIE Pro → Erweitert) das Format „24 Bit, 44100 Hz“ übernommen, dann „Testen“ (Testton) gespielt, kurz gewartet, gestoppt. Gerät wieder Adresse 13. Paketnummern beziehen sich auf den lokalen Mitschnitt `b-Wiedergabe-44k.pcapng`. Ausgewertet mit [`tools/mitschnitt-auswerten.ps1`](../tools/mitschnitt-auswerten.ps1).

### Wechsel der Abtastrate

Der Originaltreiber wechselt die Abtastrate nicht im laufenden Betrieb, sondern **startet das Gerät neu**:

| Paket | Zeit (s) | Anfrage | Antwort | Bedeutung |
|---|---|---|---|---|
| – | bis 90,588 | Datenstrom bei 48 kHz | – | letzter Auftrag auf `0x02` |
| 98607 | 90,641 | `SET_CONFIGURATION` 0 | – | Gerät abmelden (Konfiguration aus) |
| 98611–98625 | 90,641–90,644 | Geräte-Deskriptor, `'V'` (zweimal, `31 01 04`), Texte, Konfiguration | wie Mitschnitt A | |
| 98627 | 90,644 | `SET_CONFIGURATION` 1 | – | |
| 98727 | 90,706 | `'I'` lesen | `32` | |
| 98729 | 90,706 | `GET_CUR` Abtastrate, `wIndex 0` | `80 BB 00` (48 000) | noch die alte Rate |
| 98733–99035 | 90,706–90,872 | `SET_CUR` Abtastrate, Daten `44 AC 00` | – | 0x00AC44 = **44 100 Hz**, siebenmal im Wechsel an `0x86` und `0x02` (viermal `0x86`, dreimal `0x02`), je etwa 27 ms Abstand |
| 99041 | 90,900 | `GET_CUR`, `wIndex 0x0086` | `44 AC 00` | neue Rate bestätigt |
| 99043, 99045 | 90,900 | `'I'` lesen (`32`) und `0x32` zurückschreiben | | wie Mitschnitt A |
| 99047–99050 | 90,939 | Pipe `0x86` abbrechen und zurücksetzen | | |
| – | ab 90,940 | Datenstrom bei 44,1 kHz | | Lücke im Strom: etwa 0,35 s |

Der Treiber läuft also seine ganze Start-Routine noch einmal durch: Konfiguration aus, Deskriptoren lesen, `'V'`, Konfiguration ein, `'I'`, Abtastrate, Handshake. Vermutung: Auch die Deskriptor-Abfragen in Mitschnitt A stammen vom Originaltreiber und nicht von Windows, denn USBPcap sieht die Abfragen beim Aufzählen durch Windows nicht (deshalb bietet es an, die Deskriptoren nachträglich in den Mitschnitt einzufügen).

### Datenstrom bei 44,1 kHz

Ausgabe des Skripts, gekürzt. Der Mitschnitt enthält 90,6 s bei 48 kHz und 15,8 s bei 44,1 kHz.

```
Transfers: 21279
Packets per transfer (count):
  40: 21279
Packet length in bytes (count):
  60: 61851
  72: 789309
Last 80 packet lengths in capture order:
  72 60 72 60 72 60 72 60 72 60 72 60 72 60 72 60 72 72 60 72 60 72 60 72 72 60 72 60 ...

== Isochronous IN 0x81: feedback packets (hex, count) ==
  303030: 90063
  2c2c2c: 11135
  2d2c2c: 1550
  2c2d2c: 1550
  2c2c2d: 1549
  2f3030: 182
  302f30: 182
  30302f: 182
  ...
```

Weggelassen sind 4 Einzelpakete mit `01` oder `2B` beim Wechsel der Rate.

- **`0x02` (Wiedergabe):** Weiterhin 40 Pakete pro Auftrag. Bei 44,1 kHz wechseln sich **72 und 60 Byte** ab (6 und 5 Frames), ab und zu folgen zwei 72er aufeinander. Die Aufträge tragen 2640 oder 2652 Byte (220 oder 221 Frames pro 5 ms). Rechnung über den 44,1-kHz-Teil: 61 669 Pakete à 60 Byte und 64 771 à 72 Byte in 126 440 Mikroframes ergeben 696 971 Frames, also 44,098 Frames pro Millisekunde. Ozzys Angabe ist damit **bestätigt**.
- **`0x02` in Gruppen zu 8 Paketen (1 ms):** Die 3161 Aufträge im 44,1-kHz-Teil, ab Auftragsbeginn in Achtergruppen gezählt (nachgezählt im Review zu PR #14 aus dem USBPcap-Kopf, Hilfsskript nicht im Repo): 14 252 Gruppen mit 44 Frames (viermal 72 und viermal 60 Byte; 14 214-mal als `72 60 72 60 72 60 72 60`), 1552 Gruppen mit 45 Frames (fünfmal 72 und dreimal 60 Byte, alle als `72 72 60 72 60 72 60 72`), 1 Gruppe mit 43 Frames (vermutlich am Rand des Wechsels).
- **Testton:** 512 Aufträge zwischen 90,99 s und 93,57 s enthalten Daten ungleich Null, der Rest ist Stille. Das Format der Samples wird hier noch nicht ausgewertet.
- **`0x81` (Rückmeldung):** Bei 44,1 kHz fast immer `2C 2C 2C` (44), in rund 30 % der Pakete steht an genau einer Stelle `2D` (45). Pro Byte sind das etwa 10 % 45er, im Mittel also 44,1. **Deutung (Vermutung, gut belegt):** Jedes Byte ist die Zahl der Frames, die das Gerät in einer Millisekunde verbraucht hat. Ein Paket enthält die letzten drei Millisekunden, Byte 0 die jüngste, und mit jedem neuen Paket rückt das Fenster um eins weiter. Deshalb wandert eine Abweichung durch alle drei Stellen und erscheint dreimal.

Nachgezählt in Mitschnitt A (167 Pakete mit `2F`, 56 Ereignisse):

| Ereignis | Anzahl | Abfolge |
|---|---|---|
| vollständig | 54 | `2F 30 30` → `30 2F 30` → `30 30 2F` (Beispiel: `303030 303030 2f3030 302f30 30302f 303030`) |
| Start des Datenstroms (Paket 673) | 1 | `01 30 30` → `2F 01 30` → `30 2F 01` → `30 30 2F` |
| **Ausnahme** (Paket 922, 18,885 s) | 1 | `30 30 30` → `30 2F 30` → `30 30 2F`: Die Abweichung erscheint nie an Byte 0, nur zweimal. Es fehlt kein Paket: Die Startframes der Aufträge laufen lückenlos weiter (+5 je Auftrag), alle Pakete melden `USBD_STATUS_SUCCESS`. Ursache offen. |

**Wie der Treiber darauf reagiert:** Die 55 kurzen Aufträge auf `0x02` gehören zu den 55 Ereignissen, die an Byte 0 erscheinen. Jeder kurze Auftrag folgt 25 ms (25,1 bis 25,5 ms) nach dem Rückmeldepaket mit der Abweichung an Byte 0. Auf die Ausnahme in Paket 922 folgt kein kurzer Auftrag (zwischen 18,8 und 19,0 s gibt es keinen). Der Originaltreiber wertet also offenbar **nur Byte 0** aus; Bytes 1 und 2 sind für ihn Wiederholungen. In Mitschnitt B rückt das Fenster in allen 106 397 Rückmeldepaketen lückenlos weiter, auch über den Wechsel der Abtastrate hinweg; das Skript meldet dort keinen einzigen Sprung. Im 48-kHz-Teil stehen 182 vollständige Ereignisse 182 kurzen Aufträgen gegenüber; den zeitlichen Abstand habe ich in B nicht geprüft.

### Folgerung für unseren Treiber

- Abtastrate wechseln heißt beim Originaltreiber: Datenstrom stoppen, Konfiguration aus und wieder ein, `'V'`, `'I'`, `SET_CUR` mehrfach an `0x86` und `0x02`, Handshake, Datenstrom neu starten.
- Die Paketlänge folgt aus der Rückmeldung. Vermutung, gestützt durch Mitschnitt A (55 von 55 kurzen Aufträgen, je 25 ms nach der Meldung): Das Gerät meldet pro Millisekunde, wie viele Frames es verbraucht hat, und der Treiber liefert genau so viele nach. Er liest dafür nur Byte 0. Bei 44,1 kHz wechseln Pakete mit 5 und 6 Frames fast in jedem Mikroframe – ein WinUSB-Umweg muss also wirklich jedes Paket einzeln steuern können ([Versuch 01](versuche/01-winusb-isochron.md)).
