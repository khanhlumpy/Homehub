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
using F=System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class D9 {
 string root=AppDomain.CurrentDomain.BaseDirectory, vault, temp, did, authState;
 Window w; Process auth; bool busy,lan,online; F.NotifyIcon tray;
 List<string> ids=new List<string>(); JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=16777216};
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
 T C<T>(string n) where T:class{return w.FindName(n) as T;}
 Button B(string n){return C<Button>(n);}
 void Say(string s){C<TextBlock>("note").Text=s;}
 void Show(string n,bool yes){C<FrameworkElement>(n).Visibility=yes?Visibility.Visible:Visibility.Collapsed;}
 void Reset(){online=false;C<TextBlock>("state").Text="Chưa kết nối";C<TextBlock>("battery").Text="— %";C<ProgressBar>("level").Value=0;for(int i=0;i<4;i++){B("s"+i).ClearValue(Button.BackgroundProperty);B("s"+i).ClearValue(Button.ForegroundProperty);}}
 bool closeRequested,roomVisible,roomWorking;
 bool CanClose(){return !busy||(roomVisible&&!roomWorking);}
 void QueueCloseIfReady(){
 if(closeRequested&&CanClose())w.Dispatcher.BeginInvoke(new Action(()=>{if(closeRequested)w.Close();}));
 }
 void Lock(bool b){if(b)epoch++;busy=b;QueueCloseIfReady();B("editMap").IsEnabled=B("parts").IsEnabled=B("rooms").IsEnabled=!b&&did!=null;B("map").IsEnabled=!b&&did!=null;C<StackPanel>("setup").IsEnabled=!b;C<StackPanel>("commands").IsEnabled=!b&&online;C<ComboBox>("devices").IsEnabled=B("reload").IsEnabled=B("logout").IsEnabled=!b;}
 static string Get(Map m,string k){return m.ContainsKey(k)?Convert.ToString(m[k]):"";}
 static void Stop(Process p){if(p!=null){try{if(!p.HasExited){p.Kill();p.WaitForExit(3000);}}catch{}p.Dispose();}}
 void Cancel(){Stop(auth);auth=null;C<PasswordBox>("url").Clear();Show("paste",false);B("login").Content="Đăng nhập Xiaomi";if(File.Exists(temp)) File.Delete(temp);}
 void Save(){
 byte[] data=ProtectedData.Protect(File.ReadAllBytes(temp),null,DataProtectionScope.CurrentUser);
 File.WriteAllBytes(vault+".new",data);
 if(File.Exists(vault))File.Replace(vault+".new",vault,null);else File.Move(vault+".new",vault);
 }
 Process Open(string args,bool frame=false){
 string exe=Path.Combine(root,frame?"D9Monitor.exe":"xiaomi-home-cli.exe");
 using(var sha=SHA256.Create())using(var f=File.OpenRead(exe))
 if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant()!=(frame?MonitorDigest.SHA256:"6a4afb069b305e572ef8a24a82427f9d92b45d8e3d20c07b86aae35b2490d392"))throw new IOException();
 var si=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,StandardOutputEncoding=Encoding.UTF8,WorkingDirectory=root};
 si.EnvironmentVariables["XIAOMI_HOME_CONFIG"]=temp;
 var p=Process.Start(si);p.ErrorDataReceived+=(o,e)=>{};p.BeginErrorReadLine();return p;
 }
 string localAddress,localDevice;
 DateTime nextLookup;
 async Task Locate(){
 nextLookup=DateTime.UtcNow.AddMinutes(3);
 var peers=js.Deserialize<Map>(await Run("device scan --json --timeout 3s"));
 if(!peers.ContainsKey(did)){lanReason="Không tìm thấy D9 trên Wi-Fi.";return;}
 var peer=peers[did] as Map;System.Net.IPAddress ip;
 if(peer==null||Get(peer,"did")!=did||!System.Net.IPAddress.TryParse(Get(peer,"ip"),out ip))return;
 var a=ip.GetAddressBytes();
 if(a.Length!=4||!(a[0]==10||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<=31))return;
 localAddress=ip.ToString();localDevice=did;lanReason="Đã tìm thấy D9 nhưng chưa đọc được trạng thái nội bộ.";
 }
 async Task<string> Run(string args){
 try{
 File.WriteAllBytes(temp,ProtectedData.Unprotect(File.ReadAllBytes(vault),null,DataProtectionScope.CurrentUser));
 bool direct=args.Contains(" --lan ");
 if(direct&&localAddress!=null&&localDevice==did){
 var config=js.Deserialize<Map>(File.ReadAllText(temp));
 var devices=config["devices"] as Map;
 var dev=devices[did] as Map;
 if(Get(dev,"did")!=did||Get(dev,"model")!="dreame.vacuum.p2009")throw new IOException();
 dev["local_ip"]=localAddress;
 File.WriteAllText(temp,js.Serialize(config));
 }
 using(var p=Open(args)){

 var read=p.StandardOutput.ReadToEndAsync();
 if(!await Task.Run(()=>p.WaitForExit(65000))){p.Kill();p.WaitForExit();throw new TimeoutException();}
 string r=await read;if(p.ExitCode!=0)throw new IOException();
 if(!direct)Save();return r;
 }}finally{if(File.Exists(temp))File.Delete(temp);}
 }
 async Task Login(){
 Cancel();if(!await Hub.PrepareConnector(w,Path.Combine(root,"xiaomi-home-cli.exe"),Say))return;
 auth=Open("auth login --region sg --no-browser");
 await auth.StandardOutput.ReadLineAsync();string url=await auth.StandardOutput.ReadLineAsync();
 var u=new Uri(url);if(u.Scheme!="https"||u.Host!="account.xiaomi.com"||u.AbsolutePath!="/oauth2/authorize")throw new IOException();
 authState=System.Web.HttpUtility.ParseQueryString(u.Query)["state"];
 if(String.IsNullOrEmpty(authState))throw new IOException();
 Show("paste",true);B("login").Content="Mở lại trang đăng nhập";Say("Chỉ dán địa chỉ chuyển hướng vào ứng dụng này.");
 Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
 }
 async Task Finish(){
 Uri u;var box=C<PasswordBox>("url");string input=box.Password.Trim();box.Clear();
 if(!Uri.TryCreate(input,UriKind.Absolute,out u)||u.Scheme!="https"||u.Host!="127.0.0.1"||u.Port!=8000||u.AbsolutePath!="/login_redirect"||input.Contains("\n")||input.Contains("\r")){Say("Hãy dán đầy đủ địa chỉ chuyển hướng của Xiaomi.");return;}
 var q=System.Web.HttpUtility.ParseQueryString(u.Query);
 if(q["state"]!=authState||String.IsNullOrEmpty(q["code"])){Say("Đường dẫn không khớp. Hãy đăng nhập lại.");return;}
 try{if(Clipboard.ContainsText()&&Clipboard.GetText().Trim()==input)Clipboard.Clear();}catch{} auth.StandardInput.WriteLine(input);auth.StandardInput.Flush();
 if(!await Task.Run(()=>auth.WaitForExit(50000))||auth.ExitCode!=0){Cancel();Say("Xiaomi chưa xác nhận đăng nhập. Hãy thử lại.");return;}
 Save();Cancel();await Discover();
 }
 async Task Discover(){
 Show("setup",false);Show("panel",true);Reset();did=null;Say("Đang tìm Dreame D9 trong Xiaomi Home…");
 var data=js.Deserialize<Map>(await Run("device list --force-refresh --json"));
 var cb=C<ComboBox>("devices");cb.Items.Clear();ids.Clear();
 foreach(var obj in data.Values){
 var dev=obj as Map;if(dev==null||Get(dev,"model")!="dreame.vacuum.p2009")continue;
 string id=Get(dev,"did");if(!Regex.IsMatch(id,@"^[0-9]{1,20}$"))continue;
 lanReason=Get(dev,"token").Length==0?"Xiaomi chưa cung cấp token nội bộ.":Get(dev,"local_ip").Length==0?"Thiếu địa chỉ IP nội bộ.":"D9 chưa phản hồi qua mạng nội bộ.";
 ids.Add(id);cb.Items.Add(Get(dev,"name")+"  ·  "+Get(dev,"room_name")+"  ·  "+id.Substring(Math.Max(0,id.Length-4)));
 }
 Show("devices",ids.Count>1);
 if(ids.Count==0){Say("Không tìm thấy Dreame D9 (p2009). Kiểm tra tài khoản Xiaomi Home và khu vực Việt Nam, rồi bấm Cập nhật.");return;}
 if(ids.Count>1){Say("Chọn robot trong danh sách trước khi điều khiển.");return;}
 did=ids[0];await Read();
 }
 static int Value(Map m){int v;return Get(m,"code")=="0"&&int.TryParse(Get(m,"value"),out v)?v:-1;}
 string lanReason="D9 chưa phản hồi qua mạng nội bộ.";
 async Task<int> One(int si,int pi){
 return Value(js.Deserialize<Map>(await Run("prop get --lan --json --did "+did+" --siid "+si+" --piid "+pi)));
 }
 bool polling,loadingFrame,exiting;
 int missed,epoch;
 static bool Moving(int st){return st==1||st==5||st==7;}
 static int Rate(int st,bool local){return local?1:(Moving(st)?15:60);}
 async Task<string> Live(string command,string lastObject=null){
 bool mapRequest=command=="map"||command=="watch";
 string id=did,ip=localDevice==did&&localAddress!=null?localAddress:"auto";
 if(!Regex.IsMatch(id,@"^[0-9]{1,20}$"))throw new IOException();
 return await Task.Run(async ()=>{
 using(var proc=Open(command+" "+id+" "+ip,true)){
 var output=proc.StandardOutput.ReadToEndAsync();
 byte[] bytes=ProtectedData.Unprotect(File.ReadAllBytes(vault),null,DataProtectionScope.CurrentUser);
 try{if(mapRequest)bytes=FrameConfig(bytes,lastObject);proc.StandardInput.BaseStream.Write(bytes,0,bytes.Length);proc.StandardInput.Close();}
 finally{Array.Clear(bytes,0,bytes.Length);}
 if(!proc.WaitForExit(mapRequest?13000:5000)){proc.Kill();throw new TimeoutException();}
 return await output;
 }});
 }
 Process mapAuth;
 bool linkingMap;
 int mapGeneration;
 string MapVault(){return Path.Combine(Path.GetDirectoryName(vault),"map-xiaomi.dat");}
 void MapButton(){
  B("mapConnect").Content=linkingMap?"Hủy":File.Exists(MapVault())?"Ngắt bản đồ":"Kết nối bản đồ";
 }
 byte[] FrameConfig(byte[] raw,string lastObject){
  if(!File.Exists(MapVault()))return raw;
  byte[] session=ProtectedData.Unprotect(File.ReadAllBytes(MapVault()),null,DataProtectionScope.CurrentUser);
  try{
   var serializer=new JavaScriptSerializer{MaxJsonLength=16777216};
   var config=serializer.Deserialize<Map>(Encoding.UTF8.GetString(raw));
   config["MapSession"]=Encoding.UTF8.GetString(session);
   if(lastObject!=null)config["LastObject"]=lastObject;
   return Encoding.UTF8.GetBytes(serializer.Serialize(config));
  }finally{Array.Clear(session,0,session.Length);Array.Clear(raw,0,raw.Length);}
 }
 async void ConnectMap(){
  if(linkingMap){Stop(mapAuth);return;}
  if(busy||did==null)return;
  if(File.Exists(MapVault())){
   try{File.Delete(MapVault());mapGeneration++;ForgetMap();recentPositions.Clear();cached=null;lastFrame=null;MapButton();RefMap();C<TextBlock>("mapmsg").Text="Đã ngắt phiên đọc bản đồ.";}
   catch{Say("Chưa xóa được phiên bản đồ.");}return;
  }
  linkingMap=true;mapGeneration++;Lock(true);MapButton();Show("mapAccess",true);
  C<TextBlock>("mapinfo").Text="Đang lấy mã QR…";C<TextBlock>("mapmsg").Text="";
  bool linked=false;
  try{
   using(var proc=Open("maplogin",true)){
    mapAuth=proc;
    var line=await proc.StandardOutput.ReadLineAsync();
    if(line==null||!line.StartsWith("qr "))throw new IOException();
    using(var stream=new MemoryStream(Convert.FromBase64String(line.Substring(3)))){
     var image=new System.Windows.Media.Imaging.BitmapImage();image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();
     C<Image>("mapQr").Source=image;
    }
    C<TextBlock>("mapinfo").Text="Chờ xác nhận trên điện thoại…";
    var reply=await proc.StandardOutput.ReadLineAsync();
    if(closeRequested||reply==null||!reply.StartsWith("session "))throw new IOException();
    byte[] bytes=Encoding.UTF8.GetBytes(reply.Substring(8));
    try{File.WriteAllBytes(MapVault(),ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));}
    finally{Array.Clear(bytes,0,bytes.Length);}
    linked=true;
   }
  }catch{FallbackPosition("Đã hủy hoặc QR hết hạn. Bấm Kết nối bản đồ để thử lại.");}
  finally{
   Stop(mapAuth);mapAuth=null;linkingMap=false;C<Image>("mapQr").Source=null;
   Show("mapAccess",false);MapButton();Lock(false);
  }
  if(linked&&!closeRequested){mapGeneration++;mapDue=DateTime.MinValue;C<TextBlock>("mapinfo").Text="Đang tải bản đồ D9…";StartMap();}
 }
 static int[] ParsePulse(Map[] rows,string id){
 int[] a={-1,-1,-1,-1,-1,-1};
 foreach(var row in rows){
 if(Get(row,"did")!=""&&Get(row,"did")!=id)continue;
 switch(Get(row,"siid")+"."+Get(row,"piid")){
 case "2.1":a[0]=Value(row);break;
 case "3.2":a[5]=Value(row);break;case "3.1":a[1]=Value(row);break;
 case "4.4":a[2]=Value(row);break;
 case "4.2":a[3]=Value(row);break;
 case "4.3":a[4]=Value(row);break;
 }}
 if(a[0]<1||a[1]<0)throw new IOException();
 return a;
 }
 void PaintStatus(int state,int battery,int fan,int minutes,int area,int charge){
 bool atBase=AtDock(state,charge);
 bool done=Sleeping(state,charge);
 bool changed=state!=prev||atBase!=docked||done!=sleeping||missed>0;
 sleeping=done;
 if(atBase&&!docked)cached=null;
 docked=atBase;
 missed=0;
 Render(state,battery,fan);ShowDock(state,charge);if(sleeping)C<TextBlock>("state").Text="Sạc xong";UpdateStats(state,battery,minutes,area);
 int seconds=Rate(state,lan);
 if(timer.Interval.TotalSeconds!=seconds)timer.Interval=TimeSpan.FromSeconds(seconds);
 Say((lan?"LAN":"Xiaomi Cloud")+" · "+seconds+" giây/lần · Đã đọc "+DateTime.Now.ToString("HH:mm:ss"));
 if(changed){FallbackPosition("Đang lấy vị trí…");}
 if(!initialMap||changed||lan!=mapLan){mapLan=lan;mapDue=DateTime.MinValue;StartMap();}
 }
 void Heartbeat(){
 if(exiting||closeRequested||did==null)return;
 if(partsVisible&&DateTime.UtcNow>=partsDue)RefreshParts();
 Pulse();
 if(lan&&missed==0&&(!busy||roomVisible&&!roomWorking)&&DateTime.UtcNow>=mapDue)StartMap();
 }
 void StartPolling(){timer.Tick+=(o,e)=>Heartbeat();timer.Start();}
 async void Pulse(){
 if(exiting||closeRequested||busy&&(!roomVisible||roomWorking||!lan)||polling||did==null)return;
 if(!lan){Work("reload");return;}
 polling=true;int version=epoch;
 try{
 string raw=await Live("state");
 if(exiting||version!=epoch||busy&&(!roomVisible||roomWorking))return;
 var a=ParsePulse(js.Deserialize<Map[]>(raw),did);
 PaintStatus(a[0],a[1],a[2],a[3],a[4],a[5]);
 if(roomVisible){var page=w.Content as Grid;if(page!=null)((TextBlock)page.FindName("liveState")).Text=C<TextBlock>("state").Text+" · "+a[1]+"% · "+DateTime.Now.ToString("HH:mm:ss");}
 }catch{
 if(exiting||busy||version!=epoch)return;
 Say("Đang kết nối lại · Dữ liệu có thể đã cũ");
 missed++;docked=false;FallbackPosition("Chờ D9 phản hồi");if(missed>=2){initialMap=false;Reset();Work("reload");}
 }finally{polling=false;}
 }
 async Task Read(){

 if(did==null){await Discover();return;}
 if(lastId!=did)NewDevice();int st=-1,bat=-1,power=-1,minutes=-1,area=-1;lan=false;
 try{st=await One(2,1);if(st>0){bat=await One(3,1);power=await One(4,4);minutes=await One(4,2);area=await One(4,3);lan=bat>=0&&power>=0;}}catch{}
 if(!lan&&DateTime.UtcNow>=nextLookup&&!closeRequested){
 try{await Locate();if(localDevice==did&&localAddress!=null){st=await One(2,1);if(st>0){bat=await One(3,1);power=await One(4,4);lan=bat>=0&&power>=0;if(lan){minutes=await One(4,2);area=await One(4,3);}}}}catch{}
 }
 int charge=-1;
 if(lan){try{charge=await One(3,2);}catch{}}
 if(!lan){
 st=bat=power=-1;
 var rows=js.Deserialize<Map[]>(await Run("prop gets --json --did "+did+" --props 2.1,3.1,4.4,4.2,4.3,3.2"));
 foreach(var row in rows){if(Get(row,"did")!=""&&Get(row,"did")!=did)continue;
 switch(Get(row,"siid")+"."+Get(row,"piid")){case "2.1":st=Value(row);break;case "3.2":charge=Value(row);break;case "3.1":bat=Value(row);break;case "4.2":minutes=Value(row);break;case "4.3":area=Value(row);break;case "4.4":power=Value(row);break;}}
 }
 if(st<1)throw new IOException();PaintStatus(st,bat,power,minutes,area,charge);
 }
 void Render(int st,int bat,int power){
 string[] modes={"","Đang hút bụi","Sẵn sàng","Đã tạm dừng","Robot báo lỗi","Đang về trạm","Đang sạc","Đang lau nhà"};
 C<TextBlock>("state").Text=st<modes.Length?modes[st]:"Trạng thái "+st;
 bool ok=bat>=0&&bat<=100;C<TextBlock>("battery").Text=ok?bat+"%":"— %";C<ProgressBar>("level").Value=ok?bat:0;
 for(int i=0;i<4;i++){var b=B("s"+i);b.SetResourceReference(Button.BackgroundProperty,i==power?"Selected":"Control");if(i==power)b.Foreground=Brushes.White;else b.ClearValue(Button.ForegroundProperty);b.IsEnabled=power>=0&&power<=3;}
 B("start").Content=st==3?"Tiếp tục dọn dẹp":"Bắt đầu dọn dẹp";
 B("start").IsEnabled=st==2||st==3||st==6;B("pause").IsEnabled=st==1||st==7||st==5;B("dock").IsEnabled=st!=5&&st!=6&&st!=4;
 online=true;if(!lan)C<TextBlock>("note").ToolTip=lanReason;Say((lan?"Mạng nội bộ":"Xiaomi Cloud")+"   ·   Cập nhật lúc "+DateTime.Now.ToString("HH:mm:ss"));
 }
 static string Command(string key){
 switch(key){case "start":return "action run --siid 2 --aiid 1";case "pause":return "action run --siid 2 --aiid 2";case "dock":return "action run --siid 3 --aiid 1";}
 if(!Regex.IsMatch(key,"^s[0-3]$"))throw new ArgumentException();
 return "prop set --siid 4 --piid 4 --value "+key[1];
 }
 static int DockProgress(int state,int charge){
  if(AtDock(state,charge)||state==13)return 2;
  if(state==5||charge==5)return 1;
  return 0;
 }
 void ShowDock(int state,int charge){
  int progress=DockProgress(state,charge);
  B("dock").Content=progress==2?"Đã ở trạm sạc":progress==1?"Đang về trạm":"Về trạm sạc";
  B("dock").IsEnabled=progress==0&&state!=4;
 }
 async Task<int[]> DockStatus(bool local){
  string raw=local?await Live("state"):await Run("prop gets --json --did "+did+" --props 2.1,3.1,4.4,4.2,4.3,3.2");
  return ParsePulse(js.Deserialize<Map[]>(raw),did);
 }
 void ApplyDockStatus(int[] a,bool local){
  lan=local;PaintStatus(a[0],a[1],a[2],a[3],a[4],a[5]);
 }
 async Task ReturnHome(){
  if(!online||did==null)return;
  bool local=true,issued=false;
  int[] a=null;
  try{
   B("dock").Content="Đang kết nối…";
   try{a=await DockStatus(true);}catch{}
   if(a==null&&!closeRequested){
    try{await Locate();a=await DockStatus(true);}catch{}
   }
   if(a==null&&!closeRequested){local=false;a=await DockStatus(false);}
   if(closeRequested||a==null)return;
   int before=DockProgress(a[0],a[5]);
   if(before!=0||a[0]==4){
    ApplyDockStatus(a,local);
    Notify(before==2?"D9 đã ở trạm sạc.":before==1?"D9 đang quay về trạm.":"D9 đang báo lỗi. Kiểm tra trên Xiaomi Home.",a[0]==4);
    return;
   }
   B("dock").Content="Đang gửi…";
   issued=true;
   string answer="";
   try{answer=local?await Live("dock"):await Run(Command("dock")+" --did "+did);}catch{}
   var code=Regex.Match(answer,@"(?m)^code=(-?\d+)\r?$");
   if(code.Success&&code.Groups[1].Value!="0"){
    Notify("D9 từ chối lệnh về trạm (mã "+code.Groups[1].Value+").",true);return;
   }
   for(int i=0;i<(local?6:3)&&!closeRequested;i++){
    B("dock").Content="Đang kiểm tra…";
    await Task.Delay(local?1000:2000);if(closeRequested)return;
    try{a=await DockStatus(local);}catch{continue;}
    int progress=DockProgress(a[0],a[5]);
    int old=prev;
    ApplyDockStatus(a,local);
    if(progress!=0){
     if(old==a[0]||old<1||a[0]!=5&&a[0]!=6)Notify(progress==2?"D9 đã ở trạm sạc.":"D9 báo đang về trạm.");
     return;
    }
    if(a[0]==4)return;
   }
   if(!closeRequested)Notify("Chưa thấy D9 chuyển sang về trạm. Không tự gửi lại. Kiểm tra Xiaomi Home.",true);
  }catch{Notify(issued?"Chưa xác nhận D9 về trạm. Không tự gửi lại.":"Không đọc được D9. Chưa gửi lệnh về trạm.",true);}
  finally{ShowDock(a==null?prev:a[0],a==null?-1:a[5]);}
 }
 async Task Send(string key){
 if(!online||did==null)return;
 string r=await Run(Command(key)+" --did "+did+(lan?" --lan":""));
 if(!Regex.IsMatch(r,@"(?m)^code=0\r?$")){Say("Robot chưa xác nhận lệnh. Hãy kiểm tra trạng thái.");return;}
 await Task.Delay(1500);await Read();
 }
 async void Work(string key){
 if(busy)return;Lock(true);Say("Đang xử lý…");
 try{
 switch(key){
 case "login":await Login();break;
 case "finish":await Finish();break;
 case "logout":Cancel();mapGeneration++;ForgetMap();File.Delete(MapVault());MapButton();File.Delete(vault);did=null;NewDevice();Reset();Show("panel",false);Show("setup",true);Say("Đã xóa phiên đăng nhập trên máy này.");break;
 case "map":if(!lan){await Locate();if(localDevice==did&&localAddress!=null)await Read();}mapDue=DateTime.MinValue;StartMap();break;case "reload":if(did==null)await Discover();else await Read();break;
 case "dock":await ReturnHome();break;
 default:await Send(key);break;}
 }catch{if(did!=null&&key=="reload"&&++failures==2)Notify("Không đọc được robot trong hai lần liên tiếp.",true);Reset();if(key=="reload"&&did!=null){docked=false;initialMap=false;FallbackPosition("Mất kết nối");}Say(key=="login"||key=="finish"?"Chưa đăng nhập được. Hãy mở lại trang đăng nhập Xiaomi.":key=="reload"?"Chưa đọc được robot. Kiểm tra Wi-Fi và thử cập nhật hoặc đăng nhập lại.":"Chưa xác nhận được kết quả. Kiểm tra trạng thái trước khi thử lại.");}
 finally{Lock(false);}
 }
 void Restore(){w.Show();w.WindowState=WindowState.Normal;w.Activate();}
 void Init(bool test){
 using(var stream=typeof(D9).Assembly.GetManifestResourceStream("view.xaml"))w=(Window)XamlReader.Load(stream);
 InitTheme(test);InitEditor(test);InitParts(test);B("rooms").Click+=(o,e)=>Rooms();if(test){RoomTest();var testRows=js.Deserialize<Map[]>(@"[{""siid"":2,""piid"":1,""code"":0,""value"":7},{""siid"":3,""piid"":1,""code"":0,""value"":98},{""siid"":3,""piid"":2,""code"":0,""value"":3}]");var values=ParsePulse(testRows,"123");if(values[0]!=7||values[1]!=98||values[5]!=3)throw new Exception("Pulse");}foreach(string n in "map login finish start pause dock s0 s1 s2 s3 reload logout".Split(' '))B(n).Click+=(o,e)=>Work(((Button)o).Name);
 if(test){
 byte[] frame=new byte[127];frame[4]=73;frame[17]=50;frame[19]=frame[21]=10;for(int k=27;k<127;k++)frame[k]=2;
 using(var mem=new MemoryStream()){
 mem.WriteByte(120);mem.WriteByte(156);
 using(var z=new System.IO.Compression.DeflateStream(mem,System.IO.Compression.CompressionMode.Compress,true))z.Write(frame,0,frame.Length);
 mem.Write(new byte[4],0,4);
 string sample=Convert.ToBase64String(mem.ToArray());
 if(DockProgress(2,2)!=0||DockProgress(2,3)!=2||DockProgress(5,5)!=1||DockProgress(6,1)!=2||DockProgress(2,5)!=1)throw new Exception("Dock progress");
 ShowDock(2,3);if(B("dock").IsEnabled)throw new Exception("Docked");ShowDock(2,2);if(!B("dock").IsEnabled)throw new Exception("Idle");
 var routeTest=new DrawingGroup();
 using(var ctx=routeTest.Open()){
 if(DrawRoute(ctx,"S10,10L1,0L0,2M20,20L2,-1W3,3l5,5",(x,y)=>new Point(x,y),32,32)!=4)throw new Exception("D9 route");
 }
 if(routeTest.Bounds.Right<22||routeTest.Bounds.Right>24)throw new Exception("D9 path deltas");
 var trail=Task.Run(()=>Position(sample,false)).Result;if(!trail.Image.IsFrozen)throw new Exception("Map not transferable");var stamp=DateTime.UtcNow;lastFrameAt=stamp;prev=5;
 TrackPosition(trail,stamp);trail.World=new Point(100,0);trail.Pixel=new Point(2,10);TrackPosition(trail,stamp.AddSeconds(1));if(recentPositions.Count!=2)throw new Exception("Trail");
 trail.MapId++;TrackPosition(trail,stamp.AddSeconds(2));if(recentPositions.Count!=1)throw new Exception("Map change");
 prev=-1;recentPositions.Clear();
 if(!Sleeping(2,3)||Sleeping(6,1)||Sleeping(1,3)||Sleeping(2,-1)||Diagram(new int[0],true,true).Width<680)throw new Exception("Sleep");
 if(!AtDock(2,3)||AtDock(2,2)||AtDock(5,3)||!AtDock(6,-1)||!Position(sample,false).Robot||!Position(sample,true).Dock||Diagram(new int[0],true)==null)throw new Exception("Position");
  var extra=System.Text.Encoding.UTF8.GetBytes(@"{""nr"":1,""timestamp_ms"":1700000000000}");
 using(var missing=new MemoryStream()){
 missing.WriteByte(120);missing.WriteByte(156);
 using(var z=new System.IO.Compression.DeflateStream(missing,System.IO.Compression.CompressionMode.Compress,true)){z.Write(frame,0,frame.Length);z.Write(extra,0,extra.Length);}
 missing.Write(new byte[4],0,4);
 var encoded=Convert.ToBase64String(missing.ToArray());
 if(Position(encoded,false).Robot||!Position(encoded,true).Robot||Position(encoded,false).Stamp.Year!=2023)throw new Exception("No pose");
 }if(Rate(1,true)!=1||Rate(5,true)!=1||Rate(7,true)!=1||Rate(6,true)!=1||Diagram(new[]{2}).Width!=680||DecodeMap(Convert.ToBase64String(mem.ToArray()))==null)throw new Exception("Map test");
 }
 UpdateStats(1,24,7,5);UpdateStats(5,19,74,54);if(eventsList.Count!=2||C<TextBlock>("area").Text!="54 m²")throw new Exception();Render(6,100,0);if(!B("start").IsEnabled||B("dock").IsEnabled)throw new Exception();Render(1,45,3);if(!B("pause").IsEnabled||B("start").IsEnabled)throw new Exception();Render(3,74,2);if((string)B("start").Content!="Tiếp tục dọn dẹp"||Command("pause")!="action run --siid 2 --aiid 2"||Command("s3")!="prop set --siid 4 --piid 4 --value 3"||C<TextBlock>("battery").Text!="74%")throw new Exception();return;}
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CleanHub D9");Directory.CreateDirectory(folder);
 root=folder;
 using(var stream=typeof(D9).Assembly.GetManifestResourceStream("D9Monitor.exe"))
 using(var output=File.Create(Path.Combine(root,"D9Monitor.exe")))stream.CopyTo(output);
string pref=Path.Combine(folder,"alerts.off");var check=C<CheckBox>("alerts");check.IsChecked=!File.Exists(pref);
check.Click+=(o,e)=>{try{if(check.IsChecked==true)File.Delete(pref);else File.WriteAllText(pref,"off");}catch{Say("Không lưu được tùy chọn thông báo.");}};
vault=Path.Combine(folder,"session.dat");temp=Path.Combine(folder,"active.json");if(File.Exists(temp))File.Delete(temp);
 C<ComboBox>("devices").SelectionChanged+=(o,e)=>{int i=C<ComboBox>("devices").SelectedIndex;if(i>=0&&!busy){did=ids[i];Reset();Work("reload");}};
  B("tryAlert").Click+=(o,e)=>{if(check.IsChecked==true)Notify("Thông báo thử · CleanHub D9");else Say("Hãy bật Báo trên Windows để thử.");};
 C<Image>("floor").MouseLeftButtonUp+=(o,e)=>{var src=C<Image>("floor").Source;if(src==null)return;var popup=new Window{Title=C<TextBlock>("mapinfo").Text,Owner=w,Background=(Brush)w.Resources["MapGround"],Width=660,Height=SystemParameters.WorkArea.Height*0.94,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new Image{Source=src,Stretch=Stretch.Uniform}};((Image)popup.Content).SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Source"){Source=C<Image>("floor")});popup.SetBinding(Window.TitleProperty,new System.Windows.Data.Binding("Text"){Source=C<TextBlock>("mapinfo")});popup.ShowDialog();};
 tray=new F.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName),Text="CleanHub D9",Visible=true};
 var menu=new F.ContextMenuStrip();menu.Items.Add("Mở ứng dụng",null,(o,e)=>Restore());menu.Items.Add("Thoát",null,(o,e)=>{w.Close();});tray.ContextMenuStrip=menu;tray.BalloonTipClicked+=(o,e)=>Restore();tray.DoubleClick+=(o,e)=>Restore();
 w.StateChanged+=(o,e)=>{if(w.WindowState==WindowState.Minimized)w.Hide();};
 MapButton();B("mapConnect").Click+=(o,e)=>ConnectMap();
 w.Closing+=(o,e)=>{if(linkingMap)Stop(mapAuth);if(!CanClose()){e.Cancel=true;closeRequested=true;timer.Stop();w.Title="CleanHub D9 · Đang hoàn tất để thoát…";w.IsEnabled=false;return;}exiting=true;closeRequested=false;timer.Stop();Cancel();tray.Dispose();};
 StartPolling();
 Lock(false);if(File.Exists(vault)){Show("setup",false);Show("panel",true);w.Loaded+=(o,e)=>Work("reload");}
 }
 [STAThread] internal static int RunApp(string[] args){
 bool test=args.Contains("--test");bool first;
 using(var guard=new Mutex(true,test?"CleanHubD9Test":"CleanHubD9Local",out first)){
 if(!first){MessageBox.Show("Ứng dụng đang chạy. Nhấp đúp biểu tượng Dreame D9 trong khay hệ thống.");return 0;}
 try{var app=new Application();var d=new D9();d.Init(test);if(!test)app.Run(d.w);return 0;}
 catch(Exception ex){if(test)Console.Error.WriteLine(ex);else MessageBox.Show("Không thể mở CleanHub D9. Hãy kiểm tra quyền truy cập ứng dụng.");return 1;}}
 }
}
