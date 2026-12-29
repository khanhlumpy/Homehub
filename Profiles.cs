using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
using Map = System.Collections.Generic.Dictionary<string, object>;
partial class Hub
{
    class Bot
    {
        public readonly string id, name;
        public readonly bool w10, v1; public int fault;
        public bool local;
        public int state, battery, fan = 1, water = 2;
        public Bot(string id, string name, bool w10, bool v1=false)
        {
            this.id = id;
            this.name = name;
            this.w10 = w10; this.v1=v1;
            state = 6;
            battery = w10 ? 78 : 91;
        }
        public string Model
        {
            get {
                return v1 ? "IMILAB V1" : w10 ? "Dreame W10" : "Dreame D9";
            }
        }
        public override string ToString()
        {
            if (id.StartsWith("demo"))
                return name;
            return name + (name == Model ? "" : " · " + Model) + "  ·  " + id.Substring(Math.Max(0, id.Length - 4));
        }
    }
    List<Bot> bots = new List<Bot>();
    Bot current;
    bool demo;
    static Bot Parse(Map dev)
    {
        if (dev == null)
            return null;
        string model = Get(dev, "model"), id = Get(dev, "did"), name = Get(dev, "name").Trim();
        if (!Regex.IsMatch(id, @"\A[0-9]{1,20}\z") ||
            (model != "dreame.vacuum.p2009" && model != "dreame.vacuum.p2027" && model != V1Model))
            return null;
        bool w10 = model.EndsWith("p2027");
        if(model==V1Model)return new Bot(id,name==""?"IMILAB V1":name,false,true);
        var bot = new Bot(id, string.IsNullOrWhiteSpace(name) ? (w10 ? "Dreame W10" : "Dreame D9") : name, w10);
        bot.local = Get(dev, "local_ip") != "" && Get(dev, "token").Length == 32;
        return bot;
    }
    void NewTitle()
    {
        current = null; V1Layout(false);
        C<TextBlock>("title").Text = "CleanHub";
        C<TextBlock>("brand").Text = "D9   /   W10   /   IMILAB V1";
        Show("wet", false);
        Show("flat", false);
        Show("inside", true);
        Show("circle", true);
    }
    void SelectBot(int i)
    {
        current = bots[i];
        did = current.id;
        Reset();
        NewDevice();
        C<TextBlock>("title").Text = current.name;
        C<TextBlock>("brand").Text = (demo ? "MÔ PHỎNG   /   " : "") + current.Model;
        Show("wet", current.w10);
        Show("flat", current.w10);
        Show("circle", !current.w10);
        Show("inside", !current.w10);
        V1Layout(V1); B("dock").Content="Về trạm sạc"; B("rooms").Visibility = current.w10 || V1 ? Visibility.Collapsed : Visibility.Visible;
    }
    void Moisture(int water)
    {
        if (!current.w10)
            return;
        current.water = water;
        for (int i = 1; i <= 3; i++)
        {
            var b = B("m" + i);
            b.IsEnabled = water >= 1 && water <= 3;
            b.Background = new SolidColorBrush(i == water ? Color.FromRgb(24, 116, 102) : Color.FromRgb(37, 52, 65));
        }
    }
    void Simulate(string key)
    {
        if (!demo)
            throw new InvalidOperationException();
        switch (key)
        {
        case "start":
            current.state = 1;
            break;
        case "pause":
            current.state = 3;
            break;
        case "dock":
            current.state = 6;
            break;
        default:
            Command(key, current.w10);
            if (key[0] == 's')
                current.fan = key[1] - '0';
            else
                current.water = key[1] - '0';
            break;
        }
    }
    static ImageSource Sample()
    {
        var g = new DrawingGroup();
        using (var d = g.Open())
        {
            var edge = new Pen(new SolidColorBrush(Color.FromRgb(22, 34, 45)), 4);
            var colors = new[] { "#79CEBB", "#A9BCEE", "#E7BC77", "#B5A0DD" };
            var boxes = new[] { new Rect(0, 0, 102, 100), new Rect(102, 0, 135, 164), new Rect(0, 100, 102, 105),
                                new Rect(102, 164, 87, 41) };
            for (int i = 0; i < boxes.Length; i++)
                d.DrawRoundedRectangle((Brush) new BrushConverter().ConvertFromString(colors[i]), edge, boxes[i], 6, 6);
            var path = new Pen(Brushes.White, 1.4);
            for (int i = 0; i < 9; i++)
            {
                double y = 16 + i * 9;
                d.DrawLine(path, new Point(15, y), new Point(86, y));
                if (i < 8)
                {
                    int x = i % 2 == 0 ? 86 : 15;
                    d.DrawLine(path, new Point(x, y), new Point(x, y + 9));
                }
            }
            d.DrawEllipse(Brushes.White, edge, new Point(86, 88), 7, 7);
            d.DrawRoundedRectangle(Brushes.MidnightBlue, null, new Rect(190, 138, 28, 12), 4, 4);
        }
        g.Freeze();
        return new DrawingImage(g);
    }
    void CheckProfiles()
    {
        if (Parse(new Map { { "did", "4" }, { "model", "unknown" } }) != null)
            throw new Exception("unknown model");
        var b = Parse(new Map { { "did", "123" }, { "name", "Robot" }, { "model", "dreame.vacuum.p2027" } });
        if (!b.w10 || b.name != "Robot" || Command("s2", true) != "prop set --siid 2 --piid 3 --value 2" ||
            Command("m2", true) != "prop set --siid 4 --piid 5 --value 2")
            throw new Exception("W10");
        try
        {
            Command("m2");
            throw new Exception("D9 moisture command");
        }
        catch (ArgumentException)
        {
        }
        demo = true;
        bots.Add(b);
        bots.Add(new Bot("234", "Robot B", false));
        SelectBot(0);
        Render(9, 40, 2);
        if (B("start").IsEnabled || B("rooms").Visibility != Visibility.Collapsed)
            throw new Exception("W10 wash");
        Render(13, 100, 2);
        if (!B("start").IsEnabled)
            throw new Exception("W10 full");
        SelectBot(1);
        Simulate("start");
        if (b.state != 13 || current.state != 1 || C<StackPanel>("wet").Visibility != Visibility.Collapsed)
            throw new Exception("switch");
        CheckV1(); demo = false;
        bots.Clear();
        did = null;
        NewTitle();
        NewDevice();
        RoomTest();
    }
}
