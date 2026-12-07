using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace NexusDesk;

public partial class WallpaperWindow : Window
{
    private const uint SpawnWorkerMessage = 0x052C;
    private const uint SmtoNormal = 0x0000;
    private const int GwStyle = -16;
    private const long WsChild = 0x40000000L;
    private const long WsPopup = unchecked((long)0x80000000);
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpShowWindow = 0x0040;
    private static readonly IntPtr HwndBottom = new(1);

    private readonly DispatcherTimer clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    public bool IsAttached { get; private set; }

    public WallpaperWindow()
    {
        InitializeComponent();
        clockTimer.Tick += (_, _) => UpdateClock();
    }

    private void WallpaperWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (FindResource("CityMotion") is Storyboard motion)
            motion.Begin(this, true);

        UpdateClock();
        clockTimer.Start();
    }

    private void WallpaperWindow_Closed(object? sender, EventArgs e)
    {
        clockTimer.Stop();
    }

    public bool TryAttachToDesktop(out string reason)
    {
        reason = string.Empty;
        try
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            IntPtr host = FindWallpaperHost();
            if (hwnd == IntPtr.Zero || host == IntPtr.Zero)
            {
                reason = "Windows가 사용할 수 있는 WorkerW 데스크톱 계층을 제공하지 않았습니다.";
                return false;
            }

            GetClientRect(host, out NativeRect bounds);
            int width = bounds.Right - bounds.Left;
            int height = bounds.Bottom - bounds.Top;
            if (width < 640 || height < 480)
            {
                reason = "데스크톱 배경 영역의 크기를 확인하지 못했습니다.";
                return false;
            }

            long style = GetWindowLongPtr(hwnd, GwStyle).ToInt64();
            style = (style & ~WsPopup) | WsChild;
            SetWindowLongPtr(hwnd, GwStyle, new IntPtr(style));

            Marshal.SetLastPInvokeError(0);
            IntPtr previousParent = SetParent(hwnd, host);
            int parentError = Marshal.GetLastPInvokeError();
            if (previousParent == IntPtr.Zero && parentError != 0)
            {
                reason = $"Windows 창 연결에 실패했습니다. 오류 코드: {parentError}";
                return false;
            }

            bool positioned = SetWindowPos(hwnd, HwndBottom, 0, 0, width, height,
                SwpNoActivate | SwpFrameChanged | SwpShowWindow);
            if (!positioned)
            {
                reason = $"배경 창 크기를 설정하지 못했습니다. 오류 코드: {Marshal.GetLastWin32Error()}";
                return false;
            }

            IsAttached = true;
            return true;
        }
        catch (Exception ex)
        {
            reason = ex.Message;
            return false;
        }
    }

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;
        CityClockText.Text = now.ToString("HH:mm:ss");
        CityDateText.Text = now.ToString("yyyy.MM.dd  dddd", System.Globalization.CultureInfo.GetCultureInfo("ko-KR"));
    }

    private static IntPtr FindWallpaperHost()
    {
        IntPtr progman = FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
            return IntPtr.Zero;

        SendMessageTimeout(progman, SpawnWorkerMessage, new IntPtr(0xD), new IntPtr(0x1),
            SmtoNormal, 1000, out _);
        SendMessageTimeout(progman, SpawnWorkerMessage, IntPtr.Zero, IntPtr.Zero,
            SmtoNormal, 1000, out _);

        IntPtr childHost = FindEmptyWorkerWDescendant(progman);
        if (childHost != IntPtr.Zero)
            return childHost;

        IntPtr iconHost = IntPtr.Zero;
        EnumWindows((top, _) =>
        {
            if (FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            {
                iconHost = top;
                return false;
            }
            return true;
        }, IntPtr.Zero);

        if (iconHost != IntPtr.Zero)
        {
            IntPtr sibling = FindWindowEx(IntPtr.Zero, iconHost, "WorkerW", null);
            if (IsLargeEmptyWorkerW(sibling))
                return sibling;
        }

        IntPtr fallback = IntPtr.Zero;
        EnumWindows((top, _) =>
        {
            if (IsLargeEmptyWorkerW(top))
            {
                fallback = top;
                return false;
            }
            return true;
        }, IntPtr.Zero);

        return fallback;
    }

    private static IntPtr FindEmptyWorkerWDescendant(IntPtr parent)
    {
        IntPtr result = IntPtr.Zero;
        EnumChildWindows(parent, (child, _) =>
        {
            if (IsLargeEmptyWorkerW(child))
            {
                result = child;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    private static bool IsLargeEmptyWorkerW(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return false;

        var className = new StringBuilder(64);
        GetClassName(hwnd, className, className.Capacity);
        if (!className.ToString().Equals("WorkerW", StringComparison.Ordinal))
            return false;

        if (FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            return false;

        return GetClientRect(hwnd, out NativeRect rect) &&
               rect.Right - rect.Left >= 640 &&
               rect.Bottom - rect.Top >= 480;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter,
        string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetClassName(IntPtr hwnd, StringBuilder className, int maxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetClientRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message,
        IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter,
        int x, int y, int width, int height, uint flags);
}
