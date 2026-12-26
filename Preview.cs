using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class Hub
{
    // Render only synthetic state, with no session and no device requests.
    void Preview()
    {
        demo = true;
        Lock(true);
        Discover().GetAwaiter().GetResult();
        Lock(false);
        var content = (FrameworkElement)w.Content;
        var size = new Size(910, 780);
        content.Measure(size);
        content.Arrange(new Rect(size));
        content.UpdateLayout();
        var target = new RenderTargetBitmap(910, 780, 96, 96, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var dc = background.RenderOpen()) dc.DrawRectangle(w.Background, null, new Rect(size));
        target.Render(background);
        target.Render(content);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(target));
        using (var file = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview.png")))
            png.Save(file);
    }
}
