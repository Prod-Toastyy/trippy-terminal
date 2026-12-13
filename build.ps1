param(
    [string]$OutPath = "$PSScriptRoot\dist\trippy-terminal.exe"
)

$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "Could not find .NET Framework C# compiler at $csc"
}

$outDir = Split-Path $OutPath -Parent
if ($outDir -and -not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
}

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/out:$OutPath",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll"
)

# Auto-embed every shader and statusline asset into the single .exe
Get-ChildItem "$PSScriptRoot\assets\shaders\*.hlsl" | Sort-Object Name | ForEach-Object {
    $argsList += "/resource:$($_.FullName),$($_.Name)"
}
Get-ChildItem "$PSScriptRoot\assets\statuslines\*.js" | Sort-Object Name | ForEach-Object {
    $argsList += "/resource:$($_.FullName),$($_.Name)"
}

$argsList += @(
    "$PSScriptRoot\src\JsonHelper.cs",
    "$PSScriptRoot\src\ThemeManager.cs",
    "$PSScriptRoot\src\MainForm.cs",
    "$PSScriptRoot\src\Program.cs"
)

Write-Host "Building $OutPath..." -ForegroundColor Cyan
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$sizeKb = [Math]::Round((Get-Item $OutPath).Length / 1KB, 1)
Write-Host "Built $OutPath ($sizeKb KB)" -ForegroundColor Green
