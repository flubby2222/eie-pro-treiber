# CLAUDE.md – Arbeitsregeln für den EIE-Pro-Treiber

Hier steht nur, was sich nicht aus dem Code ablesen lässt. Die Hintergründe stehen in [docs/entscheidungen/](docs/entscheidungen/), die Begriffe im [Glossar](docs/glossar.md). Abgespeckte Fassung der Arbeitsweise von Silver & Ash.

## Ziel

Das USB-Audiointerface **Akai EIE Pro** (VID `09E8`, PID `0010`, herstellerspezifisches Protokoll von Ploytec) unter Windows 10 und 11 wieder nutzbar machen: Audio über ASIO, MIDI. Stand der Messungen: [docs/](docs/).

## Rollen

- **Der Mensch** ist Auftraggeber. Er gibt die Richtung vor, beurteilt alles Hörbare (Knackser, Aussetzer, Latenz-Gefühl), schließt das Gerät an und **merged alle Pull Requests selbst**. Er will den **professionellen Umgang mit KI** und das Thema Treiber lernen: Fachbegriffe beim ersten Auftreten kurz erklären (und ins Glossar), Git-Befehle mitzeigen.
- **Die Leitung** (Claude, Hauptsitzung) plant, schreibt Issues, misst, vergibt Aufgaben und prüft Ergebnisse.
- **Arbeits-Sitzungen** setzen je ein Issue um. **Reviewer** und **Tester** prüfen als frische Sitzungen. Rollen: [.claude/agents/](.claude/agents/).

## Arbeitsablauf

1. **Ein Issue = ein Branch = ein kleiner Pull Request.** Branch-Namen: `feat/…`, `fix/…`, `docs/…`, `chore/…`, `messung/…`. Commits nach Conventional Commits.
2. **Jedes Issue nennt Abnahmekriterien.**
3. **Pull-Request-Text auf Deutsch:** *Was*, *Warum*, *Wie testen*, *Bitte genauer ansehen*, dazu `Closes #<nr>`.
4. **Sichtbare Änderungen** stehen im `CHANGELOG.md` unter *Unveröffentlicht*.
5. **Merge macht der Mensch,** nach grüner CI (sobald es sie gibt) und Review ohne offene Befunde. Claude merged nie. Releases (Tags) löst nur der Mensch aus.
6. **Tests nie verbiegen** (nicht löschen, abschwächen, überspringen). Ist ein Test selbst falsch: im PR begründen. **Gegenprobe belegen:** Der PR zeigt, dass ein neuer Test rot wird, wenn man die geprüfte Stelle kaputt macht.
7. **Notbremse:** nach etwa drei gescheiterten Versuchen am selben Fehler aufhören und fragen.

Mehrere dieser Regeln erzwingen Hooks in [.claude/hooks/](.claude/hooks/). Blockiert ein Hook, die Ursache beheben – nicht den Hook umgehen.

## Reverse Engineering (verbindlich)

- **Messen vor Raten:** Jede Aussage über das Geräteprotokoll verweist auf eine Messung in `messungen/`, eine Fundstelle im Originaltreiber (Datei + Adresse) oder eine Stelle bei Ozzy (Datei im Ozzy-Repository). Angaben aus Ozzy tragen die Markierung „laut Ozzy“, bis ein eigener Mitschnitt sie bestätigt; erst dann baut Code darauf auf ([ADR 0003](docs/entscheidungen/0003-ozzy-als-protokollquelle.md)). Vermutungen sind als solche markiert.
- **Fremder Code im Repo – nur mit passender Lizenz:**
  - **Dekompilat nie.** Originaltreiber, Installer und Ghidra-Projekte liegen nur lokal in `original/` (von Git ausgeschlossen). Erkenntnisse in eigenen Worten in `docs/protokoll.md`. Zweck ist allein Interoperabilität ([ADR 0001](docs/entscheidungen/0001-projektgrundlagen.md)).
  - **Ozzy (MIT) erlaubt,** mit Ozzys Lizenzhinweis in der Datei und einem Eintrag in `THIRD_PARTY.md` (entsteht mit der ersten Übernahme). Auch übernommener Ozzy-Code braucht vorher den bestätigenden Mitschnitt.
  - **GPL-2.0-Code (z. B. eie-pro-linux) nie**, nur Fakten mit Quellenangabe.
