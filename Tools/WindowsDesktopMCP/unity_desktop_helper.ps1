param(
    [Parameter(Mandatory=$true)]
    [string]$Action,

    [string]$OutputPath = "",
    [switch]$ForceFullScreen,
    [double]$X = 0,
    [double]$Y = 0,
    [string]$Button = "left",
    [switch]$RelativeToScreen,
    [string]$Keys = "",
    [string]$ProcessPattern = "*Unity*"
)

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$unityHelperDef = @'
using System;
using System.Text;
using System.Runtime.InteropServices;

public class UnityHelper {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
    }

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int X, int Y);

    [DllImport("user32.dll")]
    public static extern void mouse_event(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo);

    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
    public const int SW_RESTORE = 9;

    public static IntPtr GetUnityWindow(out string outTitle, out RECT outRect) {
        IntPtr bestHwnd = IntPtr.Zero;
        string bestTitle = "";
        RECT bestRect = new RECT();
        int maxArea = 0;

        EnumWindows((hWnd, lParam) => {
            if (!IsWindowVisible(hWnd)) return true;

            StringBuilder sb = new StringBuilder(512);
            GetWindowText(hWnd, sb, 512);
            string title = sb.ToString();

            uint pid = 0;
            GetWindowThreadProcessId(hWnd, out pid);

            try {
                var proc = System.Diagnostics.Process.GetProcessById((int)pid);
                string pName = proc.ProcessName.ToLowerInvariant();

                if (pName.Contains("hub") || pName.Contains("licensing") || pName.Contains("crash")) return true;

                bool match = pName == "unity" || (title.IndexOf("Unity", StringComparison.OrdinalIgnoreCase) >= 0 && !title.Contains("Unity Hub"));

                if (match) {
                    if (IsIconic(hWnd)) {
                        ShowWindow(hWnd, SW_RESTORE);
                        System.Threading.Thread.Sleep(50);
                    }
                    RECT r = new RECT();
                    int hr = DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf(typeof(RECT)));
                    if (hr != 0) GetWindowRect(hWnd, out r);

                    int area = r.Width * r.Height;
                    if (area > maxArea && r.Width > 300 && r.Height > 200) {
                        maxArea = area;
                        bestHwnd = hWnd;
                        bestTitle = title;
                        bestRect = r;
                    }
                }
            } catch { }

            return true;
        }, IntPtr.Zero);

        outTitle = bestTitle;
        outRect = bestRect;
        return bestHwnd;
    }
}
'@

if (-not ([System.Management.Automation.PSTypeName]'UnityHelper').Type) {
    Add-Type -TypeDefinition $unityHelperDef -Language CSharp -ErrorAction SilentlyContinue
}

