# Glossar

Begriffe des Projekts, kurz erklärt. Neue Begriffe kommen beim ersten Auftreten hierher.

| Begriff | Bedeutung |
|---|---|
| **ASIO** | *Audio Stream Input/Output*, Schnittstelle von Steinberg zwischen Musikprogramm und Audiointerface. Kurze Wege, geringe Latenz. Ein ASIO-Treiber ist eine DLL, die das Programm lädt. |
| **ASIO-Puffer** | Block von Samples, den das Programm pro Durchgang liefert oder abholt. Kleiner Puffer = geringe Latenz, aber mehr Risiko für Aussetzer. |
| **Class compliant** | Gerät folgt einer USB-Standardklasse (z. B. USB Audio Class 1/2) und läuft mit dem Treiber des Betriebssystems. Das EIE Pro ist es **nicht**. |
| **Deskriptor** | Selbstbeschreibung eines USB-Geräts: Hersteller, Produkt, Klasse, Schnittstellen, Endpunkte. Wird beim Einstecken abgefragt. |
| **Dekompilieren** | Aus Maschinencode wieder lesbaren (Pseudo-)Code machen, z. B. mit Ghidra. |
| **Endpunkt** | Ein Kanal eines USB-Geräts mit Richtung (IN = zum Rechner, OUT = zum Gerät) und Übertragungsart. |
| **Isochrone Übertragung** | USB-Übertragungsart mit fester Bandbreite in festem Takt, ohne Wiederholung bei Fehlern. Üblich für Audio. |
| **Bulk-Übertragung** | USB-Übertragungsart ohne festen Takt, mit Wiederholung bei Fehlern. Manche Audiogeräte (auch von Ploytec) nutzen sie statt isochron. |
| **Kernel-Mode / User-Mode** | Kernel: Teil von Windows mit vollen Rechten, Fehler bringen das System zum Absturz, Treiber brauchen eine Signatur. User: normale Programme, abgeschottet. |
| **Mitschnitt** | Aufzeichnung des USB-Verkehrs, z. B. mit USBPcap und Wireshark, als `.pcap`-Datei. |
| **PID / VID** | *Product ID* / *Vendor ID*, die Kennung eines USB-Geräts. EIE Pro: VID `09E8`, PID `0010`. |
| **Ploytec** | Firma, die den Originaltreiber und vermutlich die USB-Technik des EIE Pro entwickelt hat. |
| **WDM** | *Windows Driver Model*, hier: der Weg, über den Windows selbst (System-Klänge, Browser) Audio ausgibt. |
| **WinUSB** | Von Microsoft mitgelieferter, signierter USB-Treiber, über den Programme im User-Mode direkt mit einem Gerät sprechen. |
