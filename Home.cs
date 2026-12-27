using System.Windows.Media.Animation;
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using F=System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class D9 {
 string lastId;
 int prev=-1,lastBat=-1,failures;
 bool initialMap,mapLan;
 string lastFrame;
 DateTime lastFrameAt;
 int mapErrors;
 DateTime mapDue=DateTime.MinValue;
 List<string> eventsList=new List<string>();
 void Notify(string text,bool warning=false){
 eventsList.Insert(0,DateTime.Now.ToString("HH:mm")+"   "+text);
 if(eventsList.Count>25)eventsList.RemoveAt(25);
 var log=C<TextBlock>("history");log.Text=string.Join("\n",eventsList.ToArray());log.ToolTip="25 sự kiện gần nhất trong phiên này";
 if(tray!=null&&C<CheckBox>("alerts").IsChecked==true)
 tray.ShowBalloonTip(6000,"Dreame D9",text,warning?F.ToolTipIcon.Warning:F.ToolTipIcon.Info);
 }
 void UpdateStats(int st,int bat,int minutes,int area){
 C<TextBlock>("area").Text=(area>=0?area.ToString():"—")+" m²";
 C<TextBlock>("minutes").Text=(minutes>=0?minutes.ToString():"—")+" phút";
 if(failures>=2)Notify("Đã kết nối lại với robot.");
 failures=0;
 string[] messages={"","Đang hút bụi","Robot sẵn sàng","Đã tạm dừng","Robot báo lỗi. Kiểm tra Xiaomi Home.","Đang quay về trạm sạc","Robot đang sạc","Đang lau nhà"};
 if(st>0&&st<messages.Length&&st!=prev&&(prev>0||st==4)){
 string msg=messages[st];
 if((st==5||st==6&&prev!=5)&&area>0&&minutes>0)msg+=" · "+area+" m² · "+minutes+" phút";
 Notify(msg,st==4);
 }
 if(bat>=0&&bat<=20&&(lastBat>20||lastBat<0)&&st!=6)Notify("Pin yếu · "+bat+"%",true);
 if(bat==100&&lastBat>=0&&lastBat<100&&st==6)Notify("Pin đã đầy.");
 if(st!=1&&st!=7&&st!=3)selectedZones=null;
 prev=st;if(bat>=0)lastBat=bat;
 }
 int[] selectedZones;
 static ImageSource Diagram(int[] chosen,bool station=false,bool asleep=false){
 var group=new DrawingGroup();
 using(var dc=group.Open()){
 dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,680,1014));
 string[] colors={"#86AFE9","#A8D18C","#F7D479","#EAB879","#87949E"};
 for(int i=0;i<4;i++){
 var path=Geometry.Parse("M"+Picker.areas[i]+" Z").Clone();
 path.Transform=new TranslateTransform(0,-176);
 bool pick=chosen!=null&&Array.IndexOf(chosen,i)>=0;
 var color=(Color)ColorConverter.ConvertFromString(pick?"#54DCC7":colors[i]);
 dc.DrawGeometry(new SolidColorBrush(color),new Pen(pick?Brushes.White:Brushes.SlateGray,pick?7:3),path);
 if(chosen!=null&&i<4){
 string[] labels={"A","B","C","D"};
 var t=new FormattedText(labels[i],System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),27,Brushes.Black,1.0);
 dc.DrawText(t,new Point(Picker.xy[i,0]-t.Width/2,Picker.xy[i,1]-176-t.Height/2));
 }
 }
 if(chosen!=null){
  var dock=new Point(640,510);
  DockIcon(dc,dock,32);
  if(station)RobotIcon(dc,Parked(dock,32,680),28,true);
 }
 }
 group.Freeze();var image=new DrawingImage(group);
 return chosen!=null&&station&&asleep?SleepEffect(image,new Point(640,510),32):image;
 }
 void RefMap(){
 var image=C<Image>("floor");image.Source=null;
 C<TextBlock>("mapinfo").Text=docked?DockTitle():"Chưa có bản đồ D9";
 }
 void NewDevice(){
 mapGeneration++;ForgetMap();
 recentPositions.Clear();sleeping=docked=false;cached=null;lastFrame=null;mapErrors=0;selectedZones=null;prev=lastBat=-1;failures=0;lastId=did;initialMap=false;mapDue=DateTime.MinValue;
 eventsList.Clear();C<TextBlock>("history").Text="Chưa có thay đổi trạng thái.";
 C<TextBlock>("mapmsg").Text="";RefMap();Show("right",did!=null);w.Width=did==null?480:896;w.Left=SystemParameters.WorkArea.Left+Math.Max(0,(SystemParameters.WorkArea.Width-w.Width)/2);
 }
 static int Short(byte[] raw,int offset){return BitConverter.ToInt16(raw,offset);}
 static byte[] Unpack(string s){
 if(s.Length>4000000||s.Contains(","))return null;
 s=s.Replace('-','+').Replace('_','/');s=s.PadRight((s.Length+3)/4*4,'=');
 byte[] z=Convert.FromBase64String(s),raw;
 if(z.Length<8||z[0]!=120)return null;
 using(var stream=new DeflateStream(new MemoryStream(z,2,z.Length-6),CompressionMode.Decompress))
 using(var output=new MemoryStream()){
 byte[] buf=new byte[8192];int n;
 while((n=stream.Read(buf,0,buf.Length))>0){if(output.Length+n>6000000)return null;output.Write(buf,0,n);}raw=output.ToArray();}
 if(raw.Length<27||raw[4]!=73)return null;
 return raw;}  bool docked,sleeping;
 static bool Sleeping(int state,int charge){return AtDock(state,charge)&&charge==3;}
 string DockTitle(){return sleeping?"Sạc xong · D9 ở trạm":"D9 ở trạm sạc";}
 PositionMap cached;
 static bool AtDock(int state,int charge){
  return state==6||state==2&&(charge==1||charge==3);
 }
 class PositionMap{
  public ImageSource Image;
  public bool Robot,Dock;
  public Point Pixel,World;public double RobotRadius;public int MapId,Step,W,H,Rotation,RouteCount;
  public Point BasePoint;public double Radius;
  public DateTime Stamp;
 }
 static void DockIcon(DrawingContext dc,Point p,double r){
  dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(75,0,222,150)),null,p,1.23*r,1.23*r);
  dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(112,255,198)),new Pen(new SolidColorBrush(Color.FromRgb(0,173,112)),r*.12),p,r,r);
  dc.PushTransform(new TranslateTransform(p.X,p.Y));
  dc.PushTransform(new ScaleTransform(r,r));
  dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(0,121,78)),null,Geometry.Parse("M 0.18,-0.78 L -0.45,0.09 -0.06,0.09 -0.23,0.78 0.49,-0.13 0.06,-0.13 Z"));
  dc.Pop();dc.Pop();
 }
 static void RobotIcon(DrawingContext dc,Point p,double r,bool station){
  var edge=new SolidColorBrush(Color.FromRgb(81,105,126));
  dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(62,12,40,65)),null,new Point(p.X,p.Y+.1*r),1.09*r,1.09*r);
  dc.DrawEllipse(new LinearGradientBrush(Colors.White,Color.FromRgb(211,225,237),90),new Pen(station?edge:Brushes.RoyalBlue,.11*r),p,r,r);
  dc.DrawEllipse(Brushes.White,new Pen(Brushes.LightSlateGray,r*.06),p,r*.82,r*.82);
  var center=new Point(p.X+.19*r,p.Y);
  dc.DrawLine(new Pen(Brushes.LightSlateGray,.065*r),new Point(center.X,p.Y-.8*r),new Point(center.X,p.Y+.8*r));
  dc.DrawEllipse(station?Brushes.White:Brushes.RoyalBlue,new Pen(edge,.075*r),center,.25*r,.25*r);
 }
 static Point Parked(Point p,double radius,double width){
  return new Point(p.X+(p.X>width/2?-1:1)*radius*1.32,p.Y);
 }
 static ImageSource SleepEffect(ImageSource source,Point p,double r){
  var original=((DrawingImage)source).Drawing;
  var group=new DrawingGroup();group.Children.Add(original);
  double side=p.X>original.Bounds.Left+original.Bounds.Width/2?-1:1;
  var box=new Rect(p.X-2.7*r,p.Y-4.6*r,5.4*r,4.6*r);
  group.Children.Add(new GeometryDrawing(Brushes.Transparent,null,new RectangleGeometry(box)));
  for(int i=0;i<2;i++){
   var z=new DrawingGroup();
   double scale=i==0?.82:1.04;
   var shape=Geometry.Parse("M 0,0 L 0.72,0 0,0.9 0.72,0.9");
   var stroke=new Pen(new SolidColorBrush(Color.FromRgb(36,54,75)),.38){LineJoin=PenLineJoin.Round};
   z.Children.Add(new GeometryDrawing(null,stroke,shape));
   z.Children.Add(new GeometryDrawing(null,new Pen(Brushes.White,.18),shape));
   var tr=new TransformGroup();
   tr.Children.Add(new ScaleTransform(r*scale,r*scale));
   var offset=new TranslateTransform(p.X+side*(.15+i*.8)*r-.36*scale*r,p.Y-(2.22+i*1.48)*r);
   tr.Children.Add(offset);z.Transform=tr;
   if(SystemParameters.ClientAreaAnimation){
    var duration=new Duration(TimeSpan.FromSeconds(1.25));
    var motion=new DoubleAnimation(offset.Y,offset.Y-.56*r,duration){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,BeginTime=TimeSpan.FromSeconds(i*.32)};
    var fade=new DoubleAnimation(1,.38,duration){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,BeginTime=motion.BeginTime};
    offset.BeginAnimation(TranslateTransform.YProperty,motion);
    z.BeginAnimation(DrawingGroup.OpacityProperty,fade);
   }
   group.Children.Add(z);
  }
  return new DrawingImage(group);
 }
 static ImageSource DecodeMap(string s){var m=Position(s,false);return m==null?null:m.Image;}
 static int DrawRoute(DrawingContext dc,string path,Func<double,double,Point> project,int w,int h){
  if(string.IsNullOrEmpty(path)||path.Length>1500000)return 0;
  var route=new StreamGeometry();
  double x=0,y=0;bool connected=false;int lines=0;
  using(var pen=route.Open()){
   foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(path,@"([MSWLl])(-?\d{1,7}),(-?\d{1,7})(?!\d)")){
    string mode=m.Groups[1].Value;
    int a=int.Parse(m.Groups[2].Value),b=int.Parse(m.Groups[3].Value);
    if(mode=="L"){x+=a;y+=b;}else{x=a;y=b;}
    var pt=project(x,y);
    if(pt.X<0||pt.X>w||pt.Y<0||pt.Y>h){connected=false;continue;}
    if(!connected||mode!="L"&&mode!="l")pen.BeginFigure(pt,false,false);
    else{pen.LineTo(pt,true,true);lines++;}
    connected=true;
   }
  }
  route.Freeze();
  double thickness=Math.Max(.6,Math.Max(w,h)/335.0);
  dc.DrawGeometry(null,new Pen(new SolidColorBrush(Color.FromArgb(85,55,100,158)),thickness*1.7){LineJoin=PenLineJoin.Round},route);
  dc.DrawGeometry(null,new Pen(Brushes.White,thickness){LineJoin=PenLineJoin.Round},route);
  return lines;
 }
 static void DrawRestrictions(DrawingContext dc,Map metadata,Func<double,double,Point> project,double size){
  if(metadata==null||!metadata.ContainsKey("vw"))return;
  var limits=metadata["vw"] as Map;if(limits==null)return;
  var parser=new System.Web.Script.Serialization.JavaScriptSerializer();
  foreach(var key in new[]{"line","rect","mop"}){
   if(!limits.ContainsKey(key)||limits[key]==null)continue;
   try{
    foreach(var l in parser.ConvertToType<List<int[]>>(limits[key])){
     if(l.Length<4)continue;
     var a=project(l[0],l[1]);var b=project(l[2],l[3]);
     Color color=key=="mop"?Colors.DodgerBlue:Color.FromRgb(227,45,64);
     var pen=new Pen(new SolidColorBrush(color),size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
     if(key=="line")dc.DrawLine(pen,a,b);
     else{color.A=60;dc.DrawRectangle(new SolidColorBrush(color),pen,new Rect(a,b));}
    }
   }catch(ArgumentException){}
  }
 }
 static PositionMap Position(string s,bool atBase){var raw=Unpack(s);if(raw==null)return null;
 int width=Short(raw,19),height=Short(raw,21),grid=Short(raw,17);
 if(width<2||height<2||width>2000||height>2000||grid<=0||raw.Length<27+width*height)return null;
 var result=new PositionMap();
 int end=27+width*height;
 Map meta=new Map();
 if(raw.Length>end){
  string json=System.Text.Encoding.UTF8.GetString(raw,end,raw.Length-end).TrimEnd((char)0).Trim();
  if(json!="")meta=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=6000000}.Deserialize<Map>(json);
 }
 // Keep live world coordinates. The embedded saved floor covers the dock beyond the current scan.
 var floor=raw;
 if(Get(meta,"ris")=="2"&&Get(meta,"rism")!=""){
  var saved=Unpack(Get(meta,"rism"));
  if(saved!=null){
   int sw=Short(saved,19),sh=Short(saved,21),step=Short(saved,17);
   if(sw>1&&sh>1&&sw<=2000&&sh<=2000&&step>0&&saved.Length>=27+sw*sh){
    floor=saved;width=sw;height=sh;grid=step;
   }
  }
 }
 int rotation;
 if(!int.TryParse(Get(meta,"mra"),out rotation)||rotation%90!=0)rotation=0;
 rotation=(rotation%360+360)%360;
 result.Rotation=rotation;
 int w=rotation%180==0?width:height,h=rotation%180==0?height:width;
 uint[] palette={0xfff3c976,0xfff8db83,0xff99dbef,0xffb5db96,0xffc6ccdb,0xffa5c5f6};
 uint[] pixels=new uint[width*height];int filled=0;
 bool packed=floor==raw&&Get(meta,"fsm")=="1";
 for(int i=0;i<pixels.Length;i++){
  int v=floor[27+i];if(v==0)continue;filled++;
  int id=packed?v>>2:v&63;
  int col=i%width,row=height-1-i/width;
  int j=rotation==90?(width-1-col)*w+row:rotation==180?(height-1-row)*w+width-1-col:rotation==270?col*w+height-1-row:row*w+col;
  pixels[j]=(!packed&&(v&128)!=0)||id==63?0xff586e80U:id==0?0xffbfcad3U:palette[(id-1)%palette.Length];
 }
 if(filled<4)return null;
 var img=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
 var drawing=new DrawingGroup();
 long stamp;
 if(long.TryParse(Get(meta,"timestamp_ms"),out stamp)&&stamp>0&&stamp<253402300800000L)
  result.Stamp=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(stamp);
 using(var ctx=drawing.Open()){
 ctx.DrawImage(img,new Rect(0,0,w,h));
 Func<double,double,Point> project=(wx,wy)=>{
  double col=(wx-Short(floor,23))/grid,row=height-(wy-Short(floor,25))/grid;
  return rotation==90?new Point(row,width-col):rotation==180?new Point(width-col,height-row):rotation==270?new Point(height-row,col):new Point(col,row);
 };
 result.RouteCount=DrawRoute(ctx,Get(meta,"tr"),project,w,h);
 Map savedMeta=meta;
 if(floor!=raw&&floor.Length>27+pixels.Length){
  string tail=System.Text.Encoding.UTF8.GetString(floor,27+pixels.Length,floor.Length-27-pixels.Length).TrimEnd((char)0);
  if(tail.Length>0)savedMeta=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Map>(tail);
 }
 DrawRestrictions(ctx,savedMeta!=null&&savedMeta.ContainsKey("vw")?savedMeta:meta,project,Math.Max(1,Math.Max(w,h)/155.0));
 foreach(int i in new[]{11,5}){
 string flag=Get(meta,i==5?"nr":"nc");
 if(flag=="1"||flag=="True"||Short(raw,i+4)==32767||Short(raw,i)==32767||Short(raw,i+2)==32767)continue;
 double x=(Short(raw,i)-Short(floor,23))/(double)grid,y=height-(Short(raw,i+2)-Short(floor,25))/(double)grid;
 if(i==11&&floor!=raw&&(x<0||x>=width||y<0||y>height)){
  x=(Short(floor,11)-Short(floor,23))/(double)grid;y=height-(Short(floor,13)-Short(floor,25))/(double)grid;
 }
 if(x<0||x>=width||y<0||y>height)continue;
 double r=Math.Max(1,Math.Max(width,height)/48.0);
 var p=rotation==90?new Point(y,width-x):rotation==180?new Point(width-x,height-y):rotation==270?new Point(height-y,x):new Point(x,y);
 if(i==11){
  result.Dock=true;result.BasePoint=p;result.Radius=r;
  DockIcon(ctx,p,r);
  if(atBase){RobotIcon(ctx,Parked(p,r,w),r*.88,true);result.Robot=true;break;}

 }else if(!atBase){result.World=new Point(Short(raw,5),Short(raw,7));result.Pixel=p;result.RobotRadius=r;
 result.W=w;result.H=h;result.MapId=Short(raw,0);result.Step=grid;RobotIcon(ctx,p,r,false);result.Robot=true;}
 }}
 drawing.Freeze();result.Image=new DrawingImage(drawing);result.Image.Freeze();return result;
 }
 readonly List<Point> recentPositions=new List<Point>();
 DateTime lastPointTime;
 int trailMap;
 void TrackPosition(PositionMap f,DateTime now){
  if(!Moving(prev)||!f.Robot||docked){
   recentPositions.Clear();return;
  }
  if(trailMap!=f.MapId||(now-lastPointTime).TotalSeconds>20||
     recentPositions.Count>0&&(recentPositions[recentPositions.Count-1]-f.World).Length>1800)recentPositions.Clear();
  lastPointTime=now;trailMap=f.MapId;
  if(recentPositions.Count==0||recentPositions[recentPositions.Count-1]!=f.World)recentPositions.Add(f.World);
  if(recentPositions.Count>30)recentPositions.RemoveAt(0);
  var group=new DrawingGroup();
  using(var dc=group.Open()){
   dc.DrawDrawing(((DrawingImage)f.Image).Drawing);
   for(int i=0;i<recentPositions.Count-1;i++){
    var v=(recentPositions[i]-f.World)/f.Step;
    var delta=new Vector(v.X,-v.Y);
    var rotation=Matrix.Identity;rotation.Rotate(-f.Rotation);var pt=f.Pixel+rotation.Transform(delta);
    if(pt.X<0||pt.X>=f.W||pt.Y<0||pt.Y>=f.H||v.Length<=f.RobotRadius)continue;
    var color=Color.FromArgb((byte)(62+180*(i+1)/recentPositions.Count),21,85,205);
    dc.DrawEllipse(new SolidColorBrush(color),null,pt,f.RobotRadius*.16,f.RobotRadius*.16);
   }
  }
  group.Freeze();f.Image=new DrawingImage(group);f.Image.Freeze();
 }
 Task<string> pendingFrame;
 string objectName,requestDevice;
 int requestGeneration;
 DateTime objectAt;
 ImageSource lastDisplay;
 void ForgetMap(){
  objectName=null;pendingFrame=null;lastDisplay=null;lastFrame=null;cached=null;
 }
 Task<string> RequestFrame(){
  if(pendingFrame!=null&&!pendingFrame.IsCompleted&&requestDevice==did&&requestGeneration==mapGeneration)return pendingFrame;
  requestDevice=did;requestGeneration=mapGeneration;
  return pendingFrame=DownloadMap(did,mapGeneration);
 }
 async Task<string> DownloadMap(string id,int generation){
  string name=(DateTime.UtcNow-objectAt).TotalMinutes<3?objectName:null;
  string value=await Live("watch",name);
  if(id!=did||generation!=mapGeneration)return "";
  if(value.StartsWith("object ")){
   int end=value.IndexOf((char)10);if(end<0)return "";
   objectName=value.Substring(7,end-7).Trim();objectAt=DateTime.UtcNow;
   value=value.Substring(end+1);
  }
  return value;
 }
 static string MapError(string response){
  if(string.IsNullOrWhiteSpace(response))return "D9 chưa trả khung bản đồ.";
  if(response.StartsWith("api login")||response.StartsWith("api status=401"))return "Phiên bản đồ hết hạn. Ngắt và kết nối lại bản đồ.";
  if(response.StartsWith("api "))return "Xiaomi chưa trả bản đồ ("+response.Substring(4)+").";
  if(response.StartsWith("data "))return "Khung D9 chưa có đủ tọa độ.";
  return "Chưa tải được tệp bản đồ từ Xiaomi.";
 }
 void FallbackPosition(string message){
  if(lastDisplay!=null&&lastId==did&&did!=null){
   C<Image>("floor").Source=lastDisplay;
   C<TextBlock>("mapinfo").Text="Bản đồ cuối · "+lastFrameAt.ToLocalTime().ToString("HH:mm:ss");
   C<TextBlock>("mapmsg").Text=message;return;
  }
  if(!docked&&cached!=null&&cached.Robot&&lastId==did&&did!=null){
  if(Moving(prev)&&(DateTime.UtcNow-lastFrameAt).TotalSeconds<=5&&message=="Đang chờ khung tiếp theo.")return;
   C<Image>("floor").Source=cached.Image;
   C<TextBlock>("mapinfo").Text="Vị trí cuối · "+lastFrameAt.ToLocalTime().ToString("dd/MM HH:mm:ss");
  }else RefMap();
  C<TextBlock>("mapmsg").Text=message;
 }
 async void StartMap(){
 if(linkingMap||loadingFrame||exiting||did==null||closeRequested)return;
 initialMap=true;loadingFrame=true;
 int generation=mapGeneration;string id=did;int state=prev;bool station=docked;
 int delay=station?30:0;
 try{
 if(!lan){FallbackPosition("Chưa kết nối LAN.");return;}
 string response=await RequestFrame();
 if(exiting||generation!=mapGeneration||did!=id||missed>0||state!=prev||station!=docked)return;
 if(String.IsNullOrWhiteSpace(response)){
  delay=Moving(state)?0:2;
  FallbackPosition("Đang chờ khung tiếp theo.");return;
 }
 if(response.StartsWith("data ")){
 string data=response.Substring(5).Trim();
 if(data.StartsWith("{"))data=Get(js.Deserialize<Map>(data),"data");
 var frame=await Task.Run(()=>Position(data,station));
 if(exiting||generation!=mapGeneration||id!=did||state!=prev||station!=docked||missed>0)return;
 if(frame!=null&&(frame.Robot||frame.Dock&&cached==null)){
 mapErrors=0;
 var now=DateTime.UtcNow;
 if(frame.Stamp>now.AddSeconds(5)){FallbackPosition("Giờ D9 lệch so với Windows. Kiểm tra đồng hồ.");return;}
 if(!station&&cached!=null&&frame.MapId==cached.MapId&&frame.Stamp!=DateTime.MinValue&&frame.Stamp<cached.Stamp){FallbackPosition("Đang chờ bản đồ mới hơn.");return;}
 if(data!=lastFrame||lastFrameAt==DateTime.MinValue){lastFrame=data;lastFrameAt=frame.Stamp==DateTime.MinValue?now:frame.Stamp;}
 if(frame.RouteCount>0)recentPositions.Clear();else TrackPosition(frame,now);
 if(!station&&frame.Robot)cached=frame;
 bool old=(now-lastFrameAt).TotalSeconds>5;
 C<Image>("floor").Source=lastDisplay=station&&sleeping&&frame.Dock?SleepEffect(frame.Image,frame.BasePoint,frame.Radius):frame.Image;
 if(!frame.Robot){C<TextBlock>("mapinfo").Text="Trạm sạc · Chưa có vị trí D9";C<TextBlock>("mapmsg").Text="Xanh lá là trạm sạc.";return;}
 C<TextBlock>("mapinfo").Text=station?DockTitle():(old?"Vị trí cuối":frame.Stamp==DateTime.MinValue?"Vị trí nhận được":"Vị trí D9")+" · "+lastFrameAt.ToLocalTime().ToString(old?"dd/MM HH:mm:ss":"HH:mm:ss");
 C<TextBlock>("mapmsg").Text=station?"Đã tải bản đồ lúc "+DateTime.Now.ToString("HH:mm:ss")+" · Trạm sạc màu xanh lá.":(old?"Dữ liệu cách đây "+Math.Floor((now-lastFrameAt).TotalSeconds)+" giây. ":"")+(frame.RouteCount>0?"Đường trắng là lộ trình D9 đã đi.":"Chấm xanh là các vị trí D9 vừa đi qua.")+(frame.Dock?" Xanh lá là trạm.":"");
 return;
 }}
 delay=File.Exists(MapVault())?Math.Min(8,1<<Math.Min(3,mapErrors++)):30;
 FallbackPosition(File.Exists(MapVault())?MapError(response):"Bấm Kết nối bản đồ để đọc vị trí qua Xiaomi Home.");
 }catch{if(!exiting&&generation==mapGeneration&&id==did)FallbackPosition("Không đọc được vị trí mới. Đang thử lại…");delay=Math.Min(8,1<<Math.Min(3,mapErrors++));}
 finally{loadingFrame=false;mapDue=delay==0?DateTime.MinValue:DateTime.UtcNow.AddSeconds(delay);if(!exiting&&did!=null&&(generation!=mapGeneration||id!=did||state!=prev||station!=docked)&&missed==0)StartMap();}
 }
}
