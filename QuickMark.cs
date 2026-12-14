using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace QuickAI
{
    internal sealed class QuickMark : FrameworkElement
    {
        // Shared with the program icon. These are the only palette values.
        private const int GraphiteTop = 0x2C3A56;
        private const int Graphite = 0x232F49;
        private const int Accent = 0x435ED1;
        private const int White = 0xFFFFFF;

        private static readonly DependencyProperty PhaseProperty = DependencyProperty.Register(
            "Phase", typeof(double), typeof(QuickMark),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        private static readonly DependencyProperty MotionProperty = DependencyProperty.Register(
            "Motion", typeof(bool), typeof(QuickMark), new PropertyMetadata(true, SettingsChanged));
        private static readonly DependencyProperty ContrastProperty = DependencyProperty.Register(
            "Contrast", typeof(bool), typeof(QuickMark), new PropertyMetadata(false, SettingsChanged));

        private string mood = "idle";
        private bool preview;
        private bool attached;
        private bool running;
        private double still;

        internal QuickMark()
        {
            ClipToBounds = true;
            IsHitTestVisible = false;
            Focusable = false;
            // Dynamic system resources track changes without static event handlers.
            SetResourceReference(MotionProperty, SystemParameters.ClientAreaAnimationKey);
            SetResourceReference(ContrastProperty, SystemParameters.HighContrastKey);
            Loaded += delegate { attached = true; Sync(); };
            Unloaded += delegate { attached = false; Sync(); };
            IsVisibleChanged += delegate { Sync(); };
        }

        private static void SettingsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            var mark = (QuickMark)sender;
            mark.Sync();
            mark.InvalidateVisual();
        }

        private bool CanAnimate
        {
            get { return !preview && attached && IsVisible && (bool)GetValue(MotionProperty) && !(bool)GetValue(ContrastProperty); }
        }

        private void Sync()
        {
            bool loop = CanAnimate && mood == "thinking";
            if (loop && running) return;
            running = loop;
            if (loop)
            {
                var beat = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1260)) {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                Timeline.SetDesiredFrameRate(beat, 30);
                BeginAnimation(PhaseProperty, beat);
            }
            else BeginAnimation(PhaseProperty, null);
        }

        private static string Known(string value)
        {
            return value == "draft" || value == "thinking" || value == "ready" || value == "error" ? value : "idle";
        }

        internal void SetMood(string value)
        {
            value = Known(value);
            if (!preview && mood == value) return;
            preview = false;
            mood = value;
            Sync();
            InvalidateVisual();
        }

        internal void Greet()
        {
            if (!CanAnimate || running || mood != "ready") return;
            BeginAnimation(PhaseProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(190)) {
                FillBehavior = FillBehavior.Stop
            });
        }

        // Deterministic single frame for offline renders. SetMood returns to live operation.
        internal void Pose(string mood, double phase)
        {
            this.mood = Known(mood);
            preview = true;
            still = Double.IsNaN(phase) ? 0 : Math.Max(0, Math.Min(1, phase));
            Sync();
            InvalidateVisual();
        }

        private static Color ColorOf(int hex)
        {
            return Color.FromRgb((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);
        }

        private static Geometry Outline()
        {
            var outline = Geometry.Parse("M2 43.5 C2 17.5 16.5 5 43 5 H57 " +
                "C83.5 5 98 17.5 98 43.5 C98 69.5 83.5 82 57 82 H43 " +
                "L25.1 95.3 C22.2 97.5 18.8 95.9 18.8 92.5 V76.8 " +
                "C7.5 70.5 2 59.4 2 43.5 Z");
            outline.Freeze();
            return outline;
        }

        private static Brush Fill(int top, int bottom)
        {
            Brush brush = top == bottom ? (Brush)new SolidColorBrush(ColorOf(top)) :
                new LinearGradientBrush(ColorOf(top), ColorOf(bottom), 80);
            brush.Freeze();
            return brush;
        }

        private static readonly Geometry Shell = Outline();
        private static readonly Brush Body = Fill(GraphiteTop, Graphite);
        private static readonly Brush Done = Fill(Accent, Accent);
        private static readonly Brush Face = Fill(White, White);

        protected override void OnRender(DrawingContext g)
        {
            double size = Math.Min(ActualWidth, ActualHeight);
            if (size <= 0) return;
            bool contrast = (bool)GetValue(ContrastProperty);
            bool animate = !contrast && (preview || CanAnimate);
            double phase = animate ? (preview ? still : (double)GetValue(PhaseProperty)) : 0;
            Brush face = contrast ? SystemColors.WindowBrush : Face;
            Brush shell = contrast ? SystemColors.WindowTextBrush : mood == "ready" ? Done : Body;

            g.PushTransform(new MatrixTransform(size / 100, 0, 0, size / 100, (ActualWidth-size)/2, (ActualHeight-size)/2));
            g.DrawGeometry(shell, null, Shell);
            if (mood == "ready" && phase > 0)
            {
                // Settle from the waiting color to the final filled mark once.
                g.PushOpacity(phase * phase);
                g.DrawGeometry(Body, null, Shell);
                g.Pop();
            }
            if (mood == "thinking")
            {
                // A stationary ellipsis, readable even when animation is disabled.
                for (int i = 0; i < 3; i++)
                {
                    double level = .68 + .32 * Math.Cos(2 * Math.PI * (phase - i * .21));
                    if (animate) g.PushOpacity(level);
                    g.DrawEllipse(face, null, new Point(30 + i * 20, 43.5), 5.8, 5.8);
                    if (animate) g.Pop();
                }
            }
            else
            {
                double width = size <= 20 ? 12.5 : 10.5;
                double height = mood == "error" ? width : 23;
                for (int i = 0; i < 2; i++)
                {
                    double x = 37.5 + i * 25;
                    g.DrawRoundedRectangle(face, null, new Rect(x - width / 2, 43.5 - height / 2, width, height),
                        width / 2, width / 2);
                }
            }
            g.Pop();
        }
    }
}
