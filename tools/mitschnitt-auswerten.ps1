<#
.SYNOPSIS
    Summarises a USBPcap capture of the EIE Pro: control requests, isochronous
    OUT packet lengths on 0x02 and feedback values on 0x81.

.DESCRIPTION
    Read-only. Uses tshark to read a local .pcapng file and prints a text
    summary that contains only traffic of the given device address. Raw
    captures stay local; only this filtered summary may go into the repo.

.PARAMETER Path
    Path to the .pcapng file.

.PARAMETER Address
    USB device address of the EIE Pro in this capture. If omitted, the script
    looks for a device descriptor with VID 0x09E8 and takes its address.

.PARAMETER TShark
    Path to tshark.exe. Default: tshark from PATH.

.PARAMETER Section
    Which parts to print: Control, OutLengths, Feedback or All (default).

.EXAMPLE
    .\tools\mitschnitt-auswerten.ps1 -Path .\original\mitschnitte\a.pcapng -TShark 'C:\Program Files\Wireshark\tshark.exe'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Path,
    [int] $Address = 0,
    [string] $TShark = 'tshark',
    [ValidateSet('Control', 'OutLengths', 'Feedback', 'All')] [string] $Section = 'All'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Path)) { throw "Capture not found: $Path" }

function Invoke-TShark {
    param([string] $Filter, [string[]] $Fields)
    $fieldArgs = foreach ($f in $Fields) { '-e'; $f }
    & $TShark -r $Path -Y $Filter -T fields -E 'separator=|' @fieldArgs
    if ($LASTEXITCODE -ne 0) { throw "tshark failed for filter: $Filter" }
}

if ($Address -eq 0) {
    $found = Invoke-TShark -Filter 'usb.idVendor == 0x09e8' -Fields 'usb.device_address' |
        Select-Object -Unique
    if (@($found).Count -ne 1) { throw "Could not determine a single EIE Pro address (found: $found). Pass -Address." }
    $Address = [int]$found
}
"Capture: $(Split-Path -Leaf $Path)"
"Device address: $Address"
$dev = "usb.device_address == $Address"

if ($Section -in 'Control', 'All') {
    ''
    '== Control requests (non-standard: vendor and class) =='
    'frame|time_s|bmRequestType|bRequest|wValue|wIndex|wLength|data_out|data_in'
    $rows = Invoke-TShark -Filter "$dev && usb.transfer_type == 2" -Fields @(
        'frame.number', 'frame.time_relative', 'usb.irp_info.direction', 'usb.bmRequestType',
        'usb.setup.bRequest', 'usb.setup.wValue', 'usb.setup.wIndex', 'usb.setup.wLength',
        'usb.data_fragment', 'usb.control.Response')
    $pending = $null
    foreach ($r in $rows) {
        $c = $r -split '\|'
        if ($c[2] -eq '0x00') {
            if ($pending) { $pending }
            $type = [Convert]::ToInt32($c[3], 16)
            # bits 6..5: 0 = standard, 1 = class, 2 = vendor
            if ((($type -shr 5) -band 3) -eq 0) {
                $pending = $null
                continue
            }
            $inv = [Globalization.CultureInfo]::InvariantCulture
            $time = [double]::Parse($c[1], $inv).ToString('0.000', $inv)
            $pending = ('{0}|{1}|{2}|0x{3:X2}|{4}|0x{5:X4}|{6}|{7}|' -f $c[0], $time, $c[3], [int]$c[4], $c[5], [int]$c[6], $c[7], $c[8])
        } elseif ($pending) {
            $pending + $c[9]
            $pending = $null
        }
    }
    if ($pending) { $pending }
}

