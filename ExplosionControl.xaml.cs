using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Biltek.MultiTool
{
    /// <summary>
    /// Interaction logic for ExplosionControl.xaml
    /// </summary>
    public partial class ExplosionControl : UserControl
    {
        private readonly Random _rnd = new Random();
        public ExplosionControl()
        {
            InitializeComponent();
        }
        public void Explode(Point center, double maxRadius = 260, int particleCount = 60)
        {
            CreateFlash(center, maxRadius * 0.6);

            for (int i = 0; i < particleCount; i++)
            {
                CreateParticle(center, maxRadius);
            }

            CreateShockwave(center, maxRadius);
        }

        private void CreateFlash(Point center, double radius)
        {
            var flash = new Ellipse
            {
                Width = 40,
                Height = 40,
                Fill = new RadialGradientBrush
                {
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Colors.White, 0),
                        new GradientStop(Color.FromArgb(255, 255, 200, 0), 0.4),
                        new GradientStop(Color.FromArgb(0, 255, 100, 0), 1)
                    }
                }
            };

            Canvas.SetLeft(flash, center.X - flash.Width / 2);
            Canvas.SetTop(flash, center.Y - flash.Height / 2);
            RootCanvas.Children.Add(flash);

            var scaleTransform = new ScaleTransform(1, 1, flash.Width / 2, flash.Height / 2);
            flash.RenderTransform = scaleTransform;

            var scaleAnim = new DoubleAnimation(1, radius / 5, TimeSpan.FromMilliseconds(350))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(450))
            {
                BeginTime = TimeSpan.FromMilliseconds(120)
            };

            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            flash.BeginAnimation(UIElement.OpacityProperty, fadeAnim);

            fadeAnim.Completed += (s, e) => RootCanvas.Children.Remove(flash);
        }

        private void CreateParticle(Point center, double maxRadius)
        {
            double size = _rnd.Next(8, 26);
            var colors = new[]
            {
                Color.FromRgb(255, 200, 0),
                Color.FromRgb(255, 120, 0),
                Color.FromRgb(255, 60, 0),
                Color.FromRgb(120, 120, 120), // duman
            };

            var particle = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(colors[_rnd.Next(colors.Length)])
            };

            Canvas.SetLeft(particle, center.X);
            Canvas.SetTop(particle, center.Y);
            RootCanvas.Children.Add(particle);

            double angle = _rnd.NextDouble() * Math.PI * 2;
            double distance = maxRadius * (0.4 + _rnd.NextDouble() * 0.6);
            double targetX = center.X + Math.Cos(angle) * distance;
            double targetY = center.Y + Math.Sin(angle) * distance;

            var transform = new TranslateTransform();
            particle.RenderTransform = transform;

            int duration = _rnd.Next(700, 1200);

            var xAnim = new DoubleAnimation(0, targetX - center.X, TimeSpan.FromMilliseconds(duration))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var yAnim = new DoubleAnimation(0, targetY - center.Y, TimeSpan.FromMilliseconds(duration))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(duration))
            {
                BeginTime = TimeSpan.FromMilliseconds(duration * 0.3)
            };

            transform.BeginAnimation(TranslateTransform.XProperty, xAnim);
            transform.BeginAnimation(TranslateTransform.YProperty, yAnim);
            particle.BeginAnimation(UIElement.OpacityProperty, fadeAnim);

            fadeAnim.Completed += (s, e) => RootCanvas.Children.Remove(particle);
        }

        private void CreateShockwave(Point center, double maxRadius)
        {
            var ring = new Ellipse
            {
                Width = 20,
                Height = 20,
                Stroke = new SolidColorBrush(Color.FromArgb(180, 255, 180, 0)),
                StrokeThickness = 8,
                Fill = null
            };

            Canvas.SetLeft(ring, center.X - ring.Width / 2);
            Canvas.SetTop(ring, center.Y - ring.Height / 2);
            RootCanvas.Children.Add(ring);

            var scaleTransform = new ScaleTransform(1, 1, ring.Width / 2, ring.Height / 2);
            ring.RenderTransform = scaleTransform;

            var scaleAnim = new DoubleAnimation(1, maxRadius / 3, TimeSpan.FromMilliseconds(650))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(650));

            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            ring.BeginAnimation(UIElement.OpacityProperty, fadeAnim);

            fadeAnim.Completed += (s, e) => RootCanvas.Children.Remove(ring);
        }
    }
}
