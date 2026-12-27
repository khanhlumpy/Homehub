using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
partial class D9 {
 string themeFile;
 void ApplyTheme(bool light){
 string[] keys="Base Stats Panel Card Control Ink MapGround Field Track Accent Warn Link Edge Muted Primary OnPrimary Selected".Split(' ');
 string[] colors=(light?
 "F0F5F8 FFFFFF FFFFFF FFFFFF DFE9EF 142C3B E4EDF3 EDF3F7 DAE5EB 006F63 964708 185E96 8299A8 425E70 00796D FFFFFF 006F64":
 "10171E 192630 1B2935 1C2934 253441 EFF6FA 000000 0D151C 405262 87E6CF FFD396 94C5EF 587382 B5C9D6 87E6CF 112B2D 187466").Split(' ');
 for(int i=0;i<keys.Length;i++){
 var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+colors[i]));
 brush.Freeze();w.Resources[keys[i]]=brush;
 }
 MarkTheme(B("lightMode"),light);MarkTheme(B("darkMode"),!light);
 }
 void MarkTheme(Button button,bool active){
 button.SetResourceReference(Button.BackgroundProperty,active?"Primary":"Control");
 button.SetResourceReference(Button.ForegroundProperty,active?"OnPrimary":"Muted");
 System.Windows.Automation.AutomationProperties.SetItemStatus(button,active?"Đang chọn":"");
 }
 void ChooseTheme(bool light){
 ApplyTheme(light);
 if(themeFile==null)return;
 try{File.WriteAllText(themeFile,light?"light":"dark");}
 catch{Say("Không lưu được giao diện cho lần mở sau.");}
 }
 void InitTheme(bool test){
 bool light=false;
 if(!test){
 themeFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CleanHub D9","theme.txt");
 try{light=File.Exists(themeFile)&&File.ReadAllText(themeFile).Trim()=="light";}catch{}
 }
 B("lightMode").Click+=(o,e)=>ChooseTheme(true);
 B("darkMode").Click+=(o,e)=>ChooseTheme(false);
 ApplyTheme(light);
 if(test){
 foreach(string mode in new[]{"lightMode","darkMode"}){
 B(mode).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(((SolidColorBrush)w.Background).Color.R!=(mode=="lightMode"?240:16)||B(mode).Background!=w.Resources["Primary"])throw new Exception("Theme switch");
 }
 }
 }
}
