# PreToolUse hook for Bash and PowerShell.
# 1. Blocks commands whose effect cannot be undone (also in the 'git -C <dir> ...' form,
#    which the prefix-based deny rules in settings.json do not catch).
# 2. Before a commit or pull request: no original driver files, raw captures, PDFs
#    (service manuals) or private paths / e-mail addresses (the repository is public, see ADR 0001).
# 3. Claude never merges; the human does.
# Exit code 2 blocks the command and shows the message to Claude.
# Adapted from Silver & Ash. Keep this file ASCII-only.

[Console]::InputEncoding = New-Object System.Text.UTF8Encoding $false
$data = [Console]::In.ReadToEnd() | ConvertFrom-Json

function Block([string]$message) {
    [Console]::Error.WriteLine($message)
    exit 2
}

$command = [string]$data.tool_input.command
if (-not $command) { exit 0 }
if ($data.cwd -and (Test-Path -LiteralPath $data.cwd)) { Set-Location -LiteralPath $data.cwd }
if ($command -match '(?i)\bgit\s+-C\s+(?:"([^"]+)"|''([^'']+)''|(\S+))') {
    $dir = @($Matches[1], $Matches[2], $Matches[3]) | Where-Object { $_ } | Select-Object -First 1
    if (Test-Path -LiteralPath $dir) { Set-Location -LiteralPath $dir }
}

# Text inside heredocs, here-strings and quotes (commit messages, PR bodies) is not a command:
# blank it out first, so a description that mentions a blocked command is not blocked itself.
$bare = $command
$bare = [regex]::Replace($bare, '(?s)<<-?\s*[''"]?(\w+)[''"]?.*?\r?\n\s*\1\b', '')
$bare = [regex]::Replace($bare, '(?s)@''.*?''@|@".*?"@', '')
$bare = $bare -replace '"[^"]*"', '""' -replace "'[^']*'", "''"
$git = '(?i)\bgit\b[^|;&\r\n]*'

# --- 1. Irreversible commands -------------------------------------------------

if ($bare -match ($git + '\bpush\b[^|;&\r\n]*(--force|\s-f\b|\s\+\S)')) {
    Block 'Blocked: force push overwrites history on GitHub and cannot be undone. Push normally; if the branch diverged, merge main into it.'
}
if ($bare -match ($git + '\bpush\b[^|;&\r\n]*[\s:]main(\s|$)')) {
    Block 'Blocked: never push to main directly. Open a pull request.'
}
if ($bare -match ($git + '\breset\b[^|;&\r\n]*--hard')) {
    Block 'Blocked: git reset --hard deletes uncommitted work. Commit or stash first, or restore single files with: git restore <file>.'
}
if ($bare -match ($git + '\bclean\b[^|;&\r\n]*\s-[a-z]*f')) {
    Block 'Blocked: git clean -f deletes untracked files for good, including the local original/ folder. Delete the specific files you mean instead.'
}
if ($bare -match ($git + '\b(checkout\s+--|restore)\s+(--worktree\s+)?\.(\s|$)')) {
    Block 'Blocked: this throws away every uncommitted change in the folder. Restore single files by name instead.'
}
if ($bare -match '(?i)--no-verify\b') {
    Block 'Blocked: --no-verify skips checks. Fix what the check reports.'
}
if ($bare -match ($git + '\bconfig\b[^|;&\r\n]*user\.email')) {
    Block 'Blocked: the commit e-mail stays the noreply address. A different address in a public commit cannot be taken back.'
}
if ($bare -match '(?i)\bgh\s+(repo\s+delete|release\s+delete)\b') {
    Block 'Blocked: deleting the repository or a release is the human''s decision.'
}
if ($bare -match '(?i)\bgh\s+api\b[^|;&\r\n]*(-X|--method)[\s=]*DELETE') {
    Block 'Blocked: DELETE calls against the GitHub API are the human''s decision.'
}
if ($bare -match '(?i)\bgh\s+repo\s+edit\b[^|;&\r\n]*--visibility') {
    Block 'Blocked: changing the repository visibility is the human''s decision.'
}

