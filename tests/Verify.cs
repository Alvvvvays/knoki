using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QuickAI;

partial class Verify
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, int access, IntPtr attributes);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo {
        public int cb; public string reserved, desktop, title;
        public int x,y,xSize,ySize,xChars,yChars,fill,flags;
        public short show,reserved2; public IntPtr reservedPtr,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo { public IntPtr process, thread; public int pid, tid; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string app, StringBuilder command, IntPtr pAttr, IntPtr tAttr, bool inherit,
        int flags, IntPtr environment, string cwd, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, int ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr handle, out int code);

    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr handle);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetUserObjectInformation(IntPtr handle, int field, StringBuilder value, int bytes, out int required);

    // No program entry point, shell, hotkeys, real credentials or API transport in this fixture.
    // Fail before showing a window if the child is not on the throwaway desktop.
    static void RequireTestDesktop(string expected)
    {
        const string prefix = "QuickAI-UI-";
        Guid id;
        Check(expected.StartsWith(prefix, StringComparison.Ordinal) &&
            Guid.TryParseExact(expected.Substring(prefix.Length), "N", out id), "bad test desktop name");
        var actual = new StringBuilder(256);
        int bytes;
        Check(GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, actual, actual.Capacity * 2, out bytes)
            && actual.ToString() == expected, "refusing to run outside the test desktop");
    }

    // The injected AnswerStream never uses a socket. These process-local guards also
    // reject accidental HTTP(S) calls through .NET Framework's request/proxy stack.
    sealed class OfflineOnly : IWebRequestCreate, IWebProxy
    {
        public ICredentials Credentials { get; set; }
        public bool IsBypassed(Uri url) { throw new InvalidOperationException("Network disabled in window tests."); }
        public Uri GetProxy(Uri url) { throw new InvalidOperationException("Network disabled in window tests."); }
        public WebRequest Create(Uri url) { throw new InvalidOperationException("Network disabled in window tests."); }
    }

    class StubResponse
    {
        internal IList<ChatTurn> Context;
        internal CancellationToken Token;
        internal Action<string> Emit;
        internal Action<int,int> Usage;
        internal readonly TaskCompletionSource<bool> End = new TaskCompletionSource<bool>();
    }

    static readonly List<StubResponse> Calls = new List<StubResponse>();
    static readonly string Model = (string)typeof(Preferences)
        .GetField("DefaultModel", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
    const string Prompt = "邮件里怎么礼貌地问对方周五有没有空？";
    const string First = "可以这样写，";
    const string Rest = "请问您周五下午方便聊十分钟吗？如果时间不合适，也请告诉我您哪天方便。";
    static readonly string Folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    // Leave room for the archive's GUID staging suffix on .NET Framework/MAX_PATH.
    static readonly string HistoryPath = Path.Combine(Folder, "h-" + Guid.NewGuid().ToString("N").Substring(0,12));
    static readonly QuestionArchive Archive = new QuestionArchive(HistoryPath);
    static Grid view;
    static StackPanel messages;
    static Button send;
    static TextBox draft;

    static MainWindow Create(bool configured)
    {
        var prefs = (Preferences)Activator.CreateInstance(typeof(Preferences),
            BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { configured ? "offline-dummy" : "", Model }, null);
        var win = new MainWindow(prefs, delegate (string endpoint, string key, string model, IList<ChatTurn> turns, Action<string> delta, CancellationToken token
            , Action<int,int> usage
        ) {
            Check((endpoint == ApiEndpoint.OpenAI && key == "offline-dummy" && model == Model)
                || (endpoint == ApiEndpoint.DeepSeek && key == "test-deep" && model == "deepseek-flash")
                || (endpoint == "https://example.com/tenant/v1/chat/completions" && key == "test-custom" && (model == "my-model" || model == "gpt-6.3-astra")),
                "provider, test credentials and model");
            var response = new StubResponse { Context = new List<ChatTurn>(turns), Token = token, Emit = delta };
            response.Usage = usage;
            Calls.Add(response);
            return response.End.Task;
        }
        , Archive
        );
        win.ShowActivated = false;
        win.WindowStartupLocation = WindowStartupLocation.Manual;
        win.Left = 20; win.Top = 20;
        win.Show();
        view = (Grid)win.Content;
        messages = Named<StackPanel>("Messages");
        send = Named<Button>("SendButton");
        draft = Named<TextBox>("Question");
        return win;
    }

    static T Named<T>(string name) where T : FrameworkElement { return (T)view.FindName(name); }
    static void Check(bool ok, string msg) { if (!ok) throw new InvalidOperationException(msg); }
    static void Click(Button b)
    {
        // Do not click copy, open links, invoke a file picker or enter settings.
        var label = b.Content as string ?? "";
        Check(new[] {"NewButton","HistoryButton","JumpButton","RemoveImageButton","SendButton","TranslateButton","SummarizeButton"}.Contains(b.Name)
            || label == "重新回答" || label.Contains("收藏") ||
            System.Windows.Automation.AutomationProperties.GetAutomationId(b) == "FavoriteEntry",
            "unexpected action: " + b.Name);
        Check(b.IsEnabled && b.Visibility == Visibility.Visible, "button unavailable: " + b.Name);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, b));
    }
    static List<T> FindAll<T>(DependencyObject root) where T : DependencyObject
    {
        var list = new List<T>();
        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            var node = child as DependencyObject;
            if (node == null) continue;
            if (node is T) list.Add((T)node);
            list.AddRange(FindAll<T>(node));
        }
        return list;
    }
    static bool VisibleText(string text)
    {
        return FindAll<TextBox>(messages).Any(b => b.IsVisible && b.Text == text) ||
               FindAll<TextBlock>(messages).Any(b => b.IsVisible && b.Text == text) ||
               FindAll<RichTextBox>(messages).Any(b => b.IsVisible && DocumentText(b).TrimEnd('\r','\n') == text);
    }
    static string DocumentText(RichTextBox answer)
    {
        return new TextRange(answer.Document.ContentStart, answer.Document.ContentEnd).Text;
    }
    static string Source(RichTextBox answer)
    {
        return (string)answer.GetType().GetProperty("SourceText", BindingFlags.Instance |
            BindingFlags.Public | BindingFlags.NonPublic).GetValue(answer, null);
    }
    static bool HasRows(RichTextBox answer, int rows)
    {
        var table = FindAll<Table>(answer.Document).SingleOrDefault();
        return table != null && table.RowGroups.Cast<TableRowGroup>().SelectMany(group => group.Rows.Cast<TableRow>()).Count() >= rows;
    }
    static Button Retry() { return FindAll<Button>(messages).Single(b => b.IsVisible && (b.Content as string) == "重新回答"); }
    static async Task Until(Func<bool> condition, string label)
    {
        var timer = Stopwatch.StartNew();
        while (!condition() && timer.Elapsed < TimeSpan.FromSeconds(6)) await Task.Delay(10);
        Check(condition(), "timed out: " + label);
    }
    static StubResponse Send(string prompt)
    {
        int count = Calls.Count;
        draft.Text = prompt;
        Click(send);
        Check(Calls.Count == count + 1 && draft.Text == "", "submit " + prompt);
        return Calls.Last();
    }
    static void Context(StubResponse call, params string[] expected)
    {
        Check(call.Context.Select(t => t.Role + "=" + t.Text).SequenceEqual(expected), "unexpected context for " + expected.Last());
    }
    static bool Idle() { return !send.IsEnabled; }

    static BitmapSource ChartScreenshot()
    {
        // Local fixture: render a synthetic process trend, with no screen capture or clipboard.
        var chart = new DrawingVisual();
        var green = new SolidColorBrush(Color.FromRgb(30,100,77));
        var light = new SolidColorBrush(Color.FromRgb(220,231,223));
        var type = new Typeface("Microsoft YaHei UI");
        using (var dc = chart.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0,0,900,380));
            dc.DrawRectangle(green,null,new Rect(0,0,900,51));
            Action<string,int,double,double,Brush> text = (s,size,x,y,brush) =>
                dc.DrawText(new FormattedText(s,System.Globalization.CultureInfo.GetCultureInfo("zh-CN"),
                    FlowDirection.LeftToRight,type,size,brush,1.0),new Point(x,y));
            text("温度趋势",23,26,8,Brushes.White);
            text("温度（°C）",14,34,68,green);
            for (int i=0; i<5; i++)
            {
                double y=111+i*48;
                dc.DrawLine(new Pen(light,1),new Point(68,y),new Point(850,y));
                text((32-i*2).ToString(),12,42,y-8,green);
            }
            var points=new[]{new Point(75,289),new Point(220,280),new Point(370,265),new Point(528,164),new Point(687,141),new Point(845,128)};
            for(int i=0;i<points.Length;i++)
            {
                if(i>0) dc.DrawLine(new Pen(green,5),points[i-1],points[i]);
                dc.DrawEllipse(green,null,points[i],5,5);
                text((8+i).ToString("D2")+":00",14,points[i].X-20,315,green);
            }
        }
        var result=new RenderTargetBitmap(900,380,96,96,PixelFormats.Pbgra32);
        result.Render(chart);result.Freeze();
        return result;
    }
    static bool PasteData(IDataObject data, string format)
    {
        var paste = new DataObjectPastingEventArgs(data,false,format);
        draft.RaiseEvent(paste);
        return paste.CommandCancelled;
    }
    static async Task CheckPictures()
    {
        Click(Named<Button>("NewButton"));
        var intro=Send("怎样比较曲线在不同时段的变化速度？");
        intro.Emit("看每个时段的斜率。时间间隔相同时，温差越大，变化越快。");
        intro.End.SetResult(true);
        await Until(Idle,"example answer before attachment");
        var picture=ChartScreenshot();
        var pack=new DataObject();
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        byte[] screenshot;
        using(var mem=new MemoryStream()) { encoder.Save(mem); screenshot=mem.ToArray(); }
        pack.SetData("PNG",screenshot,false);
        var mixed=new DataObject();
        mixed.SetData(DataFormats.UnicodeText,"正常文字粘贴",false);
        mixed.SetData(DataFormats.Bitmap,picture,false);
        var count=Calls.Count;
        var records=Archive.FilesNewestFirst().Length;
        Check(!PasteData(mixed,DataFormats.UnicodeText) && !Named<Border>("AttachmentTray").IsVisible, "mixed text/bitmap keeps normal paste");
        Check(PasteData(pack,"PNG"),"real paste handler accepts local PNG");
        await Until(()=>Named<Border>("AttachmentTray").IsVisible && send.IsEnabled,"draft preview prepared");
        Check(Named<Image>("AttachmentPreview").Source!=null && Named<TextBlock>("AttachmentMeta").Text.Contains("900 × 380") &&
            Calls.Count==count && Archive.FilesNewestFirst().Length==records, "preview before any model request/archive");
        draft.Text="这段温度曲线在哪个时段上升最快？";
        await WaitLayout();
        Capture("image-preview.png");
        Click(Named<Button>("RemoveImageButton"));
        Check(!Named<Border>("AttachmentTray").IsVisible && Named<Image>("AttachmentPreview").Source==null &&
            draft.Text.Contains("温度曲线") && Calls.Count==count && Archive.FilesNewestFirst().Length==records,"remove without sending or losing draft");
        draft.Clear();
        Check(Idle(),"empty draft after image removal");
        Check(PasteData(pack,"PNG"),"start cancellable image preparation");
        Click(Named<Button>("NewButton"));
        await Task.Delay(180);
        Check(Idle() && !Named<Border>("AttachmentTray").IsVisible && Calls.Count==count,"new chat cancels in-flight preparation");
        var bitmapPack=new DataObject(); bitmapPack.SetData(DataFormats.Bitmap,picture,false);
        Check(PasteData(bitmapPack,DataFormats.Bitmap),"native bitmap path");
        await Until(()=>Named<Border>("AttachmentTray").IsVisible && send.IsEnabled,"image-only enabled");
        var malformed=new DataObject(); malformed.SetData("PNG",new byte[]{1,2,3,4},false);
        Check(PasteData(malformed,"PNG"),"attempt invalid image replacement");
        await Until(()=>Named<TextBlock>("AttachmentFeedback").Text.Contains("保留"),"invalid image keeps draft");
        Check(Calls.Count==count && draft.Text=="" && Archive.FilesNewestFirst().Length==records,"invalid paste did not send");
        Click(send);
        Check(Calls.Count==count+1 && !Named<Border>("AttachmentTray").IsVisible,"image-only sent once and draft cleared");
        var photo=Calls.Last();
        const string fallback="请解读这张图片。";
        Context(photo,"user="+fallback);
        string url=photo.Context.Last().ImageDataUrl;
        Check(url.StartsWith("data:image/png;base64,",StringComparison.Ordinal) && FindAll<Image>(messages).Any(i=>i.IsVisible),"image-only request/thumbnail");
        byte[] optimized=Convert.FromBase64String(url.Substring(url.IndexOf(',')+1));
        Check(Archive.FilesNewestFirst().Length>0,"temporary test history could not be saved under "+HistoryPath);
        string id=Archive.FilesNewestFirst().First();
        var pending=Archive.Read(id);
        Check(pending.Status=="未完成" && pending.ImageBytes.SequenceEqual(optimized),"pending encrypted history contains optimized bytes");
        photo.Emit("部分回答"); photo.End.SetException(new InvalidOperationException("图片请求测试失败"));
        await Until(Idle,"image error finishes");
        var failed=Archive.Read(id);
        Check(VisibleText("图片请求测试失败") && failed.Answer=="部分回答" && failed.ImageBytes.SequenceEqual(optimized),"failed image stored");
        Click(Retry());
        var retry=Calls.Last();
        Check(Calls.Count==count+2 && retry.Context.Last().ImageDataUrl==url && Archive.FilesNewestFirst().Length==records+1 &&
            FindAll<Image>(messages).Count(i=>i.IsVisible)==1,"retry resends exactly one matching image, no duplicate answer record/user photo");
        retry.Emit("10:00 到 11:00 温度上升最快。");
        await Task.Run(()=>retry.Usage(342,28));
        retry.End.SetResult(true);
        await Until(Idle,"image retry completes");
        var done=Archive.Read(id);
        Check(done.Status=="已回答" && done.ImageBytes.SequenceEqual(optimized) && done.Answer.Contains("11:00"),"retry updates same history record");
        string usageText="本次用量  ·  输入 342 / 输出 28 token";
        Check(VisibleText(usageText),"UI displays actual usage");
        var follow=Send("把结论缩成一句话。");
        Context(follow,"user="+fallback,"assistant="+done.Answer,"user=把结论缩成一句话。");
        Check(follow.Context.All(t=>String.IsNullOrEmpty(t.ImageDataUrl)),"no historical images in text-only context");
        follow.Usage(90,9); follow.Emit("十点至十一点变化最快。"); follow.End.SetResult(true);
        await Until(Idle,"text follow up finishes");
        Check(FindAll<TextBlock>(messages).Count(t=>t.IsVisible && t.Text.StartsWith("本次用量"))==1 &&
            !Archive.Read(Archive.FilesNewestFirst().First()).HasImage,"text follow up has no image usage label or archive attachment");
        Console.WriteLine("PASS genuine WPF paste event, PNG/Bitmap/mixed text, attachment preview/removal without send, pending preparation reset, invalid replacement, image-only request, error/retry, image usage, clean text-only follow-up and isolated encrypted history");
    }
    static async Task WaitLayout()
    {
        await Task.Delay(375);
        await Dispatcher.Yield(DispatcherPriority.ContextIdle);
        view.UpdateLayout();
    }

    static readonly BitmapSource[] headerSamples = new BitmapSource[4];
    static void SampleHeader(string fileName)
    {
        int index=Array.IndexOf(new[]{"home.png","ultra.png","home-v6.png","pro.png"},fileName);
        if(index<0)return;
        var header=new RenderTargetBitmap(600,104,192,192,PixelFormats.Pbgra32);
        header.Render(view);
        headerSamples[index]=header;
        if(headerSamples.Any(sample=>sample==null))return;
        var comparison=new DrawingVisual();
        using(var dc=comparison.RenderOpen()) {
            for(int i=0;i<headerSamples.Length;i++) {
                dc.DrawImage(headerSamples[i],new Rect(0,i*52,300,52));
                if(i>0)dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(219,226,239)),null,new Rect(27,52*i,246,.5));
            }
        }
        var bmp=new RenderTargetBitmap(600,416,192,192,PixelFormats.Pbgra32);
        bmp.Render(comparison);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(Path.Combine(Folder,"headers.png")))png.Save(file);
    }

    static void Capture(string fileName)
    {
        view.UpdateLayout();
        SampleHeader(fileName);
        double w = view.ActualWidth, h = view.ActualHeight;
        foreach (var name in new[]{"SendButton","Question","ModelButton","TranslateButton","SummarizeButton","PictureButton","HistoryButton","HideButton","NewButton","AttachmentTray","AddImageButton"}) {
            var el=Named<FrameworkElement>(name); if(!el.IsVisible)continue;
            var box=el.TransformToAncestor(view).TransformBounds(new Rect(el.RenderSize));
            Check(box.Left>=0 && box.Top>=0 && box.Right<=w+1 && box.Bottom<=h-5 && box.Height>=6 && box.Width>=10,
                  name+" clipped "+fileName+" "+box+" in "+w+" "+h);
            if(name=="TranslateButton" || name=="PictureButton" || name=="SummarizeButton") {
                var end=send.TransformToAncestor(view).TransformBounds(new Rect(send.RenderSize));
                Check(Math.Abs(box.Top+box.Height*.5-end.Top-end.Height*.5)<1.2, "command baseline "+box+" "+end);
            }
        }
        var hide=Named<Button>("HideButton");
        var a=hide.TranslatePoint(new Point(hide.ActualWidth/2,0),view);
        var b=send.TranslatePoint(new Point(send.ActualWidth/2,0),view);
        Check(Math.Abs(a.X-b.X)<=1.5,"send alignment: "+a.X+" "+b.X);
        Console.WriteLine(fileName+" "+w+"x"+h+" editor="+Named<Grid>("InputArea").ActualHeight+" visible="+Named<StackPanel>("Welcome").IsVisible+" messages="+messages.DesiredSize);
        Check(w >= 390 && h >= 160, "window size " + w + " x " + h);
        var bmp = new RenderTargetBitmap((int)Math.Ceiling(w * 1.5), (int)Math.Ceiling(h * 1.5), 144, 144, PixelFormats.Pbgra32);
        bmp.Render(view);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using (var file = File.Create(Path.Combine(Folder, fileName))) png.Save(file);
    }

    static void CheckTableFits(RichTextBox answer)
    {
        view.UpdateLayout();
        var cells = FindAll<TableCell>(answer.Document);
        Check(cells.Count >= 9, "narrow table lost cells");
        double left = double.MaxValue, right = double.MinValue;
        foreach (var cell in cells)
        {
            // Inspect the actual TextFormatter character bounds, including wrapped lines.
            for (var at = cell.ContentStart; at != null && at.CompareTo(cell.ContentEnd) < 0;
                 at = at.GetNextInsertionPosition(LogicalDirection.Forward))
            {
                if (at.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text) continue;
                Rect glyph = at.GetCharacterRect(LogicalDirection.Forward);
                Check(!glyph.IsEmpty && glyph.Height > 0, "unlaid table glyph");
                left = Math.Min(left, glyph.Left);
                right = Math.Max(right, glyph.Right);
            }
        }
        Check(left >= -2 && right > left && right <= answer.ActualWidth + 2,
            "table glyph bounds " + left + ".." + right + " outside answer width " + answer.ActualWidth);
        Check(answer.ExtentWidth <= answer.ViewportWidth + 2, "horizontal overflow in read-only answer");
        var scroll = Named<ScrollViewer>("ConversationScroll");
        Check(scroll.ScrollableWidth < 2, "horizontal overflow in conversation");
        Console.WriteLine("PASS table bounds, left " + left.ToString("F0") + ", right " + right.ToString("F0") +
            ", width " + answer.ActualWidth.ToString("F0") + ", window " + view.ActualWidth.ToString("F0") + " DIPs");
    }

    static async Task CheckMarkdown(MainWindow window)
    {
        Click(Named<Button>("NewButton"));
        const string ask = "列个表，对比 Pa、kPa 和 MPa。";
        const string prefix = "**压力单位换算**\n\n| 单位 | 符号 | 换算关系 |\n| :---";
        const string body = " | :---: | ---: |\n| 帕斯卡 | Pa | 1 Pa |\n| 千帕 | kPa | 1 000 Pa |\n";
        const string end = "| 兆帕 | MPa | 1 000 000 Pa |";
        const string source = prefix + body + end;
        var request = Send(ask);
        await Task.Run(() => request.Emit(prefix));
        await Until(() => FindAll<RichTextBox>(messages).Any(x => x.IsVisible) || VisibleText(prefix),
            "first markdown chunk displayed");
        var answer = FindAll<RichTextBox>(messages).SingleOrDefault(x => x.IsVisible);
        if (answer == null && VisibleText(prefix))
            throw new Exception("REGRESSION: **压力单位换算** and pipe table Markdown rendered verbatim in a plain TextBox.");
        Check(answer != null && answer.IsReadOnly, "selectable read-only FlowDocument");
        await Task.Run(() => request.Emit(body));
        await Until(() => HasRows(answer, 3), "three formatted rows before request completion");
        Check(!request.End.Task.IsCompleted && DocumentText(answer).Contains("1 000 Pa"), "live table contents");
        await Task.Run(() => request.Emit(end));
        request.End.SetResult(true);
        await Until(Idle, "markdown complete");
        var table = FindAll<Table>(answer.Document).Single();
        var rows = table.RowGroups.Cast<TableRowGroup>().SelectMany(g => g.Rows.Cast<TableRow>()).ToList();
        Check(rows.Count == 4 && rows.All(row => row.Cells.Count == 3), "3x4 table with header");
        Check(FindAll<Bold>(answer.Document).Any(b => new TextRange(b.ContentStart, b.ContentEnd).Text == "压力单位换算"), "bold Chinese text");
        string visible = DocumentText(answer);
        Check(!visible.Contains("**") && !visible.Contains("|") && !visible.Contains("---") &&
            visible.Contains("1 000 000 Pa") && visible.Contains("换算关系"), "pipe/separator syntax consumed, values retained");
        Check(Source(answer) == source, "unmodified source for copy/history");
        Check(FindAll<Button>(messages).Any(b => b.IsVisible && (string)b.Content == "复制回答"), "copy action available");
        Console.WriteLine("PASS native Bold + 3-column Table; streamed split separator and full live rows; raw Markdown retained for copy");
        await WaitLayout();
        CheckTableFits(answer);
        Capture("markdown-preview.png");
        window.Width = 392;
        await WaitLayout();
        Check(Math.Abs(window.ActualWidth - 392) <= 1, "verified minimum window width");
        CheckTableFits(answer);
        Capture("markdown-narrow.png");
        window.Width = 520;
        await WaitLayout();

        const string prompt2 = "再给个保留原样的例子。";
        const string excerpt = "**保留原文**\n\n`**示例** | Pa`";
        var partial = Send(prompt2);
        Context(partial, "user=" + ask, "assistant=" + source, "user=" + prompt2);
        partial.Emit(excerpt);
        await Until(() => FindAll<RichTextBox>(messages).Count(x => x.IsVisible) == 2, "second answer has text");
        var second = FindAll<RichTextBox>(messages).Last();
        await Until(() => DocumentText(second).Contains("**示例** | Pa"), "inline code preserves literal syntax");
        Click(send);
        partial.End.SetCanceled();
        await Until(Idle,"cancel formatted partial");
        Check(Source(second)==excerpt && DocumentText(second).Contains("**示例** | Pa") && Retry() != null, "cancel keeps partial formatted source");
        var error = Send("验证中断后的部分回答");
        Context(error, "user=" + ask, "assistant=" + source, "user=验证中断后的部分回答");
        error.Emit("**已收到的文字**");
        error.End.SetException(new InvalidOperationException("离线中断"));
        await Until(Idle,"partial markdown failure");
        var failed = FindAll<RichTextBox>(messages).Last();
        Check(Source(failed)=="**已收到的文字**" && FindAll<Bold>(failed.Document).Count == 1 && VisibleText("离线中断"), "failure preserves formatted partial");
        Console.WriteLine("PASS raw follow-up context, inline code literals, cancellation/error preserve partial formatting");
    }

    static async Task CheckFavoriteFlow()
    {
        Click(Named<Button>("NewButton"));
        var call = Send("怎样读趋势图的斜率？");
        call.Emit("时间相同时，变化量越大，斜率越大。");
        await Until(() => FindAll<RichTextBox>(messages).Any(b => b.IsVisible), "partial answer rendered");
        Check(!FindAll<Button>(messages).Any(b => b.IsVisible && (b.Content as string ?? "").Contains("收藏")),
            "no premature favorite on partial stream");
        call.End.SetResult(true);
        await Until(Idle, "finished answer actions");
        var copy = FindAll<Button>(messages).Single(b => (string)b.Content == "复制回答");
        var actions = (StackPanel)copy.Parent;
        var star = (Button)actions.Children[actions.Children.IndexOf(copy) + 1];
        Check(star.IsVisible && ((string)star.Content).Contains("收藏"), "favorite sits immediately after copy");
        string id = Archive.FilesNewestFirst()[0];
        var reopened = new QuestionArchive(HistoryPath);
        int requests = Calls.Count;
        Click(star);
        Check(reopened.IsFavorite(id) && ((string)star.Content).Contains("已收藏"), "answer star persisted");
        Click(star);
        Check(!reopened.IsFavorite(id), "answer star removed");

        Exception error = null;
        var historyDispatch = Application.Current.Dispatcher.BeginInvoke(new Action(async delegate {
            var dialog = Application.Current.Windows.OfType<Window>().Single(w => w.Title.Contains("提问历史"));
            try
            {
                var rows = (StackPanel)dialog.FindName("Entries");
                await Until(() => rows.IsEnabled && rows.Children.Count > 0, "history rows");
                var row = rows.Children[0];
                var toggle = FindAll<Button>(row).Single(b =>
                    System.Windows.Automation.AutomationProperties.GetAutomationId(b) == "FavoriteEntry");
                Click(toggle);
                await Until(() => reopened.IsFavorite(id), "favorite added later from history");
            }
            catch (Exception ex) { error = ex; }
            finally { dialog.Close(); }
        }));
        Click(Named<Button>("HistoryButton"));
        await historyDispatch.Task;
        if (error != null) throw new InvalidOperationException("favorite from history", error);
        await Until(() => ((string)star.Content).Contains("已收藏") && reopened.FilesNewestFirst(true).Contains(id),
            "main answer reflects favorite even if history closes during the write");
        Check(Calls.Count == requests, "favorite actions make no API requests");
        Console.WriteLine("PASS answer star beside copy, only after completion, persistent across archive instances, history-to-answer sync without network");
    }

    static void Switch(MainWindow window, int index, string model = "deepseek-flash")
    {
        var read=typeof(Preferences).GetMethod("ReadProfiles",BindingFlags.NonPublic|BindingFlags.Static);
        var settings=(Preferences)read.Invoke(null,new object[] {new [] {Model,"offline-dummy","Ctrl+Alt+Space","48","80","true","true",
            "profiles-v1",index.ToString(),model,"test-deep","https://example.com/tenant/v1/chat/completions","my-model","test-custom"}});
        typeof(MainWindow).GetMethod("UsePreferences",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(window,new object[]{settings});
    }

    static async Task CheckTranslationToggle(MainWindow win)
    {
        int before = Calls.Count;
        int records = Archive.FilesNewestFirst().Length;
        var translate = Named<Button>("TranslateButton");
        Check(draft.Text == "" && !send.IsEnabled && translate.IsVisible, "translation starts on an empty draft");
        Click(translate);
        string prefix = draft.Text;
        Check(prefix.Contains("互译") && !send.IsEnabled && Calls.Count == before, "prefix alone cannot enable send");
        // Enter bypasses the button. Exercise the same private submit path without OS keyboard input.
        var submit = typeof(MainWindow).GetMethod("SubmitDraft", BindingFlags.NonPublic | BindingFlags.Instance);
        Check(submit != null, "missing keyboard submit path");
        var attempted = (Task)submit.Invoke(win, null);
        await Until(() => attempted.IsCompleted || Calls.Count != before, "bare translation prefix is rejected");
        Check(Calls.Count == before && draft.Text == prefix, "keyboard must not submit or remove the bare prefix");
        await attempted;
        Click(translate);
        Check(draft.Text == "" && !send.IsEnabled, "second click cancels translation of an empty draft");

        draft.Text = "  Keep the original spacing.\r\n    与中文术语  ";
        string original = draft.Text;
        Click(translate);
        Check(draft.Text.Contains("互译") && draft.Text.EndsWith(original, StringComparison.Ordinal) && send.IsEnabled,
            "translation keeps untrimmed multiline draft");
        Click(translate);
        Check(draft.Text == original && send.IsEnabled && Calls.Count == before && Archive.FilesNewestFirst().Length == records,
            "repeated translation restores the exact draft without request or archive writes");
        draft.Clear();
        Click(translate);
        draft.Text=draft.Text.TrimEnd();
        Check(!send.IsEnabled,"trimmed empty instruction stays disabled");
        Click(translate);
        Check(draft.Text=="" && !send.IsEnabled,"trimmed empty instruction is removable");
        Console.WriteLine("PASS empty translation prefix blocks button and Enter, toggle preserves exact multiline draft");
    }

    static async Task CheckProviders(MainWindow win)
    {
        Click(Named<Button>("NewButton"));
        Switch(win,1);
        await WaitLayout();
        Capture("home-v6.png");
        await CheckTranslationToggle(win);
        int before=Calls.Count;
        draft.Text="The prototype is ready.";
        Click(Named<Button>("TranslateButton"));
        Check(draft.Text.EndsWith("The prototype is ready.") && draft.Text.Contains("互译"), "prefix draft");
        Click(Named<Button>("SummarizeButton"));
        Check(!draft.Text.Contains("互译") && draft.Text.EndsWith("The prototype is ready.") &&
            draft.Text.Contains("提炼") && Calls.Count==before,"no duplicate prompt, no send");
        Click(Named<Button>("NewButton"));
        var first=Send("帮我把这段会议安排提炼成要点。");
        first.Usage(102,32);
        first.Emit("本周有 **两项安排**。\n\n| 时间 | 事项 | 负责人 |\n|---|---|---|\n| 周二上午 | 确认需求 | 项目组 |\n| 周四下午 | 评审方案 | 设计组 |\n\n请在周三下班前把评审材料发给参会人员。");
        first.End.SetResult(true);
        await Until(Idle,"DeepSeek simulation");
        Check(VisibleText("134 tokens"),"compact usage for text");
        await WaitLayout();
        Capture("answer-v6.png");
        var second=Send("安排追问");
        Check(second.Context.Count==3,"same destination uses history");
        draft.Text="保留的草稿";
        Switch(win,2);
        Check(draft.Text=="保留的草稿" && Named<Border>("Notice").IsVisible,"draft kept after switch");
        second.Emit("旧服务商的延迟答案"); second.End.SetResult(true);
        await Until(()=>VisibleText("旧服务商的延迟答案"),"old answer visible");
        var next=Send("第二家");
        Context(next,"user=第二家");
        next.End.SetException(new InvalidOperationException("模拟失败"));
        await Until(Idle,"custom failed");
        var oldRetry=Retry();
        Switch(win,0);
        Check(!oldRetry.IsVisible,"retry disabled after switch");
        var third=Send("第三家");
        Context(third,"user=第三家");
        Switch(win,1,"deepseek-v4-pro");
        third.End.SetException(new InvalidOperationException("模拟切换后的失败"));
        await Until(Idle,"provider switch on failure");
        Check(!FindAll<Button>(messages).Any(b=>b.IsVisible && b.Content as string=="重新回答"), "no stale retry");
        var data=new DataObject(); data.SetData(DataFormats.Bitmap, ChartScreenshot(),false);
        Check(PasteData(data,DataFormats.Bitmap),"image fixture");
        await Until(()=>Named<Border>("AttachmentTray").IsVisible && send.IsEnabled,"photo prepared");
        draft.Text="看一下这张图";
        before=Calls.Count;
        Click(send);
        Check(Calls.Count==before && draft.Text=="看一下这张图" && Named<Border>("AttachmentTray").IsVisible &&
            Named<TextBlock>("AttachmentFeedback").Text.Contains("DeepSeek Flash"),"Pro retains images locally");
        Switch(win,1);
        Click(send);
        Check(Calls.Count==before+1 && Calls.Last().Context.Count==1 && Calls.Last().Context.Last().ImageDataUrl!=null,
            "Flash image request with isolated context");
        Calls.Last().Emit("OK"); Calls.Last().End.SetResult(true);
        await Until(Idle,"Flash completed");
        Click(Named<Button>("NewButton"));
        win.Width=392; win.Height=320;
        await WaitLayout();
        Capture("small-v6.png");
        Check(Named<StackPanel>("Starters").ActualWidth < 384,"narrow quick actions fit");
        var longAnswer=Send("长回答");
        longAnswer.Emit(String.Join("\n\n",Enumerable.Repeat("这是测试滚动的较长段落。",36)));
        var scroll=Named<ScrollViewer>("ConversationScroll");
        await Until(()=>scroll.ScrollableHeight>500,"long output");
        scroll.ScrollToTop();
        await Until(()=>Named<Button>("JumpButton").IsVisible, "jump");
        longAnswer.Emit("结尾。");
        await Task.Delay(200);
        Check(scroll.VerticalOffset<10,"manual scroll respected");
        Click(Named<Button>("JumpButton"));
        await Until(()=>scroll.ScrollableHeight-scroll.VerticalOffset<10,"returned to end");
        longAnswer.End.SetResult(true);
        await Until(Idle,"long answer complete");
        Console.WriteLine("PASS provider switching in flight and after failure, no replay, key routing, image eligibility, quick actions, scroll lock, narrow layout, usage.");
    }

    static void CaptureDialog(Window child, string filename)
    {
        var body=(FrameworkElement)child.Content;
        body.UpdateLayout();
        int w=(int)Math.Ceiling(body.ActualWidth),h=(int)Math.Ceiling(body.ActualHeight);
        Console.WriteLine(filename+" "+w+"x"+h+" origin "+child.Left+", "+child.Top);
        var canvas=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var surface=new DrawingVisual();
        using(var dc=surface.RenderOpen()) {
            dc.DrawRectangle(child.Background,null,new Rect(0,0,w,h));
            dc.DrawRectangle(new VisualBrush(body),null,new Rect(0,0,w,h));
        }
        canvas.Render(surface);
        var image=new PngBitmapEncoder();image.Frames.Add(BitmapFrame.Create(canvas));
        using(var file=File.Create(Path.Combine(Folder,filename)))image.Save(file);
    }

    static string RenderedModel()
    {
        var name=Named<TextBlock>("ModelName");
        return new TextRange(name.ContentStart,name.ContentEnd).Text;
    }

    static async Task RunCases()
    {
        var cold = Create(false);
        await WaitLayout();
        Capture("cold-start.png");
        Check(view.FindName("SetupButton")==null && Named<Button>("ModelButton").IsVisible && RenderedModel()=="连接模型" && Idle() && Calls.Count==0,"single main-window connection entry: "+RenderedModel());
        Check(cold.Title=="Knoki" && Named<TextBlock>("Wordmark").Text=="Knoki","Knoki title");
        Check(ModelCaption.FromId("vendor/astra-6.3").Text=="Astra 6.3" && ModelCaption.FromId("vendor/original-id").Text=="original-id","display labels only");
        foreach (var pair in new [] {
            new[]{"gpt-6.3-astra","GPT-6.3 Astra","Astra"},
            new[]{"custom/gpt-6.3-astra-ultra","GPT-6.3 Astra Ultra","Ultra"},
            new[]{"GPT-5.4-mini","GPT-5.4 Mini","Mini"},
            new[]{"deepseek-flash","DeepSeek Flash","Flash"},
            new[]{"DeepSeek-V4-pro","DeepSeek V4 Pro","Pro"},
            new[]{"vendor/deepseek-v4-flash","DeepSeek V4 Flash","Flash"},
            new[]{"deepseek-r1","DeepSeek R1","R1"},
            new[]{"deepseek-v3.2","DeepSeek V3.2","V3.2"},
            new[]{"private-name","private-name",""},
            new[]{"gpt-6.3-astra-test","gpt-6.3-astra-test",""}
        }){
            var label=ModelCaption.FromId(pair[0]);
            Check(label.Text==pair[1] && label.Accent==pair[2],"model label "+pair[0]);
        }
        Console.WriteLine("PASS Knoki brand and 12 model display names, variants preserved");
        Capture("welcome.png");
        bool settingsShown=false;
        var dialogCheck=cold.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate {
            foreach(Window child in cold.OwnedWindows.Cast<Window>().ToArray()) {
                settingsShown=child.IsVisible && child.FindName("ApiKey") is PasswordBox && child.FindName("Model") is TextBox;
                CaptureDialog(child,"settings.png");
                child.Close();
            }
        }));
        Named<Button>("ModelButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await dialogCheck;
        Check(settingsShown && Calls.Count==0,"model button opens actual settings, cancel only");
        cold.Quit();
        var win = Create(true);
        await WaitLayout();
        var read=typeof(Preferences).GetMethod("ReadProfiles",BindingFlags.NonPublic|BindingFlags.Static);
        var sample=(Preferences)read.Invoke(null,new object[] {new [] {Model,"offline-dummy","Ctrl+Alt+Space","48","80","true","true",
            "profiles-v1","2","deepseek-flash","test-deep","https://example.com/tenant/v1/chat/completions","gpt-6.3-astra","test-custom"}});
        typeof(MainWindow).GetMethod("UsePreferences",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(win,new object[]{sample});
        await WaitLayout();
        Check(RenderedModel()=="GPT-6.3 Astra" && sample.Model=="gpt-6.3-astra" && Named<Button>("ModelButton").ToolTip.ToString().StartsWith(sample.Model),"badge keeps original request model "+RenderedModel());
        Capture("home.png");
        bool configuredSettings=false;
        var configuredCheck=win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate {
            foreach(Window child in win.OwnedWindows.Cast<Window>().ToArray()) {
                var model=child.FindName("Model") as TextBox;
                configuredSettings=child.IsVisible && model!=null && model.Text==sample.Model;
                CaptureDialog(child,"configured.png");
                child.Close();
            }
        }));
        Named<Button>("ModelButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await configuredCheck;
        Check(configuredSettings && Calls.Count==0,"configured model opens the current profile without sending");
        win.Width=392;
        draft.Text="这句怎么说更自然？";
        await WaitLayout();
        Capture("astra-small.png");
        draft.Clear();
        var ultra=(Preferences)read.Invoke(null,new object[] {new [] {Model,"offline-dummy","Ctrl+Alt+Space","48","80","true","true",
            "profiles-v1","2","deepseek-flash","test-deep","https://example.com/tenant/v1/chat/completions","tenant/gpt-6.3-astra-ultra","test-custom"}});
        var apply=typeof(MainWindow).GetMethod("UsePreferences",BindingFlags.Instance|BindingFlags.NonPublic);
        win.Width=528;
        apply.Invoke(win,new object[]{ultra});await WaitLayout();
        Check(RenderedModel()=="GPT-6.3 Astra Ultra","two-part Astra edition "+RenderedModel());
        Capture("ultra.png");
        win.NewChat();
        win.Width=392;draft.Text="测试一下。";await WaitLayout();
        Check(RenderedModel()=="GPT-6.3 Astra Ultra","new chat keeps one model label");
        Capture("ultra-small.png");
        draft.Clear();win.Width=528;
        Switch(win,1,"deepseek-v4-pro");await WaitLayout();
        Check(RenderedModel()=="DeepSeek V4 Pro","DeepSeek version and edition "+RenderedModel());
        Capture("pro.png");
        win.Width=392;
        draft.Text="对比两个方案。";await WaitLayout();
        Capture("pro-small.png");
        draft.Clear();win.Width=528;
        apply.Invoke(win,new object[]{sample});
        draft.Text="用一句话解释什么是变焦。";
        await WaitLayout();
        Capture("typed.png");
        draft.Clear();
        Switch(win,0);
        await WaitLayout();
        var one = Send(Prompt);
        Context(one, "user=" + Prompt);
        await Task.Run(() => one.Emit(First));
        await Until(() => VisibleText(First), "stream increment while in flight");
        one.Emit(Rest);
        one.End.SetResult(true);
        await Until(Idle, "first completion");
        Check(VisibleText(Prompt) && VisibleText(First + Rest) && !Named<StackPanel>("Welcome").IsVisible, "first turn layout");
        await WaitLayout();
        Capture("preview.png");
        Console.WriteLine("PASS first launch, composition, live delta, completion; welcome.png & preview.png");
        var two = Send("取消的问题");
        Context(two, "user=" + Prompt, "assistant=" + First + Rest, "user=取消的问题");
        two.Emit("被中止的回答");
        await Until(() => VisibleText("被中止的回答"), "partial second answer");
        Click(send);
        Check(two.Token.IsCancellationRequested, "stop cancels operation");
        two.End.SetCanceled();
        await Until(Idle, "stop settles");
        Check(VisibleText("已停止。本轮未加入后续对话。") && Retry() != null, "stop feedback and retry");
        var three = Send("重试的问题");
        const string Last = "user=重试的问题";
        Context(three, "user=" + Prompt, "assistant=" + First + Rest, Last);
        three.End.SetException(new InvalidOperationException("离线错误示例"));
        await Until(Idle, "fail");
        Check(VisibleText("离线错误示例"), "error message shown");
        int rows = messages.Children.Count;
        Click(Retry());
        var retry = Calls.Last();
        Check(retry != three && rows == messages.Children.Count, "retry replacement should not duplicate user bubble");
        Context(retry, "user=" + Prompt, "assistant=" + First + Rest, Last);
        retry.Emit("重试成功"); retry.End.SetResult(true);
        await Until(Idle, "retry settles");
        Check(VisibleText("重试成功") && !VisibleText("离线错误示例"), "retry success");
        Console.WriteLine("PASS successful history, partial cancellation excluded, failure feedback and retry deduplication");
        var old = Send("将被清除的问题");
        Context(old, "user=" + Prompt, "assistant=" + First + Rest, Last, "assistant=重试成功", "user=将被清除的问题");
        Click(Named<Button>("NewButton"));
        Check(old.Token.IsCancellationRequested && messages.Children.Count == 0 && Named<StackPanel>("Welcome").IsVisible, "clear in-flight turn");
        var fresh = Send("全新问题");
        Context(fresh, "user=全新问题");
        await Task.Run(() => { old.Emit("过时回答"); old.End.TrySetResult(true); });
        await Task.Delay(80);
        Check(send.IsEnabled && !VisibleText("过时回答") && messages.Children.Count == 2, "late answer cannot interrupt fresh request");
        fresh.Emit("新的回答"); fresh.End.SetResult(true);
        await Until(Idle, "new answer completes");
        Check(VisibleText("新的回答") && !VisibleText("过时回答"), "fresh turn shown");
        Console.WriteLine("PASS reset during in-flight turn, late callback isolation and fresh context");
        await CheckMarkdown(win);
        await CheckPictures();
        await CheckFavoriteFlow();
        bool historyShown=false;
        var historyCheck=win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async delegate {
            foreach(Window child in win.OwnedWindows.Cast<Window>().ToArray()) {
                await Task.Delay(250);
                historyShown=child.IsVisible;
                CaptureDialog(child,"history.png");
                child.Close();
            }
        }));
        Named<Button>("HistoryButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await historyCheck;
        Check(historyShown,"history opens from its icon");
        await CheckProviders(win);
        await FinalCases(win);
#if FILM
        await Film(win);
#endif
        win.Quit();
    }
    static async Task FinalCases(MainWindow win)
    {
        win.NewChat();
        var settings=(Preferences)typeof(Preferences).GetMethod("ReadProfiles",BindingFlags.NonPublic|BindingFlags.Static)
            .Invoke(null,new object[] {new [] {Model,"offline-dummy","Ctrl+Alt+Space","48","80","true","true",
            "profiles-v1","2","deepseek-flash","test-deep","https://example.com/tenant/v1/chat/completions","tenant/long-long-long-very-long-model-2026-preview","test-custom"}});
        typeof(MainWindow).GetMethod("UsePreferences",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(win,new object[]{settings});
        draft.Text="第一行\n第二行\n第三行\n第四行\n第五行\n第六行\n第七行\n第八行";
        var data=new DataObject();data.SetData(DataFormats.Bitmap,ChartScreenshot(),false);
        Check(PasteData(data,DataFormats.Bitmap),"compact picture");
        await Until(()=>Named<Border>("AttachmentTray").IsVisible && send.IsEnabled,"compact picture prepared");
        await WaitLayout();
        Capture("small-image.png");
        Check(Named<TextBlock>("ModelName").ActualWidth>=38,"long model leaves usable space");
        win.CollapseToOrb(); await WaitLayout(); win.ShowPanel(); await WaitLayout();
        Check(draft.Text.Contains("第八行")&&Named<Border>("AttachmentTray").IsVisible,"recover image and text after hide");
        win.NewChat();Switch(win,1); win.Width=528;await WaitLayout();
        Capture("back-home.png");
        var samples=new List<double>();
        SizeChangedEventHandler record=delegate { samples.Add(win.ActualHeight); };
        win.SizeChanged+=record;
        var slow=Send("日落前适合拍人像吗？");
        await WaitLayout();win.SizeChanged-=record;
        Capture("pending.png");
        Console.WriteLine("Resize trace: "+String.Join(", ",samples.Select(h=>h.ToString("F1"))));
        Check(samples.Count>0 && samples.Max()<285, "bounded resize");
        for(int i=1;i<samples.Count;i++)Check(samples[i]>=samples[i-1]-1,"non-monotone resize");
        win.CollapseToOrb(); await Task.Delay(120);
        Check(!win.IsVisible && !slow.Token.IsCancellationRequested,"background keeps working");
        slow.Emit("适合。让太阳落在人物侧后方，脸朝明亮的天空。");
        slow.End.SetResult(true);await Until(Idle,"finish in background");
        win.ShowPanel();await WaitLayout();
        Check(VisibleText("适合。让太阳落在人物侧后方，脸朝明亮的天空。"),"completed reply survives");
        Capture("short.png");
        win.CollapseToOrb();win.ShowPanel();await WaitLayout();
        Check(messages.Children.Count==0 && win.Height<175,"compact reopening");
        for(int i=0;i<5;i++){draft.Text="保留 "+i;win.CollapseToOrb();win.ShowPanel();}
        await WaitLayout();Check(draft.Text=="保留 4","repeated toggle preserves draft");
        win.NewChat();await WaitLayout();
        var longResponse=Send("长回答保留开头");
        await WaitLayout();
        longResponse.Emit(String.Join("\n\n",Enumerable.Repeat("测试段落，用来确认首屏没有跳过。",40)));
        await WaitLayout();
        var scroll=Named<ScrollViewer>("ConversationScroll");
        Console.WriteLine("First paragraph offset "+scroll.VerticalOffset+" of "+scroll.ScrollableHeight);
        Capture("reading.png");
        var jump=Named<Button>("JumpButton");
        var bar=(FrameworkElement)scroll.Template.FindName("PART_VerticalScrollBar",scroll);
        Check(jump.IsVisible && bar.IsVisible && jump.TranslatePoint(new Point(0,0),view).X >=
            messages.TranslatePoint(new Point(messages.ActualWidth,0),view).X &&
            bar.TranslatePoint(new Point(0,bar.ActualHeight),view).Y <= jump.TranslatePoint(new Point(0,0),view).Y,
            "scroll shortcut clears scrollbar and message content");
        Check(scroll.VerticalOffset<40 && scroll.ScrollableHeight>300,"first paragraph retained");
        longResponse.End.SetResult(true);await Until(Idle,"complete long response");
        await WaitLayout();Capture("long.png");
        win.WindowState=WindowState.Maximized;await WaitLayout();
        win.NewChat();await WaitLayout();Capture("last-home.png");
        Check(win.WindowState==WindowState.Normal && win.Height<175,"compact home after maximized chat");
        Console.WriteLine("PASS long model label, multiline + image, state changes, background reply, compact reopen, scroll position, quick toggles.");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int RunDispatcher()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        int code = 1;
        app.Dispatcher.BeginInvoke(new Action(async delegate {
            try { await RunCases(); code = 0; }
            catch (Exception ex) { Console.WriteLine(ex); }
            finally {
                if (Directory.Exists(HistoryPath))
                {
                    foreach (var record in Directory.GetFiles(HistoryPath,"*.qah")) File.Delete(record);
                    Directory.Delete(HistoryPath);
                }
                app.Shutdown();
            }
        }));
        app.Run();
        return code;
    }
    [STAThread] static int Main(string[] args)
    {
        if (args.Length != 0)
        {
            Check(args.Length == 2 && args[0] == "--worker", "invalid child arguments");
            RequireTestDesktop(args[1]);
            using (var watchdog = new System.Threading.Timer(_ => Environment.Exit(3), null, 60000, Timeout.Infinite))
            using (var log = new StreamWriter(Path.Combine(Folder, "verify.log"), false, new UTF8Encoding(false))) {
                log.AutoFlush = true;
                Console.SetOut(log);
                var block = new OfflineOnly();
                WebRequest.DefaultWebProxy = block;
                Check(WebRequest.RegisterPrefix("http://", block) && WebRequest.RegisterPrefix("https://", block),
                    "could not install process-local network guards");
                Console.WriteLine("Isolated desktop verified. Mock transport and synthetic archive only.");
                return RunDispatcher();
            }
        }
        string name = "QuickAI-UI-" + Guid.NewGuid().ToString("N");
        IntPtr desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x01FF, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw new Win32Exception();
        try
        {
            var start = new StartupInfo { cb = Marshal.SizeOf(typeof(StartupInfo)), desktop = name };
            ProcessInfo process;
            string exe = Assembly.GetExecutingAssembly().Location;
            if (!CreateProcess(exe, new StringBuilder("\"" + exe + "\" --worker " + name), IntPtr.Zero, IntPtr.Zero, false,
                    0x08000000, IntPtr.Zero, Folder, ref start, out process))
                throw new Win32Exception();
            try
            {
                Check(WaitForSingleObject(process.process, 70000) == 0, "isolated desktop process timeout");
                int code;
                Check(GetExitCodeProcess(process.process, out code), "read process exit code");
                string log = Path.Combine(Folder, "verify.log");
                if (File.Exists(log)) Console.WriteLine(File.ReadAllText(log, Encoding.UTF8));
                if (code != 0) Console.Error.WriteLine("Window test worker failed: " + code);
                return code;
            }
            finally { CloseHandle(process.thread); CloseHandle(process.process); }
        }
        finally { CloseDesktop(desktop); }
    }
}
