using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ClaudeMeter
{
    abstract class Floating : Window
    {
        public const double Margins = 20;

        protected Floating()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            UseLayoutRounding = false;
            FontFamily = Theme.Font;
            Title = "Claude Meter";
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            SourceInitialized += (sender, e) => Native.HideFromTaskSwitcher(this);
        }

        protected static DropShadowEffect Shadow()
        {
            return new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Direction = 270, Opacity = 0.26, Color = Color.FromRgb(20, 20, 19) };
        }

        protected static TextBlock Label(double size, bool strong)
        {
            var label = new TextBlock
            {
                FontSize = size,
                FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal
            };
            Typography.SetNumeralAlignment(label, FontNumeralAlignment.Tabular);
            return label;
        }
    }
}
