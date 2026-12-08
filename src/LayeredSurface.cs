using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ElizabethDesktopPet
{
    internal sealed class LayeredSurface : IDisposable
    {
        internal const int Layered = 0x00080000;
        internal const int ToolWindow = 0x00000080;
        internal const int WindowStyles = Layered | ToolWindow | 0x08000000;
        private IntPtr dc;
        private IntPtr dib;
        private IntPtr previousBitmap;
        private Bitmap pixels;

        internal Size Size { get; private set; }
        internal Graphics Canvas { get; private set; }

        internal LayeredSurface(int width, int height)
        {
            Size = new Size(width, height);
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero)
                    throw new Win32Exception();

                var header = new BitmapHeader
                {
                    Size = (uint)Marshal.SizeOf(typeof(BitmapHeader)),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitCount = 32,
                };
                IntPtr buffer;
                dib = CreateDIBSection(dc, ref header, 0, out buffer, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero)
                    throw new Win32Exception();

                IntPtr previous = SelectObject(dc, dib);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1))
                    throw new Win32Exception();

                previousBitmap = previous;
                pixels = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, buffer);
                Canvas = Graphics.FromImage(pixels);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Present(IntPtr window)
        {
            Size size = Size;
            var origin = Point.Empty;
            var blend = new Blend { Opacity = 255, AlphaFormat = 1 };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, IntPtr.Zero, ref size, dc, ref origin, 0, ref blend, 2))
                throw new Win32Exception();
        }

        public void Dispose()
        {
            if (Canvas != null)
            {
                Canvas.Dispose();
                Canvas = null;
            }
            if (pixels != null)
            {
                pixels.Dispose();
                pixels = null;
            }
            if (previousBitmap != IntPtr.Zero)
            {
                SelectObject(dc, previousBitmap);
                previousBitmap = IntPtr.Zero;
            }
            if (dib != IntPtr.Zero)
            {
                DeleteObject(dib);
                dib = IntPtr.Zero;
            }
            if (dc != IntPtr.Zero)
            {
                DeleteDC(dc);
                dc = IntPtr.Zero;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapHeader
        {
            internal uint Size;
            internal int Width;
            internal int Height;
            internal ushort Planes;
            internal ushort BitCount;
            internal uint Compression;
            internal uint SizeImage;
            internal int XPelsPerMeter;
            internal int YPelsPerMeter;
            internal uint ColorsUsed;
            internal uint ColorsImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Blend
        {
            internal byte Operation;
            internal byte Flags;
            internal byte Opacity;
            internal byte AlphaFormat;
        }

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header, uint usage,
                                                      out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr value);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr value);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc, IntPtr position,
                                                       ref Size size, IntPtr sourceDc, ref Point source,
                                                       int colorKey, ref Blend blend, int flags);
    }
}
