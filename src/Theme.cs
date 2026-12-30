using System;
using System.Windows.Media;
using Microsoft.Win32;

namespace ClaudeMeter
{
    sealed class Look
    {
        public Brush Ground, Text, Quiet, Track, Session, Week, Edge, Button;
    }

    static class Theme
    {
        const string Personalize = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        static readonly Look Ivory = Make("#FAF9F5", "#141413", "#5E5D59", "#E8E6DC", "#D97757", "#5E5D59", "#1F1F1E1D", "#E8E6DC");
        static readonly Look Charcoal = Make("#262624", "#FAF9F5", "#C2C0B6", "#4D4C48", "#D97757", "#C2C0B6", "#2EFAF9F5", "#3D3D3A");
        static readonly Look Clay = Make("#D97757", "#141413", "#141413", "#2E141413", "#141413", "#FAF9F5", "#1F1F1E1D", "#E8E6DC");
        static readonly Look Slate = Make("#141413", "#FAF9F5", "#C2C0B6", "#3D3D3A", "#D97757", "#C2C0B6", "#2EFAF9F5", "#3D3D3A");

        public static FontFamily Font
        {
            get { return font ?? (font = new FontFamily(new Uri("pack://application:,,,/"), "./fonts/#Figtree, Segoe UI")); }
        }

        static FontFamily font;

        public static Look Bubble(bool dark, double fullest)
        {
            if (fullest >= 90) return dark ? Ivory : Slate;
            if (fullest >= 75) return Clay;
            return Card(dark);
        }

        public static Look Card(bool dark)
        {
            return dark ? Charcoal : Ivory;
        }

        public static bool WindowsIsDark()
        {
            try
            {
                object value = Registry.GetValue(Personalize, "AppsUseLightTheme", 1);
                return value is int && (int)value == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static Look Make(string ground, string text, string quiet, string track, string session, string week, string edge, string button)
        {
            return new Look
            {
                Ground = Paint(ground),
                Text = Paint(text),
                Quiet = Paint(quiet),
                Track = Paint(track),
                Session = Paint(session),
                Week = Paint(week),
                Edge = Paint(edge),
                Button = Paint(button)
            };
        }

        static Brush Paint(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }
}
