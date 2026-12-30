using System;
using System.Collections.Generic;
using System.Globalization;

namespace ClaudeMeter
{
    enum Status { Checking, Ready, NotInstalled, SignedOut, Failed }

    sealed class Limit
    {
        public double Percent;
        public DateTime? ResetsAt;

        public int Shown
        {
            get { return (int)Math.Floor(Percent + 0.0001); }
        }

        public bool Full
        {
            get { return Shown >= 100; }
        }
    }

    sealed class Reading
    {
        public Limit Session = new Limit();
        public Limit Week = new Limit();
        public DateTime At = DateTime.Now;

        public bool WeekIsFuller
        {
            get { return Week.Percent > Session.Percent; }
        }

        public Limit Fullest
        {
            get { return WeekIsFuller ? Week : Session; }
        }
    }

    sealed class CheckResult
    {
        public Status Status;
        public Reading Reading;

        public CheckResult(Status status, Reading reading)
        {
            Status = status;
            Reading = reading;
        }
    }

    sealed class Pace
    {
        static readonly TimeSpan SessionLength = TimeSpan.FromHours(5);
        readonly List<KeyValuePair<DateTime, double>> samples = new List<KeyValuePair<DateTime, double>>();

        public void Add(Reading reading)
        {
            if (samples.Count > 0 && reading.Session.Percent < samples[samples.Count - 1].Value) samples.Clear();
            samples.Add(new KeyValuePair<DateTime, double>(reading.At, reading.Session.Percent));
            samples.RemoveAll(sample => reading.At - sample.Key > TimeSpan.FromMinutes(60));
        }

        public DateTime? FullAt(Limit session)
        {
            if (session.ResetsAt == null || session.Percent < 50 || session.Full || samples.Count == 0) return null;

            KeyValuePair<DateTime, double> first = samples[0];
            KeyValuePair<DateTime, double> last = samples[samples.Count - 1];
            double span = (last.Key - first.Key).TotalMinutes;
            double elapsed = (last.Key - (session.ResetsAt.Value - SessionLength)).TotalMinutes;
            double perMinute = 0;
            if (span >= 15) perMinute = (last.Value - first.Value) / span;
            else if (elapsed >= 20) perMinute = session.Percent / elapsed;
            if (perMinute <= 0) return null;

            DateTime full = last.Key.AddMinutes((100 - session.Percent) / perMinute);
            return full < session.ResetsAt.Value ? full : (DateTime?)null;
        }
    }

    static class Words
    {
        public static string When(DateTime time)
        {
            DateTime rounded = Round(time);
            bool soon = rounded - DateTime.Now < TimeSpan.FromHours(20);
            string clock = Format(rounded, rounded.Minute == 0 ? "h tt" : "h:mm tt").ToLowerInvariant();
            return soon ? clock : Format(rounded, "ddd") + " " + clock;
        }

        public static string Short(DateTime time)
        {
            DateTime rounded = Round(time);
            if (rounded - DateTime.Now >= TimeSpan.FromHours(20)) return Format(rounded, "ddd");
            return rounded.Minute == 0 ? Format(rounded, "h tt").ToLowerInvariant() : Format(rounded, "h:mm");
        }

        public static string Ago(DateTime time)
        {
            int minutes = (int)(DateTime.Now - time).TotalMinutes;
            if (minutes < 1) return "Just now";
            if (minutes < 60) return minutes + " min ago";
            return minutes / 60 + " hr ago";
        }

        static DateTime Round(DateTime time)
        {
            DateTime shifted = time.AddSeconds(30);
            return new DateTime(shifted.Year, shifted.Month, shifted.Day, shifted.Hour, shifted.Minute, 0);
        }

        static string Format(DateTime time, string pattern)
        {
            return time.ToString(pattern, CultureInfo.InvariantCulture);
        }
    }
}