# --- 2. Nothing foreign or private leaves this machine ------------------------

$forbiddenFile = '(?i)(^|/)(original|ghidra)/|\.(sys|cat|exe|msi|dll|pdb|pcap|pcapng|gpr|pdf)$|\.rep/'
$privatePath = '(?i)\b[a-z]:[\\/]+users[\\/]+[^\\/<\s"'']+'
$mailAddress = '(?i)\b[a-z0-9._%+-]+@[a-z0-9-]+(\.[a-z0-9-]+)*\.[a-z]{2,}\b'

function Test-Outgoing([string[]]$files, [string]$diff, [string]$what) {
    $bad = @($files | Where-Object { $_ -match $forbiddenFile })
    if ($bad.Count -gt 0) {
        Block ("Blocked: $what contains original driver files, binaries, raw captures or PDFs such as service manuals (ADR 0001, never published):`n  " + ($bad -join "`n  ") + "`nUnstage them (git restore --staged <file>) and keep them in original/ or messungen/ locally.")
    }
    $added = @($diff -split "`n" | Where-Object { $_ -match '^\+' -and $_ -notmatch '^\+\+\+ ' })
    $paths = @($added | Where-Object { $_ -match $privatePath })
    if ($paths.Count -gt 0) {
        Block ("Blocked: $what adds a private path (user folder) to a public repository:`n  " + (($paths | Select-Object -First 5) -join "`n  ") + "`nUse a relative path or a placeholder like <user>.")
    }
    $mails = @($added | Where-Object { $_ -match $mailAddress } | Where-Object {
        $m = [regex]::Matches($_, $mailAddress) | Where-Object { $_.Value -notmatch '(?i)noreply|example\.(com|org)' }
        @($m).Count -gt 0
    })
    if ($mails.Count -gt 0) {
        Block ("Blocked: $what adds an e-mail address to a public repository:`n  " + (($mails | Select-Object -First 5) -join "`n  ") + "`nRemove it; only noreply addresses are allowed.")
    }
}

if ($bare -match ($git + '\bcommit\b')) {
    $files = @(git diff --cached --name-only 2>$null)
    $diff = (git diff --cached 2>$null) -join "`n"
    if ($bare -match ($git + '\bcommit\b[^|;&\r\n]*(\s-[a-z]*a|--all)\b')) {
        $files += @(git diff HEAD --name-only 2>$null)
        $diff += "`n" + ((git diff HEAD 2>$null) -join "`n")
    }
    Test-Outgoing $files $diff 'this commit'
}

if ($bare -match '(?i)\bgh\s+pr\s+create\b' -or $bare -match ($git + '\bpush\b')) {
    $base = 'origin/main'
    git rev-parse --verify --quiet $base 2>$null | Out-Null
    if ($LASTEXITCODE -eq 0) {
        $files = @(git diff --name-only "$base...HEAD" 2>$null)
        $diff = (git diff "$base...HEAD" 2>$null) -join "`n"
        Test-Outgoing $files $diff 'this branch'
    }
}

if ($bare -match '(?i)\bgh\s+pr\s+create\b') {
    $files = @(git diff --name-only origin/main...HEAD 2>$null)
    $title = ''
    if ($command -match '(?i)--title[\s=]+["'']([^"'']+)') { $title = $Matches[1] }
    $invisibleKind = $title -match '^(refactor|test|chore|ci|docs|build|messung)(\(.+\))?:'
    $touchesCode = $files | Where-Object { $_ -match '^src/' }
    if ($touchesCode -and -not $invisibleKind -and ($files -notcontains 'CHANGELOG.md')) {
        Block 'Blocked: this branch changes src/ but not CHANGELOG.md. Add the visible change under "Unveroeffentlicht" (feat/fix), or use a refactor:/test:/chore: title if users cannot notice it.'
    }
}

# --- 3. Merging ---------------------------------------------------------------

if ($bare -match '(?i)\bgh\s+pr\s+merge\b') {
    Block 'Blocked: in this project the human merges every pull request (ADR 0001). Tell the human the PR is ready and why.'
}

exit 0
