using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;
using P=Windows.Devices.Bluetooth.GenericAttributeProfile.GattCharacteristicProperties;
using L=Windows.Devices.Bluetooth.GenericAttributeProfile.GattProtectionLevel;

[assembly:System.Reflection.AssemblyVersion("4.2.0.0")]
[assembly:System.Reflection.AssemblyProduct("Pulse")]
[assembly:System.Reflection.AssemblyTitle("Pulse Bluetooth Mouse")]
class MouseService {
 public GattServiceProvider host;
 public GattLocalCharacteristic input;
 static Guid U(int id){return new Guid(id,0,4096,128,0,0,128,95,155,52,251);}
 static IBuffer Bytes(params byte[] b){return b.AsBuffer();}
 static void Check(BluetoothError e,string part){if(e!=BluetoothError.Success) throw new Exception(part+" • "+e);}
 async Task<GattLocalCharacteristic> Add(int id,P flags,params byte[] value){
 var p=new GattLocalCharacteristicParameters{CharacteristicProperties=flags,ReadProtectionLevel=L.EncryptionRequired,WriteProtectionLevel=L.EncryptionRequired};
 if(value.Length>0)p.StaticValue=Bytes(value);
 var res=await host.Service.CreateCharacteristicAsync(U(id),p);
 Check(res.Error,id.ToString("X"));return res.Characteristic;
 }
 public async Task Init(){
 var adapter=await BluetoothAdapter.GetDefaultAsync();
 if(adapter==null)throw new Exception("Bluetooth-адаптер не найден. Проверьте драйвер.");
 if(!adapter.IsPeripheralRoleSupported)throw new Exception("Нет поддержки BLE Peripheral");
 var result=await GattServiceProvider.CreateAsync(U(0x1812));Check(result.Error,"HID");host=result.ServiceProvider;
 await Add(0x2a4a,P.Read,0x11,1,0,2);
 var cp=await Add(0x2a4c,P.WriteWithoutResponse);
 cp.WriteRequested+=async (sender,args)=>{var d=args.GetDeferral();try{await args.GetRequestAsync();}catch{}finally{d.Complete();}};
 await Add(0x2a4b,P.Read,
 0x05,1,0x09,2,0xa1,1,0x85,1,0x09,1,0xa1,0,
 0x05,9,0x19,1,0x29,3,0x15,0,0x25,1,0x95,3,0x75,1,0x81,2,
 0x95,1,0x75,5,0x81,3,0x05,1,0x09,0x30,0x09,0x31,0x09,0x38,
 0x15,0x81,0x25,0x7f,0x75,8,0x95,3,0x81,6,0xc0,0xc0);
 input=await Add(0x2a4d,P.Read|P.Notify);
 input.ReadRequested+=async (sender,args)=>{var d=args.GetDeferral();try{var req=await args.GetRequestAsync();if(req!=null)req.RespondWithValue(Bytes(0,0,0,0));}catch{}finally{d.Complete();}};
 var desc=await input.CreateDescriptorAsync(U(0x2908),new GattLocalDescriptorParameters{StaticValue=Bytes(1,1),ReadProtectionLevel=L.EncryptionRequired});
 Check(desc.Error,"Report Reference");
 }
 public void Start(){host.StartAdvertising(new GattServiceProviderAdvertisingParameters{IsConnectable=true,IsDiscoverable=true});}
 public async Task Send(GattSubscribedClient client,int btn,int x,int y){
 var r=await input.NotifyValueAsync(Bytes((byte)btn,(byte)x,(byte)y,0),client);
 if(r.Status!=GattCommunicationStatus.Success)throw new Exception("Ошибка передачи • "+r.Status);
 }
}
partial class Pulse : Form {
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,Keys k);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint n);
 [DllImport("winmm.dll")]static extern uint timeEndPeriod(uint n);
 const int W=692,H=764, extra=110;
 const int ink=0x39274d,purple=0x7740cb,lilac=0xf2ebff,pink=0xf96594,peach=0xffe0ec,white=0xffffff,muted=0x766381,bg=0xf8f2ff;
 Graphics g;float scale=1;
 static Color C(int c){return Color.FromArgb(255,c>>16,(c>>8)&255,c&255);}
 void Box(int x,int y,int w,int h,int r,int color){
 using(var b=new SolidBrush(C(color)))using(var p=new System.Drawing.Drawing2D.GraphicsPath()){
 int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);}}
 void O(int x,int y,int w,int h,int c){using(var b=new SolidBrush(C(c)))g.FillEllipse(b,x,y,w,h);}
 void Poly(int c,params int[] pts){Point[] a=new Point[pts.Length/2];for(int i=0;i<a.Length;i++)a[i]=new Point(pts[2*i],pts[2*i+1]);using(var b=new SolidBrush(C(c)))g.FillPolygon(b,a);}
 void Heart(int x,int y,int s,int c){using(var p=new System.Drawing.Drawing2D.GraphicsPath())using(var b=new SolidBrush(C(c))){p.AddBezier(x+s,y+s*.38f,x+s*.47f,y-s*.4f,x-s*.4f,y+s*.28f,x+s*.23f,y+s*.98f);p.AddLine(x+s*.23f,y+s*.98f,x+s,y+s*1.72f);p.AddLine(x+s,y+s*1.72f,x+s*1.77f,y+s*.98f);p.AddBezier(x+s*1.77f,y+s*.98f,x+s*2.4f,y+s*.28f,x+s*1.53f,y-s*.4f,x+s,y+s*.38f);g.FillPath(b,p);}}
 Bitmap atlas=new Bitmap(typeof(Pulse).Assembly.GetManifestResourceStream("friends.png"));
 Bitmap[] frames=new Bitmap[4];
 long[] petTime={-5000,-5000};
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 void Friends(double time){
 for(int i=1;i>=0;i--){
 double age=(uptime.ElapsedMilliseconds-petTime[i])/1000.0;
 double phase=i==0?time*2.15:time*2.85+1.6;
 double bounce=motion&&age<.86?Math.Pow(Math.Sin(age*Math.PI/.86),2):0;
 double cycle=i==0?(time+1.2)%5.1:(time+.4)%3.8;
 float smile=motion?(float)Math.Max(Ease(age/.14)*Ease((.83-age)/.19),Ease(cycle/.09)*Ease(((i==0?.52:.29)-cycle)/.11)):0;
 int w=i==0?165:144,h=i==0?158:123;for(int frame=0;frame<2;frame++){
 bool blink=frame==1;
 int index=i+(blink?2:0);
 
 int pw=Math.Max(1,(int)Math.Round(w*scale)),ph=Math.Max(1,(int)Math.Round(h*scale));
 if(frames[index]==null||frames[index].Width!=pw||frames[index].Height!=ph){
 if(frames[index]!=null)frames[index].Dispose();
 frames[index]=new Bitmap(pw,ph,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var q=Graphics.FromImage(frames[index])){
 q.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
 q.DrawImage(atlas,new Rectangle(0,0,pw,ph),i==0?13:622,(blink?627:0)+(i==0?25:58),i==0?607:631,i==0?581:539,GraphicsUnit.Pixel);}}
 }
 float x=i==0?448:584;
 float lift=motion?(float)(2.1+2.1*Math.Sin(phase)+bounce*10):0;
 var sv=g.Save();g.TranslateTransform(x,95-lift);
 g.RotateTransform(motion?(float)(Math.Sin(phase*.83)*1.8+(i==0?-5:5)*bounce):0);
 g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
 g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
 g.DrawImage(frames[i],-w/2,-h,w,h);
 if(smile>.001f){
 var eyes=g.Save();
 g.SetClip(new RectangleF(i==0?12:-40,i==0?-94:-79,i==0?49:77,i==0?44:30),System.Drawing.Drawing2D.CombineMode.Intersect);
 using(var attr=new System.Drawing.Imaging.ImageAttributes()){
 var mat=new System.Drawing.Imaging.ColorMatrix();mat.Matrix33=smile;attr.SetColorMatrix(mat);
 var alt=frames[i+2];g.DrawImage(alt,new Rectangle(-w/2,-h,w,h),0,0,alt.Width,alt.Height,GraphicsUnit.Pixel,attr);}
 g.Restore(eyes);}
 g.Restore(sv);
 int who=i;if(motion)hits.Add(new Hit{rect=new Rectangle(i==0?367:524,94-h,i==0?157:134,h-5),act=()=>{long now=uptime.ElapsedMilliseconds;if(now-petTime[who]>=960)petTime[who]=now;}});
 if(motion&&age<.96){float amount=(float)(Ease(age/.18)*Ease((.96-age)/.44));if(amount>.002f){
 var heart=g.Save();g.TranslateTransform(x+5*(float)Math.Sin(age*4),94-h-(float)(36*Ease(age/.96)));
 g.ScaleTransform(amount,amount);Heart(-11,-9,11,pink);g.Restore(heart);}}
 }
 Heart(524,-44,10,pink);
 }
 int TitleHeight{get{return Math.Max(30,(int)(36*scale));}}
 int CW{get{return Math.Max(38,(int)(45*scale));}}
 int titleHover=-1;long previousDown=-1000;Point downPoint;
 int TitleButton(Point p){int dx=ClientSize.Width-10-p.X;return p.Y>=4&&p.Y<TitleHeight&&dx>=0&&dx<3*CW?2-dx/CW:-1;}
 Bitmap mini;
 void Chrome(Graphics a){
 int ww=ClientSize.Width,hh=ClientSize.Height,bar=TitleHeight;
 a.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 int icon=Math.Min(64,Math.Max(24,(int)Math.Round(bar*.78)));
 if(mini==null||mini.Width!=icon){
 if(mini!=null)mini.Dispose();
 using(var stream=typeof(Pulse).Assembly.GetManifestResourceStream("brand.ico"))
 using(var br=new System.IO.BinaryReader(stream)){
 br.ReadInt32();int entries=br.ReadUInt16();
 for(int k=0;k<entries;k++){
 stream.Position=6+16*k;int size=br.ReadByte();if(size!=0&&size<icon)continue;
 stream.Position=6+16*k+8;int len=br.ReadInt32();stream.Position=br.ReadInt32();
 using(var raw=new System.IO.MemoryStream(br.ReadBytes(len)))using(var source=new Bitmap(raw)){
 mini=new Bitmap(icon,icon,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var q=Graphics.FromImage(mini)){q.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;q.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
 q.DrawImage(source,new Rectangle(0,0,icon,icon),0,0,source.Width,source.Height,GraphicsUnit.Pixel);}}
 break;}}}
 a.DrawImageUnscaled(mini,(int)(16*scale),(bar-icon)/2+2);
 using(var f=new Font("Segoe UI",Math.Max(12,13*scale),FontStyle.Bold,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(C(muted)))a.DrawString("Pulse  4.2",f,b,(int)(16*scale)+icon+6,(bar-f.GetHeight(a))/2+2);
 for(int i=0;i<3;i++){
 int cx=ww-10-(3-i)*CW+CW/2,cy=bar/2+2,d=(int)(bar*.38),u=Math.Max(5,bar/7);
 using(var brush=new SolidBrush(titleHover==i?(i==2?C(0xe65a85):C(0xe3ceff)):Color.FromArgb(185,255,255,255)))a.FillEllipse(brush,cx-d,cy-d,2*d,2*d);
 using(var pen=new Pen(titleHover==2&&i==2?Color.White:C(ink),Math.Max(1.4f,1.55f*scale))){
 if(i==0)a.DrawLine(pen,cx-u,cy+1,cx+u,cy+1);
 if(i==1){a.DrawRectangle(pen,cx-u,cy-u,2*u,2*u);if(WindowState==FormWindowState.Maximized)a.DrawLines(pen,new[]{new Point(cx-u+2,cy-u-3),new Point(cx+u+3,cy-u-3),new Point(cx+u+3,cy+u-2)});}
 if(i==2){a.DrawLine(pen,cx-u,cy-u,cx+u,cy+u);a.DrawLine(pen,cx-u,cy+u,cx+u,cy-u);}
 }}
 }
 void ToggleMax(){
 if(WindowState==FormWindowState.Maximized)WindowState=FormWindowState.Normal;
 else{MaximizedBounds=Screen.FromControl(this).WorkingArea;WindowState=FormWindowState.Maximized;}}
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int id,IntPtr wp,IntPtr lp);
 int Edge(Point p){
 if(WindowState!=FormWindowState.Normal)return 0;
 int x=p.X<6?-1:p.X>=ClientSize.Width-6?1:0,y=p.Y<6?-1:p.Y>=ClientSize.Height-6?1:0;
 return y<0?13+x:y>0?16+x:x<0?10:x>0?11:0;}
 [StructLayout(LayoutKind.Sequential)]struct DibInfo{
 public int size,width,height;public short planes,bits;public int compression,length,x,y,used,important;}
 [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte op,flags,opacity,alpha;}
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref DibInfo info,uint usage,out IntPtr pixels,IntPtr section,uint offset);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr wnd,IntPtr dst,IntPtr pt,ref Size size,IntPtr src,ref Point from,uint key,ref Blend blend,uint flags);
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80000;return cp;}}
 Bitmap surface;IntPtr dc,dib,oldDib,pixels;
 void ReleaseSurface(){
 if(surface!=null){surface.Dispose();surface=null;}
 if(dc!=IntPtr.Zero){SelectObject(dc,oldDib);DeleteObject(dib);DeleteDC(dc);dc=IntPtr.Zero;}}
 protected override void OnFormClosed(FormClosedEventArgs e){ReleaseSurface();base.OnFormClosed(e);}
 void Allocate(Size size){
 if(surface!=null&&surface.Size==size)return;
 ReleaseSurface();dc=CreateCompatibleDC(IntPtr.Zero);
 var info=new DibInfo{size=40,width=size.Width,height=-size.Height,planes=1,bits=32};
 dib=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
 if(dib==IntPtr.Zero)throw new InvalidOperationException("Не удалось создать поверхность окна.");
 oldDib=SelectObject(dc,dib);
 surface=new Bitmap(size.Width,size.Height,size.Width*4,System.Drawing.Imaging.PixelFormat.Format32bppPArgb,pixels);}
 void Mask(int width,int height){
 if(WindowState==FormWindowState.Maximized)return;
 int radius=Math.Max(10,(int)Math.Round(20*scale));
 for(int y=0;y<radius;y++)for(int x=0;x<radius;x++){
 double dx=radius-x-.5,dy=radius-y-.5,d=Math.Sqrt(dx*dx+dy*dy);
 if(d<=radius-.5)break;
 int a=(int)Math.Round(255*Math.Max(0,Math.Min(1,radius+.5-d)));
 int lo=y*width,hi=(height-1-y)*width;
 Coverage(lo+x,a);Coverage(lo+width-1-x,a);Coverage(hi+x,a);Coverage(hi+width-1-x,a);
 }}
 void Coverage(int pos,int a){
 int c=Marshal.ReadInt32(pixels,pos*4);
 int r=(((c>>16)&255)*a+127)/255,green=(((c>>8)&255)*a+127)/255,b=((c&255)*a+127)/255;
 Marshal.WriteInt32(pixels,pos*4,(a<<24)|(r<<16)|(green<<8)|b);}
 void PaintSurface(){
 var size=ClientSize;Allocate(size);
 using(var gr=Graphics.FromImage(surface)){var st=gr.Save();Draw(gr);gr.Restore(st);Fade(gr);Chrome(gr);}
 Mask(size.Width,size.Height);}
 readonly string localName=Environment.MachineName;
 readonly bool motion=true;
 float ox,oy,visualSpeed=61;
 long changed=-10000; Bitmap last;
 readonly System.Collections.Generic.Dictionary<Point,float> hover=new System.Collections.Generic.Dictionary<Point,float>();
 bool moving;Point pressedAt;long pressedTime=-1000;
 void Transition(Action a){
 if(motion&&ClientSize.Width>0){
 if(last!=null)last.Dispose();
 last=new Bitmap(ClientSize.Width,ClientSize.Height);
 using(var old=Graphics.FromImage(last))Draw(old);
 changed=uptime.ElapsedMilliseconds;
 }
 a();Invalidate();
 }
 void Fade(Graphics gr){
 if(last==null)return;
 float t=(uptime.ElapsedMilliseconds-changed)/245f;
 if(t>=1||!motion){last.Dispose();last=null;return;}
 var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=(1-t)*(1-t);
 using(var attr=new System.Drawing.Imaging.ImageAttributes()){attr.SetColorMatrix(matrix);
 gr.DrawImage(last,new Rectangle(0,0,last.Width,last.Height),0,0,last.Width,last.Height,GraphicsUnit.Pixel,attr);}
 }
 void Grad(int x,int y,int w,int h,int r,int a,int b,float angle){
 using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(x-1,y-1,w+2,h+2),C(a),C(b),angle))
 using(var p=new System.Drawing.Drawing2D.GraphicsPath()){
 int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(brush,p);}}
 void Star(int x,int y,int r,int c){
 Poly(c,x,y-r,x+2,y-2,x+r,y,x+2,y+2,x,y+r,x-2,y+2,x-r,y,x-2,y-2);}
 void Header(){
 double sec=motion?uptime.Elapsed.TotalSeconds:0;
 T("Pulse",32,-65,235,69,55,ink,true);
 Heart(184,-39,14,pink);Star(221,-47,7,white);
 T("Bluetooth-мышь для iPhone",36,0,310,30,17,muted);
 B(help?"К настройкам":"Как подключить?",36,39,201,36,()=>Transition(()=>help=!help),white,purple,!busy);
 Friends(sec);
 for(int i=0;i<5;i++){
 double phase=sec*2.8+i*2.1;
 Star(new[]{333,378,269,626,662}[i],new[]{7,-50,-26,-40,32}[i]+(int)(3*Math.Sin(phase)),7+(int)(3*Math.Cos(phase)),i%2==0?white:0xffadbc);}
 }
 void T(string t,int x,int y,int w,int h,int size,int c=ink,bool bold=false,bool center=false){
 using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(C(c)))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
 g.DrawString(t,f,b,new RectangleF(x,y,w,h),fmt);}
 class Hit {public Rectangle rect;public Action act; public bool repeat;}
 System.Collections.Generic.List<Hit> hits=new System.Collections.Generic.List<Hit>();
 Point pos=new Point(-1,-1); Hit held;long nextRepeat;bool drag;
 void B(string t,int x,int y,int w,int h,Action a,int col=lilac,int fg=purple,bool enabled=true,bool repeat=false){
 var r=new Rectangle(x,y,w,h);if(enabled)hits.Add(new Hit{rect=r,act=a,repeat=repeat});
 float f;hover.TryGetValue(r.Location,out f);
 float dest=enabled&&r.Contains(pos)?1:0;
 f=motion?f+(dest-f)*.32f:dest;if(Math.Abs(dest-f)<.025f)f=dest;else moving=true;
 hover[r.Location]=f;
 double elapsed=(uptime.ElapsedMilliseconds-pressedTime)/290.0;
 double press=motion&&elapsed<1&&r.Contains(pressedAt)?Math.Pow(Math.Sin(elapsed*Math.PI),2):0;
 if(press>0)moving=true;
 y+=(int)Math.Round(-2*f+3*press);
 int rad=Math.Min(h/2,18);
 if(enabled&&(col==purple||col==ink||f>0))Box(x,y+3,w,h,rad,0xe6dbfa);
 if(enabled&&(col==purple||col==ink))Grad(x,y,w,h,rad,col==ink?0x4f346a:0x8051e4,col==ink?0x39274d:0xc156af,12);
 else if(!enabled&&w>400)Grad(x,y,w,h,rad,0xded1f8,0xfbd6ea,10);
 else Box(x,y,w,h,rad,enabled?col:0xf2edf8);
 if(f>0)using(var pen=new Pen(Color.FromArgb((int)(180*f),C(0xe18fff)),2))g.DrawLine(pen,x+rad,y+h-1,x+w-rad,y+h-1);
 T(t,x,y,w,h,t.Length==1&&!char.IsDigit(t[0])?21:h>=50?18:15,enabled?fg:0x857496,true,true);}
 void Card(int x,int y,int w,int h){
 Box(x-2,y+3,w+4,h+2,25,0xeee4f9);Box(x,y+3,w,h,23,0xe7daf4);Box(x,y,w,h,23,white);}
 int mode=0,speed=61,amount=100,seconds=30,delay=0,step=6;long count;volatile bool running;
 bool ready,busy,started,connecting,closing,hot,help;
 string status="Мышь выключена",note="",target;
 Stopwatch clock=new Stopwatch(),uptime=Stopwatch.StartNew();
 MouseService mouse=new MouseService();
 System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer{Interval=15};
 void Draw(Graphics canvas){
 g=canvas;g.Clear(C(0xf6eafe));g.TranslateTransform(ox,oy);g.ScaleTransform(scale,scale);g.TranslateTransform(0,extra);moving=false;
 using(var grad=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(-1,-extra-1,W+2,H+2),C(0xffe6f3),C(0xedeaff),55)){grad.WrapMode=System.Drawing.Drawing2D.WrapMode.TileFlipXY;g.FillRectangle(grad,-ox/scale-1,-extra-oy/scale-1,W+2+2*ox/scale,H+2+2*oy/scale);}
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
 hits.Clear();
 Header();
 if(help){
 Card(22,92,648,530);
 T("Первое подключение",48,112,550,48,26,ink,true);
 string[] lines={"На iPhone включите AssistiveTouch в разделе","Настройки → Универсальный доступ → Касание.","В Pulse нажмите «Подключить». На телефоне откройте","AssistiveTouch → Устройства → Устройства Bluetooth.","Имя этого компьютера в Bluetooth — "+localName,"Выберите его на iPhone и подтвердите сопряжение.","Проверьте «Один клик» в калькуляторе, затем запустите серию.","F8 останавливает её глобально, Esc — в окне Pulse.","Если устройство не видно, проверьте Bluetooth на обоих","устройствах. ПК должен поддерживать BLE Peripheral."};
 for(int i=0;i<10;i++){int y=175+(i/2)*78+(i%2)*25;if(i%2==0){O(48,y,32,32,lilac);T((1+i/2).ToString(),48,y,32,32,16,purple,true,true);}T(lines[i],94,y,555,25,16);}
 T("Клики идут в текущую точку. Следите за экраном телефона.",48,558,590,40,16,purple,true);return;}
 Card(22,90,648,80);O(44,115,14,14,ready?0x26bf91:started?0xf9b34d:0xc6b9da);
 T(status,69,101,395,31,18,ink,true);T(localName,69,131,390,24,14,muted);
 B(started?"Отключить":"Подключить",482,108,165,44,Connect,ink,white,!connecting&&!busy);
 Card(22,187,372,278);Card(410,187,260,278);
 T("Скорость",42,200,170,34,19,ink,true);
 T(speed==61?"МАКС":speed+" кл/с",262,200,115,34,17,purple,true,true);
 visualSpeed=motion&&!drag?visualSpeed+(speed-visualSpeed)*.26f:speed;if(Math.Abs(visualSpeed-speed)<.1)visualSpeed=speed;else moving=true;int thumb=51+(int)((visualSpeed-1)*314/60);Box(51,252,322,8,4,lilac);Grad(51,252,thumb-43,8,4,0xab65ef,0xfd8eb1,0);O(thumb-7,245,22,22,purple);O(thumb,252,8,8,white);
 int j=0;foreach(int v in new[]{5,10,20,40,61}){int n=v;B(n==61?"Макс":n.ToString(),43+67*j++,279,61,32,()=>speed=n,speed==n?purple:lilac,speed==n?white:purple,!busy);}
 T("Режим",42,319,226,31,18,ink,true);
 for(int i=0;i<3;i++){int n=i;B(new[]{"Без лимита","По числу","Таймер"}[i],43+111*i,356,106,38,()=>{if(mode!=n)Transition(()=>mode=n);},mode==i?ink:lilac,mode==i?white:ink,!busy);}
 if(mode==0){Heart(49,422,10,pink);T("До нажатия «Стоп»",78,408,280,40,15,muted);}
 else{B("−",43,406,48,40,()=>Adjust(-1),lilac,purple,!busy,true);T(mode==1?amount+" кл.":seconds+" сек.",96,406,218,40,19,ink,true,true);B("+",325,406,48,40,()=>Adjust(1),lilac,purple,!busy,true);}
 T("Наведение",431,200,210,34,19,ink,true);
 for(int i=0;i<4;i++){int n=i,dx=i==1?-1:i==2?1:0,dy=i==0?-1:i==3?1:0;
 B(new[]{"↑","←","→","↓"}[n],514+dx*60,292+dy*51,52,45,()=>Nudge(dx,dy,step),lilac,ink,ready&&!busy,true);}
 O(522,296,36,36,peach);Heart(531,307,10,pink);
 T("Шаг",430,401,50,42,15,muted,true);
 j=0;foreach(int v in new[]{1,6,30}){int n=v;B(n.ToString(),483+55*j++,404,48,37,()=>step=n,step==n?purple:lilac,step==n?white:purple,!busy);}
 Card(22,481,648,70);
 T("Старт через",41,493,132,44,16,ink,true);j=0;foreach(int v in new[]{0,3,5}){int n=v;B(n==0?"Сразу":n+" с",170+72*j++,497,66,37,()=>delay=n,delay==n?peach:bg,delay==n?0xb43167:muted,!busy);}
 long clicks=Interlocked.Read(ref count);double elapsed=clock.Elapsed.TotalSeconds;
 T(running&&elapsed<delay?"Старт через "+Math.Ceiling(delay-elapsed)+" с":running&&mode==2?"Осталось "+Math.Max(0,Math.Ceiling(seconds+delay-elapsed))+" с":"Отправлено",403,488,250,24,14,muted,false,true);
 T(clicks.ToString("N0"),403,508,250,35,22,purple,true,true);
 B("Один клик",22,568,192,51,()=>Execute(1,0,0),white,ink,ready&&!busy);
 B(running?"Стоп":busy?"Завершение…":"Начать серию",226,568,444,51,()=>{if(running)Stop();else Execute(2,0,0);},running?0xd53769:purple,white,running||ready&&!busy);
 T(note!=""?note:hot?"F8 — стоп везде     •     Esc — стоп в окне     •     Shift + стрелки — точный шаг":"F8 недоступна   •   Для остановки нажмите Esc в окне",17,622,658,30,14,note==""?muted:0xb43167,false,true);
 }
 void Adjust(int d){int n=mode==1?amount:seconds;n=Math.Max(1,Math.Min(mode==1?99999:3600,n+d*((ModifierKeys&Keys.Control)!=0?100:(ModifierKeys&Keys.Shift)!=0?10:1)));if(mode==1)amount=n;else seconds=n;}
 protected override void OnPaintBackground(PaintEventArgs e){}
 protected override void OnPaint(PaintEventArgs e){
 if(WindowState==FormWindowState.Minimized||ClientSize.Width<45||ClientSize.Height<45)return;
 PaintSurface();
 var size=ClientSize;var from=Point.Empty;var blend=new Blend{opacity=255,alpha=1};
 UpdateLayeredWindow(Handle,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref from,0,ref blend,2);}
 protected override void OnMouseLeave(EventArgs e){titleHover=-1;pos=new Point(-1,-100);Invalidate();base.OnMouseLeave(e);}
 void LayoutPulse(){
 scale=Math.Max(.2f,Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H));
 ox=(ClientSize.Width-W*scale)/2;oy=(ClientSize.Height-H*scale)/2;
 if(last!=null){last.Dispose();last=null;}Invalidate();}

 Point At(MouseEventArgs e){return new Point((int)((e.X-ox)/scale),(int)((e.Y-oy)/scale)-extra);}
 void Slide(){speed=Math.Max(1,Math.Min(61,1+(int)Math.Round((pos.X-55)*60.0/314)));}
 protected override void OnMouseMove(MouseEventArgs e){titleHover=TitleButton(e.Location);pos=At(e);if(drag&&!busy)Slide();Cursor=titleHover>=0||hits.Exists(h=>h.rect.Contains(pos))||Slider()?Cursors.Hand:Cursors.Default;Invalidate();}
 bool Slider(){return !busy&&!help&&new Rectangle(42,238,342,36).Contains(pos);}
 protected override void OnMouseDown(MouseEventArgs e){
 if(e.Button!=MouseButtons.Left)return;
 if(e.Y<TitleHeight){
 int b=TitleButton(e.Location);
 if(b==0)WindowState=FormWindowState.Minimized;
 else if(b==1)ToggleMax();
 else if(b==2)Close();
 else if(e.Clicks==2||(uptime.ElapsedMilliseconds-previousDown<SystemInformation.DoubleClickTime&&Math.Abs(downPoint.X-e.X)<5&&Math.Abs(downPoint.Y-e.Y)<5)){previousDown=-1000;ToggleMax();}
 else{previousDown=uptime.ElapsedMilliseconds;downPoint=e.Location;
 if(WindowState==FormWindowState.Normal){ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);}}
 return;}
 pos=At(e);pressedAt=pos;pressedTime=uptime.ElapsedMilliseconds;if(Slider()){drag=true;Slide();}else{
 var h=hits.Find(a=>a.rect.Contains(pos));if(h!=null){if(h.repeat){held=h;nextRepeat=uptime.ElapsedMilliseconds+380;}h.act();}}
 Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){held=null;drag=false;}
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture){held=null;drag=false;}}
 protected override void OnMouseWheel(MouseEventArgs e){pos=At(e);if(Slider()){speed=Math.Min(61,Math.Max(1,speed+Math.Sign(e.Delta)));Invalidate();}}
 void Stop(){running=false;held=null;}
 protected override void WndProc(ref Message m){if(m.Msg==0x312)Stop();
 if(m.Msg==0x84&&IsHandleCreated){int edge=Edge(PointToClient(Cursor.Position));if(edge!=0){m.Result=(IntPtr)edge;return;}}
 base.WndProc(ref m);}
 protected override bool ProcessCmdKey(ref Message m,Keys keys){
 Keys k=keys&Keys.KeyCode;if(k==Keys.Escape||k==Keys.F8){Stop();if(help)Transition(()=>help=false);Invalidate();return true;}
 if(help)return base.ProcessCmdKey(ref m,keys);
 int s=(keys&Keys.Shift)!=0?1:(keys&Keys.Control)!=0?30:step;
 if(k>=Keys.Left&&k<=Keys.Down){Nudge(k==Keys.Left?-1:k==Keys.Right?1:0,k==Keys.Up?-1:k==Keys.Down?1:0,s);return true;}
 return base.ProcessCmdKey(ref m,keys);}
 void Nudge(int x,int y,int s){Execute(0,x*s,y*s);}
 async void Connect(){
 if(connecting||busy)return;connecting=true;note="";
 try{
 if(started){mouse.host.StopAdvertising();started=ready=false;target=null;status="Мышь выключена";return;}
 status="Проверка Bluetooth…";Invalidate();
 if(mouse.input==null)await mouse.Init();
 if(closing)return;
 mouse.Start();started=true;RefreshState();
 }catch(Exception e){status="Не удалось включить мышь";note=e.Message;mouse=new MouseService();}
 finally{connecting=false;Invalidate();if(closing)Close();}
 }
 void RefreshState(){
 if(!started)return;
 bool old=ready;string prev=status;ready=false;
 try{
 var clients=mouse.input.SubscribedClients;ready=clients.Count==1;
 if(ready){var id=clients[0].Session.DeviceId.Id;if(target!=id){Stop();target=id;note="";}}
 else target=null;
 string ad=mouse.host.AdvertisementStatus.ToString();
 status=ready?"Мышь подключена":clients.Count>1?"Оставьте одно устройство":ad.StartsWith("Started")?"Ожидание iPhone…":"Проверьте Bluetooth • "+ad;
 }catch{ready=false;status="Нет подключения";}
 if(!ready){Stop();if(old)note="Связь потеряна. Повторный запуск только вручную.";}
 if(old!=ready||prev!=status)Invalidate();
 }
 async void Execute(int kind,int x,int y){
 if(!ready||busy||help||closing)return;
 busy=true;running=kind==2;note="";Invalidate();
 try{
 var clients=mouse.input.SubscribedClients;if(clients.Count!=1||clients[0].Session.DeviceId.Id!=target)return;
 var client=clients[0];
 if(kind==0){await mouse.Send(client,0,x,y);return;}
 if(kind==2){Interlocked.Exchange(ref count,0);clock.Restart();}
 await Task.Run(()=>Loop(kind==1,b=>mouse.Send(client,b,0,0)));
 }catch(Exception e){note=e.Message;}
 finally{clock.Stop();busy=false;running=false;Invalidate();if(closing)Close();}
 }
 async Task Loop(bool single,Func<int,Task> send){
 bool precise=!single&&speed<61&&timeBeginPeriod(1)==0;
 try{
 while(!single&&running&&clock.Elapsed.TotalSeconds<delay)await Task.Delay(10);
 double first=clock.Elapsed.TotalMilliseconds;
 double end=mode==2?first+1000*seconds:double.MaxValue;
 long sent=0;
 while(single||(running&&clock.Elapsed.TotalMilliseconds<end)){
 double t=clock.Elapsed.TotalMilliseconds;
 Exception err=null;try{await send(1);}catch(Exception e){err=e;}
 await send(0);if(err!=null)throw err;
 Interlocked.Increment(ref count);sent++;
 if(single||mode==1&&sent>=amount)break;
 if(speed<61){double deadline=Math.Min(end,t+1000.0/speed);while(running&&clock.Elapsed.TotalMilliseconds<deadline)await Task.Delay(Math.Max(1,Math.Min(12,(int)(deadline-clock.Elapsed.TotalMilliseconds))));}
 }
 }finally{if(precise)timeEndPeriod(1);}
 }
 Pulse(){
 Text="Pulse   •   Bluetooth Mouse";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 AutoScaleMode=AutoScaleMode.None;DoubleBuffered=false;FormBorderStyle=FormBorderStyle.None;MaximizeBox=true;StartPosition=FormStartPosition.Manual;
 var area=Screen.PrimaryScreen.WorkingArea;using(var graphics=CreateGraphics())scale=Math.Min(graphics.DpiX/96f,Math.Min((area.Height-65f)/H,(area.Width-24f)/W));
 ClientSize=new Size((int)Math.Ceiling(W*scale),(int)Math.Ceiling(H*scale));
 Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
 MinimumSize=new Size(Math.Min(515,area.Width),Math.Min(580,area.Height));Resize+=(o,e)=>LayoutPulse();LayoutPulse();Shown+=(o,e)=>{hot=RegisterHotKey(Handle,1,0x4000,Keys.F8);tick.Start();Invalidate();};
 int ticks=0;tick.Tick+=(o,e)=>{if(WindowState!=FormWindowState.Minimized){
 if(moving||last!=null)Invalidate();
 else if(motion)Invalidate(new Rectangle((int)ox,(int)oy,(int)(W*scale)+1,(int)(200*scale)));}
 if(++ticks%12==0){RefreshState();if(busy)Invalidate();}
 if(held!=null&&held.rect.Contains(pos)&&uptime.ElapsedMilliseconds>=nextRepeat){nextRepeat=uptime.ElapsedMilliseconds+60;held.act();Invalidate();}};
 FormClosing+=(o,e)=>{Stop();if(busy||connecting){e.Cancel=true;closing=true;return;}tick.Stop();if(hot)UnregisterHotKey(Handle,1);if(started)try{mouse.host.StopAdvertising();}catch{}};
 }
 [STAThread]static void Main(string[] args){
 SetProcessDPIAware();Application.EnableVisualStyles();
 Application.Run(new Pulse());}
}









