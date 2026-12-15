
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Reflection;
[assembly: AssemblyTitle("مشغل المحاضرات")]
[assembly: AssemblyProduct("Lecture Player")]
[assembly: AssemblyCompany("HAMZA SAYHA")]
[assembly: AssemblyDescription("POWERED BY HAMZA SAYHA")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

partial class Midad {
 bool light;
 string AppName { get { return T("مشغل المحاضرات","Lecture Player"); } }
 string ThemeFile(){return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(LanguageFile()),"theme.txt");}
 void InitPalette(){
  try{light=File.ReadAllText(ThemeFile()).Trim()=="light";}catch{}
  Btn("ThemeButton").Click+=(s,e)=>{
   light=!light;ApplyPalette();IndexVisibility();
   try{Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ThemeFile()));File.WriteAllText(ThemeFile(),light?"light":"dark");}catch{}
  };
  ApplyPalette();
 }
 void Paint(string name,string dark,string day){
  var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(light?day:dark));
  b.Freeze();win.Resources[name]=b;
 }
 void ApplyPalette(){
  Paint("Page","#081D2B","#EFF5F8");
  Paint("Ink","#F1F8FC","#073750");
  Paint("Sub","#B0CAD7","#416278");
  Paint("Button","#15374B","#DBEAF1");
  Paint("PanelFill","#0D293A","#FFFFFF");
  Paint("Card","#123346","#F0F6FA");
  Paint("Hover","#20485F","#E1F1F7");
  Paint("Selected","#164E66","#D2ECF6");
  Paint("Accent","#4FC8EC","#00618A");
  Paint("Primary","#08749C","#00668C");
  Paint("Gold","#E3C478","#886515");
  Paint("PlayFill","#E4C779","#E2C373");
  Paint("TrackFill","#345569","#B9CFDB");
  Paint("Line","#24475B","#C5D9E3");
  Paint("Stage","#051520","#FFFFFF");
  Paint("OnPrimary","#FFFFFF","#FFFFFF");
  Paint("PlayInk","#082637","#082637");
  ThemeHint();
 }
 void ThemeHint(){
  var b=Btn("ThemeButton");
  b.Content=light?"\uE708":"\uE706";
  b.ToolTip=light?T("التبديل إلى المظهر الداكن","Switch to dark mode"):T("التبديل إلى المظهر الفاتح","Switch to light mode");
  System.Windows.Automation.AutomationProperties.SetName(b,b.ToolTip.ToString());
 }
 TextBlock Ink(TextBlock element,string key){
  element.SetResourceReference(TextBlock.ForegroundProperty,key);
  return element;
 }
}

