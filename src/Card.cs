using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ClaudeMeter
{
    sealed class Card : Floating
    {
        const string Moon = "M12.5,9.2 A5.5,5.5 0 1 1 6.8,3.5 A4.4,4.4 0 0 0 12.5,9.2 Z";
        const string Sun = "M8,5 A3,3 0 1 1 7.99,5 Z M7.4,1 H8.6 V3 H7.4 Z M7.4,13 H8.6 V15 H7.4 Z M1,7.4 H3 V8.6 H1 Z M13,7.4 H15 V8.6 H13 Z"
            + " M3.5,2.6 L4.9,4 L4,4.9 L2.6,3.5 Z M12.5,2.6 L13.4,3.5 L12,4.9 L11.1,4 Z M3.5,13.4 L2.6,12.5 L4,11.1 L4.9,12 Z M12.5,13.4 L11.1,12 L12,11.1 L13.4,12.5 Z";

        sealed class Row
        {
            public readonly Ring Ring = new Ring(48, 21, 5);
            public readonly TextBlock Percent = Label(13, true);
            public readonly TextBlock Name = Label(14, true);
            public readonly TextBlock Note = Label(13, false);
            public readonly StackPanel Panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };

            public Row(string name)
            {
                Name.Text = name;
                Percent.HorizontalAlignment = HorizontalAlignment.Center;
                Percent.VerticalAlignment = VerticalAlignment.Center;
                var dial = new Grid { Width = 48, Height = 48 };
                dial.Children.Add(Ring);
                dial.Children.Add(Percent);
                var words = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                words.Children.Add(Name);
                words.Children.Add(Note);
                Panel.Children.Add(dial);
                Panel.Children.Add(words);
            }

            public void Update(Limit limit, string note, Look look, Brush colour)
            {
                Ring.Paint(look.Track, colour);
                Ring.MoveTo(limit.Percent);
                Percent.Text = limit.Shown + "%";
                Note.Text = note;
                Percent.Foreground = Name.Foreground = look.Text;
                Note.Foreground = look.Quiet;
            }
        }

        readonly Settings settings;
        readonly Border panel = new Border { CornerRadius = new CornerRadius(28), BorderThickness = new Thickness(1), Padding = new Thickness(13), Width = 236, Margin = new Thickness(Margins), Effect = Shadow() };
        readonly Row session = new Row("Session");
        readonly Row week = new Row("Week");
        readonly StackPanel limits = new StackPanel();
        readonly StackPanel help = new StackPanel { Margin = new Thickness(5, 3, 5, 12) };
        readonly TextBlock helpTitle = Label(14, true);
        readonly TextBlock helpText = Label(13, false);
        readonly TextBlock age = Label(13, false);
        readonly TextBlock actionText = Label(13, true);
        readonly Border action = new Border { CornerRadius = new CornerRadius(14), Height = 28, Padding = new Thickness(12, 0, 12, 0), Cursor = Cursors.Hand };
        readonly Border mode = new Border { CornerRadius = new CornerRadius(14), Height = 28, Width = 28, Margin = new Thickness(0, 0, 6, 0), Cursor = Cursors.Hand };
        readonly Path modeIcon = new Path { Width = 16, Height = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Action pressed = delegate { };

        public event Action ModePressed = delegate { };

        public Card(Settings settings)
        {
            this.settings = settings;
            SizeToContent = SizeToContent.WidthAndHeight;
            limits.Children.Add(session.Panel);
            limits.Children.Add(week.Panel);
            helpText.TextWrapping = TextWrapping.Wrap;
            helpText.Margin = new Thickness(0, 3, 0, 0);
            help.Children.Add(helpTitle);
            help.Children.Add(helpText);

            actionText.VerticalAlignment = VerticalAlignment.Center;
            action.Child = actionText;
            action.MouseLeftButtonUp += (sender, e) => pressed();
            mode.Child = modeIcon;
            mode.MouseLeftButtonUp += (sender, e) => ModePressed();
            age.VerticalAlignment = VerticalAlignment.Center;
            age.Margin = new Thickness(5, 0, 0, 0);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(mode);
            buttons.Children.Add(action);
            var foot = new DockPanel();
            DockPanel.SetDock(buttons, Dock.Right);
            foot.Children.Add(buttons);
            foot.Children.Add(age);

            var stack = new StackPanel();
            stack.Children.Add(limits);
            stack.Children.Add(help);
            stack.Children.Add(foot);
            panel.Child = stack;
            Content = panel;
        }

        public void Update(Status status, Reading reading, DateTime? fullAt, bool busy, Action onPress)
        {
            bool dark = settings.IsDark();
            Look look = Theme.Card(dark);
            panel.Background = look.Ground;
            panel.BorderBrush = look.Edge;
            action.Background = mode.Background = look.Button;
            actionText.Foreground = helpTitle.Foreground = look.Text;
            helpText.Foreground = age.Foreground = look.Quiet;
            modeIcon.Fill = look.Text;
            modeIcon.Data = Geometry.Parse(dark ? Sun : Moon);
            mode.ToolTip = dark ? "Switch to light" : "Switch to dark";
            pressed = onPress;

            limits.Visibility = reading == null ? Visibility.Collapsed : Visibility.Visible;
            help.Visibility = reading == null ? Visibility.Visible : Visibility.Collapsed;
            if (reading != null)
            {
                session.Update(reading.Session, SessionNote(reading.Session, fullAt), look, look.Session);
                week.Update(reading.Week, WeekNote(reading.Week), look, look.Week);
                age.Text = busy ? "Checking" : Words.Ago(reading.At);
                actionText.Text = "Check now";
                return;
            }

            age.Text = "";
            switch (status)
            {
                case Status.NotInstalled:
                    Explain("Install Claude Code", "The meter reads your usage from it, and it isn't on this PC yet.", "Show me how");
                    break;
                case Status.SignedOut:
                    Explain("Sign in to Claude Code", "Use the account that has your Claude plan.", "Sign in");
                    break;
                case Status.Failed:
                    Explain("Can't read your usage", "It will keep trying by itself.", "Check now");
                    break;
                default:
                    Explain("Checking your usage", "This takes a few seconds.", "Check now");
                    break;
            }
        }

        public void ShowBeside(Bubble bubble)
        {
            if (!IsVisible)
            {
                Opacity = 0;
                Show();
            }
            UpdateLayout();
            Place(bubble);
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 130 : 0)));
        }

        public void Place(Bubble bubble)
        {
            double scale = Native.Scale(this);
            Int32Rect anchor = Native.Bounds(bubble);
            Int32Rect mine = Native.Bounds(this);
            var area = Native.WorkArea(anchor);
            int margin = (int)(Margins * scale);
            int overlap = (int)(28 * scale);
            int x = anchor.X - mine.Width + overlap;
            if (x + margin < area.Left) x = anchor.X + anchor.Width - overlap;
            int y = anchor.Y + anchor.Height - mine.Height;
            y = Math.Max(area.Top - margin / 2, Math.Min(y, area.Bottom - mine.Height + margin / 2));
            Native.Move(this, x, y);
        }

        void Explain(string title, string text, string button)
        {
            helpTitle.Text = title;
            helpText.Text = text;
            actionText.Text = button;
        }

        static string SessionNote(Limit limit, DateTime? fullAt)
        {
            if (limit.ResetsAt == null) return "not started";
            if (limit.Full) return "back at " + Words.When(limit.ResetsAt.Value);
            if (fullAt != null) return "full by " + Words.When(fullAt.Value);
            return "resets " + Words.When(limit.ResetsAt.Value);
        }

        static string WeekNote(Limit limit)
        {
            if (limit.ResetsAt == null) return "not started";
            return (limit.Full ? "back " : "resets ") + Words.When(limit.ResetsAt.Value);
        }
    }
}
