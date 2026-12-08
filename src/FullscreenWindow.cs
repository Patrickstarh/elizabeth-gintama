using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace ElizabethDesktopPet
{
    internal static class FullscreenWindow
    {
        private const int MonitorTolerance = 2;
        private static readonly StringBuilder windowClass = new StringBuilder(64);

        private static readonly uint petProcess = GetCurrentProcessId();

        internal static bool Covers(Rectangle monitor)
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || foreground == GetShellWindow() || IsIconic(foreground))
                return false;

            uint process;
            if (GetWindowThreadProcessId(foreground, out process) == 0 || process == petProcess)
                return false;

            var info = new WindowInfo { Size = (uint)Marshal.SizeOf(typeof(WindowInfo)) };
            if (!GetWindowInfo(foreground, ref info) || !CoversMonitor(info.Client, monitor))
                return false;

            GetClassName(foreground, windowClass, windowClass.Capacity);
            switch (windowClass.ToString())
            {
                case "Progman":
                case "WorkerW":
                case "Shell_TrayWnd":
                case "Shell_SecondaryTrayWnd":
                    return false;
                default:
                    return true;
            }
        }

        private static bool CoversMonitor(NativeRectangle client, Rectangle monitor)
        {
            return client.Left <= monitor.Left + MonitorTolerance &&
                   client.Top <= monitor.Top + MonitorTolerance &&
                   client.Right >= monitor.Right - MonitorTolerance &&
                   client.Bottom >= monitor.Bottom - MonitorTolerance;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            internal int Left;
            internal int Top;
            internal int Right;
            internal int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowInfo
        {
            internal uint Size;
            internal NativeRectangle Window;
            internal NativeRectangle Client;
            internal uint Style;
            internal uint ExtendedStyle;
            internal uint Status;
            internal uint BorderWidth;
            internal uint BorderHeight;
            internal ushort Type;
            internal ushort Version;
        }

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("user32.dll")]
        private static extern bool GetWindowInfo(IntPtr window, ref WindowInfo info);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
    }
}
