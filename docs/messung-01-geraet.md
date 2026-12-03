# Messung 01 – Gerät und installierter Treiber

Datum: 2026-12-03 · Rechner: Windows 10 (19045) · Quelle: `Get-PnpDevice`, `Get-PnpDeviceProperty`, `pnputil /enum-drivers`

## USB-Gerät

| Feld | Wert |
|---|---|
| Vendor ID | `0x09E8` (Akai Professional) |
| Product ID | `0x0010` |
| bcdDevice | `0x0200` (REV_0200) |
| Produktname (vom Gerät) | `EIE pro` |
| Seriennummer | keine |
| Geräteklasse | `0xFF` / Sub `0x00` / Prot `0x00` – **herstellerspezifisch** |

**Folgerung:** Das EIE Pro ist **nicht** class compliant. Der Windows-eigene Treiber `usbaudio2.sys` greift nicht; das Audio-Protokoll muss verstanden und nachgebaut werden.

## Installierter Treiber (Version 2.9.64.0 vom 2014-05-21, signiert von Ploytec GmbH)

| Dienst | Datei | INF (Original) | Aufgabe |
|---|---|---|---|
| `AKAI_EIE_PRO_USB` | `akaieieu.sys` | `akaieieu.inf` | USB-Bustreiber für das ganze Gerät |
| `AKAI_EIE_WDM` | `akaieiea.sys` | `akaieiea.inf` | Audio-Adapter (WDM, Endpunkte „Lautsprecher“/„Eingang“) |
| `AKAI_EIE_PRO_MIDI` | `akaieiem.sys` | `akaieiem.inf` | MIDI über Schnittstelle `MI_00` |

Der Treiber stammt von **Ploytec** (usb-audio.de), einem Zulieferer, dessen USB-Audio-Technik auch in Geräten anderer Hersteller steckt. Öffentliche Vorarbeit zu Ploytec-Geräten könnte das Protokoll-Verständnis abkürzen – zu recherchieren.

## Offen

- Vollständiger Konfigurations-Deskriptor (Interfaces, Endpunkte, Transfer-Arten, Paketgrößen) – braucht ein Werkzeug wie USBView (Windows SDK) oder USBTreeView.
- ASIO-Teil des alten Treibers (DLL) noch nicht lokalisiert.
