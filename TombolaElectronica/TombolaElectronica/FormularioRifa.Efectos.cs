using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace TombolaElectronica
{
    // Visual effects only (spinning drum, reveal pop, confetti). No raffle logic here.
    public partial class FormularioRifa
    {
        static readonly Random _rnd = new Random();

        /// <summary>Spins the drum: fast while drawing, slow when idle.</summary>
        private void SetSpinning(bool fast)
        {
            double start = drumRot.Angle % 360;
            drumRot.BeginAnimation(RotateTransform.AngleProperty, null);
            drumRot.Angle = start;
            var anim = new DoubleAnimation(start, start + 360, TimeSpan.FromSeconds(fast ? 0.9 : 24))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            drumRot.BeginAnimation(RotateTransform.AngleProperty, anim);
        }

        /// <summary>Reveal effect when a draw finishes: pop the result and, for a winner, throw confetti.</summary>
        private void Celebrar(bool ganador)
        {
            Pop(ganador ? scaleGanador : scalePremio);
            if (ganador)
                Confetti();
        }

        private static void Pop(ScaleTransform st)
        {
            var anim = new DoubleAnimation(0.7, 1.0, TimeSpan.FromMilliseconds(650))
            {
                EasingFunction = new ElasticEase { Oscillations = 2, Springiness = 4, EasingMode = EasingMode.EaseOut }
            };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        private void Confetti()
        {
            confetti.Children.Clear();
            double w = confetti.ActualWidth, h = confetti.ActualHeight;
            if (w < 50 || h < 50) return;

            Brush[] palette =
            {
                (Brush)FindResource("RicaRed"),
                (Brush)FindResource("RicaBlue"),
                new SolidColorBrush(Color.FromRgb(0xF5, 0xB3, 0x01)),
                new SolidColorBrush(Color.FromRgb(0x7F, 0xA2, 0xF0))
            };

            for (int i = 0; i < 90; i++)
            {
                var piece = new Rectangle
                {
                    Width = 7 + _rnd.Next(6),
                    Height = 12 + _rnd.Next(8),
                    Fill = palette[_rnd.Next(palette.Length)],
                    RadiusX = 2,
                    RadiusY = 2,
                    RenderTransformOrigin = new Point(0.5, 0.5)
                };
                var rot = new RotateTransform(_rnd.Next(360));
                piece.RenderTransform = rot;
                Canvas.SetLeft(piece, _rnd.NextDouble() * w);
                Canvas.SetTop(piece, -30);
                confetti.Children.Add(piece);

                var begin = TimeSpan.FromMilliseconds(_rnd.Next(0, 500));
                var dur = TimeSpan.FromMilliseconds(1600 + _rnd.Next(1400));

                piece.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(-30, h + 30, dur)
                {
                    BeginTime = begin,
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                });
                piece.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(
                    Canvas.GetLeft(piece), Canvas.GetLeft(piece) + _rnd.Next(-80, 80), dur) { BeginTime = begin });
                rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(
                    rot.Angle, rot.Angle + _rnd.Next(-720, 720), dur) { BeginTime = begin });
                piece.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500))
                {
                    BeginTime = begin + dur - TimeSpan.FromMilliseconds(500)
                });
            }

            var cleanup = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            cleanup.Tick += (s, e) =>
            {
                cleanup.Stop();
                confetti.Children.Clear();
            };
            cleanup.Start();
        }
    }
}
