using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Map = System.Collections.Generic.Dictionary<string, object>;

partial class Hub
{
    // HMI707 MIoT revisions 1 and 2. Keep native states separate from Dreame.
    const string V1Model = "chuangmi.vacuum.hmi707";
    const string V1Props = "2.1,2.2,2.4,2.8,3.1,7.8,8.1,9.1";
    static readonly string[] V1States = { "", "Đang ngủ", "Sẵn sàng", "Đã tạm dừng", "Đang dọn",
        "Đang về trạm", "Đang sạc", "Robot báo lỗi", "Điều khiển từ xa", "Đã sạc đầy",
        "Đã tắt", "Tạm dừng về trạm" };
    static readonly string[] V1Faults = { "Không có lỗi","Pin yếu","Hết pin","Bánh xe","Cản va chạm",
        "Robot bị nghiêng","Cảm biến laser","Cảm biến trước","Cảm biến bẩn","Chổi chính","Chổi bên",
        "Quạt hút","Nắp laser","Hộp bụi đầy","Thiếu hộp bụi","Kiểm tra hộp bụi","Vật cản",
        "Robot bị nhấc","Kiểm tra nước","Hết nước","Không tới được đích","Trong vùng cấm",
        "Cảm biến chống rơi","Bơm nước","Không tìm được trạm","Bình nước","Thiếu khăn lau",
        "Tốc độ laser","Vật cản khi về trạm","Kết nối hộp bụi" };
    bool V1 { get { return current != null && current.v1; } }
    void V1Layout(bool on)
    {
        Show("advancedD9", !on); Show("map", !on);
        Show("v1Panel", on);
        Show("floor", !on);
        if (on) Show("empty", false);
        C<TextBlock>("mapTitle").Text = on ? "IMILAB V1   ·   Thử nghiệm" : "Bản đồ nhà";
        C<TextBlock>("areaLabel").Text = on ? "Chế độ dọn" : "Diện tích đã dọn";
        C<TextBlock>("timeLabel").Text = on ? "Mã lỗi" : "Thời gian dọn";
        if (on) ClearV1();
    }
    void ClearV1()
    {
        foreach (var n in new[]{"area","minutes","v1Filter","v1Water","v1Volume","v1Mode","v1Fault"})
            C<TextBlock>(n).Text = "—";
        C<TextBlock>("mapinfo").Text="Đang chờ dữ liệu V1";
        C<TextBlock>("mapmsg").Text="Bản đồ và dọn theo phòng chưa được hỗ trợ.";
    }
    static int V1Value(Map[] rows, string id, string key)
    {
        if(rows!=null) foreach(var row in rows)
        {
            if(row==null || (Get(row,"did")!="" && Get(row,"did")!=id)) continue;
            if(Get(row,"siid")+"."+Get(row,"piid")==key) return Value(row);
        }
        return -1;
    }
    static string V1Action(string key, int state, int fault, int fan)
    {
        if(state<1 || state>11 || state==7 || state==8 || state==10) return null;
        if(key=="pause") return state==4 ? "action run --siid 7 --aiid 5" :
            state==5 ? "action run --siid 7 --aiid 6" : null;
        if(fault!=0) return null;
        if(key=="start"){
            if(state==3) return "action run --siid 7 --aiid 3";
            if(state==1||state==2||state==6||state==9) return "action run --siid 2 --aiid 1";
        }
        if(key=="dock"){
            if(state==11) return "action run --siid 7 --aiid 7";
            if(state>=1 && state<=4) return "action run --siid 3 --aiid 1";
        }
        if(Regex.IsMatch(key,@"\As[0-3]\z") && fan>=1 && fan<=4 && state!=5 && state!=11)
            return "prop set --siid 2 --piid 4 --value "+(key[1]-'0'+1);
        return null;
    }
    static string V1Percent(int n){return n>=0 && n<=100?n+"%":"—";}
    void RenderV1(int state,int fault,int battery,int fan,int type,int water,int volume,int filter)
    {
        if(!V1 || state<1) throw new IOException();
        string status=state<V1States.Length?V1States[state]:"Trạng thái "+state;
        // Render supplies only shared battery and fan styling. Restore V1 semantics below.
        Render(2,battery,fan>=1 && fan<=4?fan-1:-1);
        current.state=state; current.fan=fan; current.fault=fault;
        C<TextBlock>("state").Text=status;
        foreach(var k in new[]{"start","pause","dock","s0","s1","s2","s3"})
            B(k).IsEnabled=V1Action(k,state,fault,fan)!=null;
        B("start").Content=state==3?"Tiếp tục dọn dẹp":"Bắt đầu dọn dẹp";
        B("dock").Content=state==11?"Tiếp tục về trạm":"Về trạm sạc";
        C<TextBlock>("area").Text=type>=0 && type<=2?new[]{"Hút bụi","Lau nhà","Hút và lau"}[type]:"—";
        C<TextBlock>("minutes").Text=fault<0?"—":fault.ToString();
        C<TextBlock>("v1Mode").Text=fan>=0 && fan<=4?new[]{"Chỉ lau","Yên tĩnh","Tiêu chuẩn","Mạnh","Turbo"}[fan]:"—";
        C<TextBlock>("v1Water").Text=water>=1 && water<=4?"Mức "+water:water==0?"Lau":"—";
        C<TextBlock>("v1Filter").Text=V1Percent(filter);
        C<TextBlock>("v1Volume").Text=V1Percent(volume);
        string issue=fault<0?"Chưa đọc được mã lỗi":fault<V1Faults.Length?V1Faults[fault]:"Mã lỗi "+fault;
        if(state==7 && fault==0)issue="Kiểm tra lỗi trong Xiaomi Home";
        C<TextBlock>("v1Fault").Text=issue;
        C<TextBlock>("mapinfo").Text=demo?"Mô phỏng · Không gửi lệnh":"Xiaomi Cloud · hmi707";
        if(prev!=state && (prev>0||state==7)) Notify(status+(state==7?" · "+issue:""),state==7);
        prev=state; failures=0;
    }
    async Task ReadV1()
    {
        lan=false;
        if(demo){RenderV1(current.state,0,current.battery,current.fan,2,2,65,86);return;}
        var rows=js.Deserialize<Map[]>(await Run("prop gets --json --did "+did+" --props "+V1Props));
        Func<string,int> read=k=>V1Value(rows,did,k);
        RenderV1(read("2.1"),read("2.2"),read("3.1"),read("2.4"),read("2.8"),read("7.8"),read("8.1"),read("9.1"));
    }
    bool V1Confirmed(string key,int before)
    {
        if(key=="start")return current.state==4;
        if(key=="pause")return current.state==(before==5?11:3);
        if(key=="dock")return current.state==5||current.state==6||current.state==9;
        return current.fan==key[1]-'0'+1;
    }
    async Task SendV1(string key)
    {
        int before=current.state;
        string command=V1Action(key,before,current.fault,current.fan);
        if(command==null){Say("Chưa thể gửi lệnh ở trạng thái này.");return;}
        if(demo){
            if(key=="start")current.state=4;
            else if(key=="pause")current.state=before==5?11:3;
            else if(key=="dock")current.state=5;
            else current.fan=key[1]-'0'+1;
            await ReadV1();return;
        }
        if((key=="start"||key=="dock") && MessageBox.Show(w,B(key).Content+" với "+current.name+"?",
            "IMILAB V1",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)
        {Say("Đã hủy.");return;}
        await ReadV1();
        if(before!=current.state || command!=V1Action(key,current.state,current.fault,current.fan)){
            Say("Trạng thái đã đổi. Chưa gửi lệnh.");return;
        }
        if(key[0]=='s' && V1Confirmed(key,before)){Say("Đã ở mức này.");return;}
        string result=await Run(command+" --did "+did);
        var match=Regex.Match(result,@"(?m)^code=(-?\d+)\r?$");
        if(match.Success && match.Groups[1].Value!="0"){
            Say("V1 từ chối lệnh (mã "+match.Groups[1].Value+").");return;
        }
        for(int i=0;i<3;i++){
            await Task.Delay(2000);await ReadV1();
            if(V1Confirmed(key,before)){Say("Đã xác nhận qua trạng thái V1.");return;}
            if(current.state==7)break;
        }
        Notify("Chưa xác nhận được lệnh V1. Kiểm tra Xiaomi Home trước khi thử lại.",true);
    }
    void CheckV1()
    {
        var v=Parse(new Map{{"did","707"},{"model",V1Model}});
        if(v==null||!v.v1||v.w10||Parse(new Map{{"did","2"},{"model","chuangmi.vacuum.hmi707pro"}})!=null)
            throw new Exception("V1 identity");
        bots.Add(v);SelectBot(bots.Count-1);
        RenderV1(4,0,42,2,2,3,75,89);
        if(B("map").Visibility==Visibility.Visible||B("rooms").Visibility==Visibility.Visible||
           B("start").IsEnabled||!B("pause").IsEnabled||C<TextBlock>("battery").Text!="42%"||
           C<TextBlock>("v1Filter").Text!="89%"||C<TextBlock>("state").Text!="Đang dọn")
            throw new Exception("V1 display");
        if(V1Action("pause",4,0,2)!="action run --siid 7 --aiid 5"||
           V1Action("start",3,0,2)!="action run --siid 7 --aiid 3"||
           V1Action("start",9,0,2)!="action run --siid 2 --aiid 1"||
           V1Action("dock",2,0,2)!="action run --siid 3 --aiid 1"||
           V1Action("pause",5,0,2)!="action run --siid 7 --aiid 6"||
           V1Action("dock",11,0,2)!="action run --siid 7 --aiid 7"||
           V1Action("s3",2,0,1)!="prop set --siid 2 --piid 4 --value 4"||
           V1Action("start",7,1,2)!=null||V1Action("start",2,-1,2)!=null||
           V1Action("start",99,0,1)!=null||V1Action("s0",2,0,0)!=null||
           V1Value(new[]{new Map{{"did","999"},{"siid",3},{"piid",1},{"value",44},{"code",0}}},"707","3.1")!=-1)
            throw new Exception("V1 commands");
        SendV1("pause").GetAwaiter().GetResult();if(current.state!=3)throw new Exception("pause");
        SendV1("start").GetAwaiter().GetResult();if(current.state!=4)throw new Exception("resume");
        SelectBot(1);
        if(B("map").Visibility!=Visibility.Visible||B("rooms").Visibility!=Visibility.Visible)
            throw new Exception("D9 layout");
    }
}
