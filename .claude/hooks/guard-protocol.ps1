# PostToolUse hook for Edit and Write.
# The Protocol layer holds pure logic and must not talk to USB or Windows
# (architecture rule in CLAUDE.md, ADR 0002). It is tested with captures only.
# Exit code 2 sends the message back to Claude so it fixes the file.
# Adapted from guard-core.ps1 of Silver & Ash. Keep this file ASCII-only.

[Console]::InputEncoding = New-Object System.Text.UTF8Encoding $false
$data = [Console]::In.ReadToEnd() | ConvertFrom-Json

$path = [string]$data.tool_input.file_path
if (-not $path) { exit 0 }
$normalized = $path -replace '\\', '/'

if ($normalized -notmatch '(?i)/src/[^/]*Protocol[^/]*/.+\.(c|cc|cpp|cxx|h|hpp|cs|csproj|vcxproj)$') { exit 0 }
if (-not (Test-Path -LiteralPath $path)) { exit 0 }

$patterns = @(
    '#\s*include\s*[<"](windows|winusb|winusbio|setupapi|usbioctl|usbiodef|winioctl|cfgmgr32|mmsystem|initguid)\.h',
    '\bWinUsb_\w+',
    '\bCreateFile[AW]?\s*\(',
    '\bDeviceIoControl\s*\(',
    '\[(DllImport|LibraryImport)\b',
    'winusb\.lib|setupapi\.lib',
    'Include="LibUsbDotNet|Include="Nefarius'
)
$hits = Select-String -LiteralPath $path -Pattern $patterns -AllMatches
if ($hits) {
    $lines = ($hits | ForEach-Object { "  line $($_.LineNumber): $($_.Line.Trim())" }) -join "`n"
    [Console]::Error.WriteLine("Architecture rule broken: $path is in the Protocol layer and uses USB or Windows APIs.`n$lines`nProtocol holds pure logic and is tested with captures. Move the device access to Transport.")
    exit 2
}

exit 0