if ($Section -in 'OutLengths', 'All') {
    ''
    '== Isochronous OUT 0x02: packet lengths from the USBPcap header =='
    # The per-packet descriptors are not exposed as tshark fields for OUT
    # submissions, so they are read from the raw USBPcap header:
    # 27-byte base header, then startFrame, numberOfPackets, errorCount
    # (4 bytes each), then per packet offset, length, status (4 bytes each).
    # (tshark's usb.iso.data would also give per-packet data, but it drops
    # zero-length packets; the header lengths are exact.)
    # The JSON output is streamed line by line: large captures do not fit
    # into memory as a whole. The hex string follows the "frame_raw" line.
    $lengths = New-Object System.Collections.Generic.List[int]
    $perTransfer = @{}
    $transfers = 0
    $nextIsRaw = $false
    & $TShark -r $Path -Y "$dev && usb.endpoint_address == 0x02 && usb.irp_info.direction == 0" -T json -x -j 'frame' | ForEach-Object {
        if ($nextIsRaw) {
            $nextIsRaw = $false
            $hex = $_.Trim().Trim('",')
            $transfers++
            $u32 = { param($o) [Convert]::ToUInt32(($hex.Substring($o * 2 + 6, 2) + $hex.Substring($o * 2 + 4, 2) + $hex.Substring($o * 2 + 2, 2) + $hex.Substring($o * 2, 2)), 16) }
            $n = & $u32 31
            # Sanity check: headerLen (u16 LE at offset 0) must match the
            # layout assumed above, otherwise the lengths would be garbage.
            $headerLen = [Convert]::ToUInt16($hex.Substring(2, 2) + $hex.Substring(0, 2), 16)
            if ($headerLen -ne 39 + 12 * $n) {
                throw "Unexpected USBPcap header in transfer ${transfers}: headerLen $headerLen, $n packets"
            }
            $perTransfer[$n] = 1 + [int]$perTransfer[$n]
            for ($i = 0; $i -lt $n; $i++) { $lengths.Add([int](& $u32 (39 + 12 * $i + 4))) }
        } elseif ($_ -match '"frame_raw":\s*\[\s*$') {
            $nextIsRaw = $true
        }
    }
    if ($LASTEXITCODE -ne 0) { throw 'tshark failed while reading raw frames' }
    # Zero transfers usually means the JSON layout of this tshark version
    # differs ("frame_raw" not found), not that there was no playback.
    if ($transfers -eq 0) { throw "No OUT transfers on 0x02 found (or the tshark JSON layout is unexpected)." }
    "Transfers: $transfers"
    'Packets per transfer (count):'
    $perTransfer.GetEnumerator() | Sort-Object Name | ForEach-Object { "  $($_.Name): $($_.Value)" }
    'Packet length in bytes (count):'
    $lengths | Group-Object | Sort-Object { [int]$_.Name } | ForEach-Object { "  $($_.Name): $($_.Count)" }
    'Last 80 packet lengths in capture order:'
    '  ' + (($lengths | Select-Object -Last 80) -join ' ')
}

if ($Section -in 'Feedback', 'All') {
    ''
    '== Isochronous IN 0x81: feedback packets (hex, count) =='
    $fb = Invoke-TShark -Filter "$dev && usb.endpoint_address == 0x81 && usb.irp_info.direction == 1" -Fields 'frame.number', 'usb.iso.data'
    $skipped = 0
    $packets = @(foreach ($r in $fb) {
        $c = $r -split '\|'
        foreach ($d in ($c[1] -split ',')) {
            if ($d.Length -eq 6) { [pscustomobject]@{ Frame = $c[0]; Data = $d } }
            elseif ($d) { $skipped++ }
        }
    })
    # The window check below compares neighbours across skipped packets.
    if ($skipped -gt 0) { "  (skipped $skipped packets that are not exactly 3 bytes long)" }
    $packets | Group-Object Data | Sort-Object Count -Descending | ForEach-Object { "  $($_.Name): $($_.Count)" }

    # Sliding-window check: if each packet holds the last three milliseconds
    # with byte 0 the newest, then byte 1 must equal the previous byte 0 and
    # byte 2 the previous byte 1. List every pair that breaks this.
    ''
    '== Isochronous IN 0x81: sliding-window check (byte n = previous byte n-1) =='
    $breaks = 0
    # Count once: @(...) in the loop condition copies the array on every pass.
    $count = $packets.Count
    for ($i = 1; $i -lt $count; $i++) {
        $p = $packets[$i - 1].Data; $q = $packets[$i].Data
        if ($q.Substring(2, 4) -ne $p.Substring(0, 4)) {
            $breaks++
            "  frame $($packets[$i].Frame): $p -> $q"
        }
    }
    "Packets: $count, breaks: $breaks"
}
