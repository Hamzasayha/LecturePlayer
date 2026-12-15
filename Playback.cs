using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Small queued PCM buffers. Track the hardware position instead of the UI timer.
class Playback : IDisposable {
 [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h,int device,byte[] format,IntPtr callback,IntPtr state,int flags);
 [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h,IntPtr hdr,int size);
 [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h,IntPtr hdr,int size);
 [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h,IntPtr hdr,int size);
 [DllImport("winmm.dll")] static extern int waveOutGetPosition(IntPtr h,int[] pos,int size);
 [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
 [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
 class Chunk {
  public IntPtr Header=Marshal.AllocHGlobal(32),Data;
  public Chunk(short[] buf,int count){
   Data=Marshal.AllocHGlobal(count*2);Marshal.Copy(buf,0,Data,count);
   Marshal.Copy(new int[]{Data.ToInt32(),count*2,0,0,0,0,0,0},0,Header,8);
  }
  public void Free(){Marshal.FreeHGlobal(Data);Marshal.FreeHGlobal(Header);}
 }
 Queue<Chunk> queue=new Queue<Chunk>();
 short[] samples,tail=new short[80];
 IntPtr handle;
 public bool Playing {get{return handle!=IntPtr.Zero;}}
 public double Speed=1,Volume=1;
 int start,offset;bool overlap;
 public Playback(short[] pcm){samples=pcm;}
 public int Now {
  get{
   if(!Playing)return start;
   int[] pos={2,0,0};waveOutGetPosition(handle,pos,12);
   double dt=pos[1]/(pos[0]==2?8.0:pos[0]==4?16.0:1.0);
   return Math.Min(samples.Length/8,start+(int)(dt*Speed));
  }
 }
 public void Seek(int ms){
  bool resume=Playing;Stop();start=Math.Max(0,Math.Min(samples.Length/8,ms));
  if(resume&&start<samples.Length/8)Play();
 }
 public void Play(){
  if(Playing)return;
  if(start>=samples.Length/8)start=0;
  IntPtr dev;
  if(waveOutOpen(out dev,-1,new byte[]{1,0,1,0,64,31,0,0,128,62,0,0,2,0,16,0,0,0},IntPtr.Zero,IntPtr.Zero,0)!=0)
   throw new Exception(Lang.T("تعذّر فتح جهاز الصوت. تحقّق من سماعات الكمبيوتر.","Could not open the audio device. Check your speakers."));
  handle=dev;offset=start*8;overlap=false;Pump();
 }
 public void Stop(){
  if(!Playing)return;
  start=Now;waveOutReset(handle);while(queue.Count>0)Release();
  waveOutClose(handle);handle=IntPtr.Zero;
 }
 void Release(){
  Chunk c=queue.Dequeue();waveOutUnprepareHeader(handle,c.Header,32);c.Free();
 }
 // Overlap matching for speech at different tempos, keeping the original pitch.
 int Fill(short[] output){
  int done=0;
  while(done<output.Length&&offset<samples.Length){
   int src=offset,hop=(int)Math.Round(160*Speed);
   bool stretch=Speed!=1&&offset+300<samples.Length;
   if(stretch&&overlap){
    double best=double.NegativeInfinity;
    for(int delta=-48;delta<=48;delta++){
     int at=offset+delta;double corr=0,energy=1;
     for(int j=0;j<80;j+=2){
      double v=samples[at+j];corr+=v*tail[j];energy+=v*v;
     }
     double score=corr/Math.Sqrt(energy);
     if(score>best){src=at;best=score;}
    }
   }
   for(int j=0;j<160&&src+j<samples.Length;j++){
    double val=samples[src+j];
    if(stretch&&overlap&&j<80)val=(val*j+tail[j]*(80-j))/80;
    output[done++]=(short)Math.Max(-32768,Math.Min(32767,val*Volume));
   }
   if(stretch)Array.Copy(samples,src+160,tail,0,80);
   overlap=stretch;offset+=hop;
  }
  return done;
 }
 public void Pump(){
  if(!Playing)return;
  while(queue.Count>0&&(Marshal.ReadInt32(queue.Peek().Header,16)&1)!=0)Release();
  while(queue.Count<4&&offset<samples.Length){
   short[] buf=new short[640];int n=Fill(buf);Chunk c=new Chunk(buf,n);
   if(waveOutPrepareHeader(handle,c.Header,32)!=0){c.Free();Stop();throw new Exception(Lang.T("تعذّر تحضير الصوت.","Could not prepare the audio."));}
   queue.Enqueue(c);
   if(waveOutWrite(handle,c.Header,32)!=0){Stop();throw new Exception(Lang.T("تعذّر تشغيل الصوت.","Could not play the audio."));}
  }
  if(queue.Count==0){Stop();start=samples.Length/8;}
 }
 public void Dispose(){Stop();}
}
