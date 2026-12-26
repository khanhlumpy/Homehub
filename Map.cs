using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using F = System.Windows.Forms;
using Map = System.Collections.Generic.Dictionary<string, object>;
partial class Hub
{
    string lastId;
    int prev = -1, lastBat = -1, failures;
    bool initialMap;
    DateTime mapDue = DateTime.MinValue;
    List<string> eventsList = new List<string>();
    void Notify(string text, bool warning = false)
    {
        eventsList.Insert(0, DateTime.Now.ToString("HH:mm") + "   " + text);
        if (eventsList.Count > 25)
            eventsList.RemoveAt(25);
        var log = C<TextBlock>("history");
        log.Text = string.Join("\n", eventsList.ToArray());
        log.ToolTip = "25 sự kiện gần nhất trong phiên này";
        if (tray != null && C<CheckBox>("alerts").IsChecked == true)
            tray.ShowBalloonTip(6000, current == null ? "CleanHub" : current.name, text,
                                warning ? F.ToolTipIcon.Warning : F.ToolTipIcon.Info);
    }
    void UpdateStats(int st, int bat, int minutes, int area)
    {
        C<TextBlock>("area").Text = (area >= 0 ? area.ToString() : "—") + " m²";
        C<TextBlock>("minutes").Text = (minutes >= 0 ? minutes.ToString() : "—") + " phút";
        if (failures >= 2)
            Notify("Đã kết nối lại với robot.");
        failures = 0;
        string[] messages = { "",
                              "Đang hút bụi",
                              "Robot sẵn sàng",
                              "Đã tạm dừng",
                              "Robot báo lỗi. Kiểm tra Xiaomi Home.",
                              "Đang quay về trạm sạc",
                              "Robot đang sạc",
                              "Đang lau nhà",
                              "Đang sấy giẻ",
                              "Đang giặt giẻ",
                              "Đang về giặt giẻ",
                              "Đang lập bản đồ",
                              "Đang hút và lau",
                              "Đã sạc đầy" };
        if (st > 0 && st < messages.Length && st != prev && (prev > 0 || st == 4))
        {
            string msg = messages[st];
            if ((st == 5 || st == 6 && prev != 5) && area > 0 && minutes > 0)
                msg += " · " + area + " m² · " + minutes + " phút";
            Notify(msg, st == 4);
        }
        if (bat >= 0 && bat <= 20 && (lastBat > 20 || lastBat < 0) && st != 6)
            Notify("Pin yếu · " + bat + "%", true);
        if (bat == 100 && lastBat >= 0 && lastBat < 100 && st == 6)
            Notify("Pin đã đầy.");
        prev = st;
        if (bat >= 0)
            lastBat = bat;
    }
    void RefMap()
    {
        C<Image>("floor").Source = null;
        Show("empty", true);
        C<TextBlock>("mapinfo").Text = "Chưa tải bản đồ";
        C<TextBlock>("minutes").Text = "— phút";
        C<TextBlock>("area").Text = "— m²";
        if (demo && did != null)
        {
            C<Image>("floor").Source = Sample();
            Show("empty", false);
            C<TextBlock>("mapinfo").Text = "Sơ đồ minh họa · Dữ liệu mô phỏng";
        }
    }
    void NewDevice()
    {
        prev = lastBat = -1;
        failures = 0;
        lastId = did;
        initialMap = false;
        mapDue = DateTime.MinValue;
        eventsList.Clear();
        C<TextBlock>("history").Text = "Chưa có thay đổi trạng thái.";
        C<TextBlock>("mapmsg").Text = "";
        RefMap();
        Show("right", did != null);
        w.Width = did == null ? 480 : 896;
        w.Left = SystemParameters.WorkArea.Left + Math.Max(0, (SystemParameters.WorkArea.Width - w.Width) / 2);
    }
    static int Short(byte[] raw, int offset)
    {
        return BitConverter.ToInt16(raw, offset);
    }
    static ImageSource DecodeMap(string s)
    {
        if (s.Length > 4000000 || s.Contains(","))
            return null;
        s = s.Replace('-', '+').Replace('_', '/');
        s = s.PadRight((s.Length + 3) / 4 * 4, '=');
        byte[] z = Convert.FromBase64String(s), raw;
        if (z.Length < 8 || z[0] != 120)
            return null;
        using (var stream = new DeflateStream(new MemoryStream(z, 2, z.Length - 6), CompressionMode.Decompress)) using (
            var output = new MemoryStream())
        {
            byte[] buf = new byte[8192];
            int n;
            while ((n = stream.Read(buf, 0, buf.Length)) > 0)
            {
                if (output.Length + n > 6000000)
                    return null;
                output.Write(buf, 0, n);
            }
            raw = output.ToArray();
        }
        if (raw.Length < 27 || raw[4] != 73)
            return null;
        int width = Short(raw, 19), height = Short(raw, 21), grid = Short(raw, 17);
        if (width < 2 || height < 2 || width > 2000 || height > 2000 || grid <= 0 || raw.Length < 27 + width * height)
            return null;
        uint[] palette = { 0xff8fcdb3, 0xffa4c6f2, 0xfff2d38a, 0xffc3b5ed, 0xffefaba6, 0xff9ed5e1 };
        uint[] pixels = new uint[width * height];
        int filled = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            int v = raw[27 + i];
            if (v == 0)
                continue;
            filled++;
            int id = v & 63;
            pixels[(height - 1 - i / width) * width + i % width] = (v & 128) != 0 ? 0xff586e80U
                                                                   : id == 0 || id == 63
                                                                       ? 0xffbfcad3U
                                                                       : palette[(id - 1) % palette.Length];
        }
        if (filled < 4)
            return null;
        var img = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var drawing = new DrawingGroup();
        using (var ctx = drawing.Open())
        {
            ctx.DrawImage(img, new Rect(0, 0, width, height));
            foreach (int i in new[] { 11, 5 })
            {
                double x = (Short(raw, i) - Short(raw, 23)) / (double)grid,
                       y = height - (Short(raw, i + 2) - Short(raw, 25)) / (double)grid;
                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    double r = Math.Max(1, Math.Max(width, height) / 50.0);
                    ctx.DrawEllipse(i == 5 ? Brushes.White : Brushes.MediumSpringGreen,
                                    new Pen(Brushes.DarkSlateGray, r / 4), new Point(x, y), r, r);
                }
            }
        }
        drawing.Freeze();
        return new DrawingImage(drawing);
    }
    async Task FetchMap(bool simple = true)
    {
        if (did == null)
            return;
        if (demo)
        {
            RefMap();
            await Read();
            return;
        }
        initialMap = true;
        mapDue = DateTime.Now.AddMinutes(2);
        var status = C<TextBlock>("mapmsg");
        status.Text = "Đang yêu cầu bản đồ…";
        try
        {
            var payload = new[] { new {
                did = did, siid = 6, aiid = 1,
                @in = new[] { new { piid = 2,
                                    value = simple ? "{\"frame_type\":\"I\"}"
                                                   : "{\"req_type\":1,\"frame_type\":\"I\",\"force_type\":1}" } }
            } };
            string file = Path.Combine(Path.GetDirectoryName(temp), "map-request.json");
            string result;
            try
            {
                File.WriteAllText(file, js.Serialize(payload));
                result = await Run("action batch --json --params-file \"" + file + "\"");
            }
            finally
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
            var reply = js.Deserialize<Map[]>(result)[0];
            if (Get(reply, "code") != "0" || !reply.ContainsKey("out"))
                throw new IOException();
            bool remote = false;
            foreach (object prop in (System.Collections.IEnumerable)reply["out"])
            {
                var m = prop as Map;
                if (m == null)
                    continue;
                string key = Get(m, "piid"), value = Get(m, "value");
                if (value.Length == 0)
                    continue;
                if (key == "3" || key == "13" && !value.StartsWith("0,"))
                    remote = true;
                if (key == "13" && value.StartsWith("0,"))
                {
                    key = "1";
                    value = value.Substring(2);
                }
                if (key != "1")
                    continue;
                ImageSource frame = DecodeMap(value);
                if (frame == null)
                    continue;
                Show("empty", false);
                C<Image>("floor").Source = frame;
                C<TextBlock>("mapinfo").Text = "Bản đồ · " + DateTime.Now.ToString("HH:mm:ss");
                status.Text = "Chấm trắng là robot, xanh là trạm sạc.";
                return;
            }
            if (!remote && simple)
            {
                await FetchMap(false);
                return;
            }
            status.Text = remote ? "Robot trả tên tệp đám mây. Chưa tải được bản đồ mới."
                                 : "Robot chưa gửi ảnh mới. Bạn có thể thử lại khi robot chạy.";
        }
        catch
        {
            status.Text = "Chưa đọc được bản đồ mới từ Xiaomi.";
        }
    }
}
