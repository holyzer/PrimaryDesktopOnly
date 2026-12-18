using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PrimaryDesktopOnly
{
    internal enum TargetMonitorMode
    {
        Primary = 0,
        Cursor = 1,
        ActiveWindow = 2
    }

    internal static class NativeMethods
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const int WM_APP = 0x8000;
        public const int WM_TOGGLE_PRIMARY_DESKTOP = WM_APP + 101;
        public const int WM_REHOOK = WM_APP + 102;

        public const int VK_SHIFT = 0x10;
        public const int VK_CONTROL = 0x11;
        public const int VK_MENU = 0x12;
        public const int VK_D = 0x44;
        public const int VK_LWIN = 0x5B;
        public const int VK_RWIN = 0x5C;
        public const ushort VK_LCONTROL = 0xA2; // Reliable Win11 Start Menu mask key

        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;

        public const uint WS_CHILD = 0x40000000;
        public const uint WS_VISIBLE = 0x10000000;
        public const uint WS_DISABLED = 0x08000000;
        public const uint WS_CAPTION = 0x00C00000;

        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_APPWINDOW = 0x00040000;
        public const uint WS_EX_NOACTIVATE = 0x08000000;

        public const uint GW_OWNER = 4;
        public const uint MONITOR_DEFAULTTOPRIMARY = 1;
        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public const uint MONITORINFOF_PRIMARY = 1;

        public const int DWMWA_CLOAKED = 14;

        public const int SW_MINIMIZE = 6;
        public const int SW_SHOWMAXIMIZED = 3;
        public const int SW_RESTORE = 9;

        public const uint WPF_RESTORETOMAXIMIZED = 0x0002;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPLACEMENT
        {
            public int length;
            public int flags;
            public int showCmd;
            public POINT ptMinPosition;
            public POINT ptMaxPosition;
            public RECT rcNormalPosition;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern IntPtr GetWindowLong32(IntPtr hWnd, int nIndex);

        public static long GetWindowLongAuto(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8
                ? GetWindowLongPtr64(hWnd, nIndex).ToInt64()
                : GetWindowLong32(hWnd, nIndex).ToInt64();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AttachConsole(int dwProcessId);
    }

    internal static class DiagLog
    {
        public static string LogPath;
        private static readonly object Sync = new object();

        public static void Write(string fmt, params object[] args)
        {
            if (string.IsNullOrEmpty(LogPath)) return;
            try
            {
                string line = string.Format("[{0:HH:mm:ss.fff}] {1}", DateTime.Now, args.Length > 0 ? string.Format(fmt, args) : fmt);
                lock (Sync)
                {
                    File.AppendAllText(LogPath, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    internal static class AppConfig
    {
        private static string GetConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "PrimaryDesktopOnly", "config.ini");
        }

        public static TargetMonitorMode LoadMode()
        {
            try
            {
                string path = GetConfigPath();
                if (!File.Exists(path)) return TargetMonitorMode.Primary;
                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (line.StartsWith("Mode=", StringComparison.OrdinalIgnoreCase))
                    {
                        string val = line.Substring(5).Trim();
                        TargetMonitorMode parsed;
                        if (Enum.TryParse(val, true, out parsed))
                        {
                            return parsed;
                        }
                    }
                }
            }
            catch { }
            return TargetMonitorMode.Primary;
        }

        public static void SaveMode(TargetMonitorMode mode)
        {
            try
            {
                string path = GetConfigPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, "Mode=" + mode.ToString() + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }

    internal sealed class SavedWindowState
    {
        public IntPtr Hwnd;
        public bool WasMaximized;
    }

    internal sealed class MonitorToggleState
    {
        public readonly List<SavedWindowState> MinimizedBatch = new List<SavedWindowState>();
        public readonly HashSet<IntPtr> UnminimizableHwnds = new HashSet<IntPtr>();
        public IntPtr SavedForegroundHwnd = IntPtr.Zero;
    }

    internal sealed class WindowSnapshot
    {
        public IntPtr Hwnd;
        public IntPtr Monitor;
        public string ClassName;
        public string Title;
        public string ProcessName;
        public bool IsPrimary;
        public bool IsMaximized;
        public NativeMethods.RECT Rect;
    }

    internal sealed class PrimaryDesktopController
    {
        private static readonly HashSet<string> ExcludedClassNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "TrayNotifyWnd",
            "NotifyIconOverflowWindow",
            "TopLevelWindowForOverflowXamlIsland",
            "Windows.UI.Core.CoreWindow",
            "ForegroundStaging",
            "MultitaskingViewFrame",
            "TaskListThumbnailWnd",
            "Xaml_WindowedPopupClass",
            "DV2ControlHost",
            "EdgeUiInputTopWndClass",
            "NativeHWNDHost",
            "StatusBarWnd",
            "Shell_InputSwitchTopLevelWindow",
            "Shell_InputSwitchDismissOverlay",
            "Button"
        };

        private readonly Dictionary<IntPtr, MonitorToggleState> _monitorStates = new Dictionary<IntPtr, MonitorToggleState>();

        public TargetMonitorMode Mode { get; set; }

        public PrimaryDesktopController(TargetMonitorMode initialMode)
        {
            Mode = initialMode;
        }

        public void ClearCachedStates()
        {
            _monitorStates.Clear();
        }

        public List<WindowSnapshot> EnumerateEligibleWindows(bool includeProcessName = false)
        {
            var result = new List<WindowSnapshot>();

            NativeMethods.EnumWindows((hwnd, lParam) =>
            {
                string className;
                string title;
                NativeMethods.RECT rect;
                if (!IsEligibleAppWindow(hwnd, out className, out title, out rect))
                {
                    return true;
                }

                IntPtr hMon = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
                bool isPrimary = IsPrimaryMonitorHandle(hMon);
                string procName = includeProcessName ? GetProcessNameSafe(hwnd) : string.Empty;
                result.Add(new WindowSnapshot
                {
                    Hwnd = hwnd,
                    Monitor = hMon,
                    ClassName = className,
                    Title = title,
                    ProcessName = procName,
                    IsPrimary = isPrimary,
                    IsMaximized = NativeMethods.IsZoomed(hwnd),
                    Rect = rect
                });
                return true;
            }, IntPtr.Zero);

            return result;
        }

        private IntPtr ResolveTargetMonitor()
        {
            if (Mode == TargetMonitorMode.Cursor)
            {
                NativeMethods.POINT pt;
                if (NativeMethods.GetCursorPos(out pt))
                {
                    IntPtr hMon = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
                    if (hMon != IntPtr.Zero) return hMon;
                }
            }
            else if (Mode == TargetMonitorMode.ActiveWindow)
            {
                IntPtr fg = NativeMethods.GetForegroundWindow();
                if (fg != IntPtr.Zero && NativeMethods.IsWindow(fg))
                {
                    var clsSb = new StringBuilder(128);
                    NativeMethods.GetClassName(fg, clsSb, clsSb.Capacity);
                    string cls = clsSb.ToString();
                    if (!ExcludedClassNames.Contains(cls))
                    {
                        IntPtr hMon = NativeMethods.MonitorFromWindow(fg, NativeMethods.MONITOR_DEFAULTTONEAREST);
                        if (hMon != IntPtr.Zero) return hMon;
                    }
                }
            }

            // Default: primary monitor (origin 0,0 always maps to primary when MONITOR_DEFAULTTOPRIMARY is used)
            return NativeMethods.MonitorFromPoint(new NativeMethods.POINT { X = 0, Y = 0 }, NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        }

        private MonitorToggleState GetOrCreateState(IntPtr hMonitor)
        {
            MonitorToggleState state;
            if (!_monitorStates.TryGetValue(hMonitor, out state))
            {
                state = new MonitorToggleState();
                _monitorStates[hMonitor] = state;
            }
            return state;
        }

        public string ToggleTargetDesktop()
        {
            IntPtr targetMon = ResolveTargetMonitor();
            bool targetIsPrimary = IsPrimaryMonitorHandle(targetMon);
            MonitorToggleState state = GetOrCreateState(targetMon);

            var all = EnumerateEligibleWindows(false);
            var targetVisible = new List<WindowSnapshot>();
            foreach (var w in all)
            {
                if (w.Monitor == targetMon)
                {
                    targetVisible.Add(w);
                }
            }

            // Check if there are any new/minimizable windows on target monitor (excluding elevated UIPI windows that refused to minimize last time).
            bool hasMinimizable = false;
            foreach (var w in targetVisible)
            {
                if (!state.UnminimizableHwnds.Contains(w.Hwnd))
                {
                    hasMinimizable = true;
                    break;
                }
            }

            bool hasRestorableBatch = false;
            foreach (var item in state.MinimizedBatch)
            {
                if (NativeMethods.IsWindow(item.Hwnd) && NativeMethods.IsIconic(item.Hwnd))
                {
                    hasRestorableBatch = true;
                    break;
                }
            }

            if (hasMinimizable || !hasRestorableBatch)
            {
                if (targetVisible.Count == 0)
                {
                    state.MinimizedBatch.Clear();
                    state.UnminimizableHwnds.Clear();
                    state.SavedForegroundHwnd = IntPtr.Zero;
                    return "NOOP (target monitor already empty)";
                }

                // Minimize all visible eligible windows on the target monitor only.
                IntPtr fg = NativeMethods.GetForegroundWindow();
                state.SavedForegroundHwnd = IntPtr.Zero;
                state.MinimizedBatch.Clear();
                state.UnminimizableHwnds.Clear();

                foreach (var w in targetVisible)
                {
                    if (w.Hwnd == fg)
                    {
                        state.SavedForegroundHwnd = fg;
                    }
                    state.MinimizedBatch.Add(new SavedWindowState
                    {
                        Hwnd = w.Hwnd,
                        WasMaximized = w.IsMaximized
                    });
                }

                foreach (var w in targetVisible)
                {
                    NativeMethods.ShowWindowAsync(w.Hwnd, NativeMethods.SW_MINIMIZE);
                }

                // Track any windows that remained non-iconic (e.g. elevated windows blocked by UIPI) after a short async window.
                var attempted = new List<IntPtr>();
                foreach (var w in targetVisible) attempted.Add(w.Hwnd);
                MonitorToggleState capturedState = state;
                ScheduleAction(180, () =>
                {
                    foreach (var h in attempted)
                    {
                        if (NativeMethods.IsWindow(h) && NativeMethods.IsWindowVisible(h) && !NativeMethods.IsIconic(h))
                        {
                            capturedState.UnminimizableHwnds.Add(h);
                        }
                    }
                });

                // Only move focus to desktop if foreground window was on the target monitor.
                if (state.SavedForegroundHwnd != IntPtr.Zero)
                {
                    IntPtr progman = NativeMethods.FindWindow("Progman", null);
                    if (progman != IntPtr.Zero)
                    {
                        NativeMethods.SetForegroundWindow(progman);
                    }
                }

                return string.Format("MINIMIZED {0} window(s) on {1} monitor (mode={2})",
                    targetVisible.Count, targetIsPrimary ? "PRIMARY" : "SECONDARY", Mode);
            }
            else
            {
                // Target monitor has no new visible eligible windows: restore previously minimized batch in reverse Z-order.
                int restored = 0;
                IntPtr topToActivate = IntPtr.Zero;

                for (int i = state.MinimizedBatch.Count - 1; i >= 0; i--)
                {
                    var item = state.MinimizedBatch[i];
                    if (!NativeMethods.IsWindow(item.Hwnd) || !NativeMethods.IsIconic(item.Hwnd))
                    {
                        continue;
                    }

                    int cmd = NativeMethods.SW_RESTORE;
                    if (item.WasMaximized)
                    {
                        var wp = new NativeMethods.WINDOWPLACEMENT();
                        wp.length = Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT));
                        if (NativeMethods.GetWindowPlacement(item.Hwnd, ref wp) &&
                            (wp.flags & NativeMethods.WPF_RESTORETOMAXIMIZED) == 0)
                        {
                            cmd = NativeMethods.SW_SHOWMAXIMIZED;
                        }
                    }

                    NativeMethods.ShowWindowAsync(item.Hwnd, cmd);
                    restored++;
                    topToActivate = item.Hwnd;
                }

                if (restored > 0)
                {
                    IntPtr targetFg = (state.SavedForegroundHwnd != IntPtr.Zero && NativeMethods.IsWindow(state.SavedForegroundHwnd))
                        ? state.SavedForegroundHwnd
                        : topToActivate;

                    if (targetFg != IntPtr.Zero)
                    {
                        NativeMethods.SetForegroundWindow(targetFg);
                        IntPtr captureFg = targetFg;
                        ScheduleAction(90, () =>
                        {
                            if (NativeMethods.IsWindow(captureFg) && !NativeMethods.IsIconic(captureFg))
                            {
                                NativeMethods.SetForegroundWindow(captureFg);
                            }
                        });
                    }
                }

                state.MinimizedBatch.Clear();
                state.UnminimizableHwnds.Clear();
                state.SavedForegroundHwnd = IntPtr.Zero;
                return string.Format("RESTORED {0} window(s) on {1} monitor (mode={2})",
                    restored, targetIsPrimary ? "PRIMARY" : "SECONDARY", Mode);
            }
        }

        private static void ScheduleAction(int delayMs, Action action)
        {
            var timer = new System.Windows.Forms.Timer { Interval = delayMs };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                timer.Dispose();
                try { action(); } catch { }
            };
            timer.Start();
        }

        private static bool IsEligibleAppWindow(IntPtr hwnd, out string className, out string title, out NativeMethods.RECT rect)
        {
            className = string.Empty;
            title = string.Empty;
            rect = new NativeMethods.RECT();

            if (!NativeMethods.IsWindowVisible(hwnd)) return false;
            if (NativeMethods.IsIconic(hwnd)) return false;

            int cloaked = 0;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0)
            {
                return false;
            }

            long style = NativeMethods.GetWindowLongAuto(hwnd, NativeMethods.GWL_STYLE);
            if ((style & NativeMethods.WS_CHILD) != 0) return false;
            if ((style & NativeMethods.WS_DISABLED) != 0) return false;

            long exStyle = NativeMethods.GetWindowLongAuto(hwnd, NativeMethods.GWL_EXSTYLE);
            bool isAppWindow = (exStyle & NativeMethods.WS_EX_APPWINDOW) != 0;
            bool isToolWindow = (exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0;
            bool isNoActivate = (exStyle & NativeMethods.WS_EX_NOACTIVATE) != 0;

            if (isToolWindow && !isAppWindow) return false;
            if (isNoActivate && !isAppWindow) return false;

            IntPtr owner = NativeMethods.GetWindow(hwnd, NativeMethods.GW_OWNER);
            if (owner != IntPtr.Zero && !isAppWindow) return false;

            if (!NativeMethods.GetWindowRect(hwnd, out rect)) return false;
            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;
            if (width <= 1 || height <= 1) return false;

            var clsSb = new StringBuilder(256);
            NativeMethods.GetClassName(hwnd, clsSb, clsSb.Capacity);
            className = clsSb.ToString();
            if (ExcludedClassNames.Contains(className)) return false;

            int titleLen = NativeMethods.GetWindowTextLength(hwnd);
            if (titleLen > 0)
            {
                var titleSb = new StringBuilder(titleLen + 1);
                NativeMethods.GetWindowText(hwnd, titleSb, titleSb.Capacity);
                title = titleSb.ToString();
            }

            // Skip untitled helper windows that have neither APPWINDOW nor CAPTION.
            if (string.IsNullOrWhiteSpace(title) && !isAppWindow && (style & NativeMethods.WS_CAPTION) == 0)
            {
                return false;
            }

            return true;
        }

        private static bool IsPrimaryMonitorHandle(IntPtr hMon)
        {
            if (hMon == IntPtr.Zero) return false;
            var mi = new NativeMethods.MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
            if (!NativeMethods.GetMonitorInfo(hMon, ref mi)) return false;
            return (mi.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) != 0;
        }

        private static string GetProcessNameSafe(IntPtr hwnd)
        {
            try
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                using (var p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName;
                }
            }
            catch
            {
                return "?";
            }
        }
    }

    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        private readonly Action _onToggle;
        private readonly Action _onRehook;

        public MessageWindow(Action onToggle, Action onRehook)
        {
            _onToggle = onToggle;
            _onRehook = onRehook;
            var cp = new CreateParams
            {
                Caption = "PrimaryDesktopOnly_MsgWnd",
                Style = 0,
                ExStyle = 0
            };
            CreateHandle(cp);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_TOGGLE_PRIMARY_DESKTOP)
            {
                _onToggle();
                return;
            }
            if (m.Msg == NativeMethods.WM_REHOOK)
            {
                if (_onRehook != null) _onRehook();
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }

    internal sealed class WinDKeyboardHook : IDisposable
    {
        private static readonly UIntPtr InjectedTag = new UIntPtr(0x50444F01u);

        private readonly IntPtr _targetMsgHwnd;
        private readonly NativeMethods.LowLevelKeyboardProc _hookProc;
        private IntPtr _hookId = IntPtr.Zero;

        private bool _lWinDown;
        private bool _rWinDown;
        private bool _dIntercepted;
        private int _dInterceptedTick;
        private bool _suppressWinMenu;

        public bool Enabled { get; set; }

        public WinDKeyboardHook(IntPtr targetMsgHwnd)
        {
            _targetMsgHwnd = targetMsgHwnd;
            _hookProc = HookCallback;
            Enabled = true;
            Install();
        }

        public void Install()
        {
            Uninstall();
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = curModule != null ? NativeMethods.GetModuleHandle(curModule.ModuleName) : IntPtr.Zero;
                _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _hookProc, hMod, 0);
            }
        }

        public void ResetKeyStates()
        {
            _lWinDown = false;
            _rWinDown = false;
            _dIntercepted = false;
            _suppressWinMenu = false;
        }

        public void Uninstall()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
            ResetKeyStates();
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Enabled)
            {
                var info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));

                // Ignore our own injected mask key events.
                if (info.dwExtraInfo == InjectedTag)
                {
                    return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                int msg = wParam.ToInt32();
                bool isDown = (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN);
                bool isUp = (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP);

                if (info.vkCode == NativeMethods.VK_LWIN)
                {
                    if (isDown) _lWinDown = true;
                    else if (isUp)
                    {
                        _lWinDown = false;
                        if (!_rWinDown)
                        {
                            _dIntercepted = false;
                            if (_suppressWinMenu)
                            {
                                _suppressWinMenu = false;
                                SendMenuMaskKey();
                            }
                        }
                    }
                }
                else if (info.vkCode == NativeMethods.VK_RWIN)
                {
                    if (isDown) _rWinDown = true;
                    else if (isUp)
                    {
                        _rWinDown = false;
                        if (!_lWinDown)
                        {
                            _dIntercepted = false;
                            if (_suppressWinMenu)
                            {
                                _suppressWinMenu = false;
                                SendMenuMaskKey();
                            }
                        }
                    }
                }
                else if (info.vkCode == NativeMethods.VK_D)
                {
                    if (isDown)
                    {
                        // Sync with real async state to avoid stale flags after lock screen / UAC.
                        bool asyncLWin = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LWIN) & 0x8000) != 0;
                        bool asyncRWin = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RWIN) & 0x8000) != 0;
                        bool winDown = (_lWinDown && asyncLWin) || (_rWinDown && asyncRWin) || asyncLWin || asyncRWin;

                        bool ctrlDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_CONTROL) & 0x8000) != 0;
                        bool altDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MENU) & 0x8000) != 0;
                        bool shiftDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_SHIFT) & 0x8000) != 0;

                        if (!string.IsNullOrEmpty(DiagLog.LogPath))
                        {
                            DiagLog.Write("VK_D DOWN: lWin={0} rWin={1} aLWin={2} aRWin={3} ctrl={4} alt={5} shift={6} dInt={7}",
                                _lWinDown, _rWinDown, asyncLWin, asyncRWin, ctrlDown, altDown, shiftDown, _dIntercepted);
                        }

                        if (winDown && !ctrlDown && !altDown && !shiftDown)
                        {
                            // Timeout guard prevents stuck _dIntercepted if a previous KEYUP was swallowed by UAC/VM/lock screen.
                            bool staleIntercept = _dIntercepted && unchecked((uint)(Environment.TickCount - _dInterceptedTick)) > 600u;
                            if (!_dIntercepted || staleIntercept)
                            {
                                _dIntercepted = true;
                                _dInterceptedTick = Environment.TickCount;
                                _suppressWinMenu = true;
                                NativeMethods.PostMessage(_targetMsgHwnd, NativeMethods.WM_TOGGLE_PRIMARY_DESKTOP, IntPtr.Zero, IntPtr.Zero);
                                DiagLog.Write("INTERCEPTED Win+D -> posted toggle");
                            }
                            return (IntPtr)1;
                        }
                    }
                    else if (isUp && _dIntercepted)
                    {
                        _dIntercepted = false;
                        return (IntPtr)1;
                    }
                }
            }

            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private static void SendMenuMaskKey()
        {
            var inputs = new NativeMethods.INPUT[2];

            inputs[0].type = NativeMethods.INPUT_KEYBOARD;
            inputs[0].U.ki.wVk = NativeMethods.VK_LCONTROL;
            inputs[0].U.ki.wScan = 0;
            inputs[0].U.ki.dwFlags = 0;
            inputs[0].U.ki.dwExtraInfo = InjectedTag;

            inputs[1].type = NativeMethods.INPUT_KEYBOARD;
            inputs[1].U.ki.wVk = NativeMethods.VK_LCONTROL;
            inputs[1].U.ki.wScan = 0;
            inputs[1].U.ki.dwFlags = NativeMethods.KEYEVENTF_KEYUP;
            inputs[1].U.ki.dwExtraInfo = InjectedTag;

            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        public void Dispose()
        {
            Uninstall();
        }
    }

    internal static class ElevationHelper
    {
        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool RestartAsAdministrator()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    Arguments = "--wait-mutex",
                    UseShellExecute = true,
                    Verb = "runas",
                    WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath) ?? string.Empty
                };
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    internal static class StartupHelper
    {
        private const string ShortcutName = "PrimaryDesktopOnly.lnk";
        private const string ScheduledTaskName = "PrimaryDesktopOnly";

        public static string GetShortcutPath()
        {
            string startupDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            return Path.Combine(startupDir, ShortcutName);
        }

        public static bool IsScheduledTaskEnabled()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = "/Query /TN \"" + ScheduledTaskName + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return false;
                    p.WaitForExit(3000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsAutoStartEnabled()
        {
            return IsScheduledTaskEnabled() || File.Exists(GetShortcutPath());
        }

        private static bool RunSchtasks(string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var p = Process.Start(psi))
            {
                if (p == null) return false;
                p.WaitForExit(5000);
                return p.ExitCode == 0;
            }
        }

        public static void SetAutoStart(bool enable, bool preferElevatedTask)
        {
            string lnkPath = GetShortcutPath();
            if (!enable)
            {
                if (File.Exists(lnkPath)) File.Delete(lnkPath);
                if (IsScheduledTaskEnabled())
                {
                    RunSchtasks("/Delete /TN \"" + ScheduledTaskName + "\" /F");
                }
                return;
            }

            string exePath = Application.ExecutablePath;
            string workDir = Path.GetDirectoryName(exePath) ?? string.Empty;
            if (preferElevatedTask && ElevationHelper.IsAdministrator())
            {
                // Create a UAC-free elevated logon task with no battery restriction and no 72h execution limit.
                string userId = WindowsIdentity.GetCurrent().Name;
                string escapedExe = System.Security.SecurityElement.Escape(exePath);
                string escapedDir = System.Security.SecurityElement.Escape(workDir);
                string escapedUser = System.Security.SecurityElement.Escape(userId);

                string xml =
                    "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                    "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                    "  <RegistrationInfo><Description>PrimaryDesktopOnly elevated logon task</Description></RegistrationInfo>\r\n" +
                    "  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + escapedUser + "</UserId></LogonTrigger></Triggers>\r\n" +
                    "  <Principals><Principal id=\"Author\"><UserId>" + escapedUser + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\r\n" +
                    "  <Settings>\r\n" +
                    "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
                    "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
                    "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
                    "    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
                    "    <StartWhenAvailable>true</StartWhenAvailable>\r\n" +
                    "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
                    "    <Priority>7</Priority>\r\n" +
                    "  </Settings>\r\n" +
                    "  <Actions Context=\"Author\"><Exec><Command>\"" + escapedExe + "\"</Command><WorkingDirectory>" + escapedDir + "</WorkingDirectory></Exec></Actions>\r\n" +
                    "</Task>";

                string tempXml = Path.Combine(Path.GetTempPath(), "PrimaryDesktopOnly_task.xml");
                try
                {
                    File.WriteAllText(tempXml, xml, Encoding.Unicode);
                    string args = string.Format("/Create /TN \"{0}\" /XML \"{1}\" /F", ScheduledTaskName, tempXml);
                    if (RunSchtasks(args))
                    {
                        if (File.Exists(lnkPath)) File.Delete(lnkPath);
                        return;
                    }
                }
                finally
                {
                    try { if (File.Exists(tempXml)) File.Delete(tempXml); } catch { }
                }
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { lnkPath });

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { exePath });
                scType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
                scType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { "Win+D 仅切换目标显示器到桌面" });
                scType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (shell != null && Marshal.IsComObject(shell))
                {
                    Marshal.ReleaseComObject(shell);
                }
            }
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly PrimaryDesktopController _controller;
        private readonly MessageWindow _msgWindow;
        private readonly WinDKeyboardHook _hook;
        private readonly NotifyIcon _trayIcon;
        private readonly ToolStripMenuItem _enableItem;
        private readonly ToolStripMenuItem _autoStartItem;
        private readonly ToolStripMenuItem _modePrimaryItem;
        private readonly ToolStripMenuItem _modeCursorItem;
        private readonly ToolStripMenuItem _modeActiveItem;
        private readonly Icon _activeIcon;
        private readonly Icon _pausedIcon;

        private readonly bool _isAdmin;

        public TrayAppContext()
        {
            _isAdmin = ElevationHelper.IsAdministrator();
            TargetMonitorMode savedMode = AppConfig.LoadMode();
            _controller = new PrimaryDesktopController(savedMode);
            _msgWindow = new MessageWindow(
                () =>
                {
                    string res = _controller.ToggleTargetDesktop();
                    DiagLog.Write("Toggle result: {0}", res);
                },
                () =>
                {
                    _hook.Install();
                    DiagLog.Write("Rehooked on UI thread");
                });
            _hook = new WinDKeyboardHook(_msgWindow.Handle);

            _activeIcon = CreateMonitorIcon(true);
            _pausedIcon = CreateMonitorIcon(false);

            var menu = new ContextMenuStrip();

            var toggleNowItem = new ToolStripMenuItem("立即切换桌面 (Win+D)");
            toggleNowItem.Click += (s, e) => _controller.ToggleTargetDesktop();

            var modeMenu = new ToolStripMenuItem("目标显示器模式");
            _modePrimaryItem = new ToolStripMenuItem("仅主显示器（默认）");
            _modeCursorItem = new ToolStripMenuItem("鼠标所在显示器");
            _modeActiveItem = new ToolStripMenuItem("当前活动窗口所在显示器");

            _modePrimaryItem.Click += (s, e) => SetMode(TargetMonitorMode.Primary);
            _modeCursorItem.Click += (s, e) => SetMode(TargetMonitorMode.Cursor);
            _modeActiveItem.Click += (s, e) => SetMode(TargetMonitorMode.ActiveWindow);

            modeMenu.DropDownItems.Add(_modePrimaryItem);
            modeMenu.DropDownItems.Add(_modeCursorItem);
            modeMenu.DropDownItems.Add(_modeActiveItem);

            _enableItem = new ToolStripMenuItem("启用 Win+D 拦截")
            {
                Checked = true,
                CheckOnClick = true
            };
            _enableItem.CheckedChanged += (s, e) =>
            {
                _hook.Enabled = _enableItem.Checked;
                _hook.ResetKeyStates();
                _trayIcon.Icon = _hook.Enabled ? _activeIcon : _pausedIcon;
                UpdateTooltip();
            };

            _autoStartItem = new ToolStripMenuItem(_isAdmin ? "开机自动启动（管理员免弹窗）" : "开机自动启动")
            {
                Checked = StartupHelper.IsAutoStartEnabled(),
                CheckOnClick = true
            };
            _autoStartItem.CheckedChanged += (s, e) =>
            {
                try
                {
                    StartupHelper.SetAutoStart(_autoStartItem.Checked, _isAdmin);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("设置开机自启失败：" + ex.Message, "PrimaryDesktopOnly", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _autoStartItem.Checked = StartupHelper.IsAutoStartEnabled();
                }
            };

            var elevateItem = new ToolStripMenuItem(_isAdmin ? "已以管理员身份运行 ✓" : "以管理员身份重启（支持管理员窗口）");
            elevateItem.Enabled = !_isAdmin;
            elevateItem.Click += (s, e) =>
            {
                if (ElevationHelper.RestartAsAdministrator())
                {
                    ExitThread();
                }
            };

            var rehookItem = new ToolStripMenuItem("重新挂载热键钩子");
            rehookItem.Click += (s, e) => _hook.Install();

            var exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += (s, e) => ExitThread();

            menu.Items.Add(toggleNowItem);
            menu.Items.Add(modeMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_enableItem);
            menu.Items.Add(_autoStartItem);
            menu.Items.Add(elevateItem);
            menu.Items.Add(rehookItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon
            {
                Icon = _activeIcon,
                ContextMenuStrip = menu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => _controller.ToggleTargetDesktop();

            SyncModeMenuChecks();
            UpdateTooltip();

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        private void SetMode(TargetMonitorMode mode)
        {
            _controller.Mode = mode;
            AppConfig.SaveMode(mode);
            SyncModeMenuChecks();
            UpdateTooltip();
        }

        private void SyncModeMenuChecks()
        {
            _modePrimaryItem.Checked = (_controller.Mode == TargetMonitorMode.Primary);
            _modeCursorItem.Checked = (_controller.Mode == TargetMonitorMode.Cursor);
            _modeActiveItem.Checked = (_controller.Mode == TargetMonitorMode.ActiveWindow);
        }

        private void UpdateTooltip()
        {
            string adminTag = _isAdmin ? "[管理员]" : string.Empty;
            if (!_hook.Enabled)
            {
                _trayIcon.Text = string.Format("PrimaryDesktopOnly{0} - 已暂停", adminTag);
                return;
            }

            string modeLabel;
            switch (_controller.Mode)
            {
                case TargetMonitorMode.Cursor:
                    modeLabel = "鼠标所在屏";
                    break;
                case TargetMonitorMode.ActiveWindow:
                    modeLabel = "活动窗口屏";
                    break;
                default:
                    modeLabel = "仅主屏";
                    break;
            }
            _trayIcon.Text = string.Format("PrimaryDesktopOnly{0} - {1}", adminTag, modeLabel);
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            _hook.ResetKeyStates();
            if (e.Reason == SessionSwitchReason.SessionUnlock && _msgWindow.Handle != IntPtr.Zero)
            {
                NativeMethods.PostMessage(_msgWindow.Handle, NativeMethods.WM_REHOOK, IntPtr.Zero, IntPtr.Zero);
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            _hook.ResetKeyStates();
            if (e.Mode == PowerModes.Resume && _msgWindow.Handle != IntPtr.Zero)
            {
                NativeMethods.PostMessage(_msgWindow.Handle, NativeMethods.WM_REHOOK, IntPtr.Zero, IntPtr.Zero);
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            _controller.ClearCachedStates();
        }

        private static Icon CreateMonitorIcon(bool active)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color primaryFill = active ? Color.FromArgb(0, 120, 215) : Color.FromArgb(130, 130, 130);
                Color primaryBorder = active ? Color.FromArgb(220, 240, 255) : Color.FromArgb(200, 200, 200);
                Color secondaryFill = active ? Color.FromArgb(45, 55, 72) : Color.FromArgb(95, 95, 95);
                Color secondaryWin = active ? Color.FromArgb(245, 190, 65) : Color.FromArgb(170, 170, 170);

                // Left: Primary monitor (desktop icon)
                using (var b = new SolidBrush(primaryFill))
                using (var p = new Pen(primaryBorder, 1.5f))
                {
                    g.FillRectangle(b, 2, 6, 14, 16);
                    g.DrawRectangle(p, 2, 6, 14, 16);
                }
                using (var b = new SolidBrush(primaryBorder))
                {
                    g.FillRectangle(b, 7, 23, 4, 2);
                    g.FillRectangle(b, 5, 25, 8, 2);
                }

                // Right: Secondary monitor (keeps window)
                using (var b = new SolidBrush(secondaryFill))
                using (var p = new Pen(primaryBorder, 1.2f))
                {
                    g.FillRectangle(b, 18, 9, 12, 13);
                    g.DrawRectangle(p, 18, 9, 12, 13);
                }
                using (var b = new SolidBrush(secondaryWin))
                {
                    g.FillRectangle(b, 20, 12, 8, 7);
                }
                using (var b = new SolidBrush(primaryBorder))
                {
                    g.FillRectangle(b, 22, 23, 4, 2);
                    g.FillRectangle(b, 20, 25, 8, 2);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        protected override void ExitThreadCore()
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _hook.Dispose();
            _msgWindow.Dispose();
            _activeIcon.Dispose();
            _pausedIcon.Dispose();
            base.ExitThreadCore();
        }
    }

    internal static class Program
    {
        private const string MutexName = "Local\\PrimaryDesktopOnly_SingleInstance_Mutex";

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                NativeMethods.AttachConsole(-1);
                string cmd = args[0].Trim().ToLowerInvariant();
                if (cmd == "--list")
                {
                    var ctrl = new PrimaryDesktopController(AppConfig.LoadMode());
                    var list = ctrl.EnumerateEligibleWindows(true);
                    Console.WriteLine("Eligible visible windows ({0}):", list.Count);
                    foreach (var w in list)
                    {
                        Console.WriteLine("  [{0}] 0x{1:X8} | Max={2,-5} | Proc={3,-20} | Class={4,-26} | Title={5}",
                            w.IsPrimary ? "PRIMARY  " : "SECONDARY",
                            w.Hwnd.ToInt64(),
                            w.IsMaximized,
                            w.ProcessName,
                            w.ClassName,
                            w.Title);
                    }
                    return 0;
                }
                if (cmd == "--enable-autostart")
                {
                    StartupHelper.SetAutoStart(true, ElevationHelper.IsAdministrator());
                    Console.WriteLine("AutoStart enabled (elevatedTask={0}).", StartupHelper.IsScheduledTaskEnabled());
                    return 0;
                }
                if (cmd == "--disable-autostart")
                {
                    StartupHelper.SetAutoStart(false, false);
                    Console.WriteLine("AutoStart disabled.");
                    return 0;
                }
                if (cmd == "--log" && args.Length > 1)
                {
                    DiagLog.LogPath = args[1];
                }
            }

            bool waitMutex = (args.Length > 0 && args[0].Trim().ToLowerInvariant() == "--wait-mutex");
            Mutex mutex = null;
            bool createdNew = false;
            int attempts = waitMutex ? 25 : 1;
            for (int i = 0; i < attempts; i++)
            {
                mutex = new Mutex(true, MutexName, out createdNew);
                if (createdNew) break;
                mutex.Dispose();
                mutex = null;
                if (i + 1 < attempts) Thread.Sleep(150);
            }

            if (!createdNew || mutex == null)
            {
                return 0;
            }

            using (mutex)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext());
            }

            return 0;
        }
    }
}
