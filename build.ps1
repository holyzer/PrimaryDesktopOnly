$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$src = Join-Path $dir "PrimaryDesktopOnly.cs"
$manifest = Join-Path $dir "app.manifest"
$outExe = Join-Path $dir "PrimaryDesktopOnly.exe"

# Stop running instance before recompiling
Get-Process -Name "PrimaryDesktopOnly" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

& $csc /nologo /target:winexe /optimize+ /platform:x64 `
    /win32manifest:"$manifest" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /out:"$outExe" `
    "$src"

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $outExe" -ForegroundColor Green
Get-Item $outExe | Select-Object Name, Length, LastWriteTime