- **Vertrauliche Herstellerunterlagen** (z. B. Service-Manuals mit Vertraulichkeitsvermerk) bleiben lokal in `original/`. Ins Repo kommen Fakten daraus nur, wenn sie auch anders belegt sind (Mitschnitt, Foto der Platine, öffentliches Datenblatt).
- **Mitschnitte filtern:** Ins Repo kommen nur kurze, auf das EIE Pro gefilterte Ausschnitte mit Beschreibung; rohe `.pcap`-Dateien bleiben lokal (können andere Geräte am selben Bus enthalten).
- **Gerät schonen:** Nichts an Firmware oder Gerätespeicher schreiben und keine unbekannten Steuerbefehle senden ohne ausdrückliches Okay des Menschen. Neue Befehle an das Gerät erst, wenn sie im Mitschnitt des Originaltreibers genau so vorkommen.
- **Keine Downloads und Installationen ohne Rückfrage** (Treiber, Werkzeuge, Pakete, SDKs).

## Architektur (verbindlich)

Festgelegt in [ADR 0002](docs/entscheidungen/0002-user-mode-statt-kernel.md):

- **User-Mode statt Kernel:** Gerät an WinUSB gebunden, eigener ASIO-Treiber als DLL. Ein Kernel-Treiber nur nach Rückfrage beim Menschen.
- **`Protocol`**: reine Logik (Pakete bauen und zerlegen, Sample-Formate, Steuerbefehle) – **ohne Zugriff auf USB oder Windows-APIs**, vollständig testbar.
- **`Transport`**: spricht über WinUSB mit dem Gerät. Keine Protokoll-Regeln.
- **`Asio`** (und später MIDI): Schnittstelle zu den Programmen. Keine Protokoll-Regeln.
- **Tests mit echten Mitschnitten:** `Protocol` wird gegen aufgezeichnete Pakete aus `messungen/` getestet – unser Code muss genau die Bytes erzeugen bzw. verstehen, die der Originaltreiber gesendet hat. Fehlerzweige bekommen eigene Tests.
- **Logs nur lokal.**

## Die Leitung unterbricht den Menschen nur, wenn

- ein neues Werkzeug, Paket oder SDK nötig wird,
- das Gerät angeschlossen, umgesteckt oder angehört werden muss,
- eine Entscheidung einem ADR widerspricht,
- derselbe Fehler dreimal scheitert,
- ein Pull Request auf den Merge wartet.

## Wiederkehrendes wird Werkzeug

Vor dem Bau eines Hilfsskripts (messen, filtern, umwandeln) in `tools/` und in der Gelerntes-Notiz der Rolle nachsehen. Wird ein Skript zum zweiten Mal gebraucht, kommt es mit Parametern statt fester Pfade nach `tools/` und wird in der Gelerntes-Notiz genannt.

## Nach der Aufgabe

- **Gelerntes:** Jede Sitzung liest vor der Aufgabe die Notiz ihrer Rolle in `D:\Obsidian\Gamedev\Projekte\EIE Pro\Gelerntes\` und ergänzt sie am Ende um höchstens fünf Zeilen (was Zeit gekostet hat, was es nächstes Mal einfacher macht). Regeln: `Gelerntes (EIE Pro).md` im selben Ordner. Die Notizen heißen `Gelerntes – EIE Pro <Rolle>.md`.
- **Neues Konzept:** Notiz im Vault `D:\Obsidian\Gamedev\Konzepte\` (Frontmatter `autor: claude`, auf Deutsch, mit Links zum Code). Nie in `.obsidian/` schreiben.
- **Ende eines Meilensteins:** Retro in `D:\Obsidian\Gamedev\Retros\` mit freiem Abschnitt „Meine Sicht“ für den Menschen.

## Sprachen

- **Code, Bezeichner und Code-Kommentare auf Englisch.**
- **Alles andere auf Deutsch:** Issues, Pull Requests, Doku, Commit-Beschreibungen.

## Umgebung

- Windows 10, Windows PowerShell 5.1 (kein `pwsh`). Git for Windows, GitHub CLI.
- Mess-Werkzeuge: Wireshark mit `tshark.exe` in `D:\Program Files\Wireshark\` (nicht im `PATH`, voll angeben), USBPcap für Mitschnitte.
- Das Repository wird öffentlich: **keine privaten Pfade, Benutzernamen oder E-Mail-Adressen** in Dateien (ein Hook prüft das beim Commit). Commit-E-Mail ist die noreply-Adresse und wird nie geändert.
