# Versuch 01 – Schafft WinUSB die isochrone Wiedergabe des EIE Pro?

Issue #3. Stand: Teil 1 (Doku-Auswertung) abgeschlossen am 2026-12-03. Teil 2 (am Gerät) ist geplant (Abschnitt „Plan Teil 2“), aber noch nicht durchgeführt.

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

> Nachtrag: Die Reihenfolge der Ausweichwege legt inzwischen [ADR 0004](../entscheidungen/0004-usb-treiber-fuer-isochrone-wiedergabe.md) fest (erst dieser Versuch, dann libusb-win32, dann libusbK mit eigener Signatur; UsbDk entfällt). Die Mitschnitte des Originaltreibers liegen vor: [Messung 02](../messung-02-mitschnitte.md).

## Plan Teil 2: WinUSB am Gerät

Stand 2026-12-03, **noch nicht durchgeführt.** Was am Gerät passiert, braucht vorher das ausdrückliche Okay des Menschen (unten in „Was der Mensch freigeben muss“).

### Ziel

Zwei Fragen aus Teil 1 am echten Gerät beantworten:

1. **Kommen kurze Pakete an?** Wenn das Programm pro Mikroframe einen eigenen Schreibauftrag mit 60 oder 72 Byte abgibt: Welche Paketlängen stehen danach in den URBs, die WinUSB an den USB-Stack weitergibt?
2. **Hält der Strom?** Schafft das Programm 8000 Schreibaufträge pro Sekunde, ohne dass ein Auftrag zu spät kommt und der Strom abreißt?

Antwort am Ende: **Ja**, **Nein** oder **Ja, mit Umweg** – jeweils mit Beleg aus dem Mitschnitt.

### Rahmen

- **Nur Stille.** Das Programm sendet auf `0x02` nur Nullen. Ein Ton kommt frühestens in einem späteren Versuch und mit eigenem Okay.
- **Abtastrate 44,1 kHz.** Dort wechseln sich 60 und 72 Byte fast in jedem Mikroframe ab ([Messung 02, Teil 3](../messung-02-mitschnitte.md)). Wenn WinUSB die Längen nicht durchreicht, sieht man es hier sofort; bei 48 kHz käme ein kurzes Paket nur etwa zweimal pro Sekunde.
- **Kein Treiber-Code.** Das Testprogramm ist ein Wegwerf-Werkzeug in `tools/` mit README. Es enthält keinen Code von Ozzy oder aus dem Originaltreiber.

### Werkzeug

- **Sprache: C#** mit dem .NET SDK, das auf dem Rechner schon liegt (`dotnet --version` meldet 10.0.404). Keine Installation nötig. WinUSB wird über *P/Invoke* aus `winusb.dll` aufgerufen. *P/Invoke* heißt: C#-Code ruft eine Funktion aus einer normalen Windows-DLL direkt auf.
- Das ist **keine Entscheidung über die Sprache des Treibers.** Die fällt im geplanten ADR zu Sprache, Testwerkzeug und ASIO-SDK-Lizenz.
- **Befehle als feste Liste.** Alle Steuerbefehle stehen als Konstanten in einer Tabelle im Programm, mit Verweis auf die Paketnummer im Mitschnitt. Das Programm kann keine anderen Steuerbefehle senden; es hat keine Eingabe, über die man Bytes vorgeben könnte.
- **Längenplan prüfbar ohne Gerät.** Die Regel „Rückmeldung → acht Paketlängen“ (siehe unten) ist eine reine Funktion. Sie wird gegen die Auszählung aus Mitschnitt B getestet ([Messung 02, Teil 3](../messung-02-mitschnitte.md), Gruppen zu 8 Paketen): 44 Frames pro Millisekunde ergeben viermal 72 und viermal 60 Byte, 45 Frames fünfmal 72 und dreimal 60 Byte.

### Was an das Gerät geht

Die Reihenfolge folgt dem Neustart in Mitschnitt B (Pakete 98611–99050), weil der genau zur Rate 44,1 kHz führt. Werte siehe [Messung 02](../messung-02-mitschnitte.md), Teil 2 und Teil 3.

