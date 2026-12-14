using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace QuickAI
{
    internal sealed class FloatingOrb : Window
    {
        internal enum AnswerState { Idle, Generating, Ready, Interrupted }
        private readonly OrbFace face;
        private const int ExStyle = -20, ToolWindow = 0x80, AppWindow = 0x40000, NoActivate = 0x08000000;
        private const uint KeepZAndFocus = 0x0004 | 0x0010 | 0x0200;
        private const int NearestMonitor = 2;
        private readonly Action restore;
        private readonly DispatcherTimer dragTimer;
        private readonly DispatcherTimer fullscreenTimer;
        private HwndSource source;
        private IntPtr handle, anchorHandle, orbMonitor;
        private int diameter = 48;
        private PixelPoint? savedCenter;
        private PixelPoint pressedAt;
        private double gripX, gripY, thresholdX, thresholdY;
        private bool holding, dragging, layoutQueued, presenting, hideForFullscreen;

        internal FloatingOrb(Action restore)
        {
            if (restore == null) throw new ArgumentNullException("restore");
            this.restore = restore;
            Title = "Knoki · 悬浮球";
            AutomationProperties.SetName(this, Title);
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowActivated = false;
            ShowInTaskbar = false;
            Topmost = true;
            Focusable = false;
            Cursor = Cursors.Hand;
            Width = Height = diameter;
            face = new OrbFace();
            Content = new Viewbox { Child = face, Stretch = Stretch.Uniform };
            SetAnswerState(AnswerState.Idle);
            dragTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(24) };
            dragTimer.Tick += TrackDrag;
            fullscreenTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) {
                Interval = TimeSpan.FromMilliseconds(300)
            };
            fullscreenTimer.Tick += CheckFullscreen;
            MouseEnter += delegate { if (!holding) face.Pose(true, false); };
            MouseLeave += delegate { if (!holding) face.Pose(false, false); };
            IsVisibleChanged += delegate {
                if (!IsVisible) { EndGesture(); face.Rest(); }
                else face.Appear();
            };
        }

        internal void SetAnswerState(AnswerState state)
        {
            face.SetState(state);
            string hint = "单击打开 Knoki，拖动调整位置";
            if (state == AnswerState.Generating) hint = "正在回答，单击查看进度";
            if (state == AnswerState.Ready) hint = "回答已完成，单击查看";
            if (state == AnswerState.Interrupted) hint = "回答未完成，单击查看";
            ((FrameworkElement)Content).ToolTip = hint;
            AutomationProperties.SetHelpText(this, hint);
        }

        internal static FrameworkElement CreateFace()
        {
            return new Viewbox { Child = new OrbFace(), Stretch = Stretch.Uniform };
        }

        // The settings preview and the actual orb use the same 48-unit drawing. Only
        // the inner plate moves so the native hit area, opacity and drag grip stay put.
        private sealed class OrbFace : Grid
        {
            private static readonly DependencyProperty ContrastProperty = DependencyProperty.Register(
                "Contrast", typeof(bool), typeof(OrbFace), new PropertyMetadata(false, SystemChanged));
            private static readonly DependencyProperty AnimationProperty = DependencyProperty.Register(
                "Animation", typeof(bool), typeof(OrbFace), new PropertyMetadata(true, SystemChanged));
            private readonly QuickMark mark = new QuickMark { Width = 31, Height = 31 };
            private readonly Ellipse shade = new Ellipse { Margin = new Thickness(.45,1.1,.45,.1) };
            private readonly Ellipse plate = new Ellipse { Margin = new Thickness(2.1,1.8,2.1,2.4) };
            private readonly Ellipse badge = new Ellipse { StrokeThickness = 1.55 };
            private readonly Path symbol = new Path { StrokeThickness = 1.45, StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            private readonly ScaleTransform zoom = new ScaleTransform();
            private readonly TranslateTransform lift = new TranslateTransform();
            private readonly Grid status = new Grid { Width = 13, Height = 13, HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0,0,5.9,5.9) };
            private AnswerState state;

            internal OrbFace()
            {
                Width = Height = 48;
                var shadow = new RadialGradientBrush();
                shadow.GradientStops.Add(new GradientStop(Color.FromArgb(56,19,35,76), .86));
                shadow.GradientStops.Add(new GradientStop(Color.FromArgb(0,19,35,76), 1));
                shade.Fill = shadow;
                Children.Add(shade);
                var transforms = new TransformGroup();
                transforms.Children.Add(zoom);
                transforms.Children.Add(lift);
                var disc = new Grid { RenderTransformOrigin = new Point(.5,.5), RenderTransform = transforms };
                disc.Children.Add(plate);
                disc.Children.Add(mark);
                status.IsHitTestVisible = false;
                status.Children.Add(badge);
                status.Children.Add(symbol);
                disc.Children.Add(status);
                Children.Add(disc);
                SetResourceReference(ContrastProperty, SystemParameters.HighContrastKey);
                SetResourceReference(AnimationProperty, SystemParameters.ClientAreaAnimationKey);
                SetState(AnswerState.Idle);
                Unloaded += delegate { Rest(); };
            }

            private static void SystemChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
            {
                var orb = (OrbFace)sender;
                orb.ApplyColors();
                if (!orb.Motion) orb.Rest();
            }

            private void ApplyColors()
            {
                bool contrast = (bool)GetValue(ContrastProperty);
                shade.Visibility = contrast ? Visibility.Hidden : Visibility.Visible;
                plate.StrokeThickness = contrast ? 1.8 : 1;
                plate.Stroke = contrast ? SystemColors.WindowTextBrush : new SolidColorBrush(Color.FromRgb(192,202,223));
                plate.Fill = contrast ? (Brush)SystemColors.WindowBrush : new LinearGradientBrush(
                    Color.FromArgb(255,255,255,255), Color.FromArgb(248,237,241,251), 68);
                badge.Stroke = contrast ? SystemColors.WindowBrush : Brushes.White;
                symbol.Stroke = contrast ? SystemColors.HighlightTextBrush : Brushes.White;
                Color accent = state == AnswerState.Ready ? Color.FromRgb(67,94,209) :
                    state == AnswerState.Interrupted ? Color.FromRgb(206,87,37) : Color.FromRgb(92,110,153);
                badge.Fill = contrast ? SystemColors.HighlightBrush : new SolidColorBrush(accent);
            }

            internal void SetState(AnswerState next)
            {
                bool completed = state != next && next == AnswerState.Ready;
                state = next;
                mark.SetMood(state == AnswerState.Generating ? "thinking" : state == AnswerState.Ready ?
                    "ready" : state == AnswerState.Interrupted ? "error" : "idle");
                status.Visibility = state == AnswerState.Idle ? Visibility.Collapsed : Visibility.Visible;
                symbol.Data = state == AnswerState.Ready ? Geometry.Parse("M3.8,6.5 L5.6,8.3 9.2,4.7") :
                    state == AnswerState.Interrupted ? Geometry.Parse("M6.5,3.7 V6.8 M6.5,9 V9.1") :
                    Geometry.Parse("M6.5,3.9 V6.5 L8.4,7.6");
                ApplyColors();
                if (completed && IsVisible && Motion) mark.Greet();
            }

            private bool Motion
            {
                get { return (bool)GetValue(AnimationProperty) && !(bool)GetValue(ContrastProperty); }
            }

            private static void Tween(Animatable part, DependencyProperty property, double target, int ms)
            {
                double start = (double)part.GetValue(property);
                part.BeginAnimation(property, null);
                part.SetValue(property, target);
                if (ms == 0 || start == target) return;
                part.BeginAnimation(property, new DoubleAnimation(start, target, TimeSpan.FromMilliseconds(ms)) {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop
                });
            }

            private void Transform(double scale, double y, int ms)
            {
                Tween(zoom, ScaleTransform.ScaleXProperty, scale, ms);
                Tween(zoom, ScaleTransform.ScaleYProperty, scale, ms);
                Tween(lift, TranslateTransform.YProperty, y, ms);
            }

            internal void Rest() { Transform(1, 0, 0); }

            internal void Appear()
            {
                if (!Motion) { Rest(); return; }
                Transform(.91, 1.25, 0);
                Transform(1, 0, 190);
            }

            internal void Pose(bool over, bool pressed)
            {
                if (!IsVisible || !Motion) { Rest(); return; }
                Transform(pressed ? .945 : 1, pressed ? .45 : over ? -.9 : 0, pressed ? 78 : 145);
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            handle = new WindowInteropHelper(this).Handle;
            source = HwndSource.FromHwnd(handle);
            int style = GetWindowLong(handle, ExStyle);
            SetWindowLong(handle, ExStyle, (style | ToolWindow | NoActivate) & ~AppWindow);
            source.AddHook(WindowProc);
        }

        internal void ShowOrb(Window anchor, int diameter, int opacityPercent, bool hideInFullscreen)
        {
            Dispatcher.VerifyAccess();
            this.diameter = Math.Max(28, Math.Min(96, diameter));
            Width = Height = this.diameter;
            Opacity = Math.Max(10, Math.Min(100, opacityPercent)) / 100.0;
            anchorHandle = anchor == null ? IntPtr.Zero : new WindowInteropHelper(anchor).Handle;
            new WindowInteropHelper(this).EnsureHandle();
            presenting = true;
            hideForFullscreen = hideInFullscreen;
            PositionOrb();
            UpdateOrbVisibility();
            if (hideForFullscreen) fullscreenTimer.Start();
            else fullscreenTimer.Stop();
        }

        internal void StopPresentation()
        {
            presenting = false;
            fullscreenTimer.Stop();
            if (IsVisible) Hide();
        }

        private void CheckFullscreen(object sender, EventArgs args)
        {
            if (!holding) UpdateOrbVisibility();
        }

        private void UpdateOrbVisibility()
        {
            if (!presenting) return;
            if (hideForFullscreen && FullscreenForeground.IsOnMonitor(orbMonitor, handle, anchorHandle))
            {
                if (IsVisible) Hide();
            }
            else if (!IsVisible)
            {
                Show();
                PositionOrb();
            }
        }

        private void PositionOrb()
        {
            IntPtr monitor = savedCenter.HasValue ? MonitorFromPoint(savedCenter.Value, NearestMonitor)
                : MonitorFromWindow(anchorHandle, NearestMonitor);
            orbMonitor = monitor;
            MonitorInfo info;
            if (!TryMonitor(monitor, out info)) return;
            double scale = MonitorScale(monitor);
            int size = Math.Max(1, (int)Math.Round(diameter * scale));
            int x = savedCenter.HasValue ? savedCenter.Value.X - size / 2 :
                info.Work.Right - size - (int)Math.Round(14 * scale);
            int y = savedCenter.HasValue ? savedCenter.Value.Y - size / 2 :
                info.Work.Top + (info.Work.Bottom - info.Work.Top - size) / 2;
            Place(info.Work, x, y, size, savedCenter.HasValue);
        }

        // Work areas and pointer positions come from Win32 in the same coordinate space,
        // including monitors with a negative origin or different DPI.
        private void Place(PixelRect work, int x, int y, int size, bool remember)
        {
            x = Math.Max(work.Left, Math.Min(x, work.Right - size));
            y = Math.Max(work.Top, Math.Min(y, work.Bottom - size));
            if (SetWindowPos(handle, IntPtr.Zero, x, y, size, size, KeepZAndFocus) && remember)
                savedCenter = new PixelPoint(x + size / 2, y + size / 2);
        }

        private void QueueLayout()
        {
            if (layoutQueued || !presenting || Dispatcher.HasShutdownStarted) return;
            layoutQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate {
                layoutQueued = false;
                if (handle == IntPtr.Zero || !presenting || holding) return;
                PositionOrb();
                UpdateOrbVisibility();
            }));
        }

        private IntPtr WindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch (msg)
            {
                case 0x0021: // WM_MOUSEACTIVATE
                    handled = true;
                    return new IntPtr(3); // MA_NOACTIVATE, deliver the click
                case 0x0201: // WM_LBUTTONDOWN
                    handled = true;
                    StartGesture(ScreenPoint(lParam));
                    break;
                case 0x0200: // WM_MOUSEMOVE
                    if (holding) { handled = true; MoveGesture(ScreenPoint(lParam)); }
                    break;
                case 0x0202: // WM_LBUTTONUP
                    if (holding) { handled = true; FinishGesture(ScreenPoint(lParam)); }
                    break;
                case 0x0215: // WM_CAPTURECHANGED
                case 0x001F: // WM_CANCELMODE
                    EndGesture();
                    break;
                case 0x007E: // WM_DISPLAYCHANGE
                case 0x001A: // WM_SETTINGCHANGE (including taskbar/work area)
                case 0x02E0: // WM_DPICHANGED
                    QueueLayout();
                    break;
            }
            return IntPtr.Zero;
        }

        private PixelPoint ScreenPoint(IntPtr lParam)
        {
            int coords = unchecked((int)lParam.ToInt64());
            var p = new PixelPoint(unchecked((short)coords), unchecked((short)(coords >> 16)));
            ClientToScreen(handle, ref p);
            return p;
        }

        private static bool InCircle(PixelPoint point, PixelRect rect)
        {
            double rx = (rect.Right - rect.Left) * 0.5, ry = (rect.Bottom - rect.Top) * 0.5;
            if (rx <= 0 || ry <= 0) return false;
            double dx = (point.X - rect.Left - rx) / rx, dy = (point.Y - rect.Top - ry) / ry;
            return dx * dx + dy * dy <= 1;
        }

        private void StartGesture(PixelPoint p)
        {
            PixelRect rect;
            if (holding || !GetWindowRect(handle, out rect) || !InCircle(p, rect)) return;
            pressedAt = p;
            gripX = (double)(p.X - rect.Left) / (rect.Right - rect.Left);
            gripY = (double)(p.Y - rect.Top) / (rect.Bottom - rect.Top);
            double scale = MonitorScale(MonitorFromPoint(p, NearestMonitor));
            thresholdX = Math.Max(2, SystemParameters.MinimumHorizontalDragDistance * scale);
            thresholdY = Math.Max(2, SystemParameters.MinimumVerticalDragDistance * scale);
            holding = true;
            dragging = false;
            face.Pose(true, true);
            SetCapture(handle);
            // Windows restricts capture by an inactive window. During a physical press,
            // follow its cursor beyond the orb without installing any global input hook.
            if (PhysicalButtonDown()) dragTimer.Start();
        }

        private void MoveGesture(PixelPoint p)
        {
            if (!dragging)
            {
                if (Math.Abs(p.X - pressedAt.X) < thresholdX && Math.Abs(p.Y - pressedAt.Y) < thresholdY) return;
                dragging = true;
                Cursor = Cursors.SizeAll;
            }
            IntPtr monitor = MonitorFromPoint(p, NearestMonitor);
            MonitorInfo info;
            if (!TryMonitor(monitor, out info)) return;
            orbMonitor = monitor;
            int size = Math.Max(1, (int)Math.Round(diameter * MonitorScale(monitor)));
            Place(info.Work, p.X - (int)Math.Round(gripX * size), p.Y - (int)Math.Round(gripY * size), size, true);
        }

        private void FinishGesture(PixelPoint p)
        {
            MoveGesture(p);
            PixelRect rect;
            bool click = !dragging && GetWindowRect(handle, out rect) && InCircle(p, rect);
            EndGesture();
            if (click) restore();
        }

        private void TrackDrag(object sender, EventArgs e)
        {
            PixelPoint p;
            if (!holding || !GetCursorPos(out p)) { EndGesture(); return; }
            if (PhysicalButtonDown()) MoveGesture(p);
            else FinishGesture(p);
        }

        private static bool PhysicalButtonDown()
        {
            // GetAsyncKeyState uses physical button identities, even for a left-handed mouse.
            int primary = GetSystemMetrics(23) == 0 ? 1 : 2;
            return (GetAsyncKeyState(primary) & 0x8000) != 0;
        }

        private void EndGesture()
        {
            if (!holding) return;
            holding = false;
            dragging = false;
            dragTimer.Stop();
            Cursor = Cursors.Hand;
            face.Pose(IsMouseOver, false);
            if (handle != IntPtr.Zero && GetCapture() == handle) ReleaseCapture();
        }

        protected override void OnClosed(EventArgs e)
        {
            EndGesture();
            dragTimer.Stop();
            dragTimer.Tick -= TrackDrag;
            presenting = false;
            fullscreenTimer.Stop();
            fullscreenTimer.Tick -= CheckFullscreen;
            if (source != null && !source.IsDisposed) source.RemoveHook(WindowProc);
            handle = IntPtr.Zero;
            base.OnClosed(e);
        }

        private static bool TryMonitor(IntPtr monitor, out MonitorInfo info)
        {
            info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            return monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info);
        }

        private double MonitorScale(IntPtr monitor)
        {
            try
            {
                uint x, y;
                if (monitor != IntPtr.Zero && GetDpiForMonitor(monitor, 0, out x, out y) == 0 && x > 0)
                    return x / 96.0;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return source != null && source.CompositionTarget != null ? source.CompositionTarget.TransformToDevice.M11 : 1;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PixelPoint
        {
            internal int X, Y;
            internal PixelPoint(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PixelRect { internal int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { internal int Size; internal PixelRect Monitor, Work; internal uint Flags; }

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(PixelPoint point, uint flags);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref PixelPoint point);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out PixelRect rect);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out PixelPoint point);
        [DllImport("user32.dll")] private static extern IntPtr SetCapture(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern IntPtr GetCapture();
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    }
}
