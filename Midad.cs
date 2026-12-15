using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using Microsoft.Win32;

partial class Midad {
 public Window win;
 Recording rec; Playback player;
 Slider seek,volume;ListBox list;Image image;
 bool loading,updating,drag,wasPlaying,full,showIndex=true,muted;
 WindowState oldState;
 string savePath;int current=-1,frame,scene=-1;
 WriteableBitmap bitmap;byte[] screen;
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(35)};
 T Find<T>(string id) where T:class{return win.FindName(id) as T;}
 Button Btn(string id){return Find<Button>(id);}
 TextBlock Txt(string id){return Find<TextBlock>(id);}
 void Visible(string id,bool value){Find<FrameworkElement>(id).Visibility=value?Visibility.Visible:Visibility.Collapsed;}
 string Clock(int ms){return TimeSpan.FromMilliseconds(ms).ToString(ms<3600000?@"mm\:ss":@"h\:mm\:ss");}
 void Error(Exception e){MessageBox.Show(win,e.GetBaseException().Message,T("مشغل المحاضرات","Lecture Player"),MessageBoxButton.OK,MessageBoxImage.Information,MessageBoxResult.OK,Lang.English?MessageBoxOptions.None:MessageBoxOptions.RtlReading|MessageBoxOptions.RightAlign);}
 public Midad(){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Player.xaml"))win=(Window)XamlReader.Load(s);
  seek=Find<Slider>("SeekBar");volume=Find<Slider>("Volume");image=Find<Image>("Slide");list=Find<ListBox>("Chapters");
  Btn("IndexButton").IsEnabled=false;
  Btn("OpenFile").Click+=(s,e)=>Choose();Btn("Choose").Click+=(s,e)=>Choose();
  InitFeatures();InitPalette();
  Btn("IndexButton").Click+=(s,e)=>{showIndex=chatOpen||!showIndex;chatOpen=false;IndexVisibility();};
  Btn("Play").Click+=(s,e)=>Toggle();
  Btn("Full").Click+=(s,e)=>Fullscreen();
  image.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)Fullscreen();};
  Btn("Forward").Click+=(s,e)=>Jump(player.Now+10000);
  Btn("Back").Click+=(s,e)=>Jump(player.Now-10000);
  Btn("Mute").Click+=(s,e)=>{muted=!muted;Volume();};
  volume.ValueChanged+=(s,e)=>{muted=false;Volume();};
  list.SelectionChanged+=(s,e)=>{if(!updating&&list.SelectedIndex>=0)Jump(rec.Marks[list.SelectedIndex]);};
  seek.PreviewMouseLeftButtonDown+=(s,e)=>{if(player==null)return;drag=true;wasPlaying=player.Playing;player.Stop();};
  seek.ValueChanged+=(s,e)=>{if(!updating&&drag){Render((int)seek.Value);Txt("Elapsed").Text=Clock((int)seek.Value);}};
  win.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,new MouseButtonEventHandler((s,e)=>EndDrag()),true);
  win.Deactivated+=(s,e)=>EndDrag();
  win.PreviewKeyDown+=KeyDown;
  win.DragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
  win.Drop+=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&files.Length>0)Open(files[0]);};
  Btn("Speed").Click+=(s,e)=>{
   var menu=new ContextMenu{PlacementTarget=Btn("Speed"),Placement=System.Windows.Controls.Primitives.PlacementMode.Top,FontSize=16};
   foreach(double speed in new double[]{0.75,1,1.25,1.5,1.75,2}){
    var item=new MenuItem{Header=speed.ToString("0.##",CultureInfo.InvariantCulture)+"×",IsChecked=player.Speed==speed};
    item.Click+=(sender,args)=>SetSpeed(speed);menu.Items.Add(item);
   }menu.IsOpen=true;
  };
  timer.Tick+=(s,e)=>Tick();
  win.Closing+=(s,e)=>{
   if(exporting!=null){e.Cancel=true;
    if(!closing&&MessageBox.Show(win,T("هل تريد إلغاء التصدير وإغلاق المشغّل؟","Cancel the export and close the player?"),AppName,MessageBoxButton.YesNo)==MessageBoxResult.Yes){closing=true;exporting.Cancel();}
    return;
   }
   timer.Stop();Save();if(player!=null)player.Dispose();
  };
 }
 void Volume(){
  if(player!=null)player.Volume=muted?0:volume.Value;
  Btn("Mute").Content=muted||volume.Value==0?"\uE74F":"\uE767";
  volume.ToolTip=(int)(volume.Value*100)+"%";
 }
 void EndDrag(){if(!drag)return;drag=false;Jump((int)seek.Value);if(wasPlaying&&player.Now<rec.Duration)Toggle();}
 void SetSpeed(double speed){
  bool play=player.Playing;player.Stop();player.Speed=speed;
  Btn("Speed").Content=speed.ToString("0.##",CultureInfo.InvariantCulture)+"×";if(play)Toggle();
 }
 void KeyDown(object sender,KeyEventArgs e){
  if(e.Key==Key.O&&(Keyboard.Modifiers&ModifierKeys.Control)!=0){Choose();e.Handled=true;return;}
  if(player==null||drag||loading)return;
  switch(e.Key){
   case Key.Space:if(!e.IsRepeat)Toggle();break;
   case Key.Left:Jump(player.Now-10000);break;
   case Key.Right:Jump(player.Now+10000);break;
   case Key.Up:volume.Value+=.1;break;
   case Key.Down:volume.Value-=.1;break;
   case Key.Home:Jump(0);break;
   case Key.M:muted=!muted;Volume();break;
   case Key.Escape:if(full)Fullscreen();break;
   case Key.F11:case Key.F:Fullscreen();break;
   default:return;
  }e.Handled=true;
 }
 void Fullscreen(){
  if(!full){oldState=win.WindowState;win.WindowState=WindowState.Normal;win.WindowStyle=WindowStyle.None;win.ResizeMode=ResizeMode.NoResize;win.WindowState=WindowState.Maximized;}
  else{win.WindowState=WindowState.Normal;win.WindowStyle=WindowStyle.SingleBorderWindow;win.ResizeMode=ResizeMode.CanResize;win.WindowState=oldState;}
  full=!full;Visible("Header",!full);Visible("Credit",!full);IndexVisibility();
  Btn("Full").Content=full?"\uE73F":"\uE740";
 }
 void Choose(){
  if(loading||exporting!=null)return;
  var dialog=new OpenFileDialog{Title=T("اختيار محاضرة","Open lecture"),Filter="Linktivity (*.lrec)|*.lrec"};
  if(dialog.ShowDialog(win)==true)Open(dialog.FileName);
 }
 void Save(){
  try{if(player!=null&&savePath!=null){int at=player.Now;Directory.CreateDirectory(Path.GetDirectoryName(savePath));File.WriteAllText(savePath,(rec.Duration-at<3000?0:at).ToString());}}catch{}
 }
 void LoadRecording(Recording value,string path,int at){
  rec=value;player=new Playback(rec.Sound);Volume();
  savePath=null;
  if(at<0){
   at=0;
   try{
    string key=Path.GetFullPath(path)+"|"+new FileInfo(path).Length;
    string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if TEST
    root=Environment.CurrentDirectory;
#endif
    using(var sha=SHA256.Create())savePath=Path.Combine(root,"Midad",BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key)))+".pos");
    if(File.Exists(savePath))int.TryParse(File.ReadAllText(savePath),out at);
   }catch{}
  }
  updating=true;list.Items.Clear();seek.Maximum=rec.Duration;seek.Value=0;scene=-1;frame=0;current=-1;
  image.Source=null;bitmap=null;
  if(rec.Frames.Count>0){
   bitmap=new WriteableBitmap(rec.W,rec.H,96,96,PixelFormats.Bgr24,null);screen=new byte[rec.W*rec.H*3];
   for(int i=0;i<rec.Marks.Count;i++){
    int t=rec.Marks[i];Render(t+450);
    var thumb=new TransformedBitmap(bitmap,new ScaleTransform(87.0/rec.W,87.0/rec.W));
    var snap=BitmapFrame.Create(new WriteableBitmap(thumb));snap.Freeze();
    var row=new StackPanel{Orientation=Orientation.Horizontal};
    row.Children.Add(new Image{Source=snap,Width=87,Height=53,Stretch=Stretch.Uniform});
    var detail=new StackPanel{Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center};
    detail.Children.Add(Ink(new TextBlock{Text="مشهد "+(i+1),FontSize=13,Foreground=Brushes.White,TextAlignment=TextAlignment.Right,FlowDirection=FlowDirection.RightToLeft},"Ink"));
    detail.Children.Add(Ink(new TextBlock{Text=Clock(t),FontSize=13,FontFamily=new FontFamily("Consolas"),Foreground=Brushes.LightSteelBlue,Margin=new Thickness(0,4,0,0)},"Sub"));
    row.Children.Add(detail);list.Items.Add(row);
   }
   image.Source=bitmap;
  }
  Txt("TitleText").Text=Path.GetFileNameWithoutExtension(path);
  Txt("TitleText").ToolTip=Path.GetFileName(path);
  Txt("IndexTitle").Text="فهرس المشاهد  ·  "+list.Items.Count;
  Txt("Total").Text=Clock(rec.Duration);
  Visible("Welcome",bitmap==null);Visible("Choose",true);Txt("Prompt").Text="محاضرة صوتية";Txt("Hint").Text="لا توجد شاشة مسجّلة";
  IndexVisibility();Btn("IndexButton").IsEnabled=bitmap!=null;Btn("Speed").Content="1×";
  Find<StackPanel>("Controls").IsEnabled=true;
  original=path;PopulateChat();Translate();
  Btn("ChatButton").IsEnabled=Btn("ExportButton").IsEnabled=true;
  updating=false;Jump(at);
 }
 async void Open(string path){
  if(loading||exporting!=null)return;
  Visible("StatusBar",false);outputPath=null;
  Btn("ExportButton").IsEnabled=Btn("LanguageButton").IsEnabled=Btn("ChatButton").IsEnabled=chat.IsEnabled=false;
  loading=true;timer.Stop();Save();bool resume=player!=null&&player.Playing;if(player!=null)player.Stop();
  string oldTitle=Txt("TitleText").Text;Txt("TitleText").Text=T("جارٍ تجهيز المحاضرة…","Loading lecture…");
  Btn("OpenFile").IsEnabled=Btn("Choose").IsEnabled=Find<StackPanel>("Controls").IsEnabled=list.IsEnabled=false;
  try{
   var result=await Task.Run(()=>new Recording(path));
   if(!win.IsVisible)return;
   LoadRecording(result,path,-1);Toggle();
  }catch(Exception e){Txt("TitleText").Text=oldTitle;Error(e);if(resume)Toggle();}
  finally{
   loading=false;Btn("OpenFile").IsEnabled=Btn("Choose").IsEnabled=list.IsEnabled=true;
   Btn("LanguageButton").IsEnabled=chat.IsEnabled=true;
   Btn("ExportButton").IsEnabled=Btn("ChatButton").IsEnabled=Find<StackPanel>("Controls").IsEnabled=player!=null;if(player!=null)timer.Start();
  }
 }
 void Render(int t){
  if(bitmap==null)return;
  t=Math.Max(t,rec.Frames[0].Time);
  bool changed=false;
  if(current>t){frame=0;Array.Clear(screen,0,screen.Length);changed=true;}
  while(frame<rec.Frames.Count&&rec.Frames[frame].Time<=t){
   var f=rec.Frames[frame++];
   for(int y=0;y<f.H;y++)Buffer.BlockCopy(f.Pixels,y*f.W*3,screen,((f.Y+y)*rec.W+f.X)*3,f.W*3);
   changed=true;
  }
  if(changed)bitmap.WritePixels(new Int32Rect(0,0,rec.W,rec.H),screen,rec.W*3,0);
  current=t;
 }
 void Toggle(){
  if(player==null)return;
  try{if(player.Playing)player.Stop();else player.Play();}catch(Exception e){Error(e);}Tick();
 }
 void Jump(int t){
  if(player==null)return;
  try{player.Seek(t);}catch(Exception e){Error(e);}Tick();
 }
 void Tick(){
  if(player==null||drag)return;
  try{player.Pump();}catch(Exception e){player.Stop();Error(e);}
  int now=player.Now;ChatClock(now);
  updating=true;
  Render(now);seek.Value=now;Txt("Elapsed").Text=Clock(now);Btn("Play").Content=player.Playing?"\uE769":"\uE768";
  if(list.Items.Count>0){
   int i=rec.Marks.BinarySearch(now);if(i<0)i=~i-1;
   if(i!=scene){scene=i;list.SelectedIndex=i;list.ScrollIntoView(list.SelectedItem);}
  }
  updating=false;
 }
 [STAThread] static void Main(string[] args){
  try{
   var app=new Application();var ui=new Midad();
#if TEST
   ui.Test(args);return;
#else
   if(args.Length>0)ui.win.ContentRendered+=delegate{if(ui.rec==null&&!ui.loading)ui.Open(args[0]);};
   app.Run(ui.win);
#endif
  }catch(Exception e){
#if TEST
   Console.WriteLine(e);Environment.ExitCode=1;
#else
   MessageBox.Show(e.Message,Lang.T("مشغل المحاضرات","Lecture Player"));
#endif
  }
 }
