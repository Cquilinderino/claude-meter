using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;

namespace ClaudeMeter
{
    sealed class Bubble : Floating
    {
        const double Size = 96;

        readonly Settings settings;
        readonly Ellipse disc = new Ellipse { Width = Size, Height = Size, StrokeThickness = 1, Effect = Shadow() };
        readonly Ring session = new Ring(Size, 42, 6);
        readonly Ring week = new Ring(Size, 34.5, 4);
        readonly TextBlock above = Label(12, false);
        readonly TextBlock main = Label(20, true);
        readonly TextBlock below = Label(12, false);
        readonly Grid face = new Grid { Width = Size, Height = Size };

        public event Action Clicked = delegate { };
        public event Action Dragged = delegate { };

        public Bubble(Settings settings)
        {
            this.settings = settings;
            Width = Height = Size + Margins * 2;
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            foreach (TextBlock label in new[] { above, main, below })
            {
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
                label.LineHeight = label == main ? 22 : 14;
                words.Children.Add(label);
            }
            face.Children.Add(disc);
            face.Children.Add(session);
            face.Children.Add(week);
            face.Children.Add(words);
            face.Cursor = Cursors.Hand;
            Content = face;
            Loaded += (sender, e) => Restore();
            face.MouseLeftButtonDown += (sender, e) => Drag();
        }

        public void Update(Status status, Reading reading, bool stale)
        {
            bool dark = settings.IsDark();
            Limit fullest = reading == null ? null : reading.Fullest;
            Look look = Theme.Bubble(dark, fullest == null ? 0 : fullest.Shown);
            disc.Fill = look.Ground;
            disc.Stroke = look.Edge;
            session.Paint(look.Track, look.Session);
            week.Paint(look.Track, look.Week);
            main.Foreground = look.Text;
            above.Foreground = below.Foreground = look.Quiet;
            session.MoveTo(reading == null ? 0 : reading.Session.Percent);
            week.MoveTo(reading == null ? 0 : reading.Week.Percent);
            face.Opacity = stale ? 0.6 : 1;

            if (fullest == null) Say(null, status == Status.Checking ? null : status == Status.Failed ? "No data" : "Set up", status == Status.Checking ? "checking" : null);
            else if (fullest.Full && fullest.ResetsAt != null) Say("back at", Words.Short(fullest.ResetsAt.Value), null);
            else Say(null, fullest.Shown + "%", reading.WeekIsFuller ? "week" : "session");

            AutomationProperties.SetName(this, reading == null
                ? "Claude Meter"
                : "Claude session " + reading.Session.Shown + " percent used, week " + reading.Week.Shown + " percent used");
        }

        public void MoveToCorner()
        {
            var primary = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
            Int32Rect bounds = Native.Bounds(this);
            Native.Move(this, primary.Right - bounds.Width, primary.Bottom - bounds.Height);
            Remember();
        }

        public void KeepOnScreen()
        {
            Int32Rect bounds = Native.Bounds(this);
            var monitor = Native.Monitor(bounds);
            int margin = (int)(Margins * Native.Scale(this));
            int x = Math.Max(monitor.Left - margin, Math.Min(bounds.X, monitor.Right - bounds.Width + margin));
            int y = Math.Max(monitor.Top - margin, Math.Min(bounds.Y, monitor.Bottom - bounds.Height + margin));
            if (x != bounds.X || y != bounds.Y) Native.Move(this, x, y);
        }

        void Say(string first, string second, string third)
        {
            Fill(above, first);
            Fill(main, second);
            Fill(below, third);
            main.FontSize = second != null && second.Length > 4 ? 15 : 20;
        }

        static void Fill(TextBlock label, string text)
        {
            label.Text = text ?? "";
            label.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible;
        }

        void Restore()
        {
            if (!settings.Placed)
            {
                MoveToCorner();
                return;
            }
            Native.Move(this, settings.X, settings.Y);
            KeepOnScreen();
        }

        void Drag()
        {
            Int32Rect before = Native.Bounds(this);
            DragMove();
            Int32Rect after = Native.Bounds(this);
            if (Math.Abs(before.X - after.X) < 3 && Math.Abs(before.Y - after.Y) < 3)
            {
                Clicked();
                return;
            }
            KeepOnScreen();
            Remember();
            Dragged();
        }

        void Remember()
        {
            Int32Rect bounds = Native.Bounds(this);
            settings.X = bounds.X;
            settings.Y = bounds.Y;
            settings.Placed = true;
            settings.Save();
        }
    }
}
