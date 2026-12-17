$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

Add-Type @"
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class TestWin32 {
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

    public const uint INPUT_KEYBOARD = 1;
    public const uint KEYEVENTF_KEYUP = 0x0002;
    public const ushort VK_LWIN = 0x5B;
    public const ushort VK_D = 0x44;

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public InputUnion U; }
    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    public struct HARDWAREINPUT { public uint uMsg; public ushort wParamL; public ushort wParamH; }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    public static void SendKey(ushort vk, bool up) {
        var inp = new INPUT[1];
        inp[0].type = INPUT_KEYBOARD;
        inp[0].U.ki.wVk = vk;
        inp[0].U.ki.dwFlags = up ? KEYEVENTF_KEYUP : 0;
        SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
    }

    public static void PressWinD() {
        SendKey(VK_LWIN, false);
        System.Threading.Thread.Sleep(50);
        SendKey(VK_D, false);
        System.Threading.Thread.Sleep(50);
        SendKey(VK_D, true);
        System.Threading.Thread.Sleep(50);
        SendKey(VK_LWIN, true);
    }

    public static string GetForegroundInfo() {
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return "NONE";
        var sb = new StringBuilder(256);
        GetClassName(fg, sb, 256);
        uint pid;
        GetWindowThreadProcessId(fg, out pid);
        string pname = "?";
        try { pname = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; } catch {}
        return pname + " (" + sb.ToString() + ")";
    }
}
"@

$exe = "D:\04_Tools\PrimaryDesktopOnly\PrimaryDesktopOnly.exe"

# Ensure PrimaryDesktopOnly is running fresh
$logFile = Join-Path $env:TEMP "pdo_test.log"
Remove-Item $logFile -Force -ErrorAction SilentlyContinue
Get-Process -Name "PrimaryDesktopOnly" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
$appProc = Start-Process -FilePath $exe -ArgumentList "--log", $logFile -PassThru
Start-Sleep -Milliseconds 800

if ($appProc.HasExited) {
    throw "PrimaryDesktopOnly.exe exited unexpectedly!"
}

$screens = [System.Windows.Forms.Screen]::AllScreens
$primary = $screens | Where-Object { $_.Primary } | Select-Object -First 1
$secondary = $screens | Where-Object { -not $_.Primary } | Select-Object -First 1
if (-not $secondary) {
    throw "No secondary monitor detected!"
}

# Create 3 test windows on a separate UI thread so they pump messages normally
$rs = [runspacefactory]::CreateRunspace()
$rs.ApartmentState = "STA"
$rs.ThreadOptions = "ReuseThread"
$rs.Open()

