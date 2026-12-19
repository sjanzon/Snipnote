using System; using System.IO; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
static class P {
 [STAThread] static void Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(Brushes.White,null,new Rect(0,0,700,360)); dc.DrawText(new FormattedText("Beispielbild",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),40,Brushes.DimGray,1),new Point(230,140)); }
  var rt=new RenderTargetBitmap(700,360,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  // Backdrop so that nothing of the desktop behind the test window is captured
  var back=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,WindowState=WindowState.Maximized,Background=Brushes.SlateGray,ShowInTaskbar=false,Topmost=true}; back.Show();
  foreach(var mode in new[]{"Light","Dark"}){
   var w=new EditorWindow(img,new AppSettings());
#pragma warning disable WPF0001
   w.ThemeMode=mode=="Dark"?ThemeMode.Dark:ThemeMode.Light;
#pragma warning restore WPF0001
   w.Topmost=true; w.Show(); w.Activate();
   void Wait(int ms){ var f=new DispatcherFrame(); var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)}; t.Tick+=(_,_)=>{t.Stop(); f.Continue=false;}; t.Start(); Dispatcher.PushFrame(f); }
   Wait(700);
   var s=(EditorCanvas)w.FindName("Surface"); s.Tool=EditorTool.Rectangle; s.BeginDrag(s.ToView(new Point(200,120))); s.ContinueDrag(s.ToView(new Point(480,220)),false); s.EndDrag(); Wait(200);
   void Shot(string n){ var root=(FrameworkElement)w.Content; var p=root.PointToScreen(new Point(0,0)); var q=root.PointToScreen(new Point(root.ActualWidth,root.ActualHeight)); int m=w.WindowState==WindowState.Maximized?0:24;
     using var b=new System.Drawing.Bitmap((int)(q.X-p.X)+2*m,(int)(q.Y-p.Y)+2*m); using(var g=System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen((int)p.X-m,(int)p.Y-m,0,0,b.Size); b.Save(Path.Combine(a[0],n)); }
   Shot(mode+".png");
   // Even at the minimum width, the size of a large picture fits between the two groups of buttons
   { var head=(TextBlock)w.FindName("HeaderSize"); var (ow,ot)=(w.Width,head.Text); head.Text="13840 × 12160"; w.Width=w.MinWidth; Wait(200); var gr=(Grid)head.Parent; double room=gr.ColumnDefinitions[1].ActualWidth; Console.WriteLine((room>=head.DesiredSize.Width+16?"ok    ":"FEHLER ")+$"Bildgroesse passt bei Breite {w.ActualWidth:0}: {head.DesiredSize.Width:0} von {room:0}"); Shot(mode+"-schmal.png");
     bool L(string n)=>((ContentControl)w.FindName(n)).Content!=null; void Check(string n,bool ok)=>Console.WriteLine((ok?"ok    ":"FEHLER ")+n);
     Check("schmal: nur Einstellungen ohne Text",!L("SettingsButton")&&L("SaveButton")&&L("CopyButton")&&L("OcrButton"));
     head.Text="1384000000 × 1216000000"; w.Width=w.MinWidth+1; Wait(200); Check("sehr lange Angabe: weitere Texte weg, passt",!L("SaveButton")&&L("OcrButton")&&gr.ColumnDefinitions[1].ActualWidth>=head.DesiredSize.Width+16);
     head.Text="13840 × 12160"; w.Width=1050; Wait(200); Check("breit: alle Texte da",L("SettingsButton")&&L("SaveButton")&&gr.ColumnDefinitions[1].ActualWidth>=head.DesiredSize.Width+16); Shot(mode+"-breit.png"); head.Text=ot; w.Width=ow; Wait(200); }
   if(mode=="Light"){ w.WindowState=WindowState.Maximized; Wait(700); var root=(FrameworkElement)w.Content; var wa=System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea; Console.WriteLine($"Maximiert: {root.PointToScreen(new Point(0,0))} bis {root.PointToScreen(new Point(root.ActualWidth,root.ActualHeight))}, Arbeitsbereich {wa}"); w.WindowState=WindowState.Normal; Wait(400); Console.WriteLine($"Rand danach: {root.Margin}"); }
   while(s.Document.CanUndo) s.Undo(); w.Close();
  }
  back.Close();
 }}
