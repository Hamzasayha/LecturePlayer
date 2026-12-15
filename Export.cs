using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Globalization;
using System.Threading.Tasks;

static class Lang {
 public static bool English;
 public static string T(string ar,string en){return English?en:ar;}
}

static class Exporter {
 static string FFmpeg(){
  var local=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe");
  if(File.Exists(local))return local;
  string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
  if(File.Exists(link))return link;
  foreach(var folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
   string root=folder.Trim().Trim('"');
   if(!Path.IsPathRooted(root))continue;
   string exe=Path.Combine(root,"ffmpeg.exe");
   if(File.Exists(exe))return exe;
  }
  throw new FileNotFoundException(Lang.T("يتطلّب تصدير MP4 برنامج FFmpeg. ضَع ملف ffmpeg.exe بجوار المشغّل.","MP4 export requires FFmpeg. Place ffmpeg.exe next to the player."));
 }
 static void Wav(Recording r,string file,CancellationToken ct,Action<int> progress){
  using(var writer=new BinaryWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write))){
   int n=r.Sound.Length*2;
   writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+n);writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
   writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(8000);writer.Write(16000);
   writer.Write((short)2);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(n);
   byte[] block=new byte[262144];
   for(int i=0;i<n;i+=block.Length){
    ct.ThrowIfCancellationRequested();
    int length=Math.Min(block.Length,n-i);
    Buffer.BlockCopy(r.Sound,i,block,0,length);writer.Write(block,0,length);
    if(progress!=null)progress((int)((long)i*98/n));
   }
  }
 }
 static void Mp4(Recording r,string file,CancellationToken ct,Action<int> progress){
  string exe=FFmpeg();
  if(r.Frames.Count==0)throw new InvalidOperationException(Lang.T("لا توجد شاشة مسجّلة. اختر تصدير الصوت.","No screen was recorded. Choose audio export."));
  string tmp=Path.Combine(Path.GetTempPath(),"Midad-"+Guid.NewGuid().ToString("N")+".wav");
  try{
   Wav(r,tmp,ct,null);
   string args="-hide_banner -loglevel error -nostdin -n -f rawvideo -pix_fmt bgr24 -s "+r.W+"x"+r.H+" -framerate 5 -i pipe:0 -i \""+tmp+
   "\" -map 0:v:0 -map 1:a:0 -vf pad=ceil(iw/2)*2:ceil(ih/2)*2 -c:v libx264 -threads 4 -preset veryfast -crf 17 -g 50 -pix_fmt yuv420p -c:a aac -ar 24000 -b:a 64k -t "+(r.Duration/1000.0).ToString("F3",CultureInfo.InvariantCulture)+" -movflags +faststart -f mp4 \""+file+"\"";
   using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true})){
    using(ct.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}})){
     var errors=p.StandardError.ReadToEndAsync();
     try{
      int next=0,last=-1;var pixels=new byte[r.W*r.H*3];
      using(var stream=p.StandardInput.BaseStream){
       for(int t=0;t<r.Duration;t+=200){
        ct.ThrowIfCancellationRequested();
        while(next<r.Frames.Count&&r.Frames[next].Time<=Math.Max(t,r.Frames[0].Time)){
         var f=r.Frames[next++];
         for(int y=0;y<f.H;y++)Buffer.BlockCopy(f.Pixels,y*f.W*3,pixels,((f.Y+y)*r.W+f.X)*3,f.W*3);
        }
        stream.Write(pixels,0,pixels.Length);
        int percent=(int)((long)t*99/r.Duration);
        if(percent!=last){progress(percent);last=percent;}
       }
      }
      p.WaitForExit();ct.ThrowIfCancellationRequested();
      if(p.ExitCode!=0)throw new IOException(errors.Result);
     }catch{
      if(!p.HasExited){try{p.Kill();}catch{}}
      p.WaitForExit();ct.ThrowIfCancellationRequested();
      if(errors.Result.Length>0)throw new IOException(Lang.T("تعذّر إنشاء الفيديو.","Could not create the video.")+"\n"+errors.Result);
      throw;
     }
    }
   }
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static void Write(Recording r,string path,bool video,CancellationToken ct,Action<int> progress){
  string temp=Path.Combine(Path.GetDirectoryName(path),".midad-"+Guid.NewGuid().ToString("N")+(video?".mp4":".wav"));
  try{
   if(video)Mp4(r,temp,ct,progress);else Wav(r,temp,ct,progress);
   ct.ThrowIfCancellationRequested();
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
   progress(100);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
