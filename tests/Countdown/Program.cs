using System; using System.IO; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Capture;
static class P {
 [DllImport("user32.dll")] static extern nint GetForegroundWindow();
 [DllImport("user32.dll")] static extern nint WindowFromPoint(Pt p);
 [DllImport("user32.dll")] static extern bool GetWindowRect(nint h,out R r);
 struct Pt { public int X,Y; } struct R { public int L,T,Rr,B; }
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  void Wait(int ms){ var f=new DispatcherFrame(); var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)}; t.Tick+=(_,_)=>{t.Stop();f.Continue=false;}; t.Start(); Dispatcher.PushFrame(f); }
  var back=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,WindowState=WindowState.Maximized,Background=Brushes.SteelBlue,Topmost=true,ShowInTaskbar=false}; back.Show(); back.Activate(); Wait(500);
  var before=GetForegroundWindow(); bool done=false,openAtEnd=true; var sw=System.Diagnostics.Stopwatch.StartNew(); long ms=0;
  var c=new CountdownWindow(2,Colors.Orange); c.Finished+=()=>{ done=true; openAtEnd=c.IsVisible; ms=sw.ElapsedMilliseconds; }; c.Show(); Wait(700);
  var h=new WindowInteropHelper(c).Handle; GetWindowRect(h,out var r); int cx=(r.L+r.Rr)/2, cy=(r.T+r.B)/2; Console.WriteLine($"Lage {r.L},{r.T} Groesse {r.Rr-r.L}x{r.B-r.T}");
  Check("Fokus bleibt", GetForegroundWindow()==before);
  Check("Klicks gehen hindurch", WindowFromPoint(new Pt{X=cx,Y=cy})!=h);
  var shot=ScreenSnapshot.Take(); var px=new int[1]; bool clean=true; for(int y=r.T;y<r.B;y+=4) for(int x=r.L;x<r.Rr;x+=4){ shot.Image.CopyPixels(new Int32Rect(x-shot.Bounds.X,y-shot.Bounds.Y,1,1),px,4,0); if((px[0]&0xFFFFFF)!=0x4682B4) clean=false; }
  Check("nicht auf dem Bildschirmfoto", clean);
  var e=(FrameworkElement)c.Content; var rt=new RenderTargetBitmap(192,192,192,192,PixelFormats.Pbgra32); rt.Render(e); var enc=new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rt)); using(var o=File.Create(Path.Combine(a[0],"countdown.png"))) enc.Save(o);
  Wait(1700); Check($"endet nach 2 Sekunden ({ms} ms) und ist dann zu", done&&!openAtEnd&&ms is >1900 and <2500);
  bool late=false; var c2=new CountdownWindow(1,Colors.Orange); c2.Finished+=()=>late=true; c2.Show(); Wait(200); c2.Close(); Wait(1200); Check("Abbruch loest nichts aus", !late);
  back.Close(); Console.WriteLine("Fehlgeschlagen: "+fails); return fails;
 }}
