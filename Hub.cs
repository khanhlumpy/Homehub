using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using F = System.Windows.Forms;
using Map = System.Collections.Generic.Dictionary<string, object>;
partial class Hub
{
    string vault, temp, did, authState;
    Window w;
    Process auth;
    bool busy, lan, online;
    F.NotifyIcon tray;
    JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = 16777216 };
    DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
    T C<T>(string n)
        where T : class
    {
        return w.FindName(n) as T;
    }
    Button B(string n)
    {
        return C<Button>(n);
    }
    void Say(string s)
    {
        C<TextBlock>("note").Text = s;
    }
    void Show(string n, bool yes)
    {
        C<FrameworkElement>(n).Visibility = yes ? Visibility.Visible : Visibility.Collapsed;
    }
    void Reset()
    {
        online = false; if(V1)ClearV1();
        C<TextBlock>("state").Text = "Chưa kết nối";
        C<TextBlock>("battery").Text = "— %";
        C<ProgressBar>("level").Value = 0;
        for (int i = 0; i < 4; i++)
            B("s" + i).ClearValue(Button.BackgroundProperty);
    }
    void Lock(bool b)
    {
        busy = b;
        B("sync").IsEnabled = !b;
        B("rooms").IsEnabled = !b && did != null;
        B("map").IsEnabled = !b && did != null;
        C<StackPanel>("setup").IsEnabled = !b;
        C<StackPanel>("commands").IsEnabled = !b && online;
        C<ComboBox>("devices").IsEnabled = B("reload").IsEnabled = B("logout").IsEnabled = !b;
    }
    static string Get(Map m, string k)
    {
        return m.ContainsKey(k) ? Convert.ToString(m[k]) : "";
    }
    static void Stop(Process p)
    {
        if (p != null)
        {
            try
            {
                if (!p.HasExited)
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
            }
            catch
            {
            }
            p.Dispose();
        }
    }
    void Cancel()
    {
        Stop(auth);
        auth = null;
        C<PasswordBox>("url").Clear();
        Show("paste", false);
        B("login").Content = "Đăng nhập Xiaomi";
        if (File.Exists(temp))
            File.Delete(temp);
        C<ComboBox>("region").IsEnabled = true;
    }
    void Save()
    {
        byte[] data = ProtectedData.Protect(File.ReadAllBytes(temp), null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(vault + ".new", data);
        if (File.Exists(vault))
            File.Replace(vault + ".new", vault, null);
        else
            File.Move(vault + ".new", vault);
    }
    Process Open(string args)
    {
        string exe = ConnectorPath;
        if (!Verified(exe))
            throw new IOException();
        var si = new ProcessStartInfo(exe, args) { UseShellExecute = false,
                                                   CreateNoWindow = true,
                                                   RedirectStandardOutput = true,
                                                   RedirectStandardError = true,
                                                   RedirectStandardInput = true,
                                                   StandardOutputEncoding = Encoding.UTF8,
                                                   WorkingDirectory = Path.GetDirectoryName(vault) };
        si.EnvironmentVariables["XIAOMI_HOME_CONFIG"] = temp;
        var p = Process.Start(si);
        p.ErrorDataReceived += (o, e) =>
        {};
        p.BeginErrorReadLine();
        return p;
    }
    async Task<string> Run(string args)
    {
        if (demo)
            throw new InvalidOperationException();
        try
        {
            File.WriteAllBytes(
                temp, ProtectedData.Unprotect(File.ReadAllBytes(vault), null, DataProtectionScope.CurrentUser));
            using (var p = Open(args))
            {
                var read = p.StandardOutput.ReadToEndAsync();
                if (!await Task.Run(() => p.WaitForExit(65000)))
                {
                    p.Kill();
                    p.WaitForExit();
                    throw new TimeoutException();
                }
                string r = await read;
                if (p.ExitCode != 0)
                    throw new IOException();
                Save();
                return r;
            }
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }
    async Task Login()
    {
        Cancel();
        if (!await EnsureConnector())
            return;
        string region = new[] { "sg", "cn", "de", "us", "i2", "ru" }[C<ComboBox>("region").SelectedIndex];
        auth = Open("auth login --region " + region + " --no-browser");
        await auth.StandardOutput.ReadLineAsync();
        string url = await auth.StandardOutput.ReadLineAsync();
        var u = new Uri(url);
        if (u.Scheme != "https" || u.Host != "account.xiaomi.com" || u.AbsolutePath != "/oauth2/authorize")
            throw new IOException();
        authState = System.Web.HttpUtility.ParseQueryString(u.Query)["state"];
        if (String.IsNullOrEmpty(authState))
            throw new IOException();
        C<ComboBox>("region").IsEnabled = false;
        Show("paste", true);
        B("login").Content = "Mở lại trang đăng nhập";
        Say("Chỉ dán địa chỉ chuyển hướng vào ứng dụng này.");
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
    async Task Finish()
    {
        Uri u;
        var box = C<PasswordBox>("url");
        string input = box.Password.Trim();
        box.Clear();
        if (!Uri.TryCreate(input, UriKind.Absolute, out u) || u.Scheme != "https" || u.Host != "127.0.0.1" ||
            u.Port != 8000 || u.AbsolutePath != "/login_redirect" || input.Contains("\n") || input.Contains("\r"))
        {
            Say("Hãy dán đầy đủ địa chỉ chuyển hướng của Xiaomi.");
            return;
        }
        var q = System.Web.HttpUtility.ParseQueryString(u.Query);
        if (q["state"] != authState || String.IsNullOrEmpty(q["code"]))
        {
            Say("Đường dẫn không khớp. Hãy đăng nhập lại.");
            return;
        }
        try
        {
            if (Clipboard.ContainsText() && Clipboard.GetText().Trim() == input)
                Clipboard.Clear();
        }
        catch
        {
        }
        auth.StandardInput.WriteLine(input);
        auth.StandardInput.Flush();
        if (!await Task.Run(() => auth.WaitForExit(50000)) || auth.ExitCode != 0)
        {
            Cancel();
            Say("Xiaomi chưa xác nhận đăng nhập. Hãy thử lại.");
            return;
        }
        Save();
        Cancel();
        await Discover();
    }
    async Task Discover()
    {
        Show("setup", false);
        Show("panel", true);
        Reset();
        did = null;
        NewTitle();
        NewDevice();
        Say("Đang tìm robot…");
        var cb = C<ComboBox>("devices");
        cb.Items.Clear();
        bots.Clear();
        B("logout").Content = demo ? "Thoát mô phỏng" : "Đăng xuất";
        if (demo)
        {
            bots.Add(new Bot("demo1", "Dreame D9", false));
            bots.Add(new Bot("demo2", "Dreame W10", true));
            bots.Add(new Bot("demo3","IMILAB V1",false,true){state=9,battery=100,fan=2});
        }
        else
        {
            var data = js.Deserialize<Map>(await Run("device list --force-refresh --json"));
            foreach (var obj in data.Values)
            {
                var bot = Parse(obj as Map);
                if (bot != null && !bots.Any(x => x.id == bot.id))
                    bots.Add(bot);
            }
        }
        foreach (var b in bots)
            cb.Items.Add(b.ToString());
        if (bots.Count == 0)
        {
            Say("Không thấy D9, W10 hoặc IMILAB V1. Kiểm tra máy chủ đã chọn và quyền truy cập.");
            return;
        }
        if (bots.Count > 1 && !demo)
        {
            Say("Chọn một robot trong danh sách.");
            return;
        }
        cb.SelectedIndex = demo ? (Environment.GetCommandLineArgs().Contains("--v1") ? 2 : 1) : 0;
        SelectBot(cb.SelectedIndex);
        await Read();
    }
    static int Value(Map m)
    {
        int v;
        return Get(m, "code") == "0" && int.TryParse(Get(m, "value"), out v) ? v : -1;
    }
    async Task<int> One(int si, int pi)
    {
        return Value(
            js.Deserialize<Map>(await Run("prop get --lan --json --did " + did + " --siid " + si + " --piid " + pi)));
    }
    async Task Read()
    {
        if(V1){await ReadV1();return;}
        if (did == null)
            return;
        if (demo)
        {
            Render(current.state, current.battery, current.fan);
            Moisture(current.water);
            UpdateStats(current.state, current.battery, 16, 12);
            return;
        }
        int st = -1, bat = -1, power = -1, minutes = -1, area = -1, water = -1;
        lan = false;
        if (current.local)
        {
            try
            {
                st = await One(2, 1);
                if (st > 0)
                {
                    bat = await One(3, 1);
                    power = await One(current.w10 ? 2 : 4, current.w10 ? 3 : 4);
                    minutes = await One(4, 2);
                    area = await One(4, 3);
                    if (current.w10)
                        water = await One(4, 5);
                    lan = bat >= 0 && power >= 0;
                }
            }
            catch
            {
            }
        }
        if (!lan)
        {
            st = bat = power = minutes = area = water = -1;
            var rows =
                js.Deserialize<Map[]>(await Run("prop gets --json --did " + did + " --props " +
                                                (current.w10 ? "2.1,3.1,2.3,4.2,4.3,4.5" : "2.1,3.1,4.4,4.2,4.3")));
            foreach (var row in rows)
            {
                if (Get(row, "did") != "" && Get(row, "did") != did)
                    continue;
                switch (Get(row, "siid") + "." + Get(row, "piid"))
                {
                case "2.1":
                    st = Value(row);
                    break;
                case "3.1":
                    bat = Value(row);
                    break;
                case "4.2":
                    minutes = Value(row);
                    break;
                case "4.3":
                    area = Value(row);
                    break;
                case "4.5":
                    water = Value(row);
                    break;
                case "2.3":
                case "4.4":
                    power = Value(row);
                    break;
                }
            }
        }
        if (st < 1)
            throw new IOException();
        Render(st, bat, power);
        Moisture(water);
        UpdateStats(st, bat, minutes, area);
        if (initialMap && (st == 1 || st == 7 || st == 12) && DateTime.Now >= mapDue)
            await FetchMap();
    }
    void Render(int st, int bat, int power)
    {
        string[] modes = { "",
                           "Đang hút bụi",
                           "Sẵn sàng",
                           "Đã tạm dừng",
                           "Robot báo lỗi",
                           "Đang về trạm",
                           "Đang sạc",
                           "Đang lau nhà",
                           "Đang sấy giẻ",
                           "Đang giặt giẻ",
                           "Đang về giặt giẻ",
                           "Đang lập bản đồ",
                           "Đang hút và lau",
                           "Đã sạc đầy" };
        C<TextBlock>("state").Text = st < modes.Length ? modes[st] : "Trạng thái " + st;
        bool ok = bat >= 0 && bat <= 100;
        C<TextBlock>("battery").Text = ok ? bat + "%" : "— %";
        C<ProgressBar>("level").Value = ok ? bat : 0;
        for (int i = 0; i < 4; i++)
        {
            var b = B("s" + i);
            b.Background = new SolidColorBrush(i == power ? Color.FromRgb(24, 116, 102) : Color.FromRgb(37, 52, 65));
            b.IsEnabled = power >= 0 && power <= 3;
        }
        B("start").Content = st == 3 ? "Tiếp tục dọn dẹp" : "Bắt đầu dọn dẹp";
        B("start").IsEnabled = st == 2 || st == 3 || st == 6 || st == 13;
        B("pause").IsEnabled = st == 1 || st == 7 || st == 5 || st == 12;
        B("dock").IsEnabled = st == 1 || st == 2 || st == 3 || st == 7 || st == 12;
        current.state = st;
        current.fan = power;
        current.battery = bat;
        online = true;
        Say((demo  ? "Mô phỏng · Không gửi lệnh"
             : lan ? "Mạng nội bộ"
                   : "Xiaomi Cloud") +
            "   ·   Cập nhật lúc " + DateTime.Now.ToString("HH:mm:ss"));
    }
    static string Command(string key, bool w10 = false)
    {
        switch (key)
        {
        case "start":
            return "action run --siid 2 --aiid 1";
        case "pause":
            return "action run --siid 2 --aiid 2";
        case "dock":
            return "action run --siid 3 --aiid 1";
        }
        if (w10 && Regex.IsMatch(key, "^m[1-3]$"))
            return "prop set --siid 4 --piid 5 --value " + key[1];
        if (!Regex.IsMatch(key, "^s[0-3]$"))
            throw new ArgumentException();
        return (w10 ? "prop set --siid 2 --piid 3 --value " : "prop set --siid 4 --piid 4 --value ") + key[1];
    }
    async Task Send(string key)
    {
        if(V1 && online && did!=null){await SendV1(key);return;}
        if (!online || did == null)
            return;
        if (demo)
        {
            Simulate(key);
            await Read();
            return;
        }
        if (key == "start" &&
            MessageBox.Show(w, "Dọn hoặc tiếp tục dọn với " + current.name + "?", "CleanHub", MessageBoxButton.YesNo,
                            MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            Say("Đã hủy.");
            return;
        }
        string r = await Run(Command(key, current.w10) + " --did " + did + (lan ? " --lan" : ""));
        if (!Regex.IsMatch(r, @"(?m)^code=0\r?$"))
        {
            Say("Robot chưa xác nhận lệnh. Hãy kiểm tra trạng thái.");
            return;
        }
        await Task.Delay(1500);
        await Read();
    }
    async void Work(string key)
    {
        if (busy)
            return;
        Lock(true);
        Say("Đang xử lý…");
        try
        {
            switch (key)
            {
            case "demo":
                Cancel();
                demo = true;
                await Discover();
                break;
            case "sync":
                await Discover();
                break;
            case "login":
                await Login();
                break;
            case "finish":
                await Finish();
                break;
            case "logout":
                bool wasDemo = demo;
                Cancel();
                if (!demo)
                    File.Delete(vault);
                demo = false;
                bots.Clear();
                C<ComboBox>("devices").Items.Clear();
                did = null;
                NewTitle();
                NewDevice();
                Reset();
                Show("panel", false);
                Show("setup", true);
                Say(wasDemo ? "Đã thoát mô phỏng." : "Đã xóa phiên đăng nhập trên máy này.");
                break;
            case "map": if(V1)break;
                await FetchMap();
                Say("Cập nhật trạng thái tự động mỗi phút.");
                break;
            case "reload":
                if (did == null)
                    await Discover();
                else
                    await Read();
                break;
            default:
                await Send(key);
                break;
            }
        }
        catch
        {
            if (key == "login" || key == "finish")
                Cancel();
            if (did != null && key == "reload" && ++failures == 2)
                Notify("Không đọc được robot trong hai lần liên tiếp.", true);
            Reset();
            Say(key == "login" || key == "finish" ? "Chưa đăng nhập được. Hãy mở lại trang đăng nhập Xiaomi."
                : key == "reload" ? "Chưa đọc được robot. Kiểm tra Wi-Fi và thử cập nhật hoặc đăng nhập lại."
                                  : "Chưa xác nhận được kết quả. Kiểm tra trạng thái trước khi thử lại.");
        }
        finally
        {
            Lock(false);
        }
    }
    void Restore()
    {
        w.Show();
        w.WindowState = WindowState.Normal;
        w.Activate();
    }
    void Init(bool test)
    {
        using (var stream = typeof(Hub).Assembly.GetManifestResourceStream("Main.xaml")) w =
            (Window)XamlReader.Load(stream);
        B("rooms").Click += (o, e) => {if(!V1)Rooms();};
        if (test)
            CheckProfiles();
        foreach (string n in
                 "sync demo m1 m2 m3 map login finish start pause dock s0 s1 s2 s3 reload logout".Split(' '))
            B(n).Click += (o, e) => Work(((Button)o).Name);
        if (test)
        {
            current = new Bot("test", "test", false);
            byte[] frame = new byte[127];
            frame[4] = 73;
            frame[17] = 50;
            frame[19] = frame[21] = 10;
            for (int k = 27; k < 127; k++)
                frame[k] = 2;
            using (var mem = new MemoryStream())
            {
                mem.WriteByte(120);
                mem.WriteByte(156);
                using (var z = new System.IO.Compression.DeflateStream(
                           mem, System.IO.Compression.CompressionMode.Compress, true)) z.Write(frame, 0, frame.Length);
                mem.Write(new byte[4], 0, 4);
                if (DecodeMap(Convert.ToBase64String(mem.ToArray())) == null)
                    throw new Exception("Map test");
            }
            UpdateStats(1, 24, 7, 5);
            UpdateStats(5, 19, 30, 20);
            if (eventsList.Count != 2 || C<TextBlock>("area").Text != "20 m²")
                throw new Exception();
            Render(6, 100, 0);
            if (!B("start").IsEnabled || B("dock").IsEnabled)
                throw new Exception();
            Render(1, 45, 3);
            if (!B("pause").IsEnabled || B("start").IsEnabled)
                throw new Exception();
            Render(3, 74, 2);
            if ((string)B("start").Content != "Tiếp tục dọn dẹp" ||
                Command("pause") != "action run --siid 2 --aiid 2" ||
                Command("s3") != "prop set --siid 4 --piid 4 --value 3" || C<TextBlock>("battery").Text != "74%")
                throw new Exception();
            return;
        }
        string folder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanHub");
        Directory.CreateDirectory(folder);

        string pref = Path.Combine(folder, "alerts.off");
        var check = C<CheckBox>("alerts");
        check.IsChecked = !File.Exists(pref);
        check.Click += (o, e) =>
        {
            try
            {
                if (check.IsChecked == true)
                    File.Delete(pref);
                else
                    File.WriteAllText(pref, "off");
            }
            catch
            {
                Say("Không lưu được tùy chọn thông báo.");
            }
        };
        vault = Path.Combine(folder, "session.dat");
        temp = Path.Combine(folder, "active.json");
        if (File.Exists(temp))
            File.Delete(temp);
        C<ComboBox>("devices").SelectionChanged += (o, e) =>
        {
            int i = C<ComboBox>("devices").SelectedIndex;
            if (i >= 0 && !busy)
            {
                SelectBot(i);
                Work("reload");
            }
        };
        B("tryAlert").Click += (o, e) =>
        {
            if (check.IsChecked == true)
                Notify("Thông báo thử · CleanHub");
            else
                Say("Hãy bật Báo trên Windows để thử.");
        };
        C<Image>("floor").MouseLeftButtonUp += (o, e) =>
        {
            var src = C<Image>("floor").Source;
            if (src == null)
                return;
            var popup = new Window { Title = C<TextBlock>("mapinfo").Text,
                                     Owner = w,
                                     Background = Brushes.Black,
                                     Width = 660,
                                     Height = SystemParameters.WorkArea.Height * 0.94,
                                     WindowStartupLocation = WindowStartupLocation.CenterOwner,
                                     Content = new Image { Source = src, Stretch = Stretch.Uniform } };
            popup.ShowDialog();
        };
        tray = new F.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(
                                      Process.GetCurrentProcess().MainModule.FileName),
                                  Text = "CleanHub", Visible = true };
        var menu = new F.ContextMenuStrip();
        menu.Items.Add("Mở ứng dụng", null, (o, e) => Restore());
        menu.Items.Add("Thoát", null,
                       (o, e) =>
                       { w.Close(); });
        tray.ContextMenuStrip = menu;
        tray.BalloonTipClicked += (o, e) => Restore();
        tray.DoubleClick += (o, e) => Restore();
        w.StateChanged += (o, e) =>
        {
            if (w.WindowState == WindowState.Minimized)
                w.Hide();
        };
        w.Closing += (o, e) =>
        {
            if (busy)
            {
                e.Cancel = true;
                Say("Hãy chờ tác vụ hiện tại hoàn tất.");
                return;
            }
            timer.Stop();
            Cancel();
            tray.Dispose();
        };
        timer.Tick += (o, e) =>
        {
            if (!busy && did != null)
                Work("reload");
        };
        timer.Start();
        Lock(false);
        if (Environment.GetCommandLineArgs().Contains("--demo") && !File.Exists(vault))
        {
            w.Loaded += (o, e) => Work("demo");
        }
        else if (File.Exists(vault))
        {
            Show("setup", false);
            Show("panel", true);
            w.Loaded += (o, e) => Work("reload");
        }
    }
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--d9")) return D9.RunApp(args);
        bool test = args.Contains("--test");
        bool first;
        using (var guard = new Mutex(true, test ? "CleanHubTestLocal" : "CleanHubLocal", out first))
        {
            if (!first)
            {
                MessageBox.Show("Ứng dụng đang chạy. Nhấp đúp biểu tượng CleanHub trong khay hệ thống.");
                return 0;
            }
            try
            {
                var app = new Application();
                var d = new Hub();
                d.Init(test);
                d.B("advancedD9").Click += (o,e) => Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--d9"){UseShellExecute=false});
                if (test && args.Contains("--preview"))
                    d.Preview();
                if (!test)
                    app.Run(d.w);
                return 0;
            }
            catch (Exception ex)
            {
                if (test)
                    Console.Error.WriteLine(ex);
                else
                    MessageBox.Show("Không thể mở CleanHub. Hãy kiểm tra quyền truy cập ứng dụng.");
                return 1;
            }
        }
    }
}
