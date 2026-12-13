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
    "/r:System.Web.Extensions.dll",
    "/resource:$PSScriptRoot\assets\shaders\crt-chromatic.hlsl,crt-chromatic.hlsl",
    "/resource:$PSScriptRoot\assets\shaders\winter-campfire.hlsl,winter-campfire.hlsl",
    "/resource:$PSScriptRoot\assets\shaders\pixel-snow.hlsl,pixel-snow.hlsl",
    "/resource:$PSScriptRoot\assets\statuslines\agy-tokyo-trippy.js,agy-tokyo-trippy.js",
    "/resource:$PSScriptRoot\assets\statuslines\agy-winter-campfire.js,agy-winter-campfire.js",
    "/resource:$PSScriptRoot\assets\statuslines\tokyo-trippy-statusline.js,tokyo-trippy-statusline.js",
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
