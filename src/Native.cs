using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace ClaudeMeter
{
    static class Native
    {
        const int ExtendedStyle = -20;
        const int ToolWindow = 0x80;
        const uint NoSize = 0x1;
        const uint NoMove = 0x2;
        const uint NoOrder = 0x4;
        const uint NoActivate = 0x10;
        static readonly IntPtr OnTop = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct Box
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Box box);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr icon);

        public static void HideFromTaskSwitcher(Window window)
        {
            IntPtr handle = Handle(window);
            SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | ToolWindow);
        }

        public static void KeepOnTop(Window window)
        {
            SetWindowPos(Handle(window), OnTop, 0, 0, 0, 0, NoMove | NoSize | NoActivate);
        }

        public static void Move(Window window, int x, int y)
        {
            SetWindowPos(Handle(window), IntPtr.Zero, x, y, 0, 0, NoSize | NoOrder | NoActivate);
        }

        public static Int32Rect Bounds(Window window)
        {
            Box box;
            GetWindowRect(Handle(window), out box);
            return new Int32Rect(box.Left, box.Top, box.Right - box.Left, box.Bottom - box.Top);
        }

        public static double Scale(Window window)
        {
            PresentationSource source = PresentationSource.FromVisual(window);
            return source == null || source.CompositionTarget == null ? 1 : source.CompositionTarget.TransformToDevice.M11;
        }

        public static System.Drawing.Rectangle WorkArea(Int32Rect near)
        {
            return Forms.Screen.FromRectangle(new System.Drawing.Rectangle(near.X, near.Y, near.Width, near.Height)).WorkingArea;
        }

        public static System.Drawing.Rectangle Monitor(Int32Rect near)
        {
            return Forms.Screen.FromRectangle(new System.Drawing.Rectangle(near.X, near.Y, near.Width, near.Height)).Bounds;
        }

        static IntPtr Handle(Window window)
        {
            return new WindowInteropHelper(window).Handle;
        }
    }
}
