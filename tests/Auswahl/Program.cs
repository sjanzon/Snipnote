using System; using System.IO; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Controls; using System.Windows.Controls.Primitives; using System.Windows.Input; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Capture; using Snipnote.Settings; using Snipnote.Shared;
// Window that asks what to do with a capture. Never touches the clipboard.
static class P {
 [DllImport("user32.dll")] static extern bool GetWindowRect(nint h,out R r);
 struct R { public int L,T,Rr,B; }
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  foreach(var (language,theme) in new[]{(AppLanguage.German,AppTheme.Light),(AppLanguage.English,AppTheme.Dark),(AppLanguage.German,AppTheme.Nord)}){
   Strings.Use(language); bool de=language==AppLanguage.German; Console.WriteLine($"-- {language} {theme}");
   AfterCapture? chosen=null; bool openAtChoice=false;
   ChoiceWindow Open(){ chosen=null; var w=new ChoiceWindow(theme); w.Chosen+=c=>{ chosen=c; openAtChoice=w.IsVisible; }; w.Show(); w.Activate(); w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); return w; }
   void Press(ChoiceWindow w,Key k)=>w.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,k){RoutedEvent=Keyboard.PreviewKeyDownEvent});
   void Click(ChoiceWindow w,string n)=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

   var c=Open(); GetWindowRect(new WindowInteropHelper(c).Handle,out var r); var area=System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
   Check($"liegt ganz auf dem Bildschirm ({r.L},{r.T} {r.Rr-r.L}x{r.B-r.T})", r.L>=area.Left&&r.T>=area.Top&&r.Rr<=area.Right&&r.B<=area.Bottom&&r.Rr-r.L>100);
   var at=System.Windows.Forms.Cursor.Position; at.X=Math.Clamp(at.X,area.Left,area.Right); at.Y=Math.Clamp(at.Y,area.Top,area.Bottom); /* may be above the taskbar */ int dx=Math.Max(0,Math.Max(r.L-at.X,at.X-r.Rr)), dy=Math.Max(0,Math.Max(r.T-at.Y,at.Y-r.B)); Check($"liegt am Mauszeiger ({at.X},{at.Y})", dx<=20&&dy<=20);
   Check("Bearbeiten hat den Fokus", ((Button)c.FindName("EditButton")).IsFocused);
   var e=(FrameworkElement)c.Content; var rt=new RenderTargetBitmap((int)(c.ActualWidth*2),(int)(c.ActualHeight*2),192,192,PixelFormats.Pbgra32); rt.Render(e); var enc=new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rt)); using(var o=File.Create(Path.Combine(a[0],$"{language}-{theme}.png"))) enc.Save(o);
   Click(c,"EditButton"); Check("Bearbeiten, Fenster ist vorher zu", chosen==AfterCapture.Editor&&!openAtChoice);
   Click(Open(),"CopyButton"); Check("Kopieren", chosen==AfterCapture.Copy);
   c=Open(); Click(c,"DiscardButton"); Check("Verwerfen", chosen==null&&!c.IsVisible);
   c=Open(); Press(c,Key.Escape); Check("Esc verwirft", chosen==null&&!c.IsVisible);
   Press(Open(),de?Key.B:Key.E); Check("Taste zum Bearbeiten", chosen==AfterCapture.Editor);
   Press(Open(),de?Key.K:Key.C); Check("Taste zum Kopieren", chosen==AfterCapture.Copy);
  }
  Console.WriteLine("Fehlgeschlagen: "+fails); return fails;
 }}
