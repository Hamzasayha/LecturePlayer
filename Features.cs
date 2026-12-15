using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

partial class Midad {
 ListBox chat;
 bool chatOpen,closing;
 int highlight=-1;
 CancellationTokenSource exporting;
 string original,outputPath;
 string T(string ar,string en){return Lang.T(ar,en);}
 string LanguageFile(){
#if TEST
  return Path.Combine(Environment.CurrentDirectory,"Midad","language.txt");
#else
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Midad","language.txt");
#endif
 }
 void InitFeatures(){
  chat=Find<ListBox>("ChatList");
  try{Lang.English=File.ReadAllText(LanguageFile()).Trim()=="en";}catch{}
  Btn("LanguageButton").Click+=(s,e)=>{
   Lang.English=!Lang.English;Translate();
   try{Directory.CreateDirectory(Path.GetDirectoryName(LanguageFile()));File.WriteAllText(LanguageFile(),Lang.English?"en":"ar");}catch{}
  };
  Btn("ChatButton").Click+=(s,e)=>{showIndex=!chatOpen||!showIndex;chatOpen=true;IndexVisibility();};
  Btn("ExportButton").Click+=(s,e)=>{
   var m=new ContextMenu{PlacementTarget=Btn("ExportButton"),Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,FontSize=15,FlowDirection=Direction()};
   var video=new MenuItem{Header=T("فيديو المحاضرة  (MP4)","Lecture video (MP4)"),IsEnabled=rec.Frames.Count>0};
   var audio=new MenuItem{Header=T("الصوت فقط  (WAV)","Audio only (WAV)")};
   video.Click+=(sender,args)=>ChooseExport(true);audio.Click+=(sender,args)=>ChooseExport(false);
   m.Items.Add(video);m.Items.Add(audio);m.IsOpen=true;
  };
  Btn("CancelExport").Click+=(s,e)=>{if(exporting!=null)exporting.Cancel();else Visible("StatusBar",false);};
  Translate();
 }
 FlowDirection Direction(){return Lang.English?FlowDirection.LeftToRight:FlowDirection.RightToLeft;}
 void Translate(){
  Txt("Brand").Text=win.Title=AppName;ThemeHint();
  Btn("OpenFile").Content=T("فتح محاضرة","Open lecture");
  Btn("IndexButton").Content=T("الفهرس","Scenes");Btn("IndexButton").ToolTip=T("إظهار فهرس المشاهد أو إخفاؤه","Show or hide scenes");
  Btn("ChatButton").Content=T("المحادثة","Chat")+(rec!=null&&rec.Messages.Count>0?"  "+rec.Messages.Count:"");
  Btn("ChatButton").ToolTip=T("عرض المحادثة أو إخفاؤها","Show or hide chat");
  Btn("ExportButton").Content=T("تصدير","Export");Btn("LanguageButton").Content=T("English","العربية");
  Btn("Choose").Content=T("اختيار ملف من الحاسوب","Choose a file");
  Btn("Mute").ToolTip=T("كتم الصوت أو إعادته  M","Mute or unmute  M");
  Btn("Speed").ToolTip=T("سرعة التشغيل","Playback speed");
  Btn("Back").ToolTip=T("الرجوع عشر ثوانٍ","Back 10 seconds");
  Btn("Forward").ToolTip=T("التقدّم عشر ثوانٍ","Forward 10 seconds");
  Btn("Play").ToolTip=T("التشغيل أو الإيقاف المؤقت  Space","Play or pause  Space");
  Btn("Full").ToolTip=T("ملء الشاشة  F11","Full screen  F11");
  volume.ToolTip=T("مستوى الصوت","Volume")+"  "+(int)(volume.Value*100)+"%";
  if(rec==null){
   Txt("TitleText").Text=T("تسجيلات الجامعة","University recordings");
   Txt("Prompt").Text=T("اسحب ملف المحاضرة إلى هنا","Drop your lecture here");
  }else{
   Txt("Prompt").Text=T("محاضرة صوتية","Audio lecture");Txt("Hint").Text=T("لا توجد شاشة مسجّلة","No screen recording");
   for(int i=0;i<list.Items.Count;i++){
    var label=(TextBlock)((StackPanel)((StackPanel)list.Items[i]).Children[1]).Children[0];
    label.Text=T("مشهد ","Scene ")+(i+1);label.FlowDirection=Direction();
   }
  }
  IndexVisibility();
  if(exporting==null&&outputPath!=null)Finished();
 }
 void IndexVisibility(){
  bool active=showIndex&&!full&&rec!=null&&(chatOpen||list.Items.Count>0);
  Visible("Panel",active);Visible("ChatList",chatOpen);Visible("Chapters",!chatOpen);
  Visible("ChatInfo",chatOpen);
  Find<Border>("Panel").Width=chatOpen?278:220;
  var title=Txt("IndexTitle");title.FlowDirection=Direction();title.Margin=new Thickness(10,1,10,9);
  title.Text=chatOpen?T("المحادثة","Chat")+"  ·  "+chat.Items.Count:T("فهرس المشاهد","Scenes")+"  ·  "+list.Items.Count;
  var tip=Txt("ChatInfo");tip.FlowDirection=Direction();
  tip.Text=chat.Items.Count==0?T("لم يُعثر على رسائل في هذا التسجيل.","No messages were found in this recording."):T("اختر رسالة للانتقال إلى توقيتها.","Select a message to jump to its time.");
  const string selected="Selected",normal="Button";
  Btn("IndexButton").SetResourceReference(Control.BackgroundProperty,active&&!chatOpen?selected:normal);
  Btn("ChatButton").SetResourceReference(Control.BackgroundProperty,active&&chatOpen?selected:normal);
  if(active){var visible=chatOpen?chat:list;if(visible.SelectedItem!=null)visible.ScrollIntoView(visible.SelectedItem);}
 }
 void PopulateChat(){
  highlight=-1;chat.Items.Clear();
  foreach(var msg in rec.Messages){
   var row=new StackPanel{Width=211,Margin=new Thickness(1,3,1,3)};
   var header=new DockPanel();
   var stamp=new TextBlock{Text=Clock(msg.Time),FontFamily=new FontFamily("Consolas"),Foreground=new SolidColorBrush(Color.FromRgb(103,233,207)),FontSize=13,VerticalAlignment=VerticalAlignment.Center};
   Ink(stamp,"Accent");DockPanel.SetDock(stamp,Dock.Right);header.Children.Add(stamp);
   header.Children.Add(Ink(new TextBlock{Text=msg.Author,FontSize=13,Foreground=Brushes.LightSteelBlue,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,0,7,0),ToolTip=msg.Author},"Sub"));
   row.Children.Add(header);
   bool rtl=System.Text.RegularExpressions.Regex.IsMatch(msg.Text,@"[\u0590-\u08FF]");
   row.Children.Add(Ink(new TextBlock{Text=msg.Text,FontSize=15,Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0),FlowDirection=rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight},"Ink"));
   var item=new ListBoxItem{Content=row};
   int at=msg.Time;
   item.PreviewMouseLeftButtonDown+=(s,e)=>{e.Handled=true;Jump(at);};
   chat.Items.Add(item);
  }
 }
 void ChatClock(int ms){
  int low=0,high=rec.Messages.Count;
  while(low<high){int mid=(low+high)/2;if(rec.Messages[mid].Time<=ms)low=mid+1;else high=mid;}
  int index=low-1;
  if(index==highlight)return;
  highlight=index;chat.SelectedIndex=index;
  if(chatOpen&&showIndex&&chat.Items.Count>0)chat.ScrollIntoView(chat.Items[Math.Max(0,index)]);
 }
 void Finished(){
  Txt("Status").Text=T("تمّ الحفظ  ·  ","Saved  ·  ")+Path.GetFileName(outputPath);Txt("Status").ToolTip=outputPath;
  Btn("CancelExport").Content=T("إغلاق","Close");
 }
 void ChooseExport(bool video){
  if(loading||rec==null||exporting!=null)return;
  string ext=video?".mp4":".wav";
  var dialog=new SaveFileDialog{Title=T("تصدير المحاضرة","Export lecture"),DefaultExt=ext,FileName=Path.GetFileNameWithoutExtension(original)+ext,Filter=video?"MP4 (*.mp4)|*.mp4":"WAV (*.wav)|*.wav",AddExtension=true,OverwritePrompt=true};
  if(dialog.ShowDialog(win)!=true)return;
  if(!String.Equals(Path.GetExtension(dialog.FileName),ext,StringComparison.OrdinalIgnoreCase)){Error(new Exception(T("اختر اسمًا ينتهي بالامتداد ","Choose a file name ending in ")+ext));return;}
  Export(dialog.FileName,video);
 }
 async void Export(string target,bool video){
  exporting=new CancellationTokenSource();var token=exporting.Token;var recording=rec;
  outputPath=null;
  var bar=Find<ProgressBar>("Progress");bar.Value=0;
  Visible("StatusBar",true);Btn("CancelExport").Content=T("إلغاء","Cancel");
  Btn("ExportButton").IsEnabled=Btn("OpenFile").IsEnabled=Btn("Choose").IsEnabled=Btn("LanguageButton").IsEnabled=false;
  string label=T("جارٍ التصدير","Exporting")+(video?" MP4":" WAV");
  Txt("Status").Text=label;Txt("Status").ToolTip=target;
  try{
   await Task.Run(()=>Exporter.Write(recording,target,video,token,pct=>{
    win.Dispatcher.InvokeAsync(()=>{if(exporting!=null){bar.Value=pct;Txt("Status").Text=label+"  "+pct+"%";}});
   }));
   outputPath=target;bar.Value=100;Finished();
  }catch(OperationCanceledException){Visible("StatusBar",false);}
  catch(Exception e){Visible("StatusBar",false);if(!closing)Error(e);}
  finally{
   exporting.Dispose();exporting=null;
   Btn("ExportButton").IsEnabled=Btn("OpenFile").IsEnabled=Btn("Choose").IsEnabled=Btn("LanguageButton").IsEnabled=true;
   if(closing)win.Close();
  }
 }
}
