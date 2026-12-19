using System; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
static class P {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static byte[] Px(BitmapSource s,int x,int y){ var c=new FormatConvertedBitmap(s,PixelFormats.Bgra32,null,0); var b=new byte[4]; c.CopyPixels(new Int32Rect(x,y,1,1),b,4,0); return b; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(Brushes.White,null,new Rect(0,0,900,500)); for(int i=0;i<20;i++) dc.DrawText(new FormattedText("Beispieltext fuer den Editor, Zeile "+i+" mit einigen Woertern und Zahlen 12345",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),15,Brushes.Black,1),new Point(30,15+i*24)); dc.DrawRectangle(Brushes.Blue,null,new Rect(880,0,20,20)); }
  var rt=new RenderTargetBitmap(900,500,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  var w=new EditorWindow(img,new AppSettings()); w.Show(); w.Activate();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  var s=(EditorCanvas)w.FindName("Surface"); var d=s.Document;
  void Drag(double x1,double y1,double x2,double y2){ s.BeginDrag(s.ToView(new Point(x1,y1))); s.ContinueDrag(s.ToView(new Point((x1+x2)/2,(y1+y2)/2)),false); s.ContinueDrag(s.ToView(new Point(x2,y2)),false); s.EndDrag(); }
  void Click(double x,double y){ s.BeginDrag(s.ToView(new Point(x,y))); s.EndDrag(); }
  TextBox? Box()=>(TextBox?)typeof(EditorCanvas).GetField("_textBox",F)!.GetValue(s);
  void Type(string t){ Box()!.Text=t; Idle(); }
  void Shot(string n){ Idle(); var c=(FrameworkElement)w.Content; double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }

  s.Tool=EditorTool.Text; Click(560,40); Check("Textfeld offen", Box()!=null && d.State.Items.Count==0); Type("Hallo Welt\r\nzweite Zeile"); Shot("tippen.png"); s.FinishText();
  Check("Text uebernommen", s.Selected is TextAnnotation{Text:"Hallo Welt\nzweite Zeile"} && Box()==null);
  Shot("nachtippen.png");
  Click(565,45); Check("Klick auf Text bearbeitet", Box()!=null); Type("Geaendert"); s.FinishText(); Check("ein Element, neuer Text", d.State.Items.Count==1 && d.State.Items[0] is TextAnnotation{Text:"Geaendert"});
  s.Undo(); Check("Textaenderung rueckgaengig", d.State.Items[0] is TextAnnotation{Text:"Hallo Welt\nzweite Zeile"});
  Click(700,400); s.FinishText(); Check("leerer Text verschwindet", d.State.Items.Count==1);
  s.Tool=EditorTool.Bubble; Drag(200,150,420,80); Type("Schau mal hier"); s.FinishText(); Check("Sprechblase", s.Selected is BubbleAnnotation b && (b.Tip-new Point(200,150)).Length<1);
  Drag(200,150,220,190); Check("Spitze verschiebbar", s.Selected is BubbleAnnotation b2 && (b2.Tip-new Point(220,190)).Length<1 && d.State.Items.Count==2);
  s.ChangeStyle(q=>q.WithBackground(Color.FromRgb(0xF9,0xC8,0x2B)),"color");
  s.Tool=EditorTool.Number; s.ChangeStyle(q=>q with{Background=Color.FromRgb(0x2F,0x6F,0xEB)},"color"); Click(600,200); Click(650,200); Click(700,200);
  Check("Nummern 1-3", d.State.Items.OfType<NumberAnnotation>().Select(n=>n.Number).SequenceEqual(new[]{1,2,3}));
  s.Tool=EditorTool.Select; Click(650,200); s.DeleteSelected(); Check("Nummern ruecken auf", d.State.Items.OfType<NumberAnnotation>().Select(n=>n.Number).SequenceEqual(new[]{1,2})); s.Undo(); Check("und zurueck", d.State.Items.OfType<NumberAnnotation>().Count()==3);

  s.Tool=EditorTool.Marker; Drag(30,255,330,277); var o=EditorRenderer.Render(d.State,false); var p=Px(o,329,257); Check("Marker faerbt Weiss gelb", p[2]>240&&p[0]<130);
  bool dark=false; for(int x=30;x<330;x++) for(int y=256;y<276;y++) if(Px0(o,x,y)<20) {dark=true;break;} Check("Schwarz bleibt schwarz", dark);
  s.Tool=EditorTool.Pixelate; Drag(30,300,330,372); o=EditorRenderer.Render(d.State,false); var q1=Px(o,30,300); Check("Block einfarbig", Enumerable.Range(0,144).All(i=>Px(o,30+i%12,300+i/12).SequenceEqual(q1)));
  Check("ausserhalb unveraendert", Enumerable.Range(0,72).All(y=>Px(o,331,300+y).SequenceEqual(Px(img,331,300+y))));
  // A removed area must not reappear underneath pixelation
  s.Tool=EditorTool.Rectangle; s.ChangeStyle(q=>q with{Fill=FillMode.Erase},"fill"); Drag(400,300,500,360); s.Tool=EditorTool.Pixelate; Drag(400,300,500,360); Check("entfernt bleibt entfernt", Px(EditorRenderer.Render(d.State,false),450,330)[3]==0); s.Undo(); s.Undo();
  var sw=System.Diagnostics.Stopwatch.StartNew(); for(int i=0;i<20;i++) EditorRenderer.Render(d.State,false); Console.WriteLine($"Rendern mit Effekten: {sw.ElapsedMilliseconds/20.0} ms");
  s.Tool=EditorTool.Text; s.ChangeStyle(q=>q.WithBackground(q.Color),"fill"); Click(560,330); Type("Mit Hintergrund"); s.FinishText(); Shot("alles.png");

  int n=d.State.Items.Count; s.Tool=EditorTool.Crop; Drag(20,10,860,450); Check("Zuschnitt wartet", s.HasCrop && d.State.Image.PixelWidth==900); Shot("zuschnitt.png");
  var arrowBefore=((NumberAnnotation)d.State.Items.First(i=>i is NumberAnnotation)).Center; s.ApplyCrop();
  Check("zugeschnitten 840x440", d.State.Image.PixelWidth==840&&d.State.Image.PixelHeight==440&&d.State.Items.Count==n && s.Tool==EditorTool.Select);
  Check("Elemente wandern mit", (((NumberAnnotation)d.State.Items.First(i=>i is NumberAnnotation)).Center-(arrowBefore-new Vector(20,10))).Length<0.01);
  Check("Pixel stimmen", Enumerable.Range(0,200).All(i=>Px(d.State.Image,i,i).SequenceEqual(Px(img,i+20,i+10))));
  s.Undo(); Check("Zuschnitt rueckgaengig", d.State.Image.PixelWidth==900); Check("Anzeige 900 x 500", ((TextBlock)w.FindName("HeaderSize")).Text=="900 × 500");
  s.Tool=EditorTool.Crop; Drag(-50,-50,2000,2000); s.ApplyCrop(); Check("Zuschnitt auf Bild begrenzt", d.State.Image.PixelWidth==900&&d.State.Image.PixelHeight==500); s.Undo();
  s.Rotate(true); Check("rechts gedreht: blaue Ecke unten rechts", d.State.Image.PixelWidth==500&&Px(d.State.Image,495,895).SequenceEqual(new byte[]{255,0,0,255}));
  var m=(BoxAnnotation)d.State.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Highlight}); Check("Marker mitgedreht", m.Box==new Rect(500-277,30,22,300)); Shot("gedreht.png");
  s.Rotate(false); Check("zurueckgedreht pixelgleich", Enumerable.Range(0,400).All(i=>Px(d.State.Image,i*2,i).SequenceEqual(Px(img,i*2,i))) && ((BoxAnnotation)d.State.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Highlight})).Box==new Rect(30,255,300,22));
  s.Tool=EditorTool.Rotate; Idle(); var ro=(Panel)w.FindName("RotateOptions"); var rot=ro.Children.OfType<Button>().ToList(); var sl=(Slider)w.FindName("AngleSlider");
  void Press(Button b){ b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Idle(); } var blue=new byte[]{255,0,0,255};
  Check("Drehleiste sichtbar", ro.IsVisible&&rot.Count==6); Press(rot[0]); Check("gegen Uhrzeigersinn: blaue Ecke oben links", Px(d.State.Image,5,5).SequenceEqual(blue)); Press(rot[1]); Check("im Uhrzeigersinn dreht zurueck", d.State.Image.PixelWidth==900);
  Press(rot[2]); Check("180 Grad: blaue Ecke unten links, Marker dabei", Px(d.State.Image,5,495).SequenceEqual(blue) && ((BoxAnnotation)d.State.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Highlight})).Box==new Rect(570,223,300,22)); s.Undo();
  var hm=(BoxAnnotation)d.State.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Highlight}); BoxAnnotation Hm()=>(BoxAnnotation)d.State.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Highlight}); var orig=d.State;
  Press(rot[3]); Check("horizontal gespiegelt, Marker dabei", Px(d.State.Image,5,5).SequenceEqual(blue)&&Enumerable.Range(0,500).All(i=>Px(d.State.Image,899-i,i).SequenceEqual(Px(orig.Image,i,i)))&&Hm().Box==new Rect(570,255,300,22)); Shot("gespiegelt.png");
  Press(rot[3]); Check("zweimal gespiegelt wie vorher", Enumerable.Range(0,500).All(i=>Px(d.State.Image,i,i).SequenceEqual(Px(orig.Image,i,i)))&&Hm().Box==hm.Box); s.Undo(); s.Undo();
  Press(rot[4]); Check("vertikal gespiegelt, Marker dabei", Px(d.State.Image,895,495).SequenceEqual(blue)&&Enumerable.Range(0,500).All(i=>Px(d.State.Image,i,499-i).SequenceEqual(Px(orig.Image,i,i)))&&Hm().Box==new Rect(30,223,300,22)); s.Undo();
  sl.Value=20; Idle(); var tilt=d.State.Image; Press(rot[3]); var mir=d.State.Image; int same=Enumerable.Range(0,700).Count(i=>{ var a1=Px(tilt,100+i,i); var b1=Px(mir,tilt.PixelWidth-101-i,i); return (a1[3]>128)==(b1[3]>128); }); Check($"schraeg gespiegelt: Winkel kehrt sich um ({same}/700)", sl.Value==-20&&mir.PixelWidth==tilt.PixelWidth&&same>=695); s.Undo(); s.Undo(); Check("Spiegeln rueckgaengig", ReferenceEquals(d.State,orig));
  var start=d.State; for(int i=1;i<=20;i++){ sl.Value=i; Idle(); } double ra=20*Math.PI/180; Check("20 Grad: Groesse waechst", d.State.Image.PixelWidth==(int)Math.Ceiling(900*Math.Cos(ra)+500*Math.Sin(ra)) && d.State.Image.PixelHeight==(int)Math.Ceiling(900*Math.Sin(ra)+500*Math.Cos(ra)) && sl.Value==20);
  Check("Ecken durchsichtig, in JPG weiss", Px(EditorRenderer.Render(d.State,false),2,2)[3]==0 && Px(EditorRenderer.Render(d.State,true),2,2).SequenceEqual(new byte[]{255,255,255,255})); Shot("frei gedreht.png");
  var direct=ImageTransforms.RotateFreely(start,20).Image; Check("Reglerweg ohne Qualitaetsverlust", Enumerable.Range(0,600).All(i=>Px(direct,200+i,i).SequenceEqual(Px(d.State.Image,200+i,i))));
  Press(rot[1]); Check("Viertel zaehlt zum Winkel dazu", sl.Value==110 && d.State.Image.PixelWidth==direct.PixelHeight); s.Undo();
  s.Undo(); Idle(); Check("Regler ist ein Schritt, Elemente zurueck", ReferenceEquals(d.State,start)&&sl.Value==0); s.Redo(); Idle(); Check("Wiederholen setzt den Regler", sl.Value==20);
  Press(rot[5]); Check("Zuruecksetzen auf 0", ReferenceEquals(d.State,start)&&sl.Value==0);
  sl.Value=90; Idle(); Check("90 Grad per Regler pixelgleich", d.State.Image.PixelWidth==500&&d.State.Image.PixelHeight==900&&Px(d.State.Image,495,895).SequenceEqual(blue)&&Px(d.State.Image,499,899).SequenceEqual(blue)); s.Undo();
  sl.Value=20; Idle(); s.Tool=EditorTool.Rectangle; Drag(300,300,400,400); int cnt=d.State.Items.Count; s.Tool=EditorTool.Rotate; Idle(); Check("neues Element beendet die alte Drehung", cnt==1&&sl.Value==0); sl.Value=5; Idle(); Check("Element ist im Bild", d.State.Items.IsEmpty && d.State.Rotation!.Base.Items.Count==1); s.Undo(); s.Undo(); s.Undo(); Check("alles zurueck", ReferenceEquals(d.State,start));
  s.Tool=EditorTool.Crop; Idle(); var sc=(Slider)w.FindName("ScaleSlider"); var wb=(TextBox)w.FindName("WidthBox"); var hb=(TextBox)w.FindName("HeightBox"); var so=(FrameworkElement)w.FindName("ScaleOptions");
  Check("Skalieren sichtbar", so.IsVisible&&wb.Text=="900"&&hb.Text=="500"&&sc.Value==100);
  for(int i=95;i>=50;i-=5){ sc.Value=i; Idle(); } var half=d.State; Check("50 %: 450 x 250, Elemente bleiben", half.Area==new Int32Rect(0,0,450,250)&&half.Items.Count==start.Items.Count&&wb.Text=="450"&&hb.Text=="250"&&half.Image.Format==start.Image.Format);
  var ma=(BoxAnnotation)half.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Highlight}); var nu=(NumberAnnotation)half.Items.First(i=>i is NumberAnnotation); Check("Elemente skaliert", ma.Box==new Rect(15,128,150,10)&&nu.Style.Size==10&&(nu.Center-new Point(300,100)).Length<0.01); Shot("skaliert.png");
  Check("Rand bleibt deckend weiss", Px(half.Image,0,0).SequenceEqual(new byte[]{255,255,255,255})&&Px(half.Image,0,249).SequenceEqual(new byte[]{255,255,255,255})&&Px(half.Image,449,0).SequenceEqual(blue));
  var px=(BoxAnnotation)half.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Pixelate}); foreach(var f in new[]{0.1,0.33,0.5,1.1,1.75,2}){ var b0=(BoxAnnotation)start.Items.First(i=>i is BoxAnnotation{Kind:BoxKind.Pixelate}); var b1=(BoxAnnotation)b0.Scale(f); if(b1.Box.Left>b0.Box.Left*f+0.01||b1.Box.Right<b0.Box.Right*f-0.01||b1.Box.Top>b0.Box.Top*f+0.01||b1.Box.Bottom<b0.Box.Bottom*f-0.01||b1.Style.Size<b0.Style.Size*f) Check("Verpixeln deckt bei "+f, false); }
  s.ScaleImage(1); Idle(); double z0=s.Zoom; Point Mid(){ var ar=d.State.Area; return s.ToView(new Point(ar.Width/2.0,ar.Height/2.0)); } var mid=Mid(); double vw=s.ToView(new Point(900,0)).X-s.ToView(new Point(0,0)).X;
  sc.Value=200; Idle(); Check("Zoom bleibt, Bild ragt aus dem Fenster", s.Zoom==z0&&Math.Abs(s.ToView(new Point(1800,0)).X-s.ToView(new Point(0,0)).X-2*vw)<0.5&&2*vw>s.ActualWidth&&(Mid()-mid).Length<2); Shot("vergroessert.png");
  Check("200 % bezieht sich auf das Original", d.State.Area==new Int32Rect(0,0,1800,1000)&&ReferenceEquals(d.State.Scaling!.Base,start)); s.Undo(); Idle(); Check("ein Schritt zurueck zum Original", ReferenceEquals(d.State,start)&&sc.Value==100&&wb.Text=="900");
  void Enter(TextBox b,string t,System.Windows.Input.Key k){ b.Focus(); b.Text=t; b.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,PresentationSource.FromVisual(w)!,0,k){RoutedEvent=UIElement.PreviewKeyDownEvent}); Idle(); }
  Enter(wb,"640",System.Windows.Input.Key.Enter); Check("Breite 640 eingegeben", d.State.Area.Width==640&&d.State.Area.Height==356&&hb.Text=="356"); Enter(hb,"333",System.Windows.Input.Key.Enter); Check("Hoehe 333 eingegeben", d.State.Area.Height==333&&d.State.Area.Width==599);
  var keep=d.State; Enter(wb,"abc",System.Windows.Input.Key.Enter); Enter(wb,"0",System.Windows.Input.Key.Enter); Enter(wb,"50",System.Windows.Input.Key.Escape); Check("Unsinn und Esc aendern nichts", ReferenceEquals(d.State,keep)&&wb.Text=="599");
  Enter(wb,"99999",System.Windows.Input.Key.Enter); Check("zu gross wird begrenzt", (long)d.State.Image.PixelWidth*d.State.Image.PixelHeight<=100_100_000);
  ((Button)w.FindName("ScaleReset")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Idle(); Check("zurueck auf 100 %", ReferenceEquals(d.State,start)); Drag(20,10,400,300); Idle(); Check("beim Zuschneiden ausgeblendet", s.HasCrop&&!so.IsVisible);
  w.Width=820; w.Height=520; Shot("klein.png"); var bar=(FrameworkElement)((FrameworkElement)w.FindName("Tools")); var t0=bar.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)); Console.WriteLine($"Werkzeugleiste {t0.Y:0}..{t0.Y+bar.ActualHeight:0}, Inhalt bis {((FrameworkElement)w.Content).ActualHeight:0}"); Check("Werkzeugleiste passt", t0.Y>=56 && t0.Y+bar.ActualHeight<=((FrameworkElement)w.Content).ActualHeight-4);
  while(d.CanUndo) s.Undo(); w.Close();
  Console.WriteLine("Fehlgeschlagen: "+fails); Environment.Exit(fails); return fails;
 }
 static byte[]? buf; static BitmapSource? bufOf; static int Px0(BitmapSource s,int x,int y){ if(bufOf!=s){ bufOf=s; buf=new byte[s.PixelWidth*4*s.PixelHeight]; s.CopyPixels(buf,s.PixelWidth*4,0);} int i=(y*s.PixelWidth+x)*4; return Math.Max(buf![i],Math.Max(buf[i+1],buf[i+2])); }
}
