using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace QuickAI
{
    internal sealed partial class MainWindow
    {
        private readonly DispatcherTimer fitTimer = new DispatcherTimer(DispatcherPriority.Render);
        private readonly Stopwatch fitWatch = new Stopwatch();
        private readonly DispatcherTimer copyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1450) };
        private Button copyLatest, copyFeedback;
        private bool followLatest, fitting, requested, talking, moving, manualHeight;
        private double previousHeight, fitFrom, fitTo, rememberedHeight, readingFloor, fitElapsed;
        private int phase = -1;
        private static readonly Brush Strong = BrushOf("#435ED1"), Subtle = BrushOf("#8592AA"),
            ActiveStroke = BrushOf("#A1B1DC"), Edge = BrushOf("#D5DCE7"), Chosen = BrushOf("#E8EDFF"),
            Link = BrushOf("#384EB3"), Quiet = BrushOf("#52627A");
        private static bool Animations { get { return SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast; } }

        private static readonly Brush AstraInk = BrushOf("#7840D6"), DeepSeekInk = BrushOf("#2F60C6");

        private void ShowModel(bool configured)
        {
            var button = Find<Button>("ModelButton");
            var text = Find<TextBlock>("ModelName");
            var caption = ModelCaption.FromId(configured ? preferences.Model : "连接模型");
            text.Inlines.Clear();
            text.Inlines.Add(new Run(caption.Name));
            if (caption.Accent.Length != 0)
                text.Inlines.Add(new Run(" " + caption.Accent) {
                    Foreground = caption.DeepSeek ? DeepSeekInk : AstraInk,
                    FontWeight = FontWeights.SemiBold
                });
            button.ToolTip = (configured ? preferences.Model + "\n" : "") + "模型与 API 设置（Ctrl+,）";
            System.Windows.Automation.AutomationProperties.SetName(button,caption.Text + "，打开模型与 API 设置");
        }

        private void FitHeader()
        {
            // Leave room for the edition even when the new-chat button appears.
            bool compact = ActualWidth < 438;
            Find<Border>("HeaderDivider").Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            var selector = Find<Button>("ModelButton");
            selector.Padding = compact ? new Thickness(4,4,3,5) : new Thickness(7,4,7,5);
            selector.Margin = new Thickness(compact ? 8 : 10,0,2,0);
            Find<TextBlock>("ModelName").FontSize = compact ? 13 : 14;
            Find<Button>("NewButton").Width = Find<Button>("HistoryButton").Width = compact ? 31 : 34;
        }

        private void ConnectPresentation()
        {
            var logo=Find<Grid>("Brand");
            logo.Children.Add(brand);
            copyTimer.Tick += delegate { ResetCopy(); };
            question.IsKeyboardFocusWithinChanged += delegate { FocusComposer(); };
            Find<Grid>("InputArea").SizeChanged += delegate { RequestFit(); };
            Find<Border>("Notice").SizeChanged += delegate { RequestFit(); };
            messages.SizeChanged += delegate { RequestFit(); };
            // Rendering follows the desktop refresh rate. The timer only finishes an
            // interrupted transition when composition pauses (e.g. a covered window).
            fitTimer.Interval=TimeSpan.FromMilliseconds(310);
            fitTimer.Tick+=FitTick;
            SourceInitialized+=delegate {
                var source=PresentationSource.FromVisual(this) as HwndSource;
                if (source!=null) source.AddHook(WatchSizing);
            };
            IsVisibleChanged+=delegate {
                if(!IsVisible) { StopMotion(); return; }
                Enter(view,5,145);
                RequestFit();
            };
            Loaded+=delegate { RequestFit(); };
            SizeChanged+=delegate(object sender,SizeChangedEventArgs args) {
                if(args.WidthChanged && (args.PreviousSize.Width == 0 ||
                    (args.PreviousSize.Width < 438) != (args.NewSize.Width < 438))) FitHeader();
                if (talking) question.MaxHeight=Math.Max(43, Math.Min(114,ActualHeight-241));
            };
            Find<Border>("Composer").MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
                if (!e.Handled) question.Focus();
            };
        }

        private IntPtr WatchSizing(IntPtr handle, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            const int enter=0x231, exit=0x232, sizing=0x214;
            if(msg==enter) { moving=true; previousHeight=ActualHeight; EndResize(); }
            if(msg==sizing && talking && w.ToInt32()!=1 && w.ToInt32()!=2) manualHeight=true;
            if(msg==exit) {
                moving=false;
                if(talking && Math.Abs(ActualHeight-previousHeight)>2) {
                    manualHeight=true;
                    rememberedHeight=ActualHeight;
                }
                RequestFit();
            }
            return IntPtr.Zero;
        }

        private static DoubleAnimation Between(double from,double to,int ms)
        {
            return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)) {
                FillBehavior=FillBehavior.Stop, EasingFunction=new CubicEase { EasingMode=EasingMode.EaseOut }
            };
        }

        private void Enter(FrameworkElement target,double rise,int ms)
        {
            if (!Animations || !IsVisible) return;
            var y = new TranslateTransform();
            target.RenderTransform=y;
            y.BeginAnimation(TranslateTransform.YProperty,Between(rise,0,ms));
            target.BeginAnimation(OpacityProperty,Between(.58,1,ms));
        }

        private void FocusComposer()
        {
            bool focus=question.IsKeyboardFocusWithin;
            var ring=Find<Border>("FocusRing");
            double from=ring.Opacity, to=focus?.58:0;
            ring.Opacity=to;
            ring.BeginAnimation(OpacityProperty,Animations && IsVisible ? Between(from,to,125) : null);
            Find<Border>("Composer").BorderBrush=focus?ActiveStroke:Edge;
        }

        private void MarkAction(string key, string prefix)
        {
            var b=Find<Button>(key);
            bool set=starterPrefix!=null && starterPrefix.TrimEnd()==prefix.TrimEnd();
            b.Background=set?Chosen:Brushes.Transparent;
            b.BorderBrush=Brushes.Transparent;
            b.Foreground=set?Link:Quiet;
            b.ToolTip=set?"再次点击移除指令，保留原文":prefix==Translation?"中英互译":"提炼要点";
        }

        private void PresentComposer(bool busy,bool canSend)
        {
            bool chat=messages.Children.Count!=0 || busy;
            var hint=Find<TextBlock>("Placeholder");
            if (chat!=talking || phase<0) {
                talking=chat;
                view.RowDefinitions[2].Height=chat?new GridLength(1,GridUnitType.Star):new GridLength(0);
                Find<Grid>("InputArea").MinHeight=chat?50:94;
                Find<Grid>("ReadingArea").Visibility=chat?Visibility.Visible:Visibility.Collapsed;
                Find<StackPanel>("Welcome").Visibility=chat?Visibility.Collapsed:Visibility.Visible;
                Find<StackPanel>("Starters").Visibility=chat?Visibility.Collapsed:Visibility.Visible;
                Find<Button>("AddImageButton").Visibility=chat?Visibility.Visible:Visibility.Collapsed;
                Find<Border>("Composer").Padding=chat?new Thickness(12,7,12,7):new Thickness(12,10,12,9);
                Grid.SetColumnSpan(question,chat?1:3);
                Grid.SetColumnSpan(hint,chat?1:3);
                Grid.SetRow(send,chat?0:1);
                question.FontSize=hint.FontSize=chat?15:15.5;
                question.MaxHeight=chat?94:130;
                question.MinHeight=30;
                send.Margin=chat?new Thickness(0):new Thickness(0,9,0,0);
                view.InvalidateMeasure();
                RequestFit();
            }
            hint.Text=draftImage!=null?"想了解图中的什么？":chat?"继续追问…":"输入问题，或粘贴截图…";
            hint.Visibility=question.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
            Find<Button>("NewButton").Visibility=chat || question.Text.Length!=0 || draftImage!=null || preparingImage ?
                Visibility.Visible:Visibility.Collapsed;
            if(!chat) {
                MarkAction("TranslateButton",Translation);
                MarkAction("SummarizeButton",Summary);
                Find<Button>("PictureButton").ToolTip=draftImage==null?"选择图片，也可直接粘贴截图":"更换图片";
            }
            int next=busy?2:canSend?1:0;
            if(phase!=next) {
                send.Background=busy?BrushOf("#263450"):canSend?Strong:Subtle;
                if(phase>=0)Enter(Find<Grid>("GlyphSlot"),canSend||busy?3:-2,120);
                phase=next;
            }
            brand.SetMood(busy?"thinking":chat && lastRetry!=null?"error":canSend?"draft":"idle");
        }

        private void BeginReading()
        {
            // Position this turn once. Growth of later paragraphs must not pull a reader forward.
            followLatest=false;
            scroll.UpdateLayout();
            // ScrollToEnd queues an infinite offset. If the first delta arrives before
            // the next layout pass, that would skip directly to the end of the reply.
            // At the start of expansion the viewport can still be only one line high.
            double viewport = Math.Max(scroll.ViewportHeight, 150);
            scroll.ScrollToVerticalOffset(Math.Max(0,scroll.ExtentHeight-viewport));
            RequestFit();
        }

        private void ReadProgress()
        {
            RequestFit();
            if(followLatest && IsVisible) { scroll.UpdateLayout(); scroll.ScrollToEnd(); }
        }

        private void ResetReading()
        {
            EndResize();
            if(WindowState==WindowState.Maximized) WindowState=WindowState.Normal;
            expandedState=WindowState.Normal;
            scroll.ScrollToTop();
            readingFloor=0;
            followLatest=false;
            ResetCopy();
            if (!IsVisible && !exiting && WindowState==WindowState.Normal) {
                MinHeight=Math.Min(160,SystemParameters.WorkArea.Height);
                Height=Math.Min(161,SystemParameters.WorkArea.Height);
            }
            RequestFit();
        }

        private void RequestFit()
        {
            if (requested || exiting || moving) return;
            requested=true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(delegate {
                requested=false;
                FitPanel();
            }));
        }

        private static double Occupied(FrameworkElement child)
        {
            return child.Visibility==Visibility.Collapsed?0:child.ActualHeight+child.Margin.Top+child.Margin.Bottom;
        }

        private void FitPanel()
        {
            if (exiting || moving || WindowState!=WindowState.Normal || !IsVisible || !IsLoaded) return;
            if(!view.IsMeasureValid || !view.IsArrangeValid)view.UpdateLayout();
            var editor=Find<Grid>("InputArea");
            if(editor.ActualHeight<1) return;
            var hwnd=new WindowInteropHelper(this).Handle;
            var bounds=System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
            var scale=VisualTreeHelper.GetDpi(this).DpiScaleY;
            double limit=Math.Floor(bounds.Height/scale);
            double fixedPart=Occupied(Find<Border>("Header"))+Occupied(Find<Border>("Notice"))+Occupied(editor);
            // Never fight a manual resize. Empty drafts always have room for their full editor.
            double minimum=Math.Min(limit,Math.Ceiling(talking ? Math.Max(257,fixedPart+68) : Math.Max(161,fixedPart)));
            MinHeight=talking && !manualHeight && Animations?Math.Min(Height,minimum):minimum;
            double target=minimum;
            if(talking) {
                double desired=fixedPart+messages.DesiredSize.Height+4;
                double cap=Math.Min(limit,Math.Max(435,Math.Min(570,limit*.68)));
                if(manualHeight && rememberedHeight>0) target=Math.Max(MinHeight,rememberedHeight);
                else {
                    // Reserve a few lines at a time to avoid resizing the HWND on each streamed word.
                    if (desired>readingFloor-4) readingFloor=Math.Max(281,desired+(current!=null?42:6));
                    target=Math.Max(minimum,Math.Min(cap,Math.Ceiling(readingFloor)));
                }
            }
            target=Math.Min(limit,Math.Ceiling(target));
            double top=PointToScreen(new Point(0,0)).Y;
            double dy=Math.Max(bounds.Top,Math.Min(top,bounds.Bottom-target*scale))-top;
            if(Math.Abs(dy)>1 && !Double.IsNaN(Top)) Top+=dy/scale;
            if(fitting && Math.Abs(fitTo-target)<1)return;
            EndResize();
            if(Math.Abs(Height-target)<1)return;
            if(!Animations || !talking || manualHeight || Math.Abs(Height-target)<14) { Height=target;return; }
            fitFrom=Height;fitTo=target;
            fitting=true;
            fitElapsed=0;
            fitWatch.Restart();
            CompositionTarget.Rendering+=FitTick;
            fitTimer.Start();
        }

        private void FitTick(object sender,EventArgs e)
        {
            if(exiting || moving || !IsVisible || WindowState!=WindowState.Normal){ EndResize(); return; }
            // A delayed native resize should not consume an entire transition in one
            // frame. The timer above still guarantees a bounded finish on slow displays.
            fitElapsed+=Math.Min(25,fitWatch.Elapsed.TotalMilliseconds);
            fitWatch.Restart();
            double t=sender==fitTimer ? 1 : Math.Min(1,fitElapsed/175);
            if(t>=1 || !Animations) { Height=fitTo; EndResize(); RequestFit(); }
            else Height=Math.Round(fitTo+(fitFrom-fitTo)*(1-t)*(1-t));
            if(followLatest)scroll.ScrollToEnd();
        }

        private void EndResize()
        {
            if(fitting) CompositionTarget.Rendering-=FitTick;
            fitTimer.Stop();fitWatch.Stop();fitting=false;
        }

        private void StopMotion()
        {
            EndResize();ResetCopy();
            view.BeginAnimation(OpacityProperty,null);
            view.RenderTransform=Transform.Identity;
        }

        private bool CanCopyLatest()
        {
            return copyLatest!=null && latestCompleted!=null && question.IsKeyboardFocusWithin &&
                question.Text.Length==0 && draftImage==null && !preparingImage && current==null && !dialogOpen;
        }

        private void ResetCopy()
        {
            copyTimer.Stop();
            if (copyFeedback==null) return;
            copyFeedback.Content="复制回答";
            copyFeedback.Foreground=Quiet;
            copyFeedback=null;
        }

        private void CopyAnswer(Button button,string source)
        {
            if(String.IsNullOrEmpty(source))return;
            ResetCopy();
            try {
                Clipboard.SetText(source);
                button.Content="已复制";
                button.Foreground=Link;
            }
            catch (System.Runtime.InteropServices.ExternalException) { button.Content="复制失败，请重试"; }
            copyFeedback=button;
            copyTimer.Start();
        }
    }
}
