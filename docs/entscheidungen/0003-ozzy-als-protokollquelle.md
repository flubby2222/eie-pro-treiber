# 0003 – Ozzy als Protokollquelle

- **Status:** angenommen
- **Datum:** 2026-12-03
- **Ergänzt:** [0001](0001-projektgrundlagen.md) (Vorgehen), [0002](0002-user-mode-statt-kernel.md) (offenes Risiko)

## Kontext

Laut [ADR 0001](0001-projektgrundlagen.md) wollten wir das Protokoll selbst herausfinden: mitschneiden und den Originaltreiber gezielt dekompilieren. Die Recherche ([docs/vorarbeit.md](../vorarbeit.md)) hat ergeben, dass das offene Projekt **Ozzy** (MIT-Lizenz) das EIE Pro schon unterstützt und seinen Aufbau beschreibt. Unter macOS ist es am Gerät getestet. Ozzys Windows-Treiber passt nicht zu unserem Ziel: Kernel, nur Windows 11, Secure Boot aus, kein ASIO.

Ozzys WinUSB-Testprogramm meldet außerdem, dass das EIE Pro über WinUSB **nicht** läuft, weil WinUSB bei isochronen Schreibvorgängen keine Länge pro Paket annehme. Das stellt [ADR 0002](0002-user-mode-statt-kernel.md) in Frage.

## Entscheidung

Der Mensch hat am 2026-12-03 entschieden: **eigener Treiber nach ADR 0002, auf Basis der Erkenntnisse aus Ozzy.**

1. **Ozzy ist die erste Protokollquelle.** Wir dekompilieren den Originaltreiber nur noch für Lücken, die weder Ozzy noch ein Mitschnitt schließt.
2. **Bestätigen statt glauben:** Jede Angabe aus Ozzy wird am eigenen Gerät per Mitschnitt des Originaltreibers bestätigt, bevor Code darauf aufbaut. Bis dahin ist sie in `docs/protokoll.md` als „laut Ozzy“ markiert.
3. **Code aus Ozzy** darf übernommen werden, weil MIT mit unserer GPL-3.0 verträglich ist – dann aber mit dem Lizenzhinweis von Ozzy in der Datei und in `THIRD_PARTY.md`. Code aus GPL-2.0-Projekten (eie-pro-linux) wird nicht übernommen, nur Fakten.
4. **Erster Versuch vor allem anderen Code:** Kann WinUSB isochrone OUT-Pakete mit wechselnder Länge senden, so wie das EIE Pro sie braucht? Der Versuch ist ein eigenes Issue. Fällt er negativ aus, schlägt die Leitung in einem neuen ADR einen anderen signierten User-Mode-Weg vor (Kandidat: libusbK, der isochrone Pakete mit eigener Länge kennt) – das ist ein neues Werkzeug und braucht das Okay des Menschen.
5. **Anerkennung:** README nennt Ozzy als Grundlage. Was wir herausfinden und Ozzy fehlt (etwa ein Windows-Weg ohne Kernel), bieten wir dem Projekt an.

## Konsequenzen

- Der größte Teil des Reverse Engineering entfällt; der Zeitplan verkürzt sich deutlich.
- Wir hängen von der Richtigkeit fremder Notizen ab. Deshalb Regel 2: nichts ohne eigenen Mitschnitt.
- Das Risiko verschiebt sich vom Protokoll zum **Transport**: Ob der User-Mode-Weg über WinUSB trägt, entscheidet der erste Versuch.
- Ozzy und dieses Projekt können sich gegenseitig nutzen; Abstimmung mit dem Ozzy-Autor ist erwünscht, läuft aber nur über den Menschen (öffentliche Beiträge und Nachrichten nur mit seinem Okay).
