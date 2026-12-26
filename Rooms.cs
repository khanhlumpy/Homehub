using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Security.Cryptography;
using System.Text;
using Map = System.Collections.Generic.Dictionary<string, object>;
partial class Hub
{
    public class BindingD9
    {
        public string Name { get; set; }
        public int Room { get; set; }
        public int FloorId { get; set; }
        public string Time { get; set; }
        public bool Enabled { get; set; }
        public override string ToString()
        {
            return Time + "  ·  Phòng #" + Room + "  ·  Bản đồ " + FloorId + (Enabled ? "  ·  Bật" : "  ·  Tắt");
        }
    }
    static List<BindingD9> Timers(string data)
    {
        var ret = new List<BindingD9>();
        foreach (string row in data.Split(';'))
        {
            var a = row.Split('-');
            int f, r;
            if (a.Length < 9 || a[1] == "3" || !int.TryParse(a[5], out f) || f < 0 || !int.TryParse(a[8], out r) ||
                r < 1 || r > 63)
                continue;
            string t = a[2];
            if (t.Length == 4 && !t.Contains(":"))
                t = t.Insert(2, ":");
            ret.Add(new BindingD9 { Time = t, Enabled = a[1] == "1" || a[1] == "2", Room = r, FloorId = f });
        }
        return ret;
    }
    string Payload(string id, BindingD9[] rooms, int n, int fan, int water)
    {
        if (rooms.Length < 1 || rooms.Length > 4 || rooms.Select(x => x.FloorId).Distinct().Count() != 1 ||
            rooms.Select(x => x.Room).Distinct().Count() != rooms.Length ||
            rooms.Any(x => x.Room < 1 || x.Room > 63 || x.FloorId < 0) || n < 1 || n > 2 || fan < 0 || fan > 3 ||
            water < 1 || water > 3)
            throw new ArgumentException();
        string opts =
            js.Serialize(new { selects = rooms.Select((x, i) => new[] { x.Room, n, fan, water, i + 1 }).ToArray() });
        return js.Serialize(
            new[] { new { did = id, siid = 4, aiid = 1,
                          @in = new object[] { new { piid = 1, value = 18 }, new { piid = 10, value = opts } } } });
    }
    void RoomTest()
    {
        var q = Timers(
            "1-0-0830-0000000-0-192-1-2-5;2-0-09:15-0-0-192-1-2-3;3-1-0810-0-0-192-1-2-0;4-1-0600-0-0-192-1-2-2,3");
        if (q.Count != 2 || !Payload("123", q.ToArray(), 2, 3, 1).Contains("[[5,2,3,1,1],[3,2,3,1,2]]"))
            throw new Exception("rooms");
        q[1].FloorId = 10;
        try
        {
            Payload("1", q.ToArray(), 1, 2, 1);
            throw new Exception("mixed maps");
        }
        catch (ArgumentException)
        {
        }
    }
    async void Rooms()
    {
        if (busy || !online || current == null || current.w10)
            return;
        Lock(true);
        timer.Stop();
        bool sent = false;
        try
        {
            List<BindingD9> available;
            if (demo)
                available = Timers("1-0-0730-0-0-7-1-2-8;2-0-0810-0-0-7-1-2-9");
            else
            {
                var info = js.Deserialize<Map>(await Run("prop get --json --did " + did + " --siid 8 --piid 2"));
                if (Get(info, "code") != "0")
                    throw new IOException();
                available = Timers(Get(info, "value"));
            }
            if (available.Count == 0)
            {
                Say("Không thấy lịch một phòng. Tạo lịch một phòng trong Xiaomi Home, tắt lịch rồi thử lại.");
                return;
            }
            var dialog = new Window { Owner = w,
                                      Title = "CleanHub · Dọn theo phòng",
                                      WindowStartupLocation = WindowStartupLocation.CenterOwner,
                                      Width = 460,
                                      Height = 510,
                                      Background = w.Background,
                                      Foreground = w.Foreground,
                                      FontFamily = w.FontFamily,
                                      FontSize = 15 };
            dialog.Resources.MergedDictionaries.Add(w.Resources);
            var p = new StackPanel { Margin = new Thickness(20) };
            dialog.Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            p.Children.Add(new TextBlock { Text = current.name, FontSize = 22, FontWeight = FontWeights.SemiBold });
            p.Children.Add(new TextBlock { Text = "Chọn tối đa 4 phòng từ lịch Xiaomi Home theo thứ tự dọn. Kiểm tra " +
                                                  "bản đồ trên điện thoại trước khi gửi.",
                                           Margin = new Thickness(0, 12, 0, 12) });
            var chosen = new List<BindingD9>();
            foreach (var r in available.GroupBy(v => new { v.Room, v.FloorId }).Select(g => g.First()))
            {
                var c = new CheckBox { Content = r.ToString(), Foreground = Brushes.White,
                                       Margin = new Thickness(0, 8, 0, 8) };
                c.Checked += (o, e) => chosen.Add(r);
                c.Unchecked += (o, e) => chosen.Remove(r);
                p.Children.Add(c);
            }
            p.Children.Add(
                new TextBlock { Text = "Số lượt, lực hút và mức nước", Margin = new Thickness(0, 18, 0, 6) });
            var settings = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
            var count = new ComboBox { ItemsSource = new[] { "1 lượt", "2 lượt" }, SelectedIndex = 0 };
            var fan = new ComboBox { ItemsSource = new[] { "Yên tĩnh", "Tiêu chuẩn", "Mạnh", "Turbo" },
                                     SelectedIndex = current.fan < 0 ? 1 : current.fan };
            var water = new ComboBox { ItemsSource = new[] { "Thấp", "Vừa", "Cao" }, SelectedIndex = 0 };
            foreach (var field in new[] { count, fan, water })
            {
                field.Padding = new Thickness(6);
                settings.Children.Add(field);
            }
            p.Children.Add(settings);
            var send = new Button { Content = demo ? "Mô phỏng dọn phòng" : "Xác nhận lựa chọn",
                                    Margin = new Thickness(0, 20, 0, 8) };
            var back = new Button { Content = "Quay lại", IsCancel = true };
            p.Children.Add(send);
            p.Children.Add(back);
            send.Click += (o, e) =>
            {
                if (chosen.Count < 1 || chosen.Count > 4 || chosen.Select(x => x.FloorId).Distinct().Count() != 1)
                {
                    MessageBox.Show(dialog, "Chọn 1–4 phòng cùng bản đồ.");
                    return;
                }
                if (demo ||
                    MessageBox.Show(dialog,
                                    current.name + " · Bản đồ " + chosen[0].FloorId + "\nPhòng " +
                                        string.Join(" → ", chosen.Select(x => x.Room.ToString())) + "\n" + count.Text +
                                        " · " + fan.Text + " · Nước " + water.Text + "\nBắt đầu dọn ngay?",
                                    "CleanHub", MessageBoxButton.YesNo, MessageBoxImage.Question,
                                    MessageBoxResult.No) == MessageBoxResult.Yes)
                    dialog.DialogResult = true;
            };
            if (dialog.ShowDialog() != true)
                return;
            var body =
                Payload(did, chosen.ToArray(), count.SelectedIndex + 1, fan.SelectedIndex, water.SelectedIndex + 1);
            if (demo)
            {
                current.fan = fan.SelectedIndex;
                Simulate("start");
                await Read();
                return;
            }
            var status = Value(js.Deserialize<Map>(await Run("prop get --json --did " + did + " --siid 2 --piid 1")));
            if (status != 2 && status != 6)
            {
                Say("Chỉ dọn phòng khi D9 đang nghỉ hoặc sạc.");
                return;
            }
            var file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(temp), "selection.json");
            try
            {
                File.WriteAllText(file, body);
                sent = true;
                var result = js.Deserialize<Map[]>(await Run("action batch --json --params-file \"" + file + "\""))[0];
                if (Get(result, "code") != "0")
                {
                    Say("Robot chưa chấp nhận lệnh.");
                    return;
                }
                await Task.Delay(1500);
                await Read();
            }
            finally
            {
                File.Delete(file);
            }
        }
        catch
        {
            Say(sent ? "Chưa xác nhận kết quả. Kiểm tra Xiaomi Home trước khi thử lại."
                     : "Không đọc được lịch. Chưa gửi lệnh.");
        }
        finally
        {
            timer.Start();
            Lock(false);
        }
    }
}
