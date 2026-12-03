# PreToolUse hook for Edit and Write.
# Blocks (exit code 2) edits that would weaken tests, change the local original
# driver files, or touch the Obsidian settings.
# Adapted from Silver & Ash. Keep this file ASCII-only: Windows PowerShell 5.1
# reads scripts without BOM as ANSI.

[Console]::InputEncoding = New-Object System.Text.UTF8Encoding $false
$data = [Console]::In.ReadToEnd() | ConvertFrom-Json

function Block([string]$message) {
    [Console]::Error.WriteLine($message)
    exit 2
}

$path = [string]$data.tool_input.file_path
if (-not $path) { exit 0 }
$normalized = $path -replace '\\', '/'

# The vault has no version history; its settings folder is never ours to change.
if ($normalized -match '(?i)/Obsidian/[^/]+/\.obsidian/') {
    Block "Blocked: $path belongs to the Obsidian settings (.obsidian). The vault has no version history. Write notes only, never settings."
}

# The original driver is evidence: analyse it, never change it.
if ($normalized -match '(?i)/eie-pro-treiber/original/') {
    Block "Blocked: $path is in original/. The original driver files stay unchanged; write findings in your own words to docs/protokoll.md."
}

# Tests must not be removed or skipped to get a green run.
if ($normalized -match '(?i)/tests?/.+\.(cs|c|cc|cpp|cxx|h|hpp)$') {
    if ($data.tool_name -eq 'Write') {
        $before = ''
        if (Test-Path -LiteralPath $path) { $before = [IO.File]::ReadAllText($path) }
        $after = [string]$data.tool_input.content
    }
    else {
        $before = [string]$data.tool_input.old_string
        $after = [string]$data.tool_input.new_string
    }

    # xUnit/NUnit/MSTest, GoogleTest, Catch2, doctest
    $testPattern = '\[(Fact|Theory|Test|TestCase|TestMethod)\b|\bTEST(_F|_P)?\s*\(|\bTEST_CASE\s*\('
    $testsBefore = [regex]::Matches($before, $testPattern).Count
    $testsAfter = [regex]::Matches($after, $testPattern).Count
    if ($testsAfter -lt $testsBefore) {
        Block "Blocked: this edit removes $($testsBefore - $testsAfter) test(s) from $path. Tests are never deleted to get green. If the test itself is wrong, stop and ask; the human decides."
    }

    $skipPattern = '\bSkip\s*=|\[Ignore\b|GTEST_SKIP|\bDISABLED_|\[!mayfail\]|\[\.\]'
    if ([regex]::Matches($after, $skipPattern).Count -gt [regex]::Matches($before, $skipPattern).Count) {
        Block "Blocked: this edit skips or disables a test in $path. Tests are never skipped to get green. Fix the code or ask."
    }
}

exit 0
