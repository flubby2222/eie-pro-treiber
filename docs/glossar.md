# Glossar

Begriffe des Projekts, kurz erklärt. Neue Begriffe kommen beim ersten Auftreten hierher.

| Begriff | Bedeutung |
|---|---|
| **Alternate Setting** | Alternative Einstellung einer USB-Schnittstelle. Oft hat Setting 0 keine Endpunkte (Gerät ruht) und Setting 1 die Datenkanäle; der Treiber schaltet mit dem Standardbefehl `SET_INTERFACE` um. |
| **ASIO** | *Audio Stream Input/Output*, Schnittstelle von Steinberg zwischen Musikprogramm und Audiointerface. Kurze Wege, geringe Latenz. Ein ASIO-Treiber ist eine DLL, die das Programm lädt. |
| **ASIO-Puffer** | Block von Samples, den das Programm pro Durchgang liefert oder abholt. Kleiner Puffer = geringe Latenz, aber mehr Risiko für Aussetzer. |
| **Asynchron (USB-Audio)** | Das Gerät läuft mit eigenem Takt und meldet dem Rechner über eine Rückmeldung (*Feedback*), wie viele Samples es braucht. Gegenstück: der Rechner gibt den Takt vor. |
| **Attestation-Signatur** | Signatur eines Treibers über Microsofts Hardware Dev Center: Microsoft prüft automatisch und signiert. Braucht ein kostenpflichtiges EV-Zertifikat und ein Partner-Konto. |
| **Class compliant** | Gerät folgt einer USB-Standardklasse (z. B. USB Audio Class 1/2) und läuft mit dem Treiber des Betriebssystems. Das EIE Pro ist es **nicht**. |
| **Cross-Signing** | Altes Verfahren, bei dem Hersteller Treiber mit eigenem Zertifikat signierten, ohne Prüfung durch Microsoft. Windows 11 ab 24H2 entzieht solchen Treibern seit 2026 das Vertrauen (ADR 0004). |
| **Deskriptor** | Selbstbeschreibung eines USB-Geräts: Hersteller, Produkt, Klasse, Schnittstellen, Endpunkte. Wird beim Einstecken abgefragt. |
| **Dekompilieren** | Aus Maschinencode wieder lesbaren (Pseudo-)Code machen, z. B. mit Ghidra. |
| **Endpunkt** | Ein Kanal eines USB-Geräts mit Richtung (IN = zum Rechner, OUT = zum Gerät) und Übertragungsart. |
| **Filtertreiber** | Treiber, der sich zwischen andere Treiber schiebt und deren Verkehr mitliest oder umleitet, z. B. UsbDk im ganzen USB-Stapel. |
| **Frame (Audio)** | Ein Abtastzeitpunkt über alle Kanäle: beim EIE Pro 4 Kanäle × 3 Byte = 12 Byte. 48 kHz heißt 48 000 Frames pro Sekunde. Nicht zu verwechseln mit dem USB-Frame. |
| **Frame (USB) / Mikroframe** | Zeittakt des USB-Busses. Ein Frame dauert 1 ms; bei High-Speed ist er in 8 Mikroframes zu je 125 µs geteilt. Isochrone Pakete gehen pro Frame oder Mikroframe. |
| **Isochrone Übertragung** | USB-Übertragungsart mit fester Bandbreite in festem Takt, ohne Wiederholung bei Fehlern. Üblich für Audio. |
| **Bulk-Übertragung** | USB-Übertragungsart ohne festen Takt, mit Wiederholung bei Fehlern. Manche Audiogeräte (auch von Ploytec) nutzen sie statt isochron. |
| **Kernel-Mode / User-Mode** | Kernel: Teil von Windows mit vollen Rechten, Fehler bringen das System zum Absturz, Treiber brauchen eine Signatur. User: normale Programme, abgeschottet. |
| **Mitschnitt** | Aufzeichnung des USB-Verkehrs, z. B. mit USBPcap und Wireshark, als `.pcap`-Datei. |
| **PID / VID** | *Product ID* / *Vendor ID*, die Kennung eines USB-Geräts. EIE Pro: VID `09E8`, PID `0010`. |
| **Ploytec** | Firma, die den Originaltreiber und vermutlich die USB-Technik des EIE Pro entwickelt hat. |
| **Overlapped (überlappte Ein-/Ausgabe)** | Ein Auftrag an Windows kehrt sofort zurück und läuft im Hintergrund weiter; ein Ereignis meldet, wann er fertig ist. So kann ein Programm viele USB-Aufträge gleichzeitig in der Warteschlange halten. |
| **P/Invoke** | *Platform Invoke*: C#-Code ruft eine Funktion aus einer normalen Windows-DLL (z. B. `winusb.dll`) direkt auf. |
| **Umbinden** | Windows für ein Gerät einen anderen Treiber zuweisen (z. B. WinUSB statt Originaltreiber), etwa im Geräte-Manager über „Treiber aktualisieren“. Rückgängig auf demselben Weg. |
| **URB** | *USB Request Block*: ein Auftrag, den ein Treiber an den USB-Stapel von Windows gibt (z. B. 40 isochrone Pakete auf einmal). USBPcap zeichnet URBs auf, nicht die Bits auf der Leitung. |
| **WDM** | *Windows Driver Model*, hier: der Weg, über den Windows selbst (System-Klänge, Browser) Audio ausgibt. |
| **WinUSB** | Von Microsoft mitgelieferter, signierter USB-Treiber, über den Programme im User-Mode direkt mit einem Gerät sprechen. |
| **xUnit** | Testwerkzeug für C#. Ein Test ist eine Methode, die prüft, ob Code für bekannte Eingaben genau das erwartete Ergebnis liefert (`dotnet test`). |