#if TEST
 void Test(string[] args){
  win.ShowInTaskbar=false;win.Left=-5000;win.Top=-5000;win.WindowStartupLocation=WindowStartupLocation.Manual;win.Show();
  var r=new Recording(args[0]);LoadRecording(r,args[0],-1);Jump(1510000);Save();
  player.Dispose();LoadRecording(r,args[0],-1);
  if(player.Now!=1510000||scene!=21)throw new Exception("resume failed");
  Console.WriteLine("resume OK");
  Console.WriteLine("duration="+r.Duration+" frames="+r.Frames.Count+" chapters="+list.Items.Count+" decoder="+AudioDecoder.Engine);
  if(chat.Items.Count!=11)throw new Exception("message count");
  chatOpen=true;showIndex=true;IndexVisibility();Jump(336484);
  if(chat.SelectedIndex!=4)throw new Exception("message sync");
  Jump(0);if(chat.SelectedIndex!=-1)throw new Exception("rewind");
  Jump(183798);if(chat.SelectedIndex!=3)throw new Exception("chat seek");
  for(int view=0;view<3;view++){
   light=view!=0;ApplyPalette();Lang.English=view==1;win.Width=view==1?820:1150;chatOpen=view!=2;Translate();
   win.UpdateLayout();var canvas=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
   canvas.Render(win);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(canvas));using(var o=File.Create("ui"+view+".png"))enc.Save(o);
  }
  Console.WriteLine("chat, translation and navigation OK");
  player.Volume=0;
  foreach(double speed in new double[]{1,1.25,1.5,1.75,2,.75}){
   player.Speed=speed;player.Seek(100000);player.Play();
   for(int i=0;i<20;i++){System.Threading.Thread.Sleep(30);player.Pump();}
   player.Stop();Console.WriteLine("speed="+speed+" time="+player.Now);
   if(player.Now<100200)throw new Exception("No audio clock");
  }
  Jump(0);Jump(2908000);Jump(1510000);Console.WriteLine("scene="+scene+" frame="+frame);
  list.SelectedIndex=15;if(player.Now!=r.Marks[15])throw new Exception("chapter seek");
  Fullscreen();Fullscreen();
  player.Seek(r.Duration-250);player.Play();
  for(int i=0;i<24;i++){System.Threading.Thread.Sleep(30);Tick();}
  if(player.Playing||player.Now!=r.Duration||frame!=r.Frames.Count)throw new Exception("end");
  Console.WriteLine("chapters, fullscreen and end OK");player.Dispose();win.Close();
 }
#endif
}