| Schritt | Befehl | Werte | Beleg | Bemerkung |
|---|---|---|---|---|
| 1 | `'V'` lesen | `0xC0`, `bRequest 0x56`, `wValue 0`, `wIndex 0`, `wLength 16` | A 608, B 98613 | Antwort muss `31 01 04` sein, sonst Abbruch |
| 2 | `SET_INTERFACE` Schnittstelle 0 und 1 auf Setting 1 | Standardbefehl `bRequest 11`, über `WinUsb_SetCurrentAlternateSetting` | **nicht im Mitschnitt**, siehe unten | braucht eigenes Okay |
| 3 | `'I'` lesen | `0xC0`, `bRequest 0x49`, `wLength 1` | A 624, B 98727 | Antwort muss `32` sein, sonst Abbruch |
| 4 | `GET_CUR` Abtastrate | `0xA2`, `bRequest 0x81`, `wValue 0x0100`, `wIndex 0`, `wLength 3` | A 626, B 98729 | Antwort nur protokollieren |
| 5 | `SET_CUR` Abtastrate, siebenmal | `0x22`, `bRequest 0x01`, `wValue 0x0100`, Daten `44 AC 00`, `wIndex` im Wechsel `0x86`, `0x02`, … (viermal `0x86`, dreimal `0x02`), jeder Befehl dauert etwa 27 ms, der nächste folgt sofort (keine Pause) | B 98733–99035 | genau wie im Mitschnitt |
| 6 | `GET_CUR` an `0x86` | wie Schritt 4, aber `wIndex 0x0086` | B 99041 | Antwort muss `44 AC 00` sein, sonst Abbruch |
| 7 | `'I'` lesen, dann `'I'` schreiben | lesen wie Schritt 3; schreiben `0x40`, `bRequest 0x49`, `wValue 0x0032`, `wLength 0` | B 99043, 99045 | geschrieben wird nur, wenn gelesen `32` kam |
| 8 | Pipe `0x86` abbrechen, dann zurücksetzen | `WinUsb_AbortPipe`, dann `WinUsb_ResetPipe` | A 644–647, B 99047–99050 (URB-Funktionen `0x0002` und `0x001E`) | Abbrechen wirkt nur auf dem Rechner; Zurücksetzen ist auf dem Bus ein Standardbefehl (`CLEAR_FEATURE`), Vermutung |
| 9 | Datenstrom | `0x81` lesen, `0x86` lesen, `0x02` Stille schreiben | A ab 648 | Varianten siehe unten. `0x83` (MIDI in, B 99070–99074) liest das Programm nicht. |

**Welches Handle:** Laut Doku zu `WinUsb_ControlTransfer` geht ein Befehl an einen Endpunkt über das Handle der Schnittstelle, zu der der Endpunkt gehört: für `wIndex 0x0086` das Handle von Schnittstelle 1 (`WinUsb_GetAssociatedInterface`), für `wIndex 0x0002` das Handle aus `WinUsb_Initialize` (Schnittstelle 0). Für `GET_CUR` mit `wIndex 0` ist nichts dokumentiert; das Programm nimmt Schnittstelle 0. Die Auswertung prüft, ob `wIndex` unverändert auf dem Bus ankommt.

**Anderer Gerätezustand bei `'V'`:** Der Originaltreiber sendet `'V'` ohne gesetzte Konfiguration (in A vor `SET_CONFIGURATION 1`, in B nach `SET_CONFIGURATION 0`). Unter WinUSB ist Konfiguration 1 mit Setting 0 schon gesetzt. Die Bytes sind dieselben, der Zustand des Geräts ist ein anderer. Antwortet das Gerät nicht mit `31 01 04`, bricht das Programm ab.

**Die Lücke bei `SET_INTERFACE`:** Beide Schnittstellen haben Endpunkte nur in Setting 1. Der Originaltreiber wählt die Settings beim `SELECT_CONFIGURATION` mit aus; USBPcap zeigt davon nur `SET_CONFIGURATION 1` (Paket 622, 8 Byte Setup, keine Angaben zu den Schnittstellen). Vermutung: Windows schickt dabei selbst ein `SET_INTERFACE` auf den Bus, das USBPcap nicht sieht. WinUSB wählt beim Öffnen Setting 0; um an die Endpunkte zu kommen, muss unser Programm `SET_INTERFACE` ausdrücklich senden. Das ist ein Standardbefehl aus der USB-Norm, kein Herstellerbefehl, aber er steht so nicht im Mitschnitt. Deshalb braucht er nach CLAUDE.md ein eigenes Okay.

