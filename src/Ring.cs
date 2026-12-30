using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ClaudeMeter
{
    sealed class Ring : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(Ring), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        readonly double radius;
        readonly double thickness;
        Brush track = Brushes.Transparent;
        Brush fill = Brushes.Transparent;

        public Ring(double size, double radius, double thickness)
        {
            Width = Height = size;
            this.radius = radius;
            this.thickness = thickness;
            IsHitTestVisible = false;
        }

        public void Paint(Brush trackBrush, Brush fillBrush)
        {
            track = trackBrush;
            fill = fillBrush;
            InvalidateVisual();
        }

        public void MoveTo(double percent)
        {
            double target = Math.Max(0, Math.Min(100, percent));
            if (!SystemParameters.ClientAreaAnimation)
            {
                BeginAnimation(ValueProperty, null);
                SetValue(ValueProperty, target);
                return;
            }
            BeginAnimation(ValueProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(450))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        protected override void OnRender(DrawingContext context)
        {
            var centre = new Point(Width / 2, Height / 2);
            double value = (double)GetValue(ValueProperty);
            context.DrawEllipse(null, new Pen(track, thickness), centre, radius, radius);
            if (value <= 0) return;

            var pen = new Pen(fill, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (value >= 99.95)
            {
                context.DrawEllipse(null, pen, centre, radius, radius);
                return;
            }

            double angle = value / 100 * 2 * Math.PI;
            var end = new Point(centre.X + radius * Math.Sin(angle), centre.Y - radius * Math.Cos(angle));
            var arc = new StreamGeometry();
            using (StreamGeometryContext path = arc.Open())
            {
                path.BeginFigure(new Point(centre.X, centre.Y - radius), false, false);
                path.ArcTo(end, new Size(radius, radius), 0, value > 50, SweepDirection.Clockwise, true, false);
            }
            arc.Freeze();
            context.DrawGeometry(null, pen, arc);
        }
    }
}
