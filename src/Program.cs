using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ClaudeMeter
{
    sealed class Program : Application
    {
        const string UsagePage = "https://claude.ai/settings/usage";
        const string SetupPage = "https://code.claude.com/docs/en/setup#install-claude-code";
        static readonly int[] RetryMinutes = { 5, 10, 20, 30 };

        readonly Settings settings = Settings.Load();
        readonly Pace pace = new Pace();
        readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        readonly DispatcherTimer closing = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        Bubble bubble;
        Card card;
        Tray tray;
        Alerts alerts;
        Status status = Status.Checking;
        Reading reading;
        DateTime next = DateTime.MinValue;
        DateTime last = DateTime.MinValue;
        int failures;
        bool busy;

        [STAThread]
        static void Main()
        {
            bool first;
            using (var single = new Mutex(true, "ClaudeMeter.Single", out first))
            {
                if (!first) return;
                new Program().Run();
                GC.KeepAlive(single);
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            List<Entry> entries = Entries();
            bubble = new Bubble(settings) { ContextMenu = null };
            card = new Card(settings);
            tray = new Tray(entries, () => ShowBubble(true));
            alerts = new Alerts((title, text) =>
            {
                if (settings.Alerts) tray.Notify(title, text);
            });

            bubble.ContextMenu = Menu.ForBubble(entries);
            bubble.ContextMenuOpening += (sender, args) => card.Hide();
            bubble.MouseEnter += (sender, args) => OpenCard();
            bubble.MouseLeave += (sender, args) => closing.Start();
            card.MouseEnter += (sender, args) => closing.Stop();
            card.MouseLeave += (sender, args) => closing.Start();
            bubble.Clicked += OpenCard;
            bubble.Dragged += OpenCard;
            bubble.PreviewMouseLeftButtonDown += (sender, args) => card.Hide();
            card.ModePressed += () => SetMode(settings.IsDark() ? "light" : "dark");
            closing.Tick += (sender, args) =>
            {
                closing.Stop();
                if (!bubble.IsMouseOver && !card.IsMouseOver) card.Hide();
            };
            clock.Tick += (sender, args) => Tick();

            SystemEvents.UserPreferenceChanged += OnPreference;
            SystemEvents.DisplaySettingsChanged += OnDisplay;
            SystemEvents.PowerModeChanged += OnPower;

            Render();
            bubble.Show();
            clock.Start();
            Check();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnPreference;
            SystemEvents.DisplaySettingsChanged -= OnDisplay;
            SystemEvents.PowerModeChanged -= OnPower;
            tray.Dispose();
            base.OnExit(e);
        }

        List<Entry> Entries()
        {
            return new List<Entry>
            {
                new Entry("Check now", CheckByHand, null),
                new Entry("Open Claude's usage page", () => Open(UsagePage), null),
                null,
                new Entry("Light", () => SetMode("light"), () => settings.Mode == "light"),
                new Entry("Dark", () => SetMode("dark"), () => settings.Mode == "dark"),
                new Entry("Match Windows", () => SetMode("windows"), () => settings.Mode == "windows"),
                null,
                new Entry("Alerts", ToggleAlerts, () => settings.Alerts),
                new Entry("Start with Windows", () => Settings.StartsWithWindows = !Settings.StartsWithWindows, () => Settings.StartsWithWindows),
                new Entry("Show bubble", () => ShowBubble(!bubble.IsVisible), () => bubble.IsVisible),
                new Entry("Move to corner", MoveToCorner, null),
                null,
                new Entry("Quit", Shutdown, null)
            };
        }

        void Tick()
        {
            if (bubble.IsVisible) Native.KeepOnTop(bubble);
            if (card.IsVisible) Native.KeepOnTop(card);
            if (DateTime.Now >= next) Check();
            else if (card.IsVisible || Stale()) Render();
        }

        void Check()
        {
            if (busy) return;
            busy = true;
            last = DateTime.Now;
            ThreadPool.QueueUserWorkItem(state =>
            {
                CheckResult result = ClaudeCode.Check();
                Dispatcher.BeginInvoke(new Action(() => Accept(result)));
            });
        }

        void CheckByHand()
        {
            if (DateTime.Now - last > TimeSpan.FromSeconds(20)) Check();
            Render();
        }

        void Accept(CheckResult result)
        {
            busy = false;
            status = result.Status;
            DateTime now = DateTime.Now;
            if (result.Status == Status.Ready)
            {
                failures = 0;
                reading = result.Reading;
                pace.Add(reading);
                alerts.Look(reading, pace.FullAt(reading.Session));
                next = now.AddMinutes(5);
                foreach (Limit limit in new[] { reading.Session, reading.Week })
                {
                    if (limit.ResetsAt == null) continue;
                    DateTime afterReset = limit.ResetsAt.Value.AddSeconds(20);
                    if (afterReset > now && afterReset < next) next = afterReset;
                }
            }
            else if (result.Status == Status.Failed)
            {
                next = now.AddMinutes(RetryMinutes[Math.Min(failures, RetryMinutes.Length - 1)]);
                failures++;
            }
            else
            {
                reading = null;
                next = now.AddSeconds(result.Status == Status.NotInstalled ? 10 : 30);
            }
            tray.Update(reading);
            Render();
        }

        void Render()
        {
            bubble.Update(status, reading, Stale());
            card.Update(status, reading, reading == null ? null : pace.FullAt(reading.Session), busy, Press);
            if (card.IsVisible)
            {
                card.UpdateLayout();
                card.Place(bubble);
            }
        }

        void Press()
        {
            if (reading == null && status == Status.NotInstalled) Open(SetupPage);
            else if (reading == null && status == Status.SignedOut) ClaudeCode.SignIn();
            else CheckByHand();
        }

        bool Stale()
        {
            return reading != null && DateTime.Now - reading.At > TimeSpan.FromMinutes(12);
        }

        void OpenCard()
        {
            closing.Stop();
            Render();
            card.ShowBeside(bubble);
        }

        void SetMode(string mode)
        {
            settings.Mode = mode;
            settings.Save();
            Render();
        }

        void ToggleAlerts()
        {
            settings.Alerts = !settings.Alerts;
            settings.Save();
        }

        void ShowBubble(bool visible)
        {
            card.Hide();
            if (!visible)
            {
                bubble.Hide();
                return;
            }
            bubble.Show();
            bubble.KeepOnScreen();
            Native.KeepOnTop(bubble);
        }

        void MoveToCorner()
        {
            ShowBubble(true);
            bubble.MoveToCorner();
        }

        void OnPreference(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General) Dispatcher.BeginInvoke(new Action(Render));
        }

        void OnDisplay(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(bubble.KeepOnScreen));
        }

        void OnPower(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) next = DateTime.Now.AddSeconds(15);
        }

        static void Open(string address)
        {
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
        }
    }
}
