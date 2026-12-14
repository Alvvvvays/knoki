using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QuickAI;

partial class Verify
{
    static RenderTargetBitmap Snapshot(FrameworkElement root)
    {
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth*1.25),(int)Math.Ceiling(root.ActualHeight*1.25),120,120,PixelFormats.Pbgra32);
        bmp.Render(root);
        return bmp;
    }

    static void Label(DrawingContext dc, string value, double x, double y, double em, Brush color, bool bold=false)
    {
        var face=new Typeface(bold?"Segoe UI Bold":"Segoe UI Semibold, Microsoft YaHei UI");
        var txt=new FormattedText(value,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,face,em,color,1.25);
        dc.DrawText(txt,new Point(x-txt.Width/2,y-txt.Height/2));
    }

    static void Keys(DrawingContext dc, double top, string label, bool active, params string[] caps)
    {
        var blue=new SolidColorBrush(Color.FromRgb(62,82,191));
        var ink=new SolidColorBrush(Color.FromRgb(52,66,99));
        Label(dc,label,67,top+16,16,active?blue:ink);
        double left=104;
        foreach(string cap in caps) {
            double width=cap.Length==3?48:cap.Length==4?54:74;
            var box=new Rect(left,top+2,width,32);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(191,202,228)),null,box,8,8);
            box.Offset(0,active?-1:-2);
            dc.DrawRoundedRectangle(active?(Brush)blue:Brushes.White,null,box,8,8);
            Label(dc,cap,left+width/2,box.Y+15,15,active?Brushes.White:ink);
            left+=width+6;
        }
    }

    static RenderTargetBitmap Backdrop(int step, BitmapSource logo)
    {
        var artwork=new DrawingVisual();
        using (var dc=artwork.RenderOpen()) {
            var sky=new LinearGradientBrush(Color.FromRgb(241,246,255),Color.FromRgb(195,205,247),28);
            dc.DrawRectangle(sky,null,new Rect(0,0,912,368));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(84,255,255,255)),null,
                Geometry.Parse("M0,0 L660,0 C435,53 500,354 0,346 Z"));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(82,154,171,236)),null,
                Geometry.Parse("M270,368 C556,339 558,118 912,134 L912,368 Z"));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(69,117,137,209)),null,
                Geometry.Parse("M520,368 C712,309 735,223 912,252 L912,368 Z"));
            dc.DrawImage(logo,new Rect(47,50,51,51));
            Label(dc,"Knoki",164,75,42,new SolidColorBrush(Color.FromRgb(31,43,69)),true);
            Label(dc,"1.0",252,72,22,new SolidColorBrush(Color.FromRgb(70,89,177)));
            Label(dc,"默认快捷键 · 唤出键可自定义",146,126,14,new SolidColorBrush(Color.FromRgb(77,91,124)));
            Keys(dc,157,"呼出",step==0,"Ctrl","Alt","Space");
            Keys(dc,209,"发送",step==1,"Enter");
            Keys(dc,261,"收起",step==2,"Esc");
        }
        var result=new RenderTargetBitmap(1140,460,120,120,PixelFormats.Pbgra32);
        result.Render(artwork);result.Freeze();
        return result;
    }

    static async Task Film(MainWindow win)
    {
        string output=Directory.CreateDirectory(Path.Combine(Folder,"frames")).FullName;
        win.NewChat();
        win.Width=528;
        Switch(win,1);
        var logo=new QuickMark();
        logo.Pose("idle",0);
        logo.Measure(new Size(52,52));logo.Arrange(new Rect(0,0,52,52));logo.UpdateLayout();
        var mark=Snapshot(logo);
        var background=Enumerable.Range(0,4).Select(i=>Backdrop(i,mark)).ToArray();
        await WaitLayout();
        Capture("start.png");
        var data=new DataObject();data.SetData(DataFormats.Bitmap,ChartScreenshot(),false);
        Check(PasteData(data,DataFormats.Bitmap),"demo paste");
        await Until(()=>Named<Border>("AttachmentTray").IsVisible && send.IsEnabled,"demo preview");
        draft.Text="图里哪个小时升温最快？";
        await WaitLayout();Capture("screenshot.png");
        win.NewChat();await WaitLayout();
        const string text="「请确认交货日期」用英语怎么说？";
        var words=new[]{"Could ","you ","please ","confirm ","the ","delivery ","date?"};
        StubResponse reply=null;
        var watch=Stopwatch.StartNew();
        var sizes=new System.Collections.Generic.List<string>();
        var encoding = new System.Collections.Generic.List<Task>();
        var samples=new System.Collections.Generic.List<RenderTargetBitmap>();
        double[] thresholds={184,211,236,255,270,279};
        EventHandler sampleSize=delegate {
            if(samples.Count<thresholds.Length && view.ActualHeight>=thresholds[samples.Count]) samples.Add(Snapshot(view));
        };
        for(int frame=0;frame<160;frame++)
        {
            if(frame>=18 && (frame-18)%2==0 && (frame-18)/2<text.Length) {
                draft.AppendText(text.Substring((frame-18)/2,1));draft.CaretIndex=draft.Text.Length;
            }
            if(frame==58){
                Check(draft.Text==text,"complete typed query");
                CompositionTarget.Rendering+=sampleSize;
                Click(send);reply=Calls.Last();
                await Task.Delay(340);
                CompositionTarget.Rendering-=sampleSize;
            }
            if(frame>=78 && (frame-78)%3==0 && (frame-78)/3<words.Length)reply.Emit(words[(frame-78)/3]);
            if(frame==101)reply.End.SetResult(true);
            if(frame==133)win.CollapseToOrb();
            if(frame==151)win.ShowPanel();
            await Task.Delay(1);
            FrameworkElement root=view;
            if(!win.IsVisible)root=(FrameworkElement)Application.Current.Windows.OfType<FloatingOrb>().First().Content;
            root.UpdateLayout();
            if(frame==115)Capture("sample-answer.png");
            var snap=frame>=58 && frame<58+samples.Count?samples[frame-58]:Snapshot(root);
            var w=snap.Width;var h=snap.Height;
            if(frame>=58 && frame<67)sizes.Add(h.ToString("F1"));
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()) {
                int step=frame<16||frame>=148?0:frame>=52&&frame<77?1:frame>=122&&frame<146?2:3;
                dc.DrawImage(background[step],new Rect(0,0,912,368));
                var box=win.IsVisible?new Rect(336,Math.Round((368-h)*.625)/1.25,w,h):new Rect(816,160,w,h);
                if(win.IsVisible){
                    var shade=new SolidColorBrush(Color.FromArgb(2,27,39,65));
                    for(int i=1;i<=22;i++){
                        var shadow=box;shadow.Offset(0,3);shadow.Inflate(i*.84,i*.84);
                        dc.DrawRoundedRectangle(shade,null,shadow,11+i*.5,11+i*.5);
                    }
                    dc.PushClip(new RectangleGeometry(box,10,10));
                    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(245,247,251)),null,box);
                }
                dc.DrawImage(snap,box);
                if(win.IsVisible)dc.Pop();
            }
            var canvas=new RenderTargetBitmap(1140,460,120,120,PixelFormats.Pbgra32);
            canvas.Render(visual);
            canvas.Freeze();
            string path=Path.Combine(output,frame.ToString("000")+".png");
            encoding.Add(Task.Run(delegate{
                var image=new PngBitmapEncoder();image.Frames.Add(BitmapFrame.Create(canvas));
                using(var file=File.Create(path))image.Save(file);
            }));
            int pause=(frame+1)*40-(int)watch.ElapsedMilliseconds;
            if(frame>=58 && frame<63)continue;
            if(pause>0)await Task.Delay(pause);
            else await Task.Delay(1);
        }
        await Task.WhenAll(encoding);
        Console.WriteLine("Captured 160 native frames in "+watch.ElapsedMilliseconds+"ms, send: "+String.Join(", ",sizes));
    }
}
