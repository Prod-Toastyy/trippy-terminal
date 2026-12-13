param(
    [string]$OutDir = "$PSScriptRoot\dist"
)

$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "Could not find .NET Framework C# compiler at $csc"
}

if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
}

$appExe = Join-Path $OutDir "trippy-terminal.exe"
$setupExe = Join-Path $OutDir "trippy-terminal-setup.exe"

$icoPath = "$PSScriptRoot\assets\trippy-terminal.ico"

# 1. Build standalone trippy-terminal.exe (with all shaders, statuslines & Win32 .ico embedded)
$appArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/win32icon:$icoPath",
    "/out:$appExe",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll",
    "/r:System.IO.Compression.FileSystem.dll"
)

Get-ChildItem "$PSScriptRoot\assets\shaders\*.hlsl" | Sort-Object Name | ForEach-Object {
    $appArgs += "/resource:$($_.FullName),$($_.Name)"
}
Get-ChildItem "$PSScriptRoot\assets\statuslines\*.js" | Sort-Object Name | ForEach-Object {
    $appArgs += "/resource:$($_.FullName),$($_.Name)"
}
Get-ChildItem "$PSScriptRoot\assets\vscode\*" | Sort-Object Name | ForEach-Object {
    $appArgs += "/resource:$($_.FullName),$($_.Name)"
}

$appArgs += @(
    "$PSScriptRoot\src\AssemblyInfo.cs",
    "$PSScriptRoot\src\UiTheme.cs",
    "$PSScriptRoot\src\JsonHelper.cs",
    "$PSScriptRoot\src\ThemeManager.cs",
    "$PSScriptRoot\src\AutoUpdater.cs",
    "$PSScriptRoot\src\AiCliDialog.cs",
    "$PSScriptRoot\src\StatusBarDialog.cs",
    "$PSScriptRoot\src\ThemeStudioDialog.cs",
    "$PSScriptRoot\src\CommunityBrowserDialog.cs",
    "$PSScriptRoot\src\CustomizeDialog.cs",
    "$PSScriptRoot\src\MainForm.cs",
    "$PSScriptRoot\src\Program.cs"
)

Write-Host "Building $appExe..." -ForegroundColor Cyan
& $csc @appArgs
if ($LASTEXITCODE -ne 0) {
    throw "App build failed with exit code $LASTEXITCODE"
}
$appKb = [Math]::Round((Get-Item $appExe).Length / 1KB, 1)
Write-Host "Built $appExe ($appKb KB)" -ForegroundColor Green

# 2. Build standalone GUI installer trippy-terminal-setup.exe (embeds trippy-terminal.exe & Win32 .ico!)
$setupArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/win32icon:$icoPath",
    "/out:$setupExe",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.IO.Compression.FileSystem.dll",
    "/resource:$appExe,trippy-terminal.exe",
    "$PSScriptRoot\src\AssemblyInfo.cs",
    "$PSScriptRoot\src\UiTheme.cs",
    "$PSScriptRoot\src\SetupForm.cs"
)

Write-Host "Building $setupExe..." -ForegroundColor Cyan
& $csc @setupArgs
if ($LASTEXITCODE -ne 0) {
    throw "Installer build failed with exit code $LASTEXITCODE"
}
$setupKb = [Math]::Round((Get-Item $setupExe).Length / 1KB, 1)
Write-Host "Built $setupExe ($setupKb KB)" -ForegroundColor Green
