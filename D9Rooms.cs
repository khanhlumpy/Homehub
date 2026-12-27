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
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class D9{
 public class BindingD9{
 public string Name{get;set;}public int Room{get;set;}public int FloorId{get;set;}
 public string Time{get;set;}public bool Enabled{get;set;}
 public override string ToString(){return Time+"  ·  Phòng #"+Room+"  ·  Bản đồ "+FloorId+(Enabled?"  ·  Bật":"  ·  Tắt");}
 }
 static List<BindingD9> Timers(string data){
 var ret=new List<BindingD9>();
 foreach(string row in data.Split(';')){
 var a=row.Split('-');int f,r;
 if(a.Length<9||a[1]=="3"||!int.TryParse(a[5],out f)||f<0||!int.TryParse(a[8],out r)||r<1||r>63)continue;
 string t=a[2];if(t.Length==4&&!t.Contains(":"))t=t.Insert(2,":");
 ret.Add(new BindingD9{Time=t,Enabled=a[1]=="1"||a[1]=="2",Room=r,FloorId=f});
 }
 return ret;
 }
 string Payload(string id,BindingD9[] rooms,int n,int fan,int water){
 if(rooms.Length<1||rooms.Length>4||rooms.Select(x=>x.FloorId).Distinct().Count()!=1||rooms.Select(x=>x.Room).Distinct().Count()!=rooms.Length||rooms.Any(x=>x.Room<1||x.Room>63||x.FloorId<0)||n<1||n>2||fan<0||fan>3||water<1||water>3)throw new ArgumentException();
 string opts=js.Serialize(new {selects=rooms.Select((x,i)=>new[]{x.Room,n,fan,water,i+1}).ToArray()});
 // Direct MIoT uses tagged inputs. Never retry an action automatically.
 if(!System.Text.RegularExpressions.Regex.IsMatch(id,@"^[0-9]{1,20}$"))throw new ArgumentException();
 return js.Serialize(new object[]{new{piid=1,value=18},new{piid=10,value=opts}});
 }
 static string LanArg(string json){
 return "\""+json.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";
 }
 static bool RoomRunning(int state,int mode,int task){
 return (state==1||state==7)&&(mode==18||task==3);
 }
 void RoomTest(){
 if(RoomRunning(2,18,3)||RoomRunning(6,18,3)||RoomRunning(1,1,1)||!RoomRunning(1,18,3)||!RoomRunning(7,-1,3))throw new Exception("room status");
 var q=Timers("1-0-0830-0000000-0-192-1-2-5;2-0-09:15-0-0-192-1-2-3;3-1-0810-0-0-192-1-2-0;4-1-0600-0-0-192-1-2-2,3");
 if(q.Count!=2||!Payload("123",q.ToArray(),2,3,1).Contains("[[5,2,3,1,1],[3,2,3,1,2]]"))throw new Exception("rooms");
 var req=js.Deserialize<Map[]>(Payload("123",new[]{q[1]},1,1,1));
 if(req.Length!=2||Get(req[0],"piid")!="1"||Get(req[0],"value")!="18"||Get(req[1],"piid")!="10"||Get(req[1],"value")!="{\"selects\":[[3,1,1,1,1]]}")throw new Exception("D9 room inputs");
 q[1].FloorId=10;try{Payload("1",q.ToArray(),1,2,1);throw new Exception("mixed maps");}catch(ArgumentException){}
 var home=w.Content;int count=Application.Current.Windows.Count;
 for(int i=0;i<3;i++){
 var picker=new Picker();
 busy=true;
 if(CanClose())throw new Exception("Work still active");
 var task=picker.Navigate(this);
 if(!CanClose())throw new Exception("Room close blocked");
 roomWorking=true;
 if(CanClose())throw new Exception("Close before response");
 roomWorking=false;
 var page=(Grid)w.Content;page.Measure(new Size(880,718));page.Arrange(new Rect(0,0,880,718));
 var canvas=(Canvas)page.FindName("plan");
 var samples=new List<Change>{new Change{Tool=3,X=118,Y=221,U=150,V=221},new Change{Tool=4,X=40,Y=50,U=10,V=15}};
 if(!DrawDraftLimits(page,samples))throw new Exception("Missing draft");
 var layer=(Canvas)canvas.Children[canvas.Children.Count-1];
 if(layer.IsHitTestVisible||((Line)layer.Children[0]).Y1!=884||Canvas.GetLeft(layer.Children[1])!=40||((Rectangle)layer.Children[1]).Width!=120)throw new Exception("Overlay");
 if(page.FindName("plan")==null||Application.Current.Windows.Count!=count)throw new Exception("Room page");
 ((Button)page.FindName("back")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(roomVisible)throw new Exception("Room state retained");
 busy=false;
 if(!task.IsCompleted||task.Result||w.Content!=home||B("rooms")==null)throw new Exception("Back");
 }
 }
 Grid RoomPage(){using(var st=typeof(D9).Assembly.GetManifestResourceStream("rooms.xaml")){
 return (Grid)XamlReader.Load(st);}}
 static bool DrawDraftLimits(Grid page,List<Change> changes){
  var canvas=(Canvas)page.FindName("plan");
  var note=(TextBlock)page.FindName("limitNote");
  var layer=new Canvas{Width=680,Height=1014,IsHitTestVisible=false,ClipToBounds=true};
  int walls=0,zones=0;
  // The editor samples the picker polygons at four diagram units per cell.
  foreach(var c in changes.Where(v=>v.Tool==3||v.Tool==4)){
   double x=4*c.X,y=4*c.Y,u=4*c.U,vv=4*c.V;
   var red=new SolidColorBrush(Color.FromRgb(234,55,75));
   if(c.Tool==3){
    layer.Children.Add(new Line{X1=x,Y1=y,X2=u,Y2=vv,Stroke=red,StrokeThickness=6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
    walls++;
   }else{
    var box=new Rectangle{Width=Math.Abs(x-u),Height=Math.Abs(y-vv),Stroke=red,StrokeThickness=5,Fill=new SolidColorBrush(Color.FromArgb(70,234,55,75))};
    Canvas.SetLeft(box,Math.Min(x,u));Canvas.SetTop(box,Math.Min(y,vv));layer.Children.Add(box);
    zones++;
   }
  }
  if(walls+zones==0)return false;
  Panel.SetZIndex(layer,10);canvas.Children.Add(layer);
  note.SetResourceReference(TextBlock.ForegroundProperty,"Warn");
  note.Text="Bản nháp · "+walls+" tường ảo · "+zones+" vùng cấm. D9 chưa áp dụng các nét đỏ từ bản nháp.";
  return true;
 }
 class Picker{
 bool draftLimits;
 D9 app;Grid win;bool waiting;int active;
 readonly TaskCompletionSource<bool> done=new TaskCompletionSource<bool>();
 object home;
 void Finish(bool sent){
 if(done.Task.IsCompleted||app.w.Content!=win)return;
 app.roomVisible=false;app.w.Content=home;
 done.TrySetResult(sent);
 }
 public Task<bool> Navigate(D9 owner){
 app=owner;
 if(win==null)win=app.RoomPage();
 home=app.w.Content;
 Btn("back").Click+=(o,e)=>{if(!waiting)Finish(false);};
 win.PreviewKeyDown+=(o,e)=>{
 if(e.Key==System.Windows.Input.Key.Escape&&!waiting){e.Handled=true;Finish(false);}
 };
 app.w.Content=win;app.roomVisible=true;
 win.Focus();
 return done.Task;
 }
 List<int> order=new List<int>();List<BindingD9> sources=new List<BindingD9>();BindingD9[] links=new BindingD9[4];
 Button[] items=new Button[4];Polygon[] zones=new Polygon[4];
 string[] names={"Phòng A","Phòng B","Phòng C","Phòng D"};
 public static readonly string[] areas={"340,196 660,196 660,716 340,716","20,196 340,196 340,476 20,476","20,476 340,476 340,716 20,716","20,716 660,716 660,1170 20,1170"};
 public static readonly int[,] xy={{500,456},{180,336},{180,596},{340,943}};
 string path;
 T E<T>(string n)where T:class{return win.FindName(n) as T;}
 Button Btn(string n){return E<Button>(n);}
 void Hint(string message){E<TextBlock>("hint").Text=message;}
 string Name(int i){return links[i]==null?names[i]:links[i].Name;}
 Floor actual;
 Canvas realLayer;
 void LoadRoomMap(){
  if(string.IsNullOrEmpty(app.lastFrame)||app.did!=app.lastId)return;
  var floor=app.ParseFloor(Unpack(app.lastFrame));
  if(floor==null||floor.Limits==null||links.Any(l=>l!=null&&(l.FloorId!=floor.Id||!floor.Names.ContainsKey(l.Room))))return;
  actual=floor;
  var canvas=E<Canvas>("plan");
  double scale=1014.0/Math.Max(floor.W,floor.H);
  canvas.Width=floor.W*scale;canvas.Height=floor.H*scale;
  canvas.LayoutTransform=new RotateTransform(-floor.Rotation);
  foreach(UIElement child in canvas.Children)child.Visibility=Visibility.Collapsed;
  realLayer=new Canvas{Width=canvas.Width,Height=canvas.Height,Background=Brushes.Transparent,Cursor=System.Windows.Input.Cursors.Hand};
  canvas.Children.Add(realLayer);
  realLayer.MouseLeftButtonUp+=(o,e)=>{
   var pt=e.GetPosition(realLayer);
   int room=actual.At((int)(pt.X/scale),(int)(pt.Y/scale));
   int idx=Array.FindIndex(links,l=>l!=null&&l.FloorId==actual.Id&&l.Room==room);
   if(idx>=0)Pick(idx);else if(room>0)Hint("Phòng số "+room+" chưa ghép. Chọn A–D bên phải và đối chiếu lịch trên Xiaomi Home.");
  };
  E<TextBlock>("limitNote").Text="Bản đồ D9 · "+floor.Lines.Count+" tường ảo · "+floor.Rects.Count+" vùng cấm."+(draftLimits?" Nét nháp nằm riêng trong Chỉnh sửa.":"");
 }
 void DrawRoomMap(){
  if(actual==null)return;
  var f=actual;realLayer.Children.Clear();
  double scale=realLayer.Width/f.W;
  var pixels=new uint[f.Cells.Length];uint[] colors={0xfff3c976,0xfff8db83,0xff99dbef,0xffb5db96,0xffc6ccdb,0xffa5c5f6};
  var selected=new HashSet<int>(order.Where(i=>links[i]!=null).Select(i=>links[i].Room));
  for(int i=0;i<pixels.Length;i++){
   int id=f.Cells[i];if(id==0)continue;
   int x=i%f.W,y=i/f.W;
   pixels[i]=f.At(x-1,y)!=id||f.At(x+1,y)!=id||f.At(x,y-1)!=id||f.At(x,y+1)!=id?0xff647b90:selected.Contains(id)?0xff3199ae:colors[(id-1)%colors.Length];
  }
  var group=new DrawingGroup();
  using(var dc=group.Open()){
   dc.DrawImage(BitmapSource.Create(f.W,f.H,96,96,PixelFormats.Bgra32,null,pixels,f.W*4),new Rect(0,0,f.W,f.H));
   DrawRestrictions(dc,new Map{{"vw",f.Limits}},(x,y)=>new Point((x-f.Left)/f.Step,f.H-(y-f.Bottom)/f.Step),2);
  }
  realLayer.Children.Add(new Image{Source=new DrawingImage(group),Width=realLayer.Width,Height=realLayer.Height,Stretch=Stretch.Fill,IsHitTestVisible=false});
  for(int j=0;j<links.Length;j++){
   if(links[j]==null)continue;
   var points=Enumerable.Range(0,pixels.Length).Where(i=>f.Cells[i]==links[j].Room).ToList();
   if(points.Count==0)continue;
   double x=points.Average(i=>i%f.W),y=points.Average(i=>i/f.W);
   int k=points.OrderBy(i=>Math.Pow(i%f.W-x,2)+Math.Pow(i/f.W-y,2)).First();
   var badge=new Border{Width=54,Height=54,CornerRadius=new CornerRadius(27),IsHitTestVisible=false,Background=Brushes.MidnightBlue,Child=new TextBlock{Text=((char)(65+j)).ToString(),Foreground=Brushes.White,FontSize=30,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,LayoutTransform=new RotateTransform(f.Rotation)}};
   Canvas.SetLeft(badge,(k%f.W+.5)*scale-27);Canvas.SetTop(badge,(k/f.W+.5)*scale-27);realLayer.Children.Add(badge);
  }
 }
 void Draw(){
 DrawRoomMap();
 for(int i=0;i<4;i++){
 bool on=order.Contains(i);
 items[i].Content=(char)(65+i)+"   "+Name(i)+(links[i]==null?"  ·  ?":"");
 items[i].SetResourceReference(Button.BackgroundProperty,on?"Selected":"Control");if(on)items[i].Foreground=Brushes.White;else items[i].ClearValue(Button.ForegroundProperty);
 zones[i].Fill=new SolidColorBrush(Color.FromArgb((byte)(on?130:1),0,148,135));
 zones[i].Stroke=on?Brushes.White:Brushes.Transparent;
 }
 E<TextBlock>("order").Text=order.Count==0?"Chưa chọn phòng":string.Join("   →   ",order.Select(i=>Name(i)));
 bool all=order.Count>0&&order.All(i=>links[i]!=null);
 bool same=all&&order.Select(i=>links[i].FloorId).Distinct().Count()==1;
 Btn("clean").IsEnabled=same&&!waiting;
 Btn("clear").IsEnabled=links[active]!=null&&!waiting;
 Btn("save").IsEnabled=sources.Count>0&&!waiting;
 Hint(order.Count==0&&!app.lan?app.lanReason+" Dọn phòng cần mạng nội bộ.":order.Count==0?"Chọn một vùng để bắt đầu.":!all?"Ghép mã cho các vùng có dấu ? trước khi dọn.":!same?"Chỉ chọn các phòng cùng bản đồ.":"Kiểm tra bản đồ đang dùng trên Xiaomi Home trước khi chạy.");
 }
 void Focus(int i){
 active=i;E<TextBlock>("edit").Text="Vùng "+(char)(65+i)+"   ·   "+(links[i]==null?"Chưa ghép":"Mã "+links[i].Room+" / bản đồ "+links[i].FloorId);
 E<TextBox>("label").Text=Name(i);
 E<ComboBox>("source").SelectedIndex=-1;
 Draw();
 }
 void Pick(int i){if(waiting)return;if(!order.Remove(i))order.Add(i);Focus(i);}
 void Persist(int i,BindingD9 val){
 var copy=(BindingD9[])links.Clone();copy[i]=val;Store(copy,i);}
 void Store(BindingD9[] copy,int i){
 try{
 var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(app.js.Serialize(copy)),null,DataProtectionScope.CurrentUser);
 File.WriteAllBytes(path+".new",data);if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
 links=copy;Focus(i);
 }catch{Hint("Không lưu được ghép phòng trên máy.");}
 }
 void Bind(){
 var src=E<ComboBox>("source").SelectedItem as BindingD9;string name=E<TextBox>("label").Text.Trim();
 if(src==null||name==""){Hint("Chọn giờ lịch tương ứng và nhập tên phòng.");return;}
 if(links.Where((v,i)=>i!=active&&v!=null).Any(v=>v.FloorId==src.FloorId&&v.Room==src.Room||v.Name==name)){Hint("Tên hoặc mã phòng đã ghép với vùng khác.");return;}
 if(MessageBox.Show(app.w,"Bạn đã chọn riêng "+name+" trên Xiaomi Home cho lịch "+src.Time+"?\n"+src,"Xác nhận ghép vùng "+(char)(65+active),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 Persist(active,new BindingD9{Name=name,FloorId=src.FloorId,Room=src.Room,Time=src.Time});
 }
 void Wait(bool value){if(value)app.epoch++;waiting=value;app.roomWorking=value;win.IsEnabled=!value;app.QueueCloseIfReady();if(!value&&app.w.Content==win)win.Focus();}
 async void Scan(){
 if(waiting)return;Wait(true);var summary=E<TextBlock>("summary");summary.Text="Đang đọc lịch của D9…";
 try{
 var resp=app.js.Deserialize<Map>(await app.Run("prop get --json --did "+app.did+" --siid 8 --piid 2"));
 if(Get(resp,"code")!="0")throw new IOException();
  sources=Timers(Get(resp,"value"));
 summary.Text=sources.Count==0?"Chưa tìm thấy lịch chỉ dọn một phòng.":"Đã đọc "+sources.Count+" lịch một phòng · "+sources.Count(z=>z.Enabled)+" lịch đang bật.";
 }catch{sources.Clear();summary.Text="Chưa đọc được lịch. Kiểm tra kết nối rồi thử lại.";}
 finally{E<ComboBox>("source").ItemsSource=null;E<ComboBox>("source").ItemsSource=sources;Wait(false);Draw();}
 }
 async void Clean(){
 if(waiting||order.Count==0||order.Any(i=>links[i]==null))return;
 var rooms=order.Select(i=>links[i]).ToArray();int n=E<ComboBox>("rounds").SelectedIndex+1;
 int fan=E<ComboBox>("fan").SelectedIndex,water=E<ComboBox>("water").SelectedIndex+1;
 string payload;
 try{payload=app.Payload(app.did,rooms,n,fan,water);}catch{Hint("Kiểm tra lại phòng và bản đồ.");return;}
 string msg=string.Join(" → ",rooms.Select(r=>r.Name))+"\n"+n+" lượt · "+E<ComboBox>("fan").Text+" · Nước "+E<ComboBox>("water").Text+"\n\nHãy xác nhận bản đồ "+rooms[0].FloorId+" vẫn đang dùng và các phòng chưa bị chia lại. Bắt đầu ngay?";
 if(draftLimits)msg="Có bản nháp trên máy chưa được áp dụng. Hãy kiểm tra giới hạn thực tế trong Xiaomi Home trước khi dọn.\n\n"+msg;
 if(MessageBox.Show(app.w,msg,"Dọn phòng đã chọn",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 Wait(true);bool issued=false;
 try{
 Hint("Đang kiểm tra robot…");
 int st;
 try{st=await app.One(2,1);}catch{Hint(app.lanReason+" Chưa gửi lệnh. Hãy dùng Xiaomi Home.");return;}
 if(st!=2&&st!=6){Hint("Robot chưa sẵn sàng. Chưa gửi lệnh.");return;}
 if(app.closeRequested)return;
 issued=true;
 string response=await app.Run("action run --lan --did "+app.did+" --siid 4 --aiid 1 --in "+LanArg(payload));
 var code=System.Text.RegularExpressions.Regex.Match(response,@"(?m)^code=(-?\d+)\r?$");
 int resultCode;
 if(!int.TryParse(code.Groups[1].Value,out resultCode)){Hint("Thiếu mã phản hồi. Kiểm tra Xiaomi Home trước khi gửi lại.");return;}
 if(resultCode!=0){Hint("Lệnh dọn phòng bị từ chối (mã "+resultCode+"). Kiểm tra trên Xiaomi Home.");return;}
  int mode=-1,task=-1;
 for(int attempt=0;attempt<4&&!app.closeRequested;attempt++){
 Hint("Đã gửi. Đang kiểm tra D9 có bắt đầu dọn phòng… ("+(attempt+1)+"/4)");
 await Task.Delay(attempt==0?2000:3500);
 if(app.closeRequested)return;
 var rows=app.js.Deserialize<Map[]>(await app.Run("prop gets --json --did "+app.did+" --props 2.1,4.1,4.7"));
 st=mode=task=-1;
 foreach(var row in rows){
 if(Get(row,"did")!=""&&Get(row,"did")!=app.did)continue;
 switch(Get(row,"siid")+"."+Get(row,"piid")){
 case "2.1":st=Value(row);break;
 case "4.1":mode=Value(row);break;
 case "4.7":task=Value(row);break;
 }}
 if(RoomRunning(st,mode,task)){
 app.selectedZones=order.ToArray();app.mapDue=DateTime.MinValue;app.Notify("D9 báo đang dọn theo phòng. Đã chọn: "+string.Join(", ",rooms.Select(r=>r.Name))+".");
 order.Clear();Finish(true);return;
 }
 if(st==4||st==5)break;
 }
 string status=(st==1||st==7?"D9 đang chạy, chưa xác nhận đúng chế độ.":"Chưa xác nhận D9 bắt đầu dọn.")+" Trạng thái "+st+", chế độ "+mode+", tác vụ "+task+". Kiểm tra Xiaomi Home trước khi gửi lại.";
 Hint(status);app.Notify(status,true);

 }catch{Hint(issued?"Chưa xác nhận kết quả. Kiểm tra Xiaomi Home trước khi gửi lại.":"Không đọc được trạng thái. Chưa gửi lệnh.");}
 finally{Wait(false);}
 }
 public Task<bool> Open(D9 owner){
 app=owner;win=app.RoomPage();
 path=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(app.temp),"rooms-"+app.did+".dat");
 try{if(File.Exists(path)){var data=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
 var saved=app.js.Deserialize<BindingD9[]>(Encoding.UTF8.GetString(data));if(saved.Length==6||saved.Length==4)links=saved.Take(4).ToArray();}}catch{}

 E<Image>("ref").Source=Diagram(null);
 var plan=E<Canvas>("plan");var tiles=E<System.Windows.Controls.Primitives.UniformGrid>("tiles");
 for(int i=0;i<4;i++){
 int j=i;var poly=zones[i]=new Polygon{Points=PointCollection.Parse(areas[i]),StrokeThickness=5,Cursor=System.Windows.Input.Cursors.Hand};
 poly.RenderTransform=new TranslateTransform(0,-176);poly.MouseLeftButtonUp+=(o,e)=>Pick(j);plan.Children.Add(poly);
 var badge=new Border{Background=new SolidColorBrush(Color.FromRgb(19,35,51)),Width=60,Height=60,CornerRadius=new CornerRadius(30),IsHitTestVisible=false,Child=new TextBlock{Text=((char)(65+i)).ToString(),FontSize=34,FontWeight=FontWeights.Bold,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
 Canvas.SetLeft(badge,xy[i,0]-30);Canvas.SetTop(badge,xy[i,1]-206);plan.Children.Add(badge);
 var b=items[i]=new Button{Height=38,Margin=new Thickness(2),FontSize=13,Padding=new Thickness(4),ToolTip="Chọn hoặc bỏ phòng "+(char)(65+i)};b.Click+=(o,e)=>Pick(j);tiles.Children.Add(b);
 }
 try{draftLimits=DrawDraftLimits(win,app.ReadDraft(app.did));}
 catch{E<TextBlock>("limitNote").Text="Không đọc được giới hạn đã lưu. Kiểm tra trên Xiaomi Home trước khi dọn.";}
 try{LoadRoomMap();if(actual==null)E<TextBlock>("limitNote").Text="Sơ đồ minh họa A–D. Xác nhận phòng theo giờ lịch trong Xiaomi Home.";}catch{E<TextBlock>("limitNote").Text="Sơ đồ tham chiếu. Kiểm tra giới hạn trên Xiaomi Home."; }
 Btn("scan").Click+=(o,e)=>Scan();Btn("save").Click+=(o,e)=>Bind();Btn("clear").Click+=(o,e)=>Persist(active,null);Btn("clean").Click+=(o,e)=>Clean();
 Focus(0);
 var result=Navigate(owner);E<TextBlock>("liveState").Text=app.C<TextBlock>("state").Text;Scan();return result;
 }
 }
 async void Rooms(){
 if(busy||did==null||!online){Say("Cần kết nối D9 trước.");return;}
 Lock(true);try{if(await new Picker().Open(this)&&!closeRequested){await Task.Delay(1800);await Read();}}catch{Say("Chưa mở hoặc cập nhật được bảng phòng. Hãy kiểm tra lại trạng thái.");}finally{roomVisible=roomWorking=false;Lock(false);if(!closeRequested)timer.Start();}
 }
}
