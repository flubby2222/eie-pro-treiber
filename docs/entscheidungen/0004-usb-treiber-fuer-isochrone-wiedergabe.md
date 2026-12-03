# 0004 – USB-Treiber für die isochrone Wiedergabe

- **Status:** angenommen (vom Menschen am 2026-12-03)
- **Datum:** 2026-12-03
- **Würde ablösen:** ADR 0002, Punkt 1 („Das Gerät wird an WinUSB gebunden“) – nur falls der Versuch unten scheitert.

## Kontext

[Versuch 01, Teil 1](../versuche/01-winusb-isochron.md) kommt zu dem Schluss: Laut Microsoft-Doku kann WinUSB keine isochronen OUT-Pakete mit wechselnder Länge senden. Das EIE Pro braucht sie (laut Ozzy abwechselnd 60 und 72 Byte bei 44,1 kHz). Ein Umweg über WinUSB ist nur am Gerät prüfbar.

Bei der Suche nach einem anderen USB-Treiber für den User-Mode kam ein zweites Problem dazu, das alle Kandidaten trifft: die **Treibersignatur**.

- Jeder dieser Treiber hat einen eigenen Kernel-Teil (`.sys`). Windows lädt ihn nur mit gültiger Signatur.
- Microsoft entzieht seit dem April-Update 2026 Treibern das Vertrauen, die nur über das alte *Cross-Signing*-Programm signiert sind (eine Signatur mit eigenem Zertifikat, ohne Prüfung durch Microsoft). Betroffen: Windows 11 24H2, 25H2, 26H1 und Windows Server 2025. Erst läuft ein Prüfmodus (250 Betriebsstunden und 3 Neustarts), danach wird blockiert. Weiter geladen werden:
  - Treiber, die das Windows-Hardware-Kompatibilitätsprogramm (*WHCP*, mit Tests im Hardware Lab Kit) durchlaufen haben und über Microsofts Hardware Dev Center signiert sind;
  - eine kleine, von Microsoft gepflegte Liste ausgewählter alter Treiber;
  - Treiber, die eine eigene, mit dem Secure-Boot-Schlüssel des Rechners signierte *App-Control*-Richtlinie erlaubt. Microsoft nennt dafür interne Treiber als passenden Fall; für die Verteilung an fremde Rechner taugt das unserer Folgerung nach nicht, weil jeder Nutzer die Richtlinie selbst signieren müsste.

  Quelle: [Microsoft Tech Community, 2026-03-26, aktualisiert 2026-10-22](https://techcommunity.microsoft.com/t5/windows-it-pro-blog/advancing-windows-driver-security-removing-trust-for-the-cross/ba-p/4504818). Ob die einfachere *Attestation*-Signatur (ebenfalls über das Hardware Dev Center, aber ohne WHCP-Tests) der WHCP-Signatur gleichsteht, sagt die Ankündigung nicht ausdrücklich – Vermutung: ja, weil auch sie von Microsoft stammt.
- **Windows 10** wird in der Ankündigung nicht genannt; dort laden cross-signierte Treiber nach heutigem Stand weiter (Vermutung, nicht ausdrücklich belegt). Der Rechner, an dem das EIE Pro hängt, läuft mit Windows 10.
- WinUSB selbst ist Teil von Windows (mit Windows signiert) und davon nicht betroffen; deshalb lädt es auch mit Secure Boot und ohne Testmodus ([WinUSB-Übersicht](https://learn.microsoft.com/en-us/windows-hardware/drivers/usbcon/winusb)).

## Kandidaten

Alle Angaben mit Quelle, abgerufen 2026-12-03. „Vermutung“ heißt: nicht in Doku oder Quelltext bestätigt.

### WinUSB mit Umweg

Ein eigener Schreibaufruf pro Mikroframe, jeweils genau 60 oder 72 Byte. Ob WinUSB das annimmt und ob 8000 Aufrufe pro Sekunde zuverlässig gehen, ist offen ([Versuch 01](../versuche/01-winusb-isochron.md)). Signiert, in Windows enthalten, kein neues Werkzeug.

### libusbK

- **Länge pro Paket:** `UsbK_IsoWritePipe` mit einem `KISO_CONTEXT`; jedes Paket (`KISO_PACKET`) hat einen `Offset` im Puffer, den das Programm setzt. Das Feld `Length` wird laut Doku nur beim Lesen gefüllt und beim Schreiben nicht benutzt ([KISO_PACKET](https://libusbk.sourceforge.net/UsbK3/struct_k_i_s_o___p_a_c_k_e_t.html), [IsoK-Funktionen](https://libusbk.sourceforge.net/UsbK3/group__isok.html)). Vermutung: Die Länge ergibt sich beim Schreiben aus dem Abstand zum nächsten Offset, wie auf Kernel-Ebene (URB). Die Doku sagt das nicht; Treiber-Quelltext nicht gelesen. Die Projektseite nennt bessere isochrone Unterstützung als Vorteil gegenüber libusb0.sys ([Vergleich](https://libusbk.sourceforge.net/UsbK3/usbk_comparisons.html)).
- **Signatur:** letzte offizielle Version 3.1.0.0 vom 2021-07-20 ([Releases](https://github.com/mcuee/libusbk/releases)). Wie sie signiert ist, ist nicht belegt (Vermutung: Cross-Signing, weil der Betreuer zum Selbst-Signieren rät). Der Betreuer schreibt, libusbK könne ab April 2026 auf manchen Systemen nicht mehr installierbar sein; wer es weiter nutzen will, muss den Treiber selbst bauen und bei Microsoft signieren lassen (*Attestation*, braucht ein kostenpflichtiges EV-Zertifikat). Er rät zu WinUSB oder libusb-win32 ([Issue #61](https://github.com/mcuee/libusbk/issues/61)). Ob Attestation-signierte Treiber die neue Regel erfüllen, ist Vermutung: Ein Nutzer berichtet dort von einer erfolgreichen Attestation-Signatur, nicht vom Verhalten unter der neuen Regel.
- **Lizenz:** wahlweise BSD oder GPL ([README](https://github.com/mcuee/libusbk/blob/master/README.md)) – mit unserer GPL-3.0 verträglich.
- **Pflege:** Repository noch aktiv (letzter Push 2026-06), aber kein neues Release.
- **Bindung:** pro Gerät per INF (z. B. mit Zadig); zurück zum Originaltreiber durch Deinstallieren des Treiberpakets.

### UsbDk (Daynix / Red Hat)

- **Länge pro Paket:** ausdrücklich, als Längen-Liste in `USB_DK_TRANSFER_REQUEST` ([UsbDkData.h](https://github.com/daynix/UsbDk/blob/master/UsbDk/UsbDkData.h)); libusb nutzt das so ([windows_usbdk.c](https://github.com/libusb/libusb/blob/master/libusb/os/windows_usbdk.c), `usbdk_do_iso_transfer`). Kein Feld für Startzeitpunkt.
- **Signatur:** Art der Signatur nicht belegt (Vermutung: nur Cross-Signing). Ein offener Fehlerbericht unter Windows 11 24H2: System hängt nach der Installation beim Start, danach USB-Geräte tot bis zur Systemwiederherstellung ([Issue #134](https://github.com/daynix/UsbDk/issues/134)).
- **Lizenz:** Apache-2.0, mit GPL-3.0 verträglich.
- **Pflege:** letztes Release 2020-03, letzter Push 2024-07 – ruht.
- **Bindung:** *Filtertreiber* für den ganzen USB-Stapel; das Programm muss das Gerät bei jedem Start von Windows „abziehen“ und an sich umleiten. Greift in alle USB-Geräte ein.

### libusb-win32 (libusb0.sys)

- **Signatur:** Laut Betreuer durch Microsoft-Attestation signiert, aktuelle Version 1.4.0.2 vom 2026-01-09 ([Releases](https://github.com/mcuee/libusb-win32/releases), Aussage in [libusbK Issue #61](https://github.com/mcuee/libusbk/issues/61)). In den Release-Notizen selbst steht das nicht. Ob der Treiber unter Windows 11 24H2+ nach dem Prüfmodus weiter lädt, hängt an der offenen Frage zur Attestation oben – Vermutung.
- **Länge pro Paket:** nicht belegt. libusb kann libusb0.sys über die libusbK-Bibliothek isochron ansprechen ([windows_winusb.c](https://github.com/libusb/libusb/blob/master/libusb/os/windows_winusb.c)); ob dabei jedes Paket seine eigene Länge bekommt, ist Vermutung. Laut libusbK-Projektseite ist die isochrone Unterstützung von libusb0.sys schwächer (siehe oben) – das spricht gegen diesen Kandidaten.
- **Lizenz:** Treiber GPL, Bibliothek LGPL ([installer_license.txt](https://github.com/mcuee/libusb-win32/blob/master/libusb/installer_license.txt)). Zum bloßen Voraussetzen unkritisch; beim Mitliefern Lizenztexte beilegen.
- **Bindung:** pro Gerät per INF, wie libusbK.

### Nicht betrachtet

- **libusb-1.0** ist nur eine Schicht über diesen Treibern und löst nichts, was sie nicht schon lösen.
- **Eigener Kernel-Treiber** (wie Ozzys Windows-Teil): bräuchte ebenfalls eine Microsoft-Signatur; ausgeschlossen durch ADR 0002.

## Vergleich

| | WinUSB mit Umweg | libusbK | UsbDk | libusb-win32 |
|---|---|---|---|---|
| Länge pro Paket | offen (Gerätetest) | Vermutung (über Offsets) | ja, laut Quelltext | Vermutung |
| Lädt unter Windows 10 | ja | Vermutung: ja | Vermutung: ja | Vermutung: ja |
| Lädt unter Windows 11 24H2+ | ja | nur selbst signiert (Vermutung) | Vermutung: nein | Vermutung: ja (Attestation laut Betreuer) |
| Secure Boot an, kein Testmodus | ja | wie Zeile darüber | wie Zeile darüber | wie Zeile darüber |
| Kosten für uns | keine | EV-Zertifikat + Microsoft-Konto | keine | keine |
| Eingriff ins System | nur das Gerät | nur das Gerät | ganzer USB-Stapel | nur das Gerät |
| Gepflegt | Microsoft | Repository ja, Release nein | ruht | ja |

## Vorgeschlagene Entscheidung

Kein Treiberwechsel auf Verdacht. Stattdessen eine **Reihenfolge von Prüfungen**, jede am echten Gerät und erst nach Okay des Menschen:

1. **WinUSB mit Umweg prüfen** (Versuch 01, Teil 2). Kein neues Werkzeug außer den Mess-Werkzeugen, kein Signaturproblem. Geht es stabil, bleibt ADR 0002 unverändert.
2. **Sonst libusb-win32 1.4.0.2 prüfen:** vorher Signatur der `.sys` und die isochrone Schnittstelle im Quelltext belegen, dann am Gerät 60/72-Byte-Pakete senden und mitschneiden.
3. **Sonst libusbK mit eigener Signatur** – das bringt Kosten (EV-Zertifikat) und widerspricht dem Gedanken von ADR 0002 („keine Signaturkosten“). Darüber entscheidet der Mensch dann gesondert.
4. **UsbDk nicht weiter verfolgen** (ruht, Startprobleme unter Windows 11, greift in alle USB-Geräte ein).

Wird Schritt 2 oder 3 nötig, löst ein neuer ADR den Punkt 1 von ADR 0002 ab. Die Aufteilung in `Protocol`, `Transport` und `Asio` bleibt in jedem Fall; nur `Transport` hängt am Treiber.

## Konsequenzen

- Der nächste Schritt hängt am Gerät: Mitschnitte des Originaltreibers und Versuch 01, Teil 2. Dafür sind Mess-Werkzeuge nötig (Okay des Menschen).
- `Transport` sollte so geschnitten sein, dass ein späterer Treiberwechsel nur diese Schicht betrifft.
- Für Windows 11 ab 24H2 ist jeder Treiber außer WinUSB ein Risiko, das wir nicht selbst in der Hand haben. Unter Windows 10 ist das Risiko geringer; ein Treiber, der nur dort läuft, verfehlt aber unser Ziel (Windows 10 **und** 11).
- Ein Rest-Risiko bleibt auch bei WinUSB: Klappt der Umweg nur knapp, kann es unter Last knacken. Das beurteilt der Mensch beim Anhören.
