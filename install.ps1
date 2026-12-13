param(
    [string]$Repo = "Prod-Toastyy/trippy-terminal",
    [string]$LocalExe = ""
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

$installDir = Join-Path $env:LOCALAPPDATA "Programs\trippy-terminal"
$exePath = Join-Path $installDir "trippy-terminal.exe"
New-Item -ItemType Directory -Force -Path $installDir | Out-Null

if ($LocalExe -and (Test-Path $LocalExe)) {
    Write-Host "[1/3] Installing from local build: $LocalExe" -ForegroundColor Cyan
    Copy-Item $LocalExe $exePath -Force
} else {
    Write-Host "[1/3] Downloading latest release from github.com/$Repo..." -ForegroundColor Cyan
    if (Get-Command gh -ErrorAction SilentlyContinue) {
        $tmpDir = Join-Path $env:TEMP "trippy-terminal-release"
        if (Test-Path $tmpDir) { Remove-Item $tmpDir -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null
        gh release download --repo $Repo --pattern "trippy-terminal.exe" --dir $tmpDir
        if ($LASTEXITCODE -ne 0) { throw "gh release download failed. Make sure you are signed in with 'gh auth login'." }
        Copy-Item (Join-Path $tmpDir "trippy-terminal.exe") $exePath -Force
        Remove-Item $tmpDir -Recurse -Force
    } else {
        # Works when repo is public
        $url = "https://github.com/$Repo/releases/latest/download/trippy-terminal.exe"
        Invoke-WebRequest -Uri $url -OutFile $exePath -UseBasicParsing
    }
}

Write-Host "[2/3] Adding to PATH and Start Menu..." -ForegroundColor Cyan
$userPath = [Environment]::GetEnvironmentVariable("Path", "User")
if (-not $userPath) { $userPath = "" }
if ($userPath -notlike "*$installDir*") {
    $newPath = if ($userPath) { "$userPath;$installDir" } else { $installDir }
    [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
    $env:Path += ";$installDir"
}

try {
    $startMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
    $shortcutPath = Join-Path $startMenuDir "Trippy Terminal.lnk"
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exePath
    $shortcut.WorkingDirectory = $installDir
    $shortcut.Description = "Trippy Terminal Theme Switcher"
    $shortcut.Save()
} catch {
    Write-Warning "Could not create Start Menu shortcut: $_"
}

Write-Host "[3/3] Adding 'trippy' command to PowerShell profile..." -ForegroundColor Cyan
$cliBlock = @'
# --- TRIPPY-TERMINAL-CLI START ---
function trippy {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$ArgsList)
    $exe = Join-Path $env:LOCALAPPDATA "Programs\trippy-terminal\trippy-terminal.exe"
    if (-not (Test-Path $exe)) {
        Write-Warning "trippy-terminal.exe not found at $exe"
        return
    }
    if (-not $ArgsList -or $ArgsList.Count -eq 0 -or $ArgsList[0] -eq "gui") {
        Start-Process $exe
        return
    }
    $cmd = $ArgsList[0].ToLowerInvariant()
    if ($cmd -in @("list", "-l", "--list", "status", "--status", "help", "-h", "--help", "bar", "--bar", "statusbar", "boxes", "--boxes", "textboxes", "shadow", "wavy", "--wavy", "crt", "--crt", "version", "-v", "--version", "update", "--update")) {
        $p = Start-Process -FilePath $exe -ArgumentList $ArgsList -NoNewWindow -Wait -PassThru
        return
    }
    $p = Start-Process -FilePath $exe -ArgumentList $ArgsList -NoNewWindow -Wait -PassThru
    if ($p.ExitCode -eq 0 -and (Test-Path $PROFILE)) {
        if ($cmd -in @("default", "--default", "reset")) {
            function global:prompt { "PS $($executionContext.SessionState.Path.CurrentLocation)$('>' * ($nestedPromptLevel + 1)) " }
        }
        . $PROFILE
    }
}
Set-Alias -Name trippy-theme -Value trippy -Scope Global -ErrorAction SilentlyContinue
# --- TRIPPY-TERMINAL-CLI END ---
'@

$docs = [Environment]::GetFolderPath("MyDocuments")
$profiles = @(
    (Join-Path $docs "WindowsPowerShell\Microsoft.PowerShell_profile.ps1")
)
$ps7Dir = Join-Path $docs "PowerShell"
if (Test-Path $ps7Dir) {
    $profiles += (Join-Path $ps7Dir "Microsoft.PowerShell_profile.ps1")
}

foreach ($prof in $profiles) {
    $pDir = Split-Path $prof -Parent
    if (-not (Test-Path $pDir)) { New-Item -ItemType Directory -Force -Path $pDir | Out-Null }
    $content = if (Test-Path $prof) { Get-Content $prof -Raw } else { "" }
    if ($content -match "(?s)# --- TRIPPY-TERMINAL-CLI START ---.*?# --- TRIPPY-TERMINAL-CLI END ---") {
        $content = [regex]::Replace($content, "(?s)# --- TRIPPY-TERMINAL-CLI START ---.*?# --- TRIPPY-TERMINAL-CLI END ---", $cliBlock)
    } else {
        $content = $content.TrimEnd("`r", "`n")
        if ($content.Length -gt 0) { $content += "`n`n" }
        $content += "$cliBlock`n"
    }
    [System.IO.File]::WriteAllText($prof, $content, $utf8NoBom)
}

Write-Host "`nInstalled Trippy Terminal!" -ForegroundColor Green
Write-Host "  GUI:      Search 'Trippy Terminal' in Start Menu, or run: trippy" -ForegroundColor Yellow
Write-Host "  Commands: trippy list | trippy aurora | trippy winter | trippy snow | trippy default" -ForegroundColor Yellow
