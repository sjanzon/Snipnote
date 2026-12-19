using System; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Interop; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Capture; using Snipnote.Editor;
static class P {
 [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out R r);
 struct R { public int L,T,Rr,B; }
 const BindingFlags F = BindingFlags.NonPublic|BindingFlags.Instance;
 static int[] Px(BitmapSource s,int x,int y){var b=new byte[4]; s.CopyPixels(new Int32Rect(x,y,1,1),b,4,0); return new int[]{b[0],b[1],b[2]};}
 [STAThread] static void Main(){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  foreach(var s in System.Windows.Forms.Screen.AllScreens) Console.WriteLine($"Monitor {s.Bounds}");
  var wins=WindowFinder.GetVisibleWindows(); Console.WriteLine($"Fenster: {wins.Count}");
  var sw=System.Diagnostics.Stopwatch.StartNew(); var snap=ScreenSnapshot.Take(); Console.WriteLine($"Snapshot {snap.Bounds} in {sw.ElapsedMilliseconds} ms");
  var o=new SelectionOverlay(snap,wins,new Snipnote.Settings.AppSettings()); var t=typeof(SelectionOverlay);
  var b=snap.Bounds; var pt=t.GetField("_cursor",F)!.FieldType;
  object Mk(int x,int y){var p=Activator.CreateInstance(pt)!; pt.GetField("X")!.SetValue(p,x); pt.GetField("Y")!.SetValue(p,y); return p;}
  var region=new Int32Rect(b.X+b.Width/4,b.Y+b.Height/4,b.Width/2,b.Height/3);
  o.Loaded+=(_,_)=>{ 
   void Set(){ t.GetField("_dragStart",F)!.SetValue(o,Mk(region.X,region.Y)); t.GetField("_cursor",F)!.SetValue(o,Mk(region.X+region.Width-1,region.Y+region.Height-1)); t.GetField("_isDragging",F)!.SetValue(o,true); ((UIElement)t.GetField("_foreground",F)!.GetValue(o)!).InvalidateVisual(); }
   Set();
   var tm=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(900)}; tm.Tick+=(_,_)=>{ tm.Stop();
    GetWindowRect(new WindowInteropHelper(o).Handle,out var r); Console.WriteLine($"Overlay {r.L},{r.T},{r.Rr-r.L},{r.B-r.T} aktiv={o.IsActive}");
    var cp=System.Windows.Forms.Cursor.Position; var cr=(Int32Rect)t.GetMethod("CurrentRegion",F)!.Invoke(o,null)!; Console.WriteLine($"mit echter Maus: {cr}, Maus {cp}, erwartet ab {region.X},{region.Y}"); Set(); Console.WriteLine("Region direkt nach Setzen ok: "+t.GetMethod("CurrentRegion",F)!.Invoke(o,null)!.Equals(region));
    var s2=ScreenSnapshot.Take(); int inOk=0,inN=0,outOk=0,outN=0; var rnd=new Random(1);
    for(int i=0;i<4000;i++){int x=rnd.Next(b.Width),y=rnd.Next(b.Height); int ax=x+b.X,ay=y+b.Y;
      if(!System.Windows.Forms.Screen.AllScreens.Any(q=>q.Bounds.Contains(ax,ay))) continue;
      var m=Px(snap.Image,x,y); var n=Px(s2.Image,x,y);
      bool inside=ax>=region.X+2&&ay>=region.Y+2&&ax<region.X+region.Width-200&&ay<region.Y+region.Height-260;
      bool outside=ax<region.X-4||ay<region.Y-4;
      if(inside){inN++; if(m.Zip(n).All(z=>Math.Abs(z.First-z.Second)<=2)) inOk++;}
      else if(outside){outN++; if(m.Zip(n).All(z=>Math.Abs(z.First*(1-0x78/255.0)-z.Second)<=3)) outOk++;}}
    Console.WriteLine($"innen unverändert {inOk}/{inN}, außen abgedunkelt {outOk}/{outN}");
    o.Close(); }; tm.Start(); };
  o.ShowDialog();
  var c=snap.Crop(region)!; Console.WriteLine($"Crop {c.PixelWidth}x{c.PixelHeight}, außerhalb null: {snap.Crop(new Int32Rect(b.X-500,b.Y-500,100,100)) is null}");
  var e=new EditorWindow(c,new Snipnote.Settings.AppSettings()); e.Show(); Console.WriteLine("Editor: "+e.Title); e.Close();
  // Accent color of the theme and lines across the whole screen, drawn without showing the overlay
  foreach(var on in new[]{false,true}) foreach(var theme in new[]{Snipnote.Settings.AppTheme.System,Snipnote.Settings.AppTheme.Gruvbox}){ var ov=new SelectionOverlay(snap,[],new Snipnote.Settings.AppSettings{ShowScreenCrosshair=on,Theme=theme});
   var mb=System.Windows.Forms.Screen.PrimaryScreen!.Bounds; int cx=mb.X+mb.Width*3/4,cy=mb.Y+mb.Height/3; t.GetField("_dragStart",F)!.SetValue(ov,Mk(mb.X+mb.Width/2,mb.Y+mb.Height/2)); t.GetField("_cursor",F)!.SetValue(ov,Mk(cx,cy)); t.GetField("_isDragging",F)!.SetValue(ov,true);
   var fe=(FrameworkElement)ov.Content; ov.Content=null; var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(fe).DpiScaleX; var sz=new Size(b.Width/dpi,b.Height/dpi); fe.Measure(sz); fe.Arrange(new Rect(sz)); fe.UpdateLayout(); var rt=new RenderTargetBitmap(b.Width,b.Height,96*dpi,96*dpi,System.Windows.Media.PixelFormats.Pbgra32); rt.Render(fe);
   var ac=Snipnote.Shared.Theme.Accent(theme); bool Is(int x,int y)=>Px(rt,x-b.X,y-b.Y).SequenceEqual(new int[]{ac.B,ac.G,ac.R}); bool lines=Is(mb.X,cy)&&Is(mb.Right-1,cy)&&Is(cx,mb.Y)&&Is(cx,mb.Bottom-1), frame=Is(mb.X+mb.Width/2-1,mb.Y+mb.Height/2-20);
   Console.WriteLine((lines==on&&frame?"ok    ":"FEHLER ")+$"{theme}: Rahmen in Akzentfarbe, Fadenkreuz {(on?"bis zu allen Bildschirmraendern":"aus")}"); }
  // Whole screen: monitor with the mouse, without replacing the last region
  var cc=new CaptureController(new Snipnote.Settings.AppSettings()); cc.CaptureScreen(); var full=app.Windows.OfType<EditorWindow>().Single(); var mon=System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).Bounds;
  var im=((EditorCanvas)full.FindName("Surface")).Document.State.Image; bool good=im.PixelWidth==mon.Width&&im.PixelHeight==mon.Height&&typeof(CaptureController).GetField("_lastRegion",F)!.GetValue(cc) is null; Console.WriteLine((good?"ok    ":"FEHLER ")+$"ganzer Bildschirm {im.PixelWidth}x{im.PixelHeight}"); int asked=0; cc.SettingsRequested+=()=>asked++; ((System.Windows.Controls.Button)full.FindName("SettingsButton")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Console.WriteLine((asked==1?"ok    ":"FEHLER ")+"Einstellungen aus dem Editor angefordert"); full.Close();
 }}
