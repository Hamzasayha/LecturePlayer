using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;

class AudioDecoder {
 [DllImport("msacm32.dll")] static extern int acmStreamOpen(out IntPtr h,IntPtr d,byte[] src,byte[] dst,IntPtr filter,IntPtr callback,IntPtr user,int flags);
 [DllImport("msacm32.dll")] static extern int acmStreamPrepareHeader(IntPtr h,IntPtr header,int flags);
 [DllImport("msacm32.dll")] static extern int acmStreamConvert(IntPtr h,IntPtr header,int flags);
 [DllImport("msacm32.dll")] static extern int acmStreamUnprepareHeader(IntPtr h,IntPtr header,int flags);
 [DllImport("msacm32.dll")] static extern int acmStreamClose(IntPtr h,int flags);
 static byte[] Format(bool pcm){
  var m=new MemoryStream();var w=new BinaryWriter(m);
  w.Write((short)(pcm?1:34));w.Write((short)1);w.Write(8000);w.Write(pcm?16000:1067);
  w.Write((short)(pcm?2:32));w.Write((short)(pcm?16:1));w.Write((short)(pcm?0:32));
  if(!pcm){w.Write((short)1);w.Write((short)240);w.Write(new byte[28]);}return m.ToArray();
 }
 static byte[] Acm(byte[] data){
  IntPtr h;int r=acmStreamOpen(out h,IntPtr.Zero,Format(false),Format(true),IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,4);
  if(r!=0)throw new Exception("ACM "+r);
  byte[] result=new byte[data.Length*15];
  var src=GCHandle.Alloc(data,GCHandleType.Pinned);var dst=GCHandle.Alloc(result,GCHandleType.Pinned);
  int[] header=new int[21];header[0]=84;
  var pin=GCHandle.Alloc(header,GCHandleType.Pinned);var ptr=pin.AddrOfPinnedObject();
  try{
   for(int offset=0;offset<data.Length;){
    int n=Math.Min(32768,data.Length-offset);
    header[3]=src.AddrOfPinnedObject().ToInt32()+offset;header[4]=n;header[5]=0;
    header[7]=dst.AddrOfPinnedObject().ToInt32()+offset*15;header[8]=n*15;header[9]=0;
    if(acmStreamPrepareHeader(h,ptr,0)!=0)throw new Exception("ACM prepare");
    int flags=4|(offset==0?16:0)|(offset+n==data.Length?32:0);
    r=acmStreamConvert(h,ptr,flags);
    acmStreamUnprepareHeader(h,ptr,0);
    if(r!=0||header[9]!=n*15)throw new Exception("ACM convert "+r+" "+header[9]);
    offset+=n;
   }
   return result;
  }finally{pin.Free();dst.Free();src.Free();acmStreamClose(h,0);}
 }
 public static string Engine="";
 public static byte[] Decode(byte[] data){
  try{var pcm=Acm(data);Engine="ACM";return pcm;}catch(Exception ex){Engine="FFmpeg ("+ex.Message+")";}
  var exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe");
  if(!File.Exists(exe))foreach(string path in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
   if(string.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path))continue;
   exe=Path.Combine(path,"ffmpeg.exe");if(File.Exists(exe))break;
  }
  if(!File.Exists(exe))throw new Exception(Lang.T("تعذّر فك صوت TrueSpeech. ثبّت FFmpeg أو ضع ffmpeg.exe بجوار المشغّل.","Unable to decode TrueSpeech. Install FFmpeg or place ffmpeg.exe next to the player."));
  string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".wav");
  try{
   using(var w=new BinaryWriter(File.Create(tmp))){
    w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(data.Length+82);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(50);w.Write(Format(false));
    w.Write(Encoding.ASCII.GetBytes("fact"));w.Write(4);w.Write(data.Length/32*240);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(data.Length);w.Write(data);
   }
   var info=new ProcessStartInfo(exe,"-nostdin -v error -f wav -i \""+tmp+"\" -ac 1 -ar 8000 -f s16le pipe:1"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
   using(var proc=Process.Start(info)){
    byte[] pcm=new byte[data.Length*15];int done=0,n;
    var stream=proc.StandardOutput.BaseStream;
    while(done<pcm.Length&&(n=stream.Read(pcm,done,pcm.Length-done))>0)done+=n;
    if(done!=pcm.Length||!proc.WaitForExit(10000)||proc.ExitCode!=0)throw new Exception(Lang.T("تعذّر فك الصوت.","Could not decode the audio."));
    return pcm;
   }
  }finally{File.Delete(tmp);}
 }
}
class Recording {
 public class Message {public int Time; public string Author,Text;}
 public List<Message> Messages=new List<Message>();
 void Chat(byte[] d,int time){
  // Linktivity chat fields use a repeating mask followed by null-delimited UTF-8.
  const string mask="tmgbxdjfqavnrhewczksypluio";
  for(int i=6;i<d.Length;i++)d[i]^=(byte)mask[(i-6)%mask.Length];
  if(d.Length<17||d[6]!=3)return;
  try{
   var parts=new UTF8Encoding(false,true).GetString(d,13,d.Length-13).Split('\0');
   if(parts.Length<4||String.IsNullOrWhiteSpace(parts[3]))return;
   Messages.Add(new Message{Time=time,Author=parts[1].Trim(),Text=parts[3].Trim()});
  }catch(DecoderFallbackException){}
 }
 public class Change { public int Time,X,Y,W,H;public byte[] Pixels; }
 public List<Change> Frames=new List<Change>();
 public List<int> Marks=new List<int>{0};
 public int W,H,Duration,Packets,Tracks;
 public short[] Sound;
 class Channel {public MemoryStream Data=new MemoryStream();public List<int> Times=new List<int>();public int End;}
 static int I(byte[] d,int i){return BitConverter.ToInt32(d,i);}
 static int U(byte[] d,int i){return BitConverter.ToUInt16(d,i);}
 static void Check(bool test){if(!test)throw new InvalidDataException(Lang.T("التسجيل ناقص أو تنسيقه غير مدعوم. اختَر ملف Linktivity بامتداد ‎.lrec","Incomplete or unsupported recording. Choose a Linktivity .lrec file."));}
 byte[] palette=new byte[1024];int depth;
 void Visual(int time,byte[] d,int start,int end){
  int area=0;
  while(start<end){
   int type=d[start++];
   if(type==11){
    Check(end-start>=32);int w=I(d,start),h=I(d,start+4);depth=d[start+16];
    Check(w>0&&w<=4096&&h>0&&h<=4096&&(depth==8||depth==16||depth==24||depth==32));
    Check(W==0||(W==w&&H==h));W=w;H=h;start+=32;
   }else if(type==2){Check(end-start>=1024);Buffer.BlockCopy(d,start,palette,0,1024);start+=1024;}
   else if(type==0){
    Check(end-start>=20);
    int x=I(d,start),y=I(d,start+4),w=I(d,start+8),h=I(d,start+12),size=I(d,start+16);start+=20;
    Check(x>=0&&y>=0&&w>0&&h>0&&w<=W&&h<=H&&x<=W-w&&y<=H-h&&size<=end-start&&size==w*h*(depth/8));
    byte[] pix=new byte[w*h*3];
    for(int j=0,k=start;j<pix.Length;j+=3,k+=depth/8){
     if(depth==8){int c=d[k]*4;pix[j]=palette[c];pix[j+1]=palette[c+1];pix[j+2]=palette[c+2];}
     else if(depth==16){int c=U(d,k);pix[j]=(byte)((c&31)*255/31);pix[j+1]=(byte)(((c>>5)&31)*255/31);pix[j+2]=(byte)(((c>>10)&31)*255/31);}
     else{pix[j]=d[k];pix[j+1]=d[k+1];pix[j+2]=d[k+2];}
    }
    Frames.Add(new Change{Time=time,X=x,Y=y,W=w,H=h,Pixels=pix});area+=w*h;start+=size;
   }else break;
  }
  if(area>W*H*.26&&time-Marks[Marks.Count-1]>5500)Marks.Add(time);
 }
 public Recording(string path){
  var voices=new Dictionary<string,Channel>();
  using(var reader=new BinaryReader(File.OpenRead(path))){
   var stream=reader.BaseStream;
   while(stream.Position<stream.Length){
    Check(stream.Length-stream.Position>=13);
    long tick=reader.ReadInt64();Check(tick>=0&&tick<=18000000&&reader.ReadUInt16()==1040);
    int time=(int)tick;int len=reader.ReadUInt16()+(reader.ReadByte()<<16);Check(len>=11&&len<=stream.Length-stream.Position);
    byte[] d=reader.ReadBytes(len);Duration=Math.Max(Duration,time);
    if(d[0]==1&&d[2]==240)Chat(d,time);
    else if(d[0]==3){
     if(d[2]==140)Visual(time,d,11,len);
     else if(d[2]==142){
      int n=(d[8]|(d[9]<<8)|(d[10]<<16));Check(n>0&&len>13);
      var tmp=new byte[n];
      using(var ds=new DeflateStream(new MemoryStream(d,13,len-13),CompressionMode.Decompress)){
       for(int pos=0;pos<n;){int got=ds.Read(tmp,pos,n-pos);Check(got>0);pos+=got;}
      }
      Visual(time,tmp,0,n);
     }
    }else if(d[0]==2&&len>=287){
     int addr=U(d,13),body=11+addr;
     if(body+277!=len||d[body]!=16||d[body+1]!=4||d[body+4]!=0||d[body+5]!=2)continue;
     string id=Encoding.ASCII.GetString(d,15,addr-4);Channel v;
     if(!voices.TryGetValue(id,out v))voices.Add(id,v=new Channel());
     if(Math.Abs(time-v.End)>135&&time>v.End)v.End=time;
     v.Times.Add(v.End);v.End+=240;Duration=Math.Max(Duration,v.End);
     v.Data.Write(d,len-256,256);Packets++;
    }
   }
  }
  Check(Packets>0&&Duration<=18030000);
  Tracks=voices.Count;Sound=new short[Duration*8];
  foreach(var v in voices.Values){
   var pcm=AudioDecoder.Decode(v.Data.ToArray());int k=0;
   foreach(int t in v.Times){
    for(int j=t*8;j<t*8+1920;j++,k+=2){
     int val=Sound[j]+(short)(pcm[k]|pcm[k+1]<<8);
     Sound[j]=(short)Math.Max(-32768,Math.Min(32767,val));
    }
   }
  }
 }
}




