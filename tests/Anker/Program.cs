using System; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
static class P {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()) dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xEE,0xF1,0xF6)),null,new Rect(0,0,900,480));
  var rt=new RenderTargetBitmap(900,480,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  var w=new EditorWindow(img,new AppSettings()); w.Show(); w.Activate();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  var s=(EditorCanvas)w.FindName("Surface"); var d=s.Document; bool On(string n)=>((RadioButton)w.FindName(n)).IsChecked==true;
  void Shot(string n){ Idle(); var c=(FrameworkElement)w.Content; double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }
  var shapes=new[]{BubbleShape.Rounded,BubbleShape.Oval,BubbleShape.Cloud}; var tails=new[]{BubbleTail.Wedge,BubbleTail.Line,BubbleTail.Dots};
  for(int i=0;i<3;i++) for(int j=0;j<3;j++){ s.Tool=EditorTool.Select; s.Tool=EditorTool.Bubble; s.ChangeBubbleShape(shapes[i]); s.ChangeBubbleTail(tails[j]); s.ChangeStyle(q=>i switch{0=>q.WithBackground(Colors.White),1=>q.WithBackground(Color.FromRgb(0xE5,0x48,0x4D)),_=>q.WithBackground(null) with{Color=Colors.Black}},"fill");
   double x=60+j*290,y=130+i*150; s.BeginDrag(s.ToView(new Point(x,y))); s.ContinueDrag(s.ToView(new Point(x+110,y-80)),false); s.EndDrag(); ((TextBox)typeof(EditorCanvas).GetField("_textBox",F)!.GetValue(s)!).Text=shapes[i]+" "+tails[j]; s.FinishText(); }
  Check("9 Kombinationen", d.State.Items.OfType<BubbleAnnotation>().Select(b=>(b.Shape,b.Tail)).Distinct().Count()==9); Shot("alle.png");
  var sel=(BubbleAnnotation)s.Selected!; s.ChangeBubbleTail(BubbleTail.Line); var n=(BubbleAnnotation)s.Selected!; Check("Anker nachtraeglich aenderbar", n.Tail==BubbleTail.Line&&n.Tip==sel.Tip&&(n.Position-sel.Position).Length<0.01&&On("TailLine"));
  s.ChangeBubbleShape(BubbleShape.Oval); Check("Strich bleibt beim Formwechsel", ((BubbleAnnotation)s.Selected!).Tail==BubbleTail.Line);
  s.ChangeBubbleTail(BubbleTail.Wedge); s.ChangeBubbleShape(BubbleShape.Cloud); Check("Wolke bekommt Blasen", ((BubbleAnnotation)s.Selected!).Tail==BubbleTail.Dots&&On("TailDots")&&On("ShapeCloud")); s.Undo(); Check("ein Undo-Schritt", d.State.Items[^1] is BubbleAnnotation{Shape:BubbleShape.Oval,Tail:BubbleTail.Wedge});
  s.Tool=EditorTool.Select; s.Tool=EditorTool.Bubble; s.ChangeBubbleShape(BubbleShape.Rounded); s.ChangeBubbleShape(BubbleShape.Cloud); Check("Leiste folgt ohne Auswahl", On("ShapeCloud")&&On("TailDots"));
  var ln=(BubbleAnnotation)d.State.Items.First(i=>i is BubbleAnnotation{Tail:BubbleTail.Line}); var c0=new Point(ln.Bounds.X+ln.Bounds.Width/2,ln.Bounds.Y+ln.Bounds.Height/2); Check("Strich anklickbar", ln.HitTest(ln.Tip+(c0-ln.Tip)*0.2,5));
  s.Tool=EditorTool.Select; s.BeginDrag(s.ToView(c0)); s.EndDrag(); w.Width=880; w.Height=520; Shot("klein.png"); var bar=(FrameworkElement)w.FindName("OptionsBar"); var t=bar.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)); double cw=((FrameworkElement)w.Content).ActualWidth; Check($"Optionsleiste passt ({t.X:0}..{t.X+bar.ActualWidth:0} von {cw:0}, gewuenscht {bar.DesiredSize.Width-80:0})", t.X>=66&&t.X+bar.ActualWidth<=cw-10&&bar.ActualWidth>=((FrameworkElement)VisualTreeHelper.GetChild(bar,0)).DesiredSize.Width-0.5);
  var del=(FrameworkElement)w.FindName("DeleteOption"); var dp=del.TransformToAncestor(bar).Transform(new Point(0,0)); Check("Papierkorb sichtbar", dp.X+del.ActualWidth<=bar.ActualWidth);
  Console.WriteLine("Fehlgeschlagen: "+fails); Environment.Exit(fails); return 0;
 }}
