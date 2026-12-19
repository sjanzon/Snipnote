using System; using System.IO; using System.Linq; using System.Threading.Tasks; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
// Deliberately writes nothing to the clipboard: in the window, only a region without text is read.
static class P {
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static BitmapSource Image(Brush back,Brush fore,double size,params string[] lines){
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(back,null,new Rect(0,0,700,360)); for(int i=0;i<lines.Length;i++) dc.DrawText(new FormattedText(lines[i],System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,fore,1),new Point(30,20+i*60)); }
  var rt=new RenderTargetBitmap(700,360,96,96,PixelFormats.Pbgra32); rt.Render(dv); var img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze(); return img; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  T Wait<T>(Task<T> t){ var f=new DispatcherFrame(); t.ContinueWith(_=>f.Continue=false); Dispatcher.PushFrame(f); return t.GetAwaiter().GetResult(); }
  string Read(EditorState s,Int32Rect? r=null){ var t=Wait(TextRecognition.ReadAsync(s,r??s.Area)); Console.WriteLine("       gelesen: "+(t?.Replace("\r\n"," | ")??"null")); return t??""; }
  string[] lines=["Grüße aus Köln, schöne Straße","Rechnung 4711 über 89,90 Euro","Geheimes Passwort"]; var all=string.Join("\r\n",lines);
  SynchronizationContext();
  Check("schwarz auf weiss, 14 px", Read(new EditorState(Image(Brushes.White,Brushes.Black,14,lines),[]))==all);
  Check("hell auf dunkel, 14 px", Read(new EditorState(Image(new SolidColorBrush(Color.FromRgb(30,30,30)),Brushes.Gainsboro,14,lines),[]))==all);
  Check("kleine Schrift, 12 px", Read(new EditorState(Image(Brushes.White,Brushes.DimGray,12,lines),[]))==all);
  var state=new EditorState(Image(Brushes.White,Brushes.Black,18,lines),[]);
  Check("nur der Bereich", Read(state,new Int32Rect(20,75,400,40))==lines[1]);
  Check("knapper Ausschnitt", Read(state,new Int32Rect(28,82,79,22)).StartsWith("Rechnung"));
  var style=new AnnotationStyle(Colors.Black,20,FillMode.Erase); var secret=new Rect(20,135,300,40);
  foreach(var (n,item) in new (string,Annotation)[]{("entfernt",new BoxAnnotation(style,BoxKind.Rectangle,secret)),("verpixelt",new BoxAnnotation(style with{Fill=FillMode.None},BoxKind.Pixelate,secret))}){
   var t=Read(state with{Items=[item]}); Check(n+" ist nicht lesbar", t.Contains("Rechnung")&&!t.Contains("Geheim")&&!t.Contains("Passwort")); }
  Check("Text neben dem Screenshot", Read(state with{Items=[new TextAnnotation(new AnnotationStyle(Colors.Black,24,FillMode.None),new Point(-250,100),"Daneben")]}).Contains("Daneben"));
  Check("leere Flaeche", Read(state,new Int32Rect(450,250,200,80))=="");
  Check("winziger Bereich", Read(state,new Int32Rect(690,350,3,3))=="");
  Check("sehr breites Bild", Read(new EditorState(new TransformedBitmap(state.Image,new ScaleTransform(16,2)),[]))is not null);

  var w=new EditorWindow(state.Image,new AppSettings()); w.Show(); w.Activate();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  void Shot(string n){ Idle(); var c=(FrameworkElement)w.Content; double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }
  var s=(EditorCanvas)w.FindName("Surface"); var button=(RadioButton)w.FindName("OcrButton"); var bar=(FrameworkElement)w.FindName("OcrOptions"); var msg=(FrameworkElement)w.FindName("Message");
  Check("Leiste anfangs aus", button.IsChecked==false&&!bar.IsVisible);
  button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Idle(); Check("Knopf schaltet ein", s.Tool==EditorTool.Ocr&&button.IsChecked==true&&bar.IsVisible);
  Int32Rect? asked=null; s.OcrRequested+=r=>asked=r;
  s.BeginDrag(s.ToView(new Point(450,250))); s.ContinueDrag(s.ToView(new Point(900,340)),false); Shot("aufziehen.png"); s.EndDrag();
  Check("Bereich endet am Bildrand", asked==new Int32Rect(450,250,250,90)); Check("kein Element, kein Rueckgaengig", s.Document.State.Items.Count==0&&!s.Document.CanUndo);
  for(int i=0;i<100&&!msg.IsVisible;i++) Wait(Task.Delay(50).ContinueWith(_=>0));
  Check("Meldung: kein Text", msg.IsVisible&&((TextBlock)w.FindName("MessageText")).Text=="Kein Text erkannt");
  asked=null; s.BeginDrag(s.ToView(new Point(100,100))); s.EndDrag(); Check("Klick allein liest nichts", asked is null);
  w.Width=880; w.Height=520; Shot("klein.png");
  double X(FrameworkElement e)=>e.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)).X; var size=(FrameworkElement)w.FindName("HeaderSize"); Check($"Kopfzeile passt ({X(size)+size.ActualWidth:0} < {X(button):0})", X(size)+size.ActualWidth+8<X(button)&&X(size)>X((FrameworkElement)w.FindName("ZoomButton"))+90);
  button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Idle(); Check("Knopf schaltet aus", s.Tool==EditorTool.Select&&button.IsChecked==false&&!bar.IsVisible);
  w.Close(); Console.WriteLine("Fehlgeschlagen: "+fails); return fails;
 }
 static void SynchronizationContext()=>System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
}
