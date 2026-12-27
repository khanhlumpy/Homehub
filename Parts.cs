using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class D9 {
 bool partsVisible,partsLoading;
 DateTime partsDue;
 static int[] EmptyParts(){return new[]{-1,-1,-1,-1,-1,-1};}
 static void MergeParts(int[] values,Map[] rows,string id){
 if(rows==null)return;
 foreach(var row in rows){
 if(row==null||Get(row,"did")!=""&&Get(row,"did")!=id)continue;
 int service,property;
 if(!int.TryParse(Get(row,"siid"),out service)||service<9||service>11||
 !int.TryParse(Get(row,"piid"),out property)||property<1||property>2)continue;
 int i=11-service;
 bool percent=property==(service==11?1:2);
 int index=2*i+(percent?0:1);
 int v=Value(row);
 if(values[index]<0&&v>=0&&v<=(percent?100:new[]{150,200,300}[i]))values[index]=v;
 }
 }
 void PaintParts(int[] a){
 for(int i=0;i<3;i++){
 int level=a[2*i],hours=a[2*i+1];
 var txt=C<TextBlock>("pct"+i);var bar=C<ProgressBar>("bar"+i);
 txt.Text=level<0?"—%":level+"%";
 txt.Foreground=bar.Foreground=(Brush)w.Resources[level<0?"Muted":level<=20?"Warn":"Accent"];
 bar.Value=Math.Max(0,level);
 C<TextBlock>("hours"+i).Text=(hours<0?"Chưa có số giờ còn lại":"Thời gian còn lại  ·  "+hours+" giờ")+(level==0||hours==0?"  ·  Kiểm tra và thay phụ kiện":"");
 }
 }
 async void RefreshParts(){
 if(!partsVisible||partsLoading||exiting||did==null)return;
 string id=did;
 partsLoading=true;B("partsRefresh").IsEnabled=false;
 var note=C<TextBlock>("partsNote");note.Text="Đang đọc tuổi thọ phụ kiện từ D9…";
 int[] a=EmptyParts();
 string source="";
 try{
 foreach(string cmd in new[]{"parts","cloudparts"}){
 if(id!=did||exiting||!partsVisible)return;
 if(cmd=="parts"&&!lan)continue;
 int missing=Array.FindAll(a,v=>v<0).Length;
 try{
 var rows=js.Deserialize<Map[]>(await Live(cmd));
 MergeParts(a,rows,id);
 }catch{}
 int remaining=Array.FindAll(a,v=>v<0).Length;
 if(remaining<missing)source=cmd=="parts"?"LAN":source==""?"Xiaomi Cloud":"LAN và Xiaomi Cloud";
 if(remaining==0)break;
 }
 if(exiting||!partsVisible||did!=id)return;
 PaintParts(a);
 note.Text=source==""?"Chưa đọc được dữ liệu phụ kiện. Hãy thử Cập nhật lại.":source+"  ·  Cập nhật lúc "+DateTime.Now.ToString("HH:mm:ss")+(Array.Exists(a,v=>v<0)?"  ·  Một số chỉ số chưa có dữ liệu.":"");
 }finally{
 partsLoading=false;partsDue=DateTime.UtcNow.AddMinutes(1);
 B("partsRefresh").IsEnabled=true;
 if(!exiting&&partsVisible&&id!=did)RefreshParts();
 }
 }
 void ToggleParts(bool show){
 partsVisible=show;Show("dashboard",!show);Show("partsPage",show);
 if(show){PaintParts(EmptyParts());B("partsBack").Focus();RefreshParts();}
 else B("parts").Focus();
 }
 void LoadProductArt(){
 var boxes=new[]{new Int32Rect(3,82,620,511),new Int32Rect(630,70,624,520),
 new Int32Rect(0,650,623,586),new Int32Rect(627,670,627,505)};
 using(var stream=typeof(D9).Assembly.GetManifestResourceStream("products.png")){
 var sheet=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
 for(int i=0;i<boxes.Length;i++){
 var art=new CroppedBitmap(sheet,boxes[i]);art.Freeze();
 C<Image>("product"+i).Source=art;
 }
 }
 }
 void InitParts(bool test){
 LoadProductArt();
 B("parts").Click+=(o,e)=>{if(did!=null&&!busy)ToggleParts(true);};
 B("partsBack").Click+=(o,e)=>ToggleParts(false);
 B("partsRefresh").Click+=(o,e)=>RefreshParts();
 w.PreviewKeyDown+=(o,e)=>{if(partsVisible&&e.Key==Key.Escape){e.Handled=true;ToggleParts(false);}};
 if(!test)return;
 int[] a=EmptyParts();
 foreach(var v in new[]{new[]{9,1,284},new[]{11,2,134},new[]{10,1,184},new[]{9,2,94},new[]{10,2,92},new[]{11,1,89}}){
 MergeParts(a,new[]{new Map{{"siid",v[0]},{"piid",v[1]},{"value",v[2]},{"code",0}}},"123");
 }
 if(string.Join(",",a)!="89,134,92,184,94,284")throw new Exception("D9 accessory order");
 ToggleParts(true);PaintParts(a);
 var page=C<Grid>("partsPage");
 page.Measure(new Size(830,670));page.Arrange(new Rect(0,0,830,670));
 if(C<TextBlock>("pct0").Text!="89%"||C<ProgressBar>("bar1").Value!=92||!C<TextBlock>("hours2").Text.Contains("284"))throw new Exception("Accessory display");
 a=EmptyParts();
 MergeParts(a,new[]{new Map{{"siid",11},{"piid",1},{"code",0},{"value",0}},new Map{{"siid",9},{"piid",2},{"code",0},{"value",101}},new Map{{"siid",10},{"piid",1},{"code",-1},{"value",0}},new Map{{"siid",9},{"piid",1},{"code",0},{"value",123},{"did","other"}}},"123");
 if(string.Join(",",a)!="0,-1,-1,-1,-1,-1")throw new Exception("Invalid parts");
 B("partsBack").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(partsVisible||C<Grid>("dashboard").Visibility!=Visibility.Visible)throw new Exception("Accessory back");
 }
}
