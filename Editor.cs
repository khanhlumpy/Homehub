using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class D9 {
 public class Change {
  public int Tool,A,B,X,Y,U,V;
  public string Name;
 }
 class Floor {
  public int W,H,Left,Bottom,Step,Id,Current,Rotation;
  public int[] Cells;
  public Dictionary<int,string> Names=new Dictionary<int,string>();
  public Map Info,Limits;
  public List<int[]> Lines=new List<int[]>(),Rects=new List<int[]>(),Mops=new List<int[]>();
  public Floor Copy(){
   var f=(Floor)MemberwiseClone();
   f.Cells=(int[])Cells.Clone();f.Names=new Dictionary<int,string>(Names);
   f.Lines=new List<int[]>(Lines);f.Rects=new List<int[]>(Rects);return f;
  }
  public int X(int x){return Left+x*Step;}
  public int Y(int y){return Bottom+(H-y)*Step;}
  public static Floor Sample(){
   var f=new Floor{W=170,H=254,Step=1,Cells=new int[170*254]};
   string[] names={"Phòng A","Phòng B","Phòng C","Phòng D"};
   for(int i=0;i<4;i++){
    var poly=Geometry.Parse("M"+Picker.areas[i]+" Z");
    f.Names.Add(i+1,names[i]);
    for(int k=0;k<f.Cells.Length;k++)
     if(poly.FillContains(new Point(4*(k%170)+2,4*(k/170)+178)))f.Cells[k]=i+1;
   }
   return f;
  }
  public int At(int x,int y){return x<0||y<0||x>=W||y>=H?0:Cells[x+y*W];}
  bool Near(int a,int b){
   if(Info!=null){
    Map row=(Map)Info[a.ToString()];
    if(row.ContainsKey("nei_id"))return ((System.Collections.IEnumerable)row["nei_id"]).Cast<object>().Any(v=>Convert.ToInt32(v)==b);
   }
   for(int k=0;k<Cells.Length;k++)if(Cells[k]==a)
    for(int d=1;d<=(Id==0?6:1);d++){
     int x=k%W,y=k/W;
     if(At(x+d,y)==b||At(x-d,y)==b||At(x,y+d)==b||At(x,y-d)==b)return true;
    }
   return false;
  }
  public int[] Line(Change c){return new[]{X(c.X),Y(c.Y),X(c.U),Y(c.V)};}
  public void Apply(Change c){
   if(c.Tool<3&&!Names.ContainsKey(c.A))throw new InvalidDataException("Chọn phòng trước.");
   if(c.Tool==0){
    if(c.A==c.B||!Names.ContainsKey(c.B)||!Near(c.A,c.B))throw new InvalidDataException("Chọn hai phòng khác nhau có chung ranh giới.");
    for(int k=0;k<Cells.Length;k++)if(Cells[k]==c.B)Cells[k]=c.A;
    Names.Remove(c.B);return;
   }
   if(c.Tool==2){
    if(string.IsNullOrWhiteSpace(c.Name)||Names.Values.Contains(c.Name)||Encoding.UTF8.GetByteCount(c.Name)>48)
     throw new InvalidDataException("Nhập tên mới ngắn hơn và không trùng tên phòng.");
    Names[c.A]=c.Name;return;
   }
   int dx=c.U-c.X,dy=c.V-c.Y;
   if(dx*dx+dy*dy<16)throw new InvalidDataException("Kéo dài hơn trên bản đồ.");
   if(c.Tool==1){
    int next=Names.Keys.Max()+1,one=0,two=0;
    double min=double.MaxValue,max=double.MinValue;
    for(int k=0;k<Cells.Length;k++)if(Cells[k]==c.A){
     double x=k%W+.5-c.X,y=k/W+.5-c.Y,side=x*dy-y*dx;
     if(Math.Abs(side)<=Math.Sqrt(dx*dx+dy*dy)){
      min=Math.Min(min,x*dx+y*dy);max=Math.Max(max,x*dx+y*dy);
     }
     if(side>0){Cells[k]=next;two++;}else one++;
    }
    if(one<10||two<10||min<0||max>dx*dx+dy*dy||min>max)
     throw new InvalidDataException("Kéo đường cắt xuyên qua phòng, từ ngoài mép này đến ngoài mép đối diện.");
    Names[next]="Phòng mới "+next;return;
   }
   var l=Line(c);
   if(c.Tool==3){
    if(!Enumerable.Range(0,101).Any(t=>At(c.X+dx*t/100,c.Y+dy*t/100)>0))throw new InvalidDataException("Tường cần đi qua phần sàn trên bản đồ.");
    Lines.Add(l);
   }
   else {
    if(Math.Abs(dx)<4||Math.Abs(dy)<4)throw new InvalidDataException("Kéo theo đường chéo để tạo vùng rộng hơn.");
    int x=Math.Min(l[0],l[2]),u=Math.Max(l[0],l[2]),y=Math.Min(l[1],l[3]),v=Math.Max(l[1],l[3]);
    bool overlap=false;
    for(int j=Math.Min(c.Y,c.V);j<Math.Max(c.Y,c.V)&&!overlap;j++)
     for(int i=Math.Min(c.X,c.U);i<Math.Max(c.X,c.U);i++)if(At(i,j)>0){overlap=true;break;}
    if(!overlap)throw new InvalidDataException("Kéo vùng cấm lên phần sàn trên bản đồ.");
    Rects.Add(new[]{x,y,u,v});
   }
  }
  public object Command(Change c){
   if(c.Tool==0)return new{msr=new[]{c.A,c.B},mapid=Id};
   if(c.Tool==1)return new{dsrid=Line(c).Concat(new[]{c.A}).ToArray(),mapid=Id};
   if(c.Tool==2){
    var nsr=new Map();
    foreach(var p in Info){
     var old=(Map)p.Value;var row=new Map();
     foreach(var key in new[]{"type","index","name","roomID"})if(old.ContainsKey(key))row[key]=old[key];
     if(p.Key==c.A.ToString()){
      row["type"]=row["index"]=0;row["name"]=Convert.ToBase64String(Encoding.UTF8.GetBytes(c.Name));
     }
     if(Get(row,"name")!=""||Get(row,"type")!=""&&Get(row,"type")!="0")nsr[p.Key]=row;
    }
    return new{nsr=nsr,mapid=Current};
   }
   if(Limits==null)throw new InvalidDataException();
   return new{vw=new{line=Lines,rect=Rects,mop=Mops}};
  }
 }
 Map Tail(byte[] b){
  int n=27+Short(b,19)*Short(b,21);
  return js.Deserialize<Map>(Encoding.UTF8.GetString(b,n,b.Length-n).TrimEnd('\0'));
 }
 Floor ParseFloor(byte[] b){
  var outer=Tail(b);if(Get(outer,"ris")!="2")return null;
  int current=BitConverter.ToUInt16(b,0),id;
  if(Get(outer,"rism")!=""){
   b=Unpack(Get(outer,"rism"));id=BitConverter.ToUInt16(b,0);
  }else if(!int.TryParse(Get(outer,"saveMapId"),out id))return null;
  var meta=Tail(b);
  if(new[]{outer,meta}.Any(m=>Get(m,"suw")=="5"||Get(m,"suw")=="6"||Get(m,"risp")=="0"))return null;
  bool v3=new[]{"saveMapId","cover","diff","curtain"}.Any(k=>meta.ContainsKey(k));
  if(!v3&&Get(meta,"fsm")=="1")return null;
  if(Get(outer,"saveMapId")!=""&&Get(outer,"saveMapId")!=id.ToString())return null;
  if(!meta.ContainsKey("seg_inf")||id<=0||current<=0)return null;
  var f=new Floor{W=Short(b,19),H=Short(b,21),Left=Short(b,23),Bottom=Short(b,25),Step=Short(b,17),Id=id,Current=current,Info=(Map)meta["seg_inf"]};
  int rotation;if(int.TryParse(Get(outer,"mra"),out rotation)&&rotation%90==0)f.Rotation=(rotation%360+360)%360;
  if(f.W<2||f.H<2||f.W>1200||f.H>1200||f.Step<1||f.Step>200)return null;
  f.Cells=new int[f.W*f.H];
  for(int i=0;i<f.Cells.Length;i++){
   int v=b[27+i],r=v&63;
   if(v3){r=v&31;if(r==0||r==31||(v&96)!=0)continue;}
   else if((v&128)!=0||r==0||r==63)continue;
   if(!f.Info.ContainsKey(r.ToString()))return null;
   f.Cells[(f.H-1-i/f.W)*f.W+i%f.W]=r;
   if(!f.Names.ContainsKey(r)){
    string name=Get((Map)f.Info[r.ToString()],"name");
    f.Names.Add(r,name==""?"Phòng "+r:Encoding.UTF8.GetString(Convert.FromBase64String(name)));
   }
  }
  if(f.Names.Count==0)return null;
  Map limits=meta.ContainsKey("vw")?meta["vw"] as Map:outer.ContainsKey("vw")?outer["vw"] as Map:null;
  if(limits!=null&&new[]{"line","rect","mop"}.All(k=>limits.ContainsKey(k)&&limits[k]!=null)){
   f.Lines=js.ConvertToType<List<int[]>>(limits["line"]);
   f.Rects=js.ConvertToType<List<int[]>>(limits["rect"]);
   f.Mops=js.ConvertToType<List<int[]>>(limits["mop"]);
   if(f.Lines.Any(l=>l.Length!=4)||f.Rects.Concat(f.Mops).Any(l=>l.Length!=4))return null;
   if(limits.Count==3&&(!outer.ContainsKey("vw")||js.Serialize(outer["vw"])==js.Serialize(limits)))f.Limits=limits;
  }
  return f;
 }
 async Task<Floor> FetchFloor(bool requireFresh=false){
  string s="";
  for(int attempt=0;attempt<5&&!closeRequested;attempt++){
   s=requireFresh?await Live("map"):await RequestFrame();if(s.StartsWith("data ")||s.StartsWith("api login"))break;
   await Task.Delay(1100);
  }
  if(!s.StartsWith("data "))throw new InvalidDataException(MapError(s));
  s=s.Substring(5).Trim();if(s.StartsWith("{"))s=Get(js.Deserialize<Map>(s),"data");
  return ParseFloor(Unpack(s));
 }
 Floor original,plan;
 Canvas paper;
 int mode,chosen;
 double zoom;
 bool sent;
 string savedDraft;
 List<Change> edits=new List<Change>();
 string[] toolNames={"Hợp nhất","Tách ra","Đổi tên","Tường ảo","Khu vực cấm"};
 string[] tips={"Chọn hai phòng liền kề. Phòng mới giữ tên phòng chọn đầu tiên.","Chọn phòng rồi kéo một đường từ ngoài mép này sang ngoài mép kia.","Chọn phòng và nhập tên mới.","Kéo từ điểm đầu đến điểm cuối của tường ảo.","Kéo chéo từ một góc đến góc đối diện của khu vực cấm."};
 void NoteEdit(string s){C<TextBlock>("editNote").Text=s;}
 void Shape(int[] pts,bool mop,bool cut){
  var points=new PointCollection();
  for(int i=0;i<pts.Length;i+=2)points.Add(new Point((pts[i]-plan.Left)*zoom/plan.Step,(plan.H-(pts[i+1]-plan.Bottom)/(double)plan.Step)*zoom));
  var b=mop?Colors.DodgerBlue:cut?Colors.DarkSlateBlue:Color.FromRgb(234,55,75);
  var shape=new System.Windows.Shapes.Polyline{Stroke=new SolidColorBrush(b),StrokeThickness=4,Points=points,IsHitTestVisible=false};
  if(pts.Length==8){points.Add(points[0]);b.A=70;shape.Fill=new SolidColorBrush(b);}
  paper.Children.Add(shape);
 }
 void DrawPlan(){
  paper.LayoutTransform=new RotateTransform(-plan.Rotation);
  paper.Children.Clear();zoom=740.0/Math.Max(plan.H,plan.W);
  paper.Width=plan.W*zoom;paper.Height=plan.H*zoom;
  uint[] colors={0xffa7c8fa,0xfff6d782,0xff92d9e7,0xffb2dda3,0xffcdb0ed,0xffffb7a0};
  var pixels=new uint[plan.Cells.Length];
  var centers=new Dictionary<int,List<int>>();
  for(int k=0;k<pixels.Length;k++){
   int id=plan.Cells[k];if(id<=0)continue;
   if(!centers.ContainsKey(id))centers[id]=new List<int>();centers[id].Add(k);
   int x=k%plan.W,y=k/plan.W;
   pixels[k]=plan.At(x+1,y)!=id||plan.At(x,y+1)!=id||plan.At(x-1,y)!=id||plan.At(x,y-1)!=id?0xff607d90:id==chosen?0xff35c6ae:colors[(id-1)%colors.Length];
  }
  var bitmap=BitmapSource.Create(plan.W,plan.H,96,96,PixelFormats.Bgra32,null,pixels,plan.W*4);
  paper.Children.Add(new Image{Width=paper.Width,Height=paper.Height,Stretch=Stretch.Fill,Source=bitmap});
  foreach(var pair in centers){
   double x=pair.Value.Average(i=>i%plan.W),y=pair.Value.Average(i=>i/plan.W);
   int k=pair.Value.OrderBy(i=>Math.Pow(i%plan.W-x,2)+Math.Pow(i/plan.W-y,2)).First();
   var badge=new Border{Background=new SolidColorBrush(Color.FromArgb(218,20,43,60)),CornerRadius=new CornerRadius(16),Padding=new Thickness(12,5,12,5),Tag=pair.Key,
    Child=new TextBlock{Text=plan.Names[pair.Key],TextWrapping=TextWrapping.NoWrap,Foreground=Brushes.White,FontWeight=FontWeights.SemiBold,FontSize=18,MaxWidth=145,TextTrimming=TextTrimming.CharacterEllipsis}};
   badge.RenderTransformOrigin=new Point(.5,.5);badge.RenderTransform=new RotateTransform(plan.Rotation);
   badge.Measure(new Size(200,60));
   Canvas.SetLeft(badge,Math.Max(0,Math.Min(paper.Width-badge.DesiredSize.Width,(k%plan.W+.5)*zoom-badge.DesiredSize.Width/2)));
   Canvas.SetTop(badge,(k/plan.W+.5)*zoom-17);paper.Children.Add(badge);
  }
  foreach(var l in plan.Mops.Concat(plan.Rects))Shape(new[]{l[0],l[1],l[2],l[1],l[2],l[3],l[0],l[3]},plan.Mops.Contains(l),false);
  foreach(var l in plan.Lines)Shape(l,false,false);
  if(edits.Count>0&&edits.Last().Tool==1)Shape(plan.Line(edits.Last()),false,true);
  bool draft=plan.Id==0,dirty=edits.Count>0;
  for(int i=0;i<5;i++)MarkTheme(B("mode"+i),mode==i);
  B("localFloor").Visibility=draft?Visibility.Collapsed:Visibility.Visible;
  C<TextBlock>("sourceTitle").Text=draft?"Bản nháp trên máy":"Bản đồ D9  ·  "+plan.Id;
  C<TextBlock>("sourceHelp").Text=draft?"D9 không áp dụng nét vẽ ở đây. Bấm Tải từ D9, vẽ trên bản đồ thật rồi gửi để robot nhận giới hạn.":"Vẽ trên bản đồ thật và bấm Gửi thay đổi đến D9. Sau khi tách hoặc hợp nhất cần ghép lại phòng.";
  C<TextBlock>("floorCaption").Text=plan.Names.Count+" phòng    ·    "+plan.Lines.Count+" tường ảo    ·    "+plan.Rects.Count+" vùng cấm";
  C<TextBlock>("editSelection").Text=chosen==0?toolNames[mode]:plan.Names[chosen];
  C<TextBlock>("editHelp").Text=tips[mode];
  Show("renameBox",mode==2&&chosen>0);
  C<TextBox>("newName").Text=chosen>0?plan.Names[chosen]:"";
  B("undoEdit").IsEnabled=B("resetEdit").IsEnabled=dirty&&!sent;
  B("sendEdit").Content=draft?"Lưu bản nháp":"Gửi thay đổi đến D9";
  B("sendEdit").IsEnabled=!sent&&(draft?js.Serialize(edits)!=savedDraft:dirty&&(edits[0].Tool<3||plan.Limits!=null));
  NoteEdit(sent?"Đã thử gửi. Tải lại để kiểm tra trước khi chỉnh tiếp.":!draft&&mode>=3&&plan.Limits==null?"D9 chưa trả đủ giới hạn hiện có. Chỉ có thể xem trước.":dirty?edits.Count+" thay đổi trên bản xem trước.":"");
 }
 void Replay(){
  plan=original.Copy();foreach(var c in edits)plan.Apply(c);
  chosen=0;DrawPlan();
 }
 void AddEdit(Change c){
  if(sent||plan.Id!=0&&edits.Count>0&&(edits[0].Tool<3||c.Tool<3)){NoteEdit("Hãy gửi hoặc hoàn tác thay đổi trước rồi chỉnh tiếp.");return;}
  try{
   var copy=plan.Copy();copy.Apply(c);plan=copy;edits.Add(c);chosen=0;DrawPlan();
  }catch(InvalidDataException ex){NoteEdit(ex.Message);}
  catch{NoteEdit("Dữ liệu phòng chưa hợp lệ.");}
 }
 string DraftFile(string device){return Path.Combine(Path.GetDirectoryName(temp),"floor-draft-"+device+".dat");}
 List<Change> ReadDraft(string device){
  var file=DraftFile(device);
  if(!File.Exists(file))return new List<Change>();
  var bytes=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
  return js.Deserialize<List<Change>>(Encoding.UTF8.GetString(bytes));
 }
 void SaveDraft(){
  string path=DraftFile(editDevice),s=js.Serialize(edits);
  File.WriteAllBytes(path+".new",ProtectedData.Protect(Encoding.UTF8.GetBytes(s),null,DataProtectionScope.CurrentUser));
  if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
  savedDraft=s;DrawPlan();NoteEdit("Đã lưu bản nháp trên máy này.");
 }
 void OpenEditor(bool test){
  original=Floor.Sample();edits.Clear();sent=false;mode=0;
  Show("dashboard",false);Show("editor",true);
  try{
   if(!test)edits=ReadDraft(editDevice);
   savedDraft=js.Serialize(edits);Replay();
  }catch{savedDraft="[]";edits=new List<Change>();Replay();NoteEdit("Không đọc được bản nháp đã lưu.");}
 }
 bool LeavePlan(){
  if(sent||(plan.Id==0?savedDraft==js.Serialize(edits):edits.Count==0))return true;
  return MessageBox.Show(w,"Bỏ các thay đổi chưa lưu trên màn hình này?","Chỉnh sửa bản đồ",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 async Task ReadFloor(){
  if(busy||!LeavePlan())return;
  Lock(true);C<Grid>("editor").IsEnabled=false;NoteEdit("Đang đọc bản đồ đã lưu từ D9…");
  try{
   var f=await FetchFloor();if(f==null)throw new InvalidDataException("Bản đồ D9 thiếu thông tin phòng.");
   original=f;edits.Clear();sent=false;Replay();NoteEdit("Đã tải từ D9 lúc "+DateTime.Now.ToString("HH:mm:ss")+" · Chưa gửi thay đổi.");
  }catch(Exception error){
    var reason=error is InvalidDataException?error.Message:"Không đọc được bản đồ mới.";
    try{
     if(lastId==editDevice&&lastFrame!=null&&(edits.Count==0||plan.Id==0&&savedDraft==js.Serialize(edits))){
      var backup=ParseFloor(Unpack(lastFrame));if(backup!=null){
       original=backup;sent=false;Replay();reason+=" Đang xem bản đã nhận lúc "+lastFrameAt.ToLocalTime().ToString("HH:mm:ss")+".";
      }
     }
    }catch{}
    NoteEdit(reason);
  }
  finally{C<Grid>("editor").IsEnabled=true;Lock(false);}
 }
 string editDevice;
 bool SameFloor(Floor f){
  return f!=null&&f.Id==original.Id&&f.Current==original.Current&&f.Left==original.Left&&f.Bottom==original.Bottom&&
   f.Step==original.Step&&f.W==original.W&&f.H==original.H&&f.Cells.SequenceEqual(original.Cells)&&
   js.Serialize(f.Info)==js.Serialize(original.Info)&&js.Serialize(f.Limits)==js.Serialize(original.Limits);
 }
 async Task CommitFloor(){
  if(plan.Id==0){try{SaveDraft();}catch{NoteEdit("Không lưu được bản nháp.");}return;}
  if(sent||busy||edits.Count==0||did!=editDevice||!lan){NoteEdit("Cần kết nối mạng nội bộ với đúng D9.");return;}
  var change=edits[0];
  string action=change.Tool<3?toolNames[change.Tool]+" · "+original.Names[change.A]+(change.Tool==0?" + "+original.Names[change.B]:change.Tool==2?" → "+change.Name:""):edits.Count+" giới hạn mới";
  if(MessageBox.Show(w,action+"\nGhi lên bản đồ "+plan.Id+" của D9?"+(change.Tool<2?"\nCác liên kết dọn phòng cũ sẽ được lưu riêng. Cần ghép lại và kiểm tra lịch trên điện thoại.":""),"Xác nhận thay đổi",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  if(busy||did!=editDevice||closeRequested||exiting)return;
  Lock(true);C<Grid>("editor").IsEnabled=false;
  try{
   NoteEdit("Đang kiểm tra bản đồ và trạng thái D9…");
   if(!SameFloor(await FetchFloor(true))){NoteEdit("Không xác nhận được cùng bản đồ. Hãy tải lại.");return;}
   int state=await One(2,1);
   if(state!=2&&state!=6){NoteEdit("Chỉ chỉnh khi D9 sẵn sàng hoặc đang sạc.");return;}
   var payload=js.Serialize(new[]{new{piid=4,value=js.Serialize(plan.Command(change))}});
   if(closeRequested||exiting||did!=editDevice)return;
   if(change.Tool<2){
    var path=Path.Combine(Path.GetDirectoryName(temp),"rooms-"+did+".dat");
    if(File.Exists(path))File.Move(path,path+"."+DateTime.UtcNow.Ticks+".bak");
    selectedZones=null;
   }
   sent=true;DrawPlan();NoteEdit("Đang gửi một lần…");
   var response=await Run("action run --lan --did "+did+" --siid 6 --aiid 2 --in "+LanArg(payload));
   NoteEdit(System.Text.RegularExpressions.Regex.IsMatch(response,@"(?m)^code=0\r?$")?
    "Lệnh đã được tiếp nhận. Tải lại để kiểm tra kết quả thực tế.":"Chưa xác nhận được thay đổi. Kiểm tra lại trên Xiaomi Home.");
   mapDue=DateTime.MinValue;
   if(change.Tool>=3){
    NoteEdit("Đang đọc lại giới hạn từ D9…");
    bool ok=false;
    for(int attempt=0;attempt<3&&!closeRequested;attempt++){
     await Task.Delay(2000);
     var actual=await FetchFloor(true);
     if(actual==null||actual.Id!=plan.Id||actual.Limits==null)continue;
     if(actual.Lines.Count==plan.Lines.Count&&actual.Rects.Count==plan.Rects.Count&&actual.Mops.Count==plan.Mops.Count&&
       plan.Lines.All(l=>actual.Lines.Any(t=>t.SequenceEqual(l)||t.SequenceEqual(new[]{l[2],l[3],l[0],l[1]})))&&
       plan.Rects.All(l=>actual.Rects.Any(t=>t.SequenceEqual(l)))&&plan.Mops.All(l=>actual.Mops.Any(t=>t.SequenceEqual(l)))){
      original=actual;sent=false;edits.Clear();Replay();ok=true;break;
     }
    }
    NoteEdit(ok?"Đã kiểm tra trên D9. Giới hạn đã lưu.":"D9 chưa xác nhận giới hạn mới. Kiểm tra trên Xiaomi Home trước khi dọn.");
   }
  }catch{NoteEdit(sent?"Chưa rõ kết quả. Hãy kiểm tra trên Xiaomi Home.":"Chưa gửi. Không kiểm tra được dữ liệu D9.");}
  finally{C<Grid>("editor").IsEnabled=true;Lock(false);}
 }
 void InitEditor(bool test){
  paper=C<Canvas>("paper");
  B("localFloor").Click+=(o,e)=>{if(!busy&&LeavePlan())OpenEditor(false);};
  B("editMap").Click+=async(o,e)=>{if(!busy&&did!=null){editDevice=did;OpenEditor(false);if(lan&&File.Exists(MapVault()))await ReadFloor();}};
  B("editBack").Click+=(o,e)=>{if(LeavePlan()){Show("editor",false);Show("dashboard",true);}};
  B("readFloor").Click+=async(o,e)=>{if(did==editDevice)await ReadFloor();else NoteEdit("Quay lại và chọn đúng thiết bị.");};
  B("sendEdit").Click+=async(o,e)=>await CommitFloor();
  for(int i=0;i<5;i++){int j=i;B("mode"+i).Click+=(o,e)=>{mode=j;chosen=0;DrawPlan();};}
  B("undoEdit").Click+=(o,e)=>{if(edits.Count>0)edits.RemoveAt(edits.Count-1);Replay();};
  B("resetEdit").Click+=(o,e)=>{edits.Clear();Replay();};
  B("renameRoom").Click+=(o,e)=>AddEdit(new Change{Tool=2,A=chosen,Name=C<TextBox>("newName").Text.Trim()});
  Point start=new Point();
  Func<Point,int,int> coord=(p,axis)=>Math.Max(0,Math.Min(axis==0?plan.W:plan.H,(int)((axis==0?p.X:p.Y)/zoom)));
  Func<Point,Change> drag=p=>new Change{Tool=mode,A=chosen,X=coord(start,0),Y=coord(start,1),U=coord(p,0),V=coord(p,1)};
  int count=0;
  paper.MouseLeftButtonDown+=(o,e)=>{
   start=e.GetPosition(paper);int id=plan.At(coord(start,0),coord(start,1));
   var obj=e.OriginalSource as FrameworkElement;
   while(obj!=null&&obj!=paper){if(obj.Tag is int){id=(int)obj.Tag;break;}obj=obj.Parent as FrameworkElement;}
   if(mode>=3||mode==1&&chosen!=0){count=paper.Children.Count;paper.CaptureMouse();return;}
   if(id==0){chosen=0;DrawPlan();return;}
   if(mode==0&&chosen!=0&&chosen!=id){AddEdit(new Change{Tool=0,A=chosen,B=id});return;}
   chosen=chosen==id?0:id;DrawPlan();
   if(mode==2&&chosen>0){C<TextBox>("newName").Focus();C<TextBox>("newName").SelectAll();}
  };
  paper.MouseMove+=(o,e)=>{
   if(!paper.IsMouseCaptured)return;
   if(paper.Children.Count>count)paper.Children.RemoveAt(count);
   var l=plan.Line(drag(e.GetPosition(paper)));
   Shape(mode==4?new[]{l[0],l[1],l[2],l[1],l[2],l[3],l[0],l[3]}:l,false,mode==1);
  };
  paper.LostMouseCapture+=(o,e)=>DrawPlan();
  paper.MouseLeftButtonUp+=(o,e)=>{
   if(!paper.IsMouseCaptured)return;
   var c=drag(e.GetPosition(paper));paper.ReleaseMouseCapture();
   if(mode==1&&c.X==c.U&&c.Y==c.V){chosen=0;DrawPlan();return;}
   AddEdit(c);
  };
  if(test)EditorTest();
 }
 void EditorTest(){
  var fixture=new byte[27+16*16];
  fixture[0]=9;fixture[4]=73;fixture[17]=50;fixture[19]=fixture[21]=16;
  for(int i=27;i<fixture.Length;i++)fixture[i]=(byte)((i-27)%16<8?1:2);
  var metadata=new{ris=2,saveMapId=7,seg_inf=new Map{{"1",new{nei_id=new[]{2}}},{"2",new{nei_id=new[]{1}}}},vw=new{line=new[]{new[]{10,20,30,40}},rect=new[]{new[]{20,30,50,90}},mop=new[]{new[]{30,40,60,70}}}};
  var bytes=fixture.Concat(Encoding.UTF8.GetBytes(js.Serialize(metadata))).ToArray();
  var f=ParseFloor(bytes);original=f;
  if(!SameFloor(ParseFloor(bytes))||f.Names.Count!=2||f.Id!=7||f.Current!=9||f.Limits==null)throw new Exception("Fixture");
  var zone=new Change{Tool=4,X=2,Y=4,U=9,V=10};
  var z=f.Copy();z.Apply(zone);
  if(js.Serialize(z.Command(zone))!="{\"vw\":{\"line\":[[10,20,30,40]],\"rect\":[[20,30,50,90],[100,300,450,600]],\"mop\":[[30,40,60,70]]}}")throw new Exception("Zone conversion");
  var cut=new Change{Tool=1,A=1,X=0,Y=8,U=9,V=8};
  f.Copy().Apply(cut);
  if(!js.Serialize(f.Command(cut)).Contains("[0,400,450,400,1]"))throw new Exception("Split");
  var merge=new Change{Tool=0,A=1,B=2};f.Copy().Apply(merge);
  if(!js.Serialize(f.Command(merge)).Contains("[1,2]"))throw new Exception("Merge");
  if(!js.Serialize(f.Command(new Change{Tool=2,A=2,Name="Bếp"})).Contains(Convert.ToBase64String(Encoding.UTF8.GetBytes("Bếp"))))throw new Exception("Name");
  bytes[27]=2;if(SameFloor(ParseFloor(bytes)))throw new Exception("Changed map");
  OpenEditor(true);
  AddEdit(new Change{Tool=2,A=3,Name="Nhà bếp"});
  AddEdit(new Change{Tool=1,A=3,X=60,Y=70,U=60,V=140});
  AddEdit(new Change{Tool=0,A=3,B=5});
  AddEdit(new Change{Tool=3,X=104,Y=94,U=129,V=94});
  AddEdit(new Change{Tool=4,X=120,Y=147,U=149,V=176});
  if(edits.Count!=5||plan.Names.Count!=4||plan.Names[3]!="Nhà bếp"||plan.Lines.Count!=1||plan.Rects.Count!=1)throw new Exception("Editor tools");
  B("undoEdit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if(plan.Rects.Count!=0||plan.Lines.Count!=1)throw new Exception("Undo");
  B("resetEdit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  B("editBack").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
}