switch ($Action) {
    "get_bounds" {
        $title = ""
        $rect = New-Object UnityHelper+RECT
        $hwnd = [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect)
        if ($hwnd -ne [IntPtr]::Zero) {
            @{
                target = "unity"
                width = $rect.Width
                height = $rect.Height
                x = $rect.Left
                y = $rect.Top
                title = $title
                isUnity = $true
            } | ConvertTo-Json -Compress
        } else {
            $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
            @{
                target = "primary_screen"
                width = $screen.Width
                height = $screen.Height
                x = $screen.X
                y = $screen.Y
                isUnity = $false
                warning = "Unity window was not detected. Primary monitor bounds returned."
            } | ConvertTo-Json -Compress
        }
    }

    "take_screenshot" {
        $title = ""
        $rect = New-Object UnityHelper+RECT
        $hwnd = [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect)

        if (-not $ForceFullScreen -and $hwnd -ne [IntPtr]::Zero) {
            [UnityHelper]::SetForegroundWindow($hwnd) | Out-Null
            Start-Sleep -Milliseconds 150
            [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect) | Out-Null

            $bitmap = New-Object System.Drawing.Bitmap $rect.Width, $rect.Height
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, (New-Object System.Drawing.Size($rect.Width, $rect.Height)))
            $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
            $graphics.Dispose()
            $bitmap.Dispose()

            @{
                success = $true
                target = "unity"
                savedTo = $OutputPath
                sizeBytes = (Get-Item $OutputPath).Length
                bounds = @{ x = $rect.Left; y = $rect.Top; width = $rect.Width; height = $rect.Height }
                title = $title
                isUnity = $true
            } | ConvertTo-Json -Compress
        } else {
            $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
            $bitmap = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            $graphics.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
            $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
            $graphics.Dispose()
            $bitmap.Dispose()

            @{
                success = $true
                target = "primary_screen"
                savedTo = $OutputPath
                sizeBytes = (Get-Item $OutputPath).Length
                bounds = @{ x = $bounds.X; y = $bounds.Y; width = $bounds.Width; height = $bounds.Height }
                isUnity = $false
                warning = "Unity not found or ForceFullScreen was specified. Captured full desktop."
            } | ConvertTo-Json -Compress
        }
    }

    "click_mouse" {
        $title = ""
        $rect = New-Object UnityHelper+RECT
        $hwnd = [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect)
        $target = "screen"

        if (-not $RelativeToScreen -and $hwnd -ne [IntPtr]::Zero) {
            [UnityHelper]::SetForegroundWindow($hwnd) | Out-Null
            Start-Sleep -Milliseconds 60
            [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect) | Out-Null
            $screenX = $rect.Left + $X
            $screenY = $rect.Top + $Y
            $target = "unity"
        } else {
            $screenX = $X
            $screenY = $Y
        }

        [UnityHelper]::SetCursorPos([int]$screenX, [int]$screenY)
        Start-Sleep -Milliseconds 50

        if ($Button -eq "right") {
            [UnityHelper]::mouse_event(0x0008, 0, 0, 0, 0)
            [UnityHelper]::mouse_event(0x0010, 0, 0, 0, 0)
        } elseif ($Button -eq "double") {
            [UnityHelper]::mouse_event(0x0002, 0, 0, 0, 0)
            [UnityHelper]::mouse_event(0x0004, 0, 0, 0, 0)
            Start-Sleep -Milliseconds 60
            [UnityHelper]::mouse_event(0x0002, 0, 0, 0, 0)
            [UnityHelper]::mouse_event(0x0004, 0, 0, 0, 0)
        } else {
            [UnityHelper]::mouse_event(0x0002, 0, 0, 0, 0)
            [UnityHelper]::mouse_event(0x0004, 0, 0, 0, 0)
        }

        @{
            success = $true
            x = $X
            y = $Y
            screenX = [int]$screenX
            screenY = [int]$screenY
            target = $target
            button = $Button
        } | ConvertTo-Json -Compress
    }

    "send_keys" {
        $title = ""
        $rect = New-Object UnityHelper+RECT
        $hwnd = [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect)
        if ($hwnd -ne [IntPtr]::Zero) {
            [UnityHelper]::SetForegroundWindow($hwnd) | Out-Null
            Start-Sleep -Milliseconds 60
        }
        [System.Windows.Forms.SendKeys]::SendWait($Keys)
        @{ success = $true; sent = $Keys } | ConvertTo-Json -Compress
    }

    "focus_window" {
        $title = ""
        $rect = New-Object UnityHelper+RECT
        $hwnd = [UnityHelper]::GetUnityWindow([ref]$title, [ref]$rect)
        if ($hwnd -ne [IntPtr]::Zero) {
            $ok = [UnityHelper]::SetForegroundWindow($hwnd)
            @{ success = $ok; title = $title; target = "unity" } | ConvertTo-Json -Compress
        } else {
            $p = Get-Process | Where-Object { $_.ProcessName -like $ProcessPattern -or $_.MainWindowTitle -like $ProcessPattern } | Select-Object -First 1
            if ($p -and $p.MainWindowHandle -ne [IntPtr]::Zero) {
                $ok = [UnityHelper]::SetForegroundWindow($p.MainWindowHandle)
                @{ success = $ok; title = $p.MainWindowTitle; target = "process" } | ConvertTo-Json -Compress
            } else {
                @{ success = $false; detail = "No process or window found matching $ProcessPattern" } | ConvertTo-Json -Compress
            }
        }
    }
}