$ps = [powershell]::Create()
$ps.Runspace = $rs
$handles = [hashtable]::Synchronized(@{ Ready = $false; Stop = $false })
$ps.AddScript({
    param($h, $pBounds, $sBounds)
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing

    $f1 = New-Object System.Windows.Forms.Form
    $f1.Text = "TEST_PRIMARY_NORMAL"
    $f1.StartPosition = "Manual"
    $f1.Location = New-Object System.Drawing.Point(($pBounds.X + 120), ($pBounds.Y + 120))
    $f1.Size = New-Object System.Drawing.Size(420, 260)
    $f1.Show()

    $f2 = New-Object System.Windows.Forms.Form
    $f2.Text = "TEST_PRIMARY_MAX"
    $f2.StartPosition = "Manual"
    $f2.Location = New-Object System.Drawing.Point(($pBounds.X + 180), ($pBounds.Y + 180))
    $f2.Size = New-Object System.Drawing.Size(420, 260)
    $f2.WindowState = "Maximized"
    $f2.Show()

    $f3 = New-Object System.Windows.Forms.Form
    $f3.Text = "TEST_SECONDARY_KEEP"
    $f3.StartPosition = "Manual"
    $f3.Location = New-Object System.Drawing.Point(($sBounds.X + 150), ($sBounds.Y + 150))
    $f3.Size = New-Object System.Drawing.Size(420, 260)
    $f3.Show()

    $h.H1 = $f1.Handle
    $h.H2 = $f2.Handle
    $h.H3 = $f3.Handle
    $h.Ready = $true

    while (-not $h.Stop) {
        [System.Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 15
    }

    $f1.Close(); $f2.Close(); $f3.Close()
}).AddArgument($handles).AddArgument($primary.Bounds).AddArgument($secondary.Bounds) | Out-Null

$async = $ps.BeginInvoke()

$sw = [System.Diagnostics.Stopwatch]::StartNew()
while (-not $handles.Ready -and $sw.ElapsedMilliseconds -lt 5000) {
    Start-Sleep -Milliseconds 50
}
if (-not $handles.Ready) { throw "Test forms failed to initialize" }
Start-Sleep -Milliseconds 400

$results = New-Object System.Collections.Generic.List[string]
$failed = $false

function Assert-True($name, $cond, $detail) {
    if ($cond) {
        $script:results.Add("[PASS] $name ($detail)")
    } else {
        $script:results.Add("[FAIL] $name ($detail)")
        $script:failed = $true
    }
}

try {
    $h1 = [IntPtr]$handles.H1
    $h2 = [IntPtr]$handles.H2
    $h3 = [IntPtr]$handles.H3

    Assert-True "Initial H1 (Primary Normal) visible & not iconic" (-not [TestWin32]::IsIconic($h1)) "Iconic=$([TestWin32]::IsIconic($h1))"
    Assert-True "Initial H2 (Primary Max) maximized" ([TestWin32]::IsZoomed($h2)) "Zoomed=$([TestWin32]::IsZoomed($h2))"
    Assert-True "Initial H3 (Secondary) visible & not iconic" (-not [TestWin32]::IsIconic($h3)) "Iconic=$([TestWin32]::IsIconic($h3))"

    # Snapshot secondary real windows before Win+D
    $listBefore = & $exe --list | Out-String
    Write-Host "=== BEFORE Win+D ==="
    Write-Host $listBefore

    # Trigger 1st Win+D
    [TestWin32]::PressWinD()
    Start-Sleep -Milliseconds 600

    $fgAfter1 = [TestWin32]::GetForegroundInfo()
    Assert-True "After 1st Win+D: Primary Normal minimized" ([TestWin32]::IsIconic($h1)) "Iconic=$([TestWin32]::IsIconic($h1))"
    Assert-True "After 1st Win+D: Primary Max minimized" ([TestWin32]::IsIconic($h2)) "Iconic=$([TestWin32]::IsIconic($h2))"
    Assert-True "After 1st Win+D: Secondary KEPT intact" (-not [TestWin32]::IsIconic($h3)) "Iconic=$([TestWin32]::IsIconic($h3))"
    Assert-True "After 1st Win+D: Start Menu did NOT pop up" ($fgAfter1 -notmatch "StartMenuExperienceHost|SearchHost") "Foreground=$fgAfter1"

    # Trigger 2nd Win+D (Restore)
    [TestWin32]::PressWinD()
    Start-Sleep -Milliseconds 700

    $fgAfter2 = [TestWin32]::GetForegroundInfo()
    Assert-True "After 2nd Win+D: Primary Normal restored" (-not [TestWin32]::IsIconic($h1) -and -not [TestWin32]::IsZoomed($h1)) "Iconic=$([TestWin32]::IsIconic($h1)), Zoomed=$([TestWin32]::IsZoomed($h1))"
    Assert-True "After 2nd Win+D: Primary Max restored AS MAXIMIZED" (-not [TestWin32]::IsIconic($h2) -and [TestWin32]::IsZoomed($h2)) "Iconic=$([TestWin32]::IsIconic($h2)), Zoomed=$([TestWin32]::IsZoomed($h2))"
    Assert-True "After 2nd Win+D: Secondary STILL intact" (-not [TestWin32]::IsIconic($h3)) "Iconic=$([TestWin32]::IsIconic($h3))"
    Assert-True "After 2nd Win+D: Start Menu did NOT pop up" ($fgAfter2 -notmatch "StartMenuExperienceHost|SearchHost") "Foreground=$fgAfter2"
}
finally {
    $handles.Stop = $true
    Start-Sleep -Milliseconds 300
    try { $ps.EndInvoke($async) } catch {}
    $ps.Dispose()
    $rs.Close()
    $rs.Dispose()
}

Write-Host "=== ASSERTION SUMMARY ==="
foreach ($r in $results) { Write-Host $r }
Write-Host "=== DIAG LOG ==="
if (Test-Path $logFile) { Get-Content $logFile }

if ($failed) {
    exit 1
}
Write-Host "ALL TESTS PASSED!" -ForegroundColor Green
