using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;

namespace ClaudeMeter
{
    sealed class Tray : IDisposable
    {
        readonly Forms.NotifyIcon icon = new Forms.NotifyIcon();
        IntPtr drawn = IntPtr.Zero;

        public Tray(IEnumerable<Entry> entries, Action opened)
        {
            icon.ContextMenu = Menu.ForTray(entries);
            icon.MouseClick += (sender, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left) opened();
            };
            Update(null);
            icon.Visible = true;
        }

        public void Update(Reading reading)
        {
            icon.Text = reading == null ? "Claude Meter" : "Claude: session " + reading.Session.Shown + "%, week " + reading.Week.Shown + "%";
            IntPtr previous = drawn;
            using (Bitmap picture = Draw(reading == null ? 0 : (float)reading.Fullest.Percent)) drawn = picture.GetHicon();
            icon.Icon = Icon.FromHandle(drawn);
            if (previous != IntPtr.Zero) Native.DestroyIcon(previous);
        }

        public void Notify(string title, string text)
        {
            icon.ShowBalloonTip(8000, title, text, Forms.ToolTipIcon.None);
        }

        public void Dispose()
        {
            icon.Visible = false;
            icon.Dispose();
            if (drawn != IntPtr.Zero) Native.DestroyIcon(drawn);
        }

        static Bitmap Draw(float percent)
        {
            var picture = new Bitmap(32, 32);
            using (Graphics canvas = Graphics.FromImage(picture))
            using (var track = new Pen(Color.FromArgb(150, 135, 134, 127), 6))
            using (var fill = new Pen(Color.FromArgb(217, 119, 87), 6))
            {
                canvas.SmoothingMode = SmoothingMode.AntiAlias;
                canvas.DrawEllipse(track, 4, 4, 24, 24);
                if (percent > 0) canvas.DrawArc(fill, 4, 4, 24, 24, -90, Math.Min(360, percent * 3.6f));
            }
            return picture;
        }
    }
}
