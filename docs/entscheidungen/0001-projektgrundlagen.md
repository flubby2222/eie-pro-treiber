# 0001 – Projektgrundlagen

- **Status:** angenommen
- **Datum:** 2026-12-03

## Kontext

Das Akai EIE Pro ist ein USB-Audiointerface mit MIDI. Der letzte offizielle Treiber (Version 2.9.64 vom 2014-05-21, entwickelt von Ploytec GmbH) läuft unter Windows 11 nicht und unter Windows 10 nur teilweise und fehlerhaft. Die Messung vom 2026-12-03 ([Messung 01](../messung-01-geraet.md)) zeigt: Das Gerät meldet die USB-Klasse `0xFF` (herstellerspezifisch). Der Windows-eigene Audio-Treiber kann es deshalb nicht ansprechen.

Das Projekt dient zugleich dem Lernen: Der Mensch will Treiber-Grundlagen und den professionellen Umgang mit KI-Sitzungen lernen. Die Arbeitsweise ist eine abgespeckte Fassung des Projekts Silver & Ash.

## Entscheidung

1. **Ziel:** Das EIE Pro unter Windows 10 und 11 mit eigenem, quelloffenem Code betreiben: zuerst Audio-Wiedergabe, dann Aufnahme, dann MIDI.
2. **Weg:** Erst messen (Deskriptoren, USB-Mitschnitte des alten Treibers unter Windows 10), dann gezielt den Originaltreiber analysieren, dann neu schreiben. Vorarbeit anderer zu Ploytec-Geräten wird gesucht und genutzt, sofern ihre Lizenz es erlaubt.
3. **Rechtsrahmen:** Die Analyse dient allein der Interoperabilität (Art. 6 Richtlinie 2009/24/EG, § 69e UrhG). Daraus folgt:
   - Originaltreiber, Installer und Analyse-Projekte werden nicht veröffentlicht; sie liegen nur lokal in `original/`.
   - Dekompilierter Code wird nicht übernommen. Erkenntnisse werden in eigenen Worten beschrieben, der neue Code wird nach dieser Beschreibung geschrieben.
   - Gewonnene Informationen werden nur für dieses Ziel genutzt.
4. **Öffentliches Repository** auf GitHub, damit andere Besitzer des Geräts profitieren. Lizenz wird vor dem ersten Code festgelegt.
5. **Der Mensch merged.** Kein Auto-Merge, solange selten mehr als ein Pull Request offen ist.

## Konsequenzen

- Ohne angeschlossenes Gerät und lauffähigen Originaltreiber unter Windows 10 gibt es keine neuen Messungen. Dieser Rechner ist deshalb vorerst der Messplatz.
- Der Weg über eigene Beschreibungen ist langsamer als Abschreiben, hält das Repository aber rechtlich sauber.
- Das Projekt hat keinen Kontakt zu Akai Professional, inMusic oder Ploytec und nutzt deren Namen nur zur Beschreibung des Geräts.