Nicht gesendet werden: das zweite `'V'` mit `wLength 5` (vermutlich nur eine Wiederholung), Deskriptor-Abfragen (die erledigt Windows), `SET_CONFIGURATION` (erledigt WinUSB beim Binden).

### Varianten

Jede Variante läuft 10 Sekunden und wird einzeln gestartet. Vor jeder Variante startet der Mensch einen Mitschnitt.

| Variante | Was das Programm tut | Was es zeigen soll |
|---|---|---|
| **0 – nur lesen** | Schritte 1–8, dann nur `0x81` und `0x86` lesen, nichts auf `0x02` | Antwortet das Gerät unter WinUSB wie beim Originaltreiber? Erwartet: Rückmeldung `2C`/`2D` wie in Mitschnitt B. |
| **1 – ganze Millisekunden** | wie 0, dazu auf `0x02` pro Millisekunde ein Auftrag mit 576 Byte (8 × 72) über `WinUsb_WriteIsochPipeAsap` | Wie zerlegt WinUSB einen Auftrag? Nach Teil 1 erwartet: bis zu 156 Byte pro Paket (`wMaxPacketSize`), nicht 72. Die Doku verlangt außerdem beim Streamen ein Vielfaches von 156 × 8 = 1248 Byte; 576 Byte erfüllen das nicht, WinUSB lehnt den Auftrag also eventuell ab. Unabhängig davon sind 576 Byte 48 Frames pro Millisekunde, das Gerät verbraucht bei 44,1 kHz aber nur etwa 44,1: Sein Puffer läuft dauerhaft über. Bei Stille vermutlich harmlos, siehe Freigaben. |
| **2 – ein Auftrag pro Mikroframe** | wie 0, dazu auf `0x02` pro Mikroframe ein eigener Auftrag mit 60 oder 72 Byte, angehängt mit `ContinueStream`. Die Längen folgen Byte 0 der Rückmeldung: bei 44 Frames viermal 72 und viermal 60 Byte, bei 45 Frames fünfmal 72 und dreimal 60. | Die eigentliche Frage: Landen 60 und 72 Byte als einzelne Pakete in **aufeinanderfolgenden Mikroframes**, und hält der Strom 10 Sekunden? |

**Erwartung zu Variante 2 (Vermutung, gestützt auf die Doku):** Laut `WinUsb_WriteIsochPipeAsap` legt WinUSB einen angehängten Auftrag auf den ersten *Frame* nach dem letzten wartenden Auftrag. Geplant wird also in ganzen Millisekunden, nicht in Mikroframes. Dann belegt jeder Auftrag mit 60 oder 72 Byte eine ganze Millisekunde: Es kämen etwa 1000 statt 8000 Pakete pro Sekunde, mit sieben leeren Mikroframes dazwischen. Oder WinUSB lehnt Aufträge ab, die kein Vielfaches von 1248 Byte sind (Teil 1, Punkt 2). Beides wäre „Nein“. Der Versuch ist trotzdem sinnvoll, weil die Doku das Verhalten bei kürzeren Aufträgen nicht ausdrücklich beschreibt.

Falls WinUSB doch pro Mikroframe plant: Das Programm muss nicht alle 125 µs aufwachen. Es legt viele Aufträge im Voraus in die Warteschlange (etwa 64 Stück = 8 ms) und füllt nach, sobald einer fertig ist. Die 8000 Aufrufe pro Sekunde sind dann eine Frage des Durchsatzes.

### Was gemessen wird

