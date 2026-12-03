# Versuch 01 – Schafft WinUSB die isochrone Wiedergabe des EIE Pro?

Issue #3. Stand: Teil 1 (Doku-Auswertung) abgeschlossen am 2026-12-03, Teil 2 (am Gerät) offen.

## Die Frage

Das EIE Pro bekommt seine Wiedergabe-Daten über einen **isochronen** Endpunkt (`0x02`, laut Ozzy; Endpunkte, Frame-Größe und Rückmeldung siehe [Vorarbeit](../vorarbeit.md), dort mit Quelle und noch nicht von uns bestätigt). Isochron heißt: Der Rechner schickt in jedem USB-Zeitschlitz ein Paket, ohne Wiederholung bei Fehlern – wie ein Fließband mit festem Takt. Bei USB 2.0 High-Speed ist ein Zeitschlitz ein **Mikroframe** von 125 µs, also 8000 pro Sekunde.

Bei 44,1 kHz fallen pro Mikroframe 44 100 / 8000 = 5,5125 Audio-Frames an. Ein Paket kann aber nur ganze Frames tragen, also muss es mal 5, mal 6 Frames lang sein (laut Ozzy 12 Byte pro Frame: 60 oder 72 Byte). Welche Länge wann, sagt das Gerät über seine Rückmeldung auf Endpunkt `0x81` (*Feedback*), damit sein Puffer weder überläuft noch leerläuft.

**Frage:** Kann ein User-Mode-Programm über WinUSB in aufeinanderfolgenden Mikroframes unterschiedlich lange Pakete senden?

## Teil 1: Was Microsoft dokumentiert

Quellen (Microsoft Learn, abgerufen 2026-12-03):
[WinUsb_WriteIsochPipe](https://learn.microsoft.com/en-us/windows/win32/api/winusb/nf-winusb-winusb_writeisochpipe),
[WinUsb_WriteIsochPipeAsap](https://learn.microsoft.com/en-us/windows/win32/api/winusb/nf-winusb-winusb_writeisochpipeasap),
[WinUsb_ReadIsochPipe](https://learn.microsoft.com/en-us/windows/win32/api/winusb/nf-winusb-winusb_readisochpipe),
[WinUsb_RegisterIsochBuffer](https://learn.microsoft.com/en-us/windows/win32/api/winusb/nf-winusb-winusb_registerisochbuffer),
[Transfer data to isochronous endpoints](https://learn.microsoft.com/en-us/windows-hardware/drivers/usbcon/transfer-data-to-isochronous-endpoints) (Kernel-Ebene).

1. **Keine Länge pro Paket beim Schreiben.** Die Schreibfunktionen bekommen nur Puffer, Startposition, Gesamtlänge und Zeitpunkt. Die Lesefunktion `WinUsb_ReadIsochPipe` liefert dagegen eine Liste mit einem Eintrag pro Paket (`USBD_ISO_PACKET_DESCRIPTOR`) – beim Schreiben fehlt so etwas.
2. **Jedes Intervall wird voll gemacht.** Laut den Anmerkungen beider Schreibfunktionen zerlegt WinUSB den Puffer so, dass in jedem Intervall die höchste erlaubte Byte-Zahl gesendet wird. Die Doku spricht dabei von einem **1-ms-Intervall**, nicht vom 125-µs-Mikroframe; wie WinUSB das bei High-Speed auf die 8 Mikroframes verteilt, steht dort nicht. Dass die Gesamtlänge ein Vielfaches sein *sollte* (Maximum je Intervall × 8 / Intervall), nennt die Doku nur für mehrere aufeinanderfolgende Schreibaufrufe.
3. **Auf Kernel-Ebene (URB) geht es.** Ein Kernel-Treiber darf jedem Paket eine eigene Länge geben (unter dem Maximum); die Grenzen ergeben sich aus den Startpositionen der Pakete. Für High-Speed mit Intervall 1 muss die Paketzahl pro Übertragung ein Vielfaches von 8 sein. Das beschreibt die URB-Schnittstelle, nicht WinUSB.
4. **Ab Windows 8.1.** Alle isochronen WinUSB-Funktionen gibt es seit Windows 8.1 – für Windows 10 und 11 also kein Hindernis.
5. **Nicht dokumentiert:** was mit einem kurzen letzten Paket geschieht; ob ein Schreibvorgang über genau ein Intervall mit weniger Bytes ein kurzes Paket erzeugt; Umwege über eine andere *Alternate Setting* (alternative Endpunkt-Einstellung des Geräts).

## Ergebnis Teil 1

**Laut Doku: Nein** – als Schluss, nicht als ausdrückliche Aussage: Die Doku verbietet wechselnde Längen nicht wörtlich, aber die Schreibschnittstelle hat keinen Parameter dafür und füllt laut Beschreibung jedes Intervall bis zum Maximum. Das deckt sich mit Ozzys Beobachtung (`tools/winusb-harness/README.md` im Ozzy-Repository).

**Ungeklärter Umweg** (Vermutung, nur am Gerät prüfbar): ein eigener Schreibvorgang pro Mikroframe, jeweils genau 60 oder 72 Byte lang. Offene Fragen für Teil 2:
- Nimmt WinUSB einen Schreibvorgang an, der kürzer als ein 1-ms-Intervall ist, und wie verteilt es ihn auf die Mikroframes?
- Schafft ein Programm 8000 Aufrufe pro Sekunde zuverlässig?

Vermutung: Selbst wenn es geht, wäre es zerbrechlich. Bei `WinUsb_WriteIsochPipeAsap` mit `ContinueStream` schlägt ein Schreibvorgang fehl, wenn er nicht ohne ausgelassene Intervalle angehängt werden kann – ein verspäteter Aufruf würde den Strom also abreißen lassen.

## Was daraus folgt

- **Teil 2 am Gerät** bleibt nötig, aber nur für den Umweg. Voraussetzung: eigene Mitschnitte des Originaltreibers (Start-Ablauf, Wiedergabe) und das Okay des Menschen zum Umbinden.
- **Ausweichweg vorbereiten.** Kandidaten für einen anderen signierten User-Mode-Treiber, beide **noch ungeprüft** (Vermutung aus Erinnerung, Belege folgen im ADR-Vorschlag):
  - **libusbK** – eigene isochrone Schnittstelle mit Startposition pro Paket, wie auf Kernel-Ebene.
  - **UsbDk** (Red Hat) – Filtertreiber, über den libusb isochrone Pakete mit eigener Länge senden kann.
- Beide wären ein neues Werkzeug und brauchen nach CLAUDE.md das Okay des Menschen; die Wahl wird ein neuer ADR, der ADR 0002 im Punkt „WinUSB“ ablöst. Die Aufteilung in `Protocol`, `Transport` und `Asio` bleibt davon unberührt – nur `Transport` hängt am Treiber.
