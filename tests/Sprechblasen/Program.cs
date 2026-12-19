using System; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
static class P {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xEE,0xF1,0xF6)),null,new Rect(0,0,960,480)); }
  var rt=new RenderTargetBitmap(960,480,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  var w=new EditorWindow(img,new AppSettings()); w.Show(); w.Activate();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  var s=(EditorCanvas)w.FindName("Surface"); var d=s.Document;
  void Type(string t){ var b=(TextBox)typeof(EditorCanvas).GetField("_textBox",F)!.GetValue(s)!; b.Text=t; Idle(); }
  void Bubble(BubbleShape sh,double tx,double ty,double x,double y,string t){ s.Tool=EditorTool.Select; s.Tool=EditorTool.Bubble; s.ChangeBubbleShape(sh); s.BeginDrag(s.ToView(new Point(tx,ty))); s.ContinueDrag(s.ToView(new Point(x,y)),false); s.EndDrag(); Type(t); s.FinishText(); }
  void Text(Color? bg,Color? border,double x,double y,string t){ s.Tool=EditorTool.Select; s.Tool=EditorTool.Text; s.ChangeStyle(q=>q.WithBackground(bg) with{Border=border},"fill"); s.BeginDrag(s.ToView(new Point(x,y))); s.EndDrag(); Type(t); s.FinishText(); }
  void Shot(string n){ Idle(); var c=(FrameworkElement)w.Content; double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }
  Color red=Color.FromRgb(0xE5,0x48,0x4D),yellow=Color.FromRgb(0xF9,0xC8,0x2B),blue=Color.FromRgb(0x2F,0x6F,0xEB); Text(null,null,40,40,"Ohne Rahmen"); Text(null,blue,40,90,"Mit Rahmen"); Check("Text mit Rahmen", s.Selected is TextAnnotation{Style:{Background:null,Border:not null}}); Text(yellow,blue,40,150,"Mehrere\nZeilen"); Text(red,null,40,230,"Gefuellt"); Check("Schrift bleibt lesbar", s.Selected!.Style.Color==Colors.White); Shot("text.png");
  Bubble(BubbleShape.Rounded,230,200,330,80,"Eckig"); Bubble(BubbleShape.Oval,430,200,540,80,"Ovale Blase"); Bubble(BubbleShape.Cloud,680,220,760,90,"Wolke"); Shot("weiss.png");
  s.ChangeStyle(q=>q.WithBackground(blue),"color");
  Bubble(BubbleShape.Cloud,260,440,380,320,"Kurz"); Bubble(BubbleShape.Cloud,520,450,700,340,"Wolke mit mehreren\nZeilen und etwas\nlaengerem Text");
  Bubble(BubbleShape.Oval,900,460,880,300,"Ja"); Shot("blasen.png");
  var b0=(BubbleAnnotation)s.Selected!; var c0=new Point(b0.Bounds.X+b0.Bounds.Width/2,b0.Bounds.Y+b0.Bounds.Height/2); int n=d.State.Items.Count;
  s.ChangeBubbleShape(BubbleShape.Cloud); var b1=(BubbleAnnotation)s.Selected!; var c1=new Point(b1.Bounds.X+b1.Bounds.Width/2,b1.Bounds.Y+b1.Bounds.Height/2);
  Check("Form nachtraeglich aenderbar, Mitte bleibt", b1.Shape==BubbleShape.Cloud&&(c1-c0).Length<0.01&&b1.Text=="Ja"&&d.State.Items.Count==n&&(b1.Tip-b0.Tip).Length==0);
  s.Undo(); Check("rueckgaengig", d.State.Items[^1] is BubbleAnnotation{Shape:BubbleShape.Oval});
  // Selecting takes the shape over into the bar
  s.Tool=EditorTool.Select; var r0=(BubbleAnnotation)d.State.Items.First(i=>i is BubbleAnnotation); s.BeginDrag(s.ToView(new Point(r0.Bounds.X+5,r0.Bounds.Y+5))); s.EndDrag(); Check("Leiste zeigt Form der Auswahl", ((RadioButton)w.FindName("ShapeRounded")).IsChecked==true);
  // The drawing stays inside the rectangle of the cloud
  foreach(var cl in d.State.Items.OfType<BubbleAnnotation>().Where(i=>i.Shape==BubbleShape.Cloud)){ var g=((Geometry)typeof(BubbleAnnotation).GetMethod("CreateCloud",F)!.Invoke(cl,new object[]{cl.Bounds})!).Bounds; var o=cl.Bounds; o.Inflate(1,1); Check($"Wolke im Rahmen ({cl.Text.Length} Zeichen)", o.Contains(g)); }
  w.Width=820; w.Height=520; Shot("klein.png"); var bar=(FrameworkElement)w.FindName("OptionsBar"); var t=bar.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)); Check($"Optionsleiste passt ({t.X:0}..{t.X+bar.ActualWidth:0})", t.X>=60&&t.X+bar.ActualWidth<=870);
  Console.WriteLine("Fehlgeschlagen: "+fails); Environment.Exit(fails); return 0;
 }}