- **Mitschnitt** mit USBPcap in Wireshark (Mensch, als Administrator), eine Datei pro Variante, lokal in `original/mitschnitte/`.
- **Auswertung** mit [`tools/mitschnitt-auswerten.ps1`](../../tools/mitschnitt-auswerten.ps1): `-Section Control` (genau die Befehle aus der Tabelle?), `-Section OutLengths` (Paketlängen auf `0x02`), `-Section Feedback` (Rückmeldung, Fenster lückenlos?). Für die Mikroframe-Frage zählt zusätzlich die Zahl der Pakete pro Auftrag und der Startframe jedes Auftrags im USBPcap-Kopf. Grenzen des Skripts: `-Section Control` zeigt nur Hersteller- und Klassenbefehle, also weder `SET_INTERFACE` noch das Zurücksetzen der Pipe (ob USBPcap ein `SELECT_INTERFACE` überhaupt aufzeichnet, ist offen; dafür den Mitschnitt in Wireshark ansehen). Ohne Deskriptoren im Mitschnitt findet das Skript die Geräteadresse nicht: dann `-Address` angeben oder beim Mitschnitt die Deskriptoren einfügen lassen. Ins Repo kommt nur diese gefilterte Textausgabe nach `messungen/`, nicht die `.pcapng`.
- **Protokoll des Programms** (lokal): Zahl der Aufträge, fehlgeschlagene Aufträge mit Fehlercode, erstes Fehlschlagen von `ContinueStream`, Rückmeldewerte.
- **Hören** (Mensch): Bei Stille darf nichts zu hören sein. Knacken oder Rauschen am Ausgang heißt: Das Gerät bekommt Pakete, mit denen es nichts anfangen kann. Kopfhörer leise stellen.

### Bewertung

| Ergebnis | Bedingung |
|---|---|
| **Ja** | Variante 2: Im Mitschnitt stehen 60- und 72-Byte-Pakete im Verhältnis wie in Mitschnitt B, kein Auftrag schlägt fehl, Rückmeldung bleibt bei `2C`/`2D`, kein Geräusch. |
| **Ja, mit Umweg** | Variante 2 klappt, aber nur unter Bedingungen, die ein Treiber nicht garantieren kann (z. B. Strom reißt unter Last ab, braucht sehr tiefe Warteschlange). Wird im Ergebnis genau beschrieben. |
| **Nein** | WinUSB lehnt kurze Aufträge ab, füllt sie auf oder fasst sie zusammen (Paketlängen ≠ 60/72), **oder die Pakete haben zwar 60/72 Byte, kommen aber nur eines pro Millisekunde bzw. mit leeren Mikroframes dazwischen**, oder der Strom hält keine 10 Sekunden. Dann folgt nach ADR 0004 der nächste Kandidat (libusb-win32); ein ADR-Vorschlag dazu wird erst nach Zustimmung des Menschen umgesetzt. |

### Abbruch

Das Programm hört sofort auf und sendet nichts mehr, wenn eine Antwort nicht dem Mitschnitt entspricht (Schritte 1, 3, 6, 7) oder ein Steuerbefehl fehlschlägt. Der Mensch bricht ab (Strg+C, notfalls USB-Kabel ziehen), wenn etwas zu hören ist, das nicht Stille ist. Nach einem Abbruch: Gerät aus- und wieder einschalten, Rückweg wie unten.

### Umbinden auf WinUSB (macht der Mensch)

*Umbinden* heißt: Windows lädt für das Gerät einen anderen Treiber. Dazu ist kein Download nötig; Windows bringt WinUSB mit (`C:\Windows\INF\winusb.inf`, Eintrag „WinUsb Device“, Geräteschnittstelle `{F72FE0D4-CBCB-407d-8814-9ED673D0DD6B}`).

1. **Vorher notieren**, welches Treiberpaket jetzt gilt:
   ```powershell
   pnputil /enum-drivers | Select-String -Context 1,5 'akaieie'
   ```
   Der Befehl findet drei Pakete (USB, Audio, MIDI). Für den Rückweg zählt das mit Originalname `akaieieu.inf` (Klasse „USB-Controller“); sein „Veröffentlichter Name“ (`oemNN.inf`, die Nummer hängt vom Rechner ab) ist der Rückweg. Für die Notlösung zusätzlich den Ordner des vollständigen Pakets notieren:
   ```powershell
   Get-ChildItem "$env:windir\System32\DriverStore\FileRepository" -Directory -Filter 'akaieieu.inf_*'
   ```
