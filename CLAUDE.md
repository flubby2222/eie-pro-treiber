# CLAUDE.md – EIE Pro Treiber

## Ziel
Akai EIE Pro (USB-Audio + MIDI) unter Windows 10/11 lauffähig machen. Details im [README](README.md).

## Regeln
- **Messen vor Raten:** Jede Aussage über das Geräteprotokoll verweist auf eine Messung in `messungen/` oder eine Fundstelle im Originaltreiber (Datei + Adresse).
- **Kein fremder Code im Repo:** Originaltreiber liegen nur lokal in `original/` (gitignored). Dekompilat nie wörtlich übernehmen; Erkenntnisse in eigenen Worten in `docs/protokoll.md`.
- **User-Mode bevorzugen:** WinUSB + ASIO-DLL. Ein Kernel-Treiber nur nach Rückfrage beim Menschen.
- **Keine Downloads und Installationen ohne Rückfrage** (Treiber, Werkzeuge, Pakete). Nichts am Gerät schreiben (Firmware, EEPROM) ohne ausdrückliches Okay.
- **Sprache:** Code und Bezeichner auf Englisch, alles andere (Doku, Commits, Issues) auf Deutsch.
- Der Mensch lernt mit: Fachbegriffe beim ersten Auftreten kurz erklären, Git-Befehle mitzeigen.

## Umgebung
Windows 10, Windows PowerShell 5.1, Git for Windows, GitHub CLI.
