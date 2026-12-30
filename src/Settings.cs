using System;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace ClaudeMeter
{
    public sealed class Settings
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "ClaudeMeter";

        public static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeMeter");

        public string Mode { get; set; }
        public bool Alerts { get; set; }
        public bool Placed { get; set; }
        public int X { get; set; }
        public int Y { get; set; }

        public Settings()
        {
            Mode = "windows";
            Alerts = true;
        }

        public bool IsDark()
        {
            return Mode == "dark" || (Mode == "windows" && Theme.WindowsIsDark());
        }

        public static Settings Load()
        {
            Directory.CreateDirectory(Folder);
            try
            {
                return new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
            }
            catch (Exception)
            {
                return new Settings();
            }
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        public static bool StartsWithWindows
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return key != null && string.Equals(key.GetValue(RunName) as string, Command, StringComparison.OrdinalIgnoreCase);
                }
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(RunName, Command);
                    else key.DeleteValue(RunName, false);
                }
            }
        }

        static string FilePath
        {
            get { return Path.Combine(Folder, "settings.json"); }
        }

        static string Command
        {
            get { return "\"" + Assembly.GetExecutingAssembly().Location + "\""; }
        }
    }
}