2. Optional, ohne Änderung: den Dialog aus Schritt 4 einmal öffnen und prüfen, ob „WinUsb Device“ in der Liste steht; dann abbrechen.
3. Optional: Wiederherstellungspunkt anlegen (Systemsteuerung → System → Computerschutz).
4. Geräte-Manager → „Akai EIE Pro USB 2.9.64“ → Rechtsklick „Treiber aktualisieren“ → „Auf dem Computer nach Treibern suchen“ → „Aus einer Liste verfügbarer Treiber auswählen“ → Haken bei „Kompatible Hardware anzeigen“ entfernen → Hersteller „WinUsb Device“, Modell „WinUsb Device“ → Warnung bestätigen. Steht „WinUsb Device“ nicht in der Liste (Vermutung: der Dialog zeigt nur Treiber der jetzigen Geräteklasse „USB-Controller“, WinUSB gehört zur Klasse „USB-Geräte“): „Datenträger…“ → `C:\Windows\INF\winusb.inf`.
5. Prüfen (ohne Adminrechte):
   ```powershell
   Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -match 'VID_09E8|AKAI_EIE' } | Format-Table Status, Class, FriendlyName, InstanceId
   ```
   Erwartet (Vermutung): ein Gerät „WinUsb Device“ in der Klasse `USBDevice`. Die beiden Untergeräte, die der Originaltreiber selbst anlegt (`…MI_00…` für MIDI und `MEDIA\AKAI_EIE_AUDIOADAPTER\…` für Audio), fehlen in dieser Liste; ohne `-PresentOnly` stünden sie mit Status `Unknown` da. Erscheint etwas anderes, nicht weitermachen.

Solange WinUSB gebunden ist, funktioniert das EIE Pro nicht als Soundkarte.

### Rückweg zum Originaltreiber (macht der Mensch)

1. Programm beenden.
2. Geräte-Manager → „WinUsb Device“ → „Treiber aktualisieren“ → „Aus einer Liste verfügbarer Treiber auswählen“ → „Akai EIE Pro USB 2.9.64“.
3. Falls er dort nicht steht: „Gerät deinstallieren“ – **ohne** Haken bei „Treibersoftware löschen“ –, dann USB-Kabel ab und wieder an. Windows wählt das Paket mit der genauen Hardware-ID (`USB\VID_09E8&PID_0010`), also wieder den Originaltreiber.
4. Notlösung, falls beides nicht greift (als Administrator, Ordner aus Schritt 1 oben; `<Kennung>` hängt vom Rechner ab). Die Kopie in `C:\Windows\INF` reicht dafür nicht, weil dort die `.sys`- und `.cat`-Dateien fehlen:
   ```powershell
   pnputil /add-driver "$env:windir\System32\DriverStore\FileRepository\akaieieu.inf_amd64_<Kennung>\akaieieu.inf" /install
   ```
5. Prüfen mit demselben `Get-PnpDevice`-Befehl wie oben: „Akai EIE Pro USB 2.9.64“, „Akai EIE Pro MIDI 2.9.64“ und „Akai EIE Pro Audio - WDM 2.9.64“ (`MEDIA\AKAI_EIE_AUDIOADAPTER\…`) wieder da. Danach in der Systemsteuerung (`mmsys.cpl`) „Testen“: Der Testton muss klingen wie vorher.

### Was der Mensch freigeben muss

1. **Umbinden** auf WinUSB nach dem Ablauf oben, mit beschriebenem Rückweg.
2. **`SET_INTERFACE`** auf Setting 1 für beide Schnittstellen (Standardbefehl, im Mitschnitt nicht sichtbar).
3. **Variante 1** mit möglicherweise zu großen Paketen (bis 156 Byte Stille) und zu viel Audio für den Puffer des Geräts (48 statt etwa 44,1 Frames pro Millisekunde). Kann entfallen; dann stützt sich „Nein“ zu dieser Variante nur auf Teil 1.
4. **Werkzeug:** C# mit dem vorhandenen .NET SDK, keine Installation.

### Reihenfolge

1. Testprogramm schreiben, mit Test des Längenplans, eigener Pull Request mit Review (Gerät noch beim Originaltreiber).
2. Mensch: Rückweg notieren, umbinden, prüfen.
3. Variante 0, dann 2, dann (wenn freigegeben) 1 – jeweils mit Mitschnitt.
4. Mensch: zurück zum Originaltreiber, prüfen.
5. Auswerten, Ergebnis in diesem Dokument, gefilterte Ausgabe in `messungen/`, Eintrag im Changelog.
