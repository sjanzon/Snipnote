using System; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
// Elements outside the screenshot: the picture grows along
static class P {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static byte[] Px(BitmapSource s,int x,int y){ var c=new FormatConvertedBitmap(s,PixelFormats.Bgra32,null,0); var b=new byte[4]; c.CopyPixels(new Int32Rect(x,y,1,1),b,4,0); return b; }
 static BitmapSource Decode(byte[] b)=>BitmapFrame.Create(new MemoryStream(b),BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  // Blue picture with a black strip at the right edge
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x80,0xA0,0xF0)),null,new Rect(0,0,400,200)); dc.DrawRectangle(Brushes.Black,null,new Rect(396,0,4,200)); }
  var rt=new RenderTargetBitmap(400,200,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  var w=new EditorWindow(img,new AppSettings()); w.Show(); w.Activate();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  var s=(EditorCanvas)w.FindName("Surface"); var d=s.Document; var full=new Int32Rect(0,0,400,200);
  void Drag(double x1,double y1,double x2,double y2){ s.BeginDrag(s.ToView(new Point(x1,y1))); s.ContinueDrag(s.ToView(new Point(x2,y2)),false); s.EndDrag(); }
  void Type(string t){ ((TextBox)typeof(EditorCanvas).GetField("_textBox",F)!.GetValue(s)!).Text=t; s.FinishText(); }
  void Use(EditorTool t){ s.Tool=EditorTool.Select; s.Tool=t; }
  void Shot(string n){ Idle(); var c=(FrameworkElement)w.Content; double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }
  BitmapSource Png()=>Decode(ImageExport.Encode(d.State,false)); BitmapSource Jpg()=>Decode(ImageExport.Encode(d.State,true));

  Use(EditorTool.Line); Drag(5,1,390,1); Check("Strich am Rand vergroessert nichts", d.State.Area==full); s.Undo();
  Use(EditorTool.Rectangle); s.ChangeStyle(q=>q with{Color=Colors.Red,Fill=FillMode.Color},"fill"); Drag(-60,-40,-20,-10);
  Check("waechst nach links oben", d.State.Area==new Int32Rect(-60,-40,460,240));
  var p=Png(); Check("PNG: Groesse, Element, Bild, transparent", p.PixelWidth==460&&p.PixelHeight==240&&Px(p,5,5).SequenceEqual(new byte[]{0,0,255,255})&&Px(p,60,40).SequenceEqual(Px(img,0,0))&&Px(p,200,10)[3]==0);
  var j=Jpg(); Check("JPG: neue Flaeche weiss", j.PixelWidth==460&&Px(j,200,10).Take(3).All(v=>v>=250));
  Check("Bildpunkte unveraendert", Enumerable.Range(0,200).All(i=>Px(p,60+i*2,40+i).SequenceEqual(Px(img,i*2,i))));
  Check("Kopfzeile zeigt neue Groesse", ((TextBlock)w.FindName("HeaderSize")).Text=="460 × 240");
  Drag(-40,-25,100,100); // new rectangle? No: the tool draws, so undo it right away
  s.Undo(); s.Tool=EditorTool.Select; Drag(-40,-25,100,100); Check("zurueckgeschoben: wieder Originalgroesse", d.State.Area==full); s.Undo(); Check("rueckgaengig waechst wieder", d.State.Area.Width==460); s.Undo(); Check("ohne Elemente original", d.State.Area==full);

  Use(EditorTool.Bubble); Drag(380,100,520,40); Type("Daneben"); var b=(BubbleAnnotation)s.Selected!; p=Png();
  Check("Sprechblase daneben ganz im Bild", d.State.Area.X+d.State.Area.Width>=b.Bounds.Right&&Px(p,(int)b.Bounds.Right-8-d.State.Area.X,(int)(b.Bounds.Top+b.Bounds.Height/2)-d.State.Area.Y)[3]==255);
  Use(EditorTool.Text); Drag(60,230,60,230); Type("Text darunter"); Use(EditorTool.Number); Drag(-40,100,-40,100); Use(EditorTool.Arrow); s.ChangeStyle(q=>q with{Fill=FillMode.None},"fill"); Drag(480,180,380,150); Shot("wachsen.png");
  w.WindowState=WindowState.Maximized; Idle(); s.ToggleFit(); Idle(); var ar=d.State.Area; var m=s.ToView(new Point(ar.X+ar.Width/2.0,ar.Y)); Check("Ansicht zentriert die ganze Flaeche", Math.Abs(m.X-s.ActualWidth/2)<40); w.WindowState=WindowState.Normal; Idle();

  // Pixelating across the edge of the picture: the black strip must not shine through
  Use(EditorTool.Pixelate); var before=d.State.Area; Drag(390,100,430,130); Check("Verpixeln vergroessert nichts", d.State.Area==before); p=Png(); Check("Verpixeltes scheint nicht durch", Px(p,397-d.State.Area.X,115-d.State.Area.Y).SequenceEqual(Px(p,393-d.State.Area.X,115-d.State.Area.Y))); s.Undo();

  // Cropping: back to the picture and to a region with new area
  int n=d.State.Items.Count; Use(EditorTool.Crop); Drag(0,0,400,200); s.ApplyCrop(); Check("Zuschnitt auf den Screenshot haelt", d.State.Area==full&&d.State.Image.PixelWidth==400&&Png().PixelWidth==400);
  var ci=d.State.Items.Select((x,i)=>(x,i)).First(t=>t.x is LineAnnotation).x; s.Tool=EditorTool.Select; s.BeginDrag(s.ToView(new Point(390,153))); Check("Pfeil gewaehlt", s.Selected==ci); s.ContinueDrag(s.ToView(new Point(390,153)),false); s.EndDrag(); Check("Anklicken vergroessert nicht", d.State.Area==full);
  Drag(390,153,385,153); Check("Verschieben zeigt ihn wieder ganz", d.State.Area.Width>400); s.Undo(); s.Undo(); Check("Zuschnitt rueckgaengig", d.State.Items.Count==n&&d.State.Area==before);
  Use(EditorTool.Crop); Drag(300,-5000,5000,5000); s.ApplyCrop(); Check("Zuschnitt mit neuer Flaeche", d.State.Image.PixelWidth==before.X+before.Width-300&&d.State.Image.PixelHeight==before.Height&&d.State.Area.Width==d.State.Image.PixelWidth); p=Png(); Check("Pixel nach Zuschnitt", Px(p,10,-before.Y+20).SequenceEqual(Px(img,310,20))&&Px(p,p.PixelWidth-2,p.PixelHeight-2)[3]==0); Shot("zugeschnitten.png"); s.Undo();
  s.Rotate(true); var r1=d.State.Area; Check("Drehen behaelt alles", r1.Width>200&&r1.Height>400&&d.State.Items.Count==n); s.Undo();
  Use(EditorTool.Rectangle); Drag(0,0,20000,10); Check("Groesse begrenzt", d.State.Area.Width<=400+6000); s.Undo();
  Console.WriteLine("Fehlgeschlagen: "+fails); Environment.Exit(fails); return 0;
 }}
