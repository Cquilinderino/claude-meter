using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace ClaudeMeter
{
    static class ClaudeCode
    {
        const string Common = "--output-format stream-json --verbose --no-session-persistence --strict-mcp-config";
        const string Ask = "{\"type\":\"control_request\",\"request_id\":\"meter\",\"request\":{\"subtype\":\"get_usage\",\"skip_behaviors\":true}}\n";
        const int Patience = 45000;

        public static CheckResult Check()
        {
            string program = Find();
            if (program == null) return new CheckResult(Status.NotInstalled, null);
            try
            {
                CheckResult result = ReadControl(Run(program, "-p --input-format stream-json " + Common, Ask, "\"control_response\""));
                return result ?? ReadReport(Run(program, "-p /usage " + Common, null, "\"usage_report\""));
            }
            catch (Exception)
            {
                return new CheckResult(Status.Failed, null);
            }
        }

        public static void SignIn()
        {
            string program = Find();
            if (program == null) return;
            Process.Start(new ProcessStartInfo(program, "auth login") { UseShellExecute = true });
        }

        static string Find()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var folders = new List<string> { Path.Combine(home, ".local", "bin") };
            foreach (EnvironmentVariableTarget target in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
            {
                string paths = Environment.GetEnvironmentVariable("PATH", target) ?? "";
                folders.AddRange(paths.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            }
            folders.Add(Path.Combine(roaming, "npm"));

            foreach (string name in new[] { "claude.exe", "claude.cmd" })
            {
                foreach (string folder in folders)
                {
                    try
                    {
                        string path = Path.Combine(Environment.ExpandEnvironmentVariables(folder.Trim().Trim('"')), name);
                        if (Path.IsPathRooted(path) && File.Exists(path)) return path;
                    }
                    catch (ArgumentException)
                    {
                        continue;
                    }
                }
            }
            return null;
        }

        static string Run(string program, string arguments, string input, string wanted)
        {
            bool script = program.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
            var start = new ProcessStartInfo
            {
                FileName = script ? "cmd.exe" : program,
                Arguments = script ? "/d /s /c \"\"" + program + "\" " + arguments + "\"" : arguments,
                WorkingDirectory = Settings.Folder,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            start.EnvironmentVariables.Remove("ANTHROPIC_API_KEY");

            string found = null;
            using (var done = new ManualResetEvent(false))
            using (var process = new Process { StartInfo = start })
            {
                process.OutputDataReceived += (sender, line) =>
                {
                    if (line.Data == null) Signal(done);
                    else if (found == null && line.Data.Contains(wanted))
                    {
                        found = line.Data;
                        Signal(done);
                    }
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                Stream pipe = process.StandardInput.BaseStream;
                if (input != null)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(input);
                    pipe.Write(bytes, 0, bytes.Length);
                    pipe.Flush();
                    done.WaitOne(Patience);
                }
                pipe.Close();
                if (input == null) done.WaitOne(Patience);
                if (!process.WaitForExit(4000)) Stop(process);
            }
            return found;
        }

        static void Signal(ManualResetEvent done)
        {
            try
            {
                done.Set();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        static void Stop(Process process)
        {
            try
            {
                process.Kill();
            }
            catch (Exception)
            {
            }
        }

        static CheckResult ReadControl(string line)
        {
            if (line == null) return new CheckResult(Status.Failed, null);
            Dictionary<string, object> envelope = Child(Parse(line), "response");
            if (envelope == null || Text(envelope, "subtype") != "success") return null;

            Dictionary<string, object> body = Child(envelope, "response");
            if (body == null) return null;
            object available;
            if (body.TryGetValue("rate_limits_available", out available) && Equals(available, false)) return new CheckResult(Status.SignedOut, null);

            Dictionary<string, object> limits = Child(body, "rate_limits");
            if (limits == null) return new CheckResult(Status.Failed, null);
            Limit session = ReadWindow(Child(limits, "five_hour"));
            Limit week = ReadWindow(Child(limits, "seven_day"));
            if (session == null && week == null) return null;
            return Ready(session, week);
        }

        static CheckResult ReadReport(string line)
        {
            if (line == null) return new CheckResult(Status.Failed, null);
            Dictionary<string, object> limits = Child(Child(Parse(line), "usage_report"), "rate_limits");
            object rows;
            if (limits == null || !limits.TryGetValue("limits", out rows)) return new CheckResult(Status.Failed, null);

            Limit session = null;
            Limit week = null;
            foreach (object item in rows as object[] ?? new object[0])
            {
                var row = item as Dictionary<string, object>;
                string kind = Text(row, "kind");
                if (kind == "session") session = ReadRow(row, "percent");
                if (kind == "weekly_all") week = ReadRow(row, "percent");
            }
            if (session == null && week == null) return new CheckResult(Status.Failed, null);
            return Ready(session, week);
        }

        static CheckResult Ready(Limit session, Limit week)
        {
            return new CheckResult(Status.Ready, new Reading { Session = session ?? new Limit(), Week = week ?? new Limit() });
        }

        static Limit ReadWindow(Dictionary<string, object> window)
        {
            if (window == null) return null;
            Limit limit = ReadRow(window, "utilization");
            double precise;
            if (limit.Percent < 100 && Number(window, "utilization_precise", out precise)) limit.Percent = Math.Min(precise, 99.9);
            return limit;
        }

        static Limit ReadRow(Dictionary<string, object> row, string field)
        {
            double percent;
            Number(row, field, out percent);
            return new Limit { Percent = percent, ResetsAt = Time(Text(row, "resets_at")) };
        }

        static Dictionary<string, object> Parse(string json)
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json) as Dictionary<string, object>;
        }

        static Dictionary<string, object> Child(Dictionary<string, object> parent, string key)
        {
            object value;
            return parent != null && parent.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        }

        static string Text(Dictionary<string, object> parent, string key)
        {
            object value;
            return parent != null && parent.TryGetValue(key, out value) ? value as string : null;
        }

        static bool Number(Dictionary<string, object> parent, string key, out double number)
        {
            object value;
            number = 0;
            if (parent == null || !parent.TryGetValue(key, out value) || value == null) return false;
            number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
            return true;
        }

        static DateTime? Time(string text)
        {
            DateTimeOffset time;
            if (text == null || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out time)) return null;
            return time.LocalDateTime;
        }
    }
}
