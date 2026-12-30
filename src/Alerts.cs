using System;

namespace ClaudeMeter
{
    sealed class Alerts
    {
        sealed class Memory
        {
            public DateTime? Window;
            public int Level;
            public bool PaceSaid;
        }

        readonly Memory session = new Memory();
        readonly Memory week = new Memory();
        readonly Action<string, string> notify;

        public Alerts(Action<string, string> notify)
        {
            this.notify = notify;
        }

        public void Look(Reading reading, DateTime? fullAt)
        {
            bool said = Judge("Session", reading.Session, session);
            if (Judge("Week", reading.Week, week)) said = true;
            if (fullAt == null || session.PaceSaid || said) return;
            session.PaceSaid = true;
            notify("Your session is filling fast", "At this pace it's full by " + Words.When(fullAt.Value) + ". It resets at " + Words.When(reading.Session.ResetsAt.Value) + ".");
        }

        bool Judge(string name, Limit limit, Memory memory)
        {
            if (memory.Window == null || limit.ResetsAt == null || Math.Abs((limit.ResetsAt.Value - memory.Window.Value).TotalMinutes) > 30)
            {
                memory.Window = limit.ResetsAt;
                memory.Level = 0;
                memory.PaceSaid = false;
            }
            int level = limit.Full ? 3 : limit.Shown >= 90 ? 2 : limit.Shown >= 75 ? 1 : 0;
            if (level <= memory.Level) return false;
            memory.Level = level;
            string reset = limit.ResetsAt == null ? "" : (level == 3 ? "You're back " : "Resets ") + Words.When(limit.ResetsAt.Value) + ".";
            notify(level == 3 ? name + " limit used up" : name + " limit at " + limit.Shown + "%", reset);
            return true;
        }
    }
}
