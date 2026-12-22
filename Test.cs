using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
partial class Pulse {
 [STAThread] static void TestMainRun(){
 using(var p=new Pulse()){
 p.ClientSize=new Size(W,H);p.ox=p.oy=0;p.scale=1;p.hot=true;
 foreach(string s in new[]{"main","help","on"})using(var bmp=new Bitmap(W,H))using(var g=Graphics.FromImage(bmp)){
 if(s=="on"){p.petTime[0]=p.petTime[1]=p.uptime.ElapsedMilliseconds-240;}p.help=s=="help";if(s=="on"){p.mode=1;p.ready=p.started=true;p.status="Мышь подключена";p.speed=20;p.visualSpeed=20;p.delay=3;}
 p.PaintSurface();p.surface.Save("work/"+s+".png");}
 foreach(int w in new int[]{500,1038}){
 int h=(int)Math.Ceiling(w*H/(float)W);p.ClientSize=new Size(w,h);p.LayoutPulse();
 using(var b=new Bitmap(w,h))using(var g=Graphics.FromImage(b)){
 p.PaintSurface();
 int soft=0;for(int y=0;y<35;y++)for(int x=0;x<35;x++){int a=p.surface.GetPixel(x,y).A;if(a!=p.surface.GetPixel(w-1-x,h-1-y).A)throw new Exception("asymmetry");if(a>0&&a<255)soft++;}if(soft<10)throw new Exception("no alpha");Console.WriteLine("Smooth edge pixels: "+soft);p.surface.Save("work/size"+w+".png");
 p.Transition(()=>p.help=true);p.PaintSurface();
 Thread.Sleep(260);p.PaintSurface();
 if(p.last!=null||!p.help)throw new Exception("transition");
 p.help=false;
 }}
 Console.WriteLine("OK resize, transition");
 SynchronizationContext.SetSynchronizationContext(null);int events=0;
 Func<int,Task> fake=b=>{if(b!=1-events%2)throw new Exception("button order");events++;return Task.FromResult(0);};
 p.delay=0;p.speed=61;p.running=true;p.clock.Restart();p.Loop(false,fake).Wait();if(events!=200)throw new Exception("count");
 p.mode=0;p.Loop(false,b=>{if(events==220)p.Stop();return fake(b);}).Wait();if(events!=222)throw new Exception("release");
 p.running=true;p.mode=2;p.seconds=1;p.speed=10;p.clock.Restart();p.Loop(false,fake).Wait();if(events!=242||p.clock.ElapsedMilliseconds<995)throw new Exception("timer "+events);
 p.running=true;p.delay=3;p.clock.Restart();var task=p.Loop(false,fake);Thread.Sleep(60);p.Stop();task.Wait();if(events!=242)throw new Exception("cancel");
 Console.WriteLine("OK count, stop, timer, cancel");
 if(Environment.GetEnvironmentVariable("PULSE_BLE_TEST")!="1")return; var s1=new MouseService();s1.Init().GetAwaiter().GetResult();s1.Start();Thread.Sleep(1300);Console.WriteLine(s1.host.AdvertisementStatus);s1.host.StopAdvertising();
 }}
 public class Test { [STAThread]public static void Main(){TestMainRun();}}
}
class Runner { [STAThread] public static void Main(){Pulse.Test.Main();}}








