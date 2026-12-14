using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using QuickAI;

partial class Verify
{
    // Keep the first frame useful on clients that disable animated images.
    // Only native controls, a synthetic bitmap and a local response are recorded.
    static RenderTargetBitmap Snapshot(FrameworkElement root)
    {
        root.UpdateLayout();
        var result = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * 2),
            (int)Math.Ceiling(root.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        result.Render(root);
        result.Freeze();
        return result;
    }

    static RenderTargetBitmap Frame(BitmapSource panel, double width, double height)
    {
        var scene = new DrawingVisual();
        using (var dc = scene.RenderOpen())
        {
            var sky = new LinearGradientBrush(Color.FromRgb(225,239,255),Color.FromRgb(192,199,245),36);
            dc.DrawRectangle(sky,null,new Rect(0,0,width,height));
            dc.PushTransform(new ScaleTransform(width/440, height/400));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(95,255,255,255)),null,
                Geometry.Parse("M0,0 H333 C200,24 196,133 0,184 Z"));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(50,135,152,230)),null,
                Geometry.Parse("M0,400 C201,350 255,233 440,210 V400 Z"));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(55,104,123,201)),null,
                Geometry.Parse("M171,400 C293,384 338,315 440,320 V400 Z"));
            dc.Pop();

            var box = new Rect(Math.Round(width-panel.Width)/2, Math.Round(height-panel.Height)/2,
                panel.Width,panel.Height);
            var shade = new SolidColorBrush(Color.FromArgb(3,26,39,85));
            for(int i=1;i<=20;i++)
            {
                var shadow = box;
                shadow.Offset(0,3);
                shadow.Inflate(i*.78,i*.78);
                dc.DrawRoundedRectangle(shade,null,shadow,11+i*.6,11+i*.6);
            }
            dc.PushClip(new RectangleGeometry(box,11,11));
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(245,247,251)),null,box);
            dc.DrawImage(panel,box);
            dc.Pop();
        }
        var result = new RenderTargetBitmap((int)width*2,(int)height*2,192,192,PixelFormats.Pbgra32);
        result.Render(scene);
        result.Freeze();
        return result;
    }

    static async Task Film(MainWindow win)
    {
        string output = Directory.CreateDirectory(Path.Combine(Folder,"frames")).FullName;
        win.NewChat();
        win.Width = 400;
        Switch(win,1);
        await WaitLayout();
        var home = Snapshot(view);

        var data = new DataObject();
        data.SetData(DataFormats.Bitmap,ChartScreenshot(),false);
        Check(PasteData(data,DataFormats.Bitmap),"demo paste");
        await Until(()=>Named<Border>("AttachmentTray").IsVisible && send.IsEnabled,"demo preview");
        await WaitLayout();
        var attached = Snapshot(view);

        const string question = "图里哪个小时升温最快？";
        var typing = new List<BitmapSource>();
        foreach (char c in question)
        {
            draft.AppendText(c.ToString());
            draft.CaretIndex = draft.Text.Length;
            await Task.Delay(48);
            typing.Add(Snapshot(view));
        }
        Check(draft.Text==question,"complete demo question");
        Capture("screenshot.png");

        var expanding = new List<BitmapSource>();
        EventHandler sample = delegate {
            if (expanding.Count < 12) expanding.Add(Snapshot(view));
        };
        CompositionTarget.Rendering += sample;
        try { Click(send); await Task.Delay(330); }
        finally { CompositionTarget.Rendering -= sample; }
        var reply = Calls.Last();
        Check(reply.Context.Count==1 && reply.Context[0].ImageDataUrl!=null,"demo includes the chart");
        var waiting = Snapshot(view);
        var writing = new List<BitmapSource>();
        foreach (var part in new[]{"10:00"," 到 ","11:00"," 升温","最快，","一小时","升了","约 4 °C。"})
        {
            reply.Emit(part);
            await Task.Delay(115);
            writing.Add(Snapshot(view));
        }
        reply.End.SetResult(true);
        await Until(Idle,"demo finished");
        await WaitLayout();
        Capture("sample-answer.png");
        var answer = Snapshot(view);

        // Start on the completed exchange, then replay it. Reuse still frames so
        // timing is independent of desktop refresh rate and GIF encoder speed.
        var frames = new List<BitmapSource>();
        Action<BitmapSource,int> hold = (image,count) => {
            for (int i=0;i<count;i++) frames.Add(image);
        };
        hold(answer,32);
        hold(home,17);
        hold(attached,15);
        foreach(var image in typing) hold(image,2);
        hold(typing.Last(),16);
        frames.AddRange(expanding);
        hold(waiting,7);
        foreach(var image in writing) hold(image,3);
        hold(answer,160-frames.Count);
        int width = (int)Math.Ceiling(frames.Max(f=>f.Width))+40;
        int height = (int)Math.Ceiling(frames.Max(f=>f.Height))+44;
        var paths = new Dictionary<BitmapSource,string>();
        for (int i=0;i<frames.Count;i++)
        {
            string path = Path.Combine(output,i.ToString("000")+".png");
            string previous;
            if (paths.TryGetValue(frames[i],out previous)) File.Copy(previous,path,true);
            else
            {
                var image = new PngBitmapEncoder();
                image.Frames.Add(BitmapFrame.Create(Frame(frames[i],width,height)));
                using (var file=File.Create(path)) image.Save(file);
                paths.Add(frames[i],path);
            }
        }
        Console.WriteLine("Captured {0} frames at {1}x{2}, {3} distinct views",
            frames.Count,width*2,height*2,paths.Count);
    }
}
