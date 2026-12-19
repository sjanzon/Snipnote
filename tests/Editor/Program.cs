using System; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
static class P {
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static byte[] Px(BitmapSource s,int x,int y){ var c=new FormatConvertedBitmap(s,PixelFormats.Bgra32,null,0); var b=new byte[4]; c.CopyPixels(new Int32Rect(x,y,1,1),b,4,0); return b; }
 static BitmapSource Decode(byte[] b)=>BitmapFrame.Create(new MemoryStream(b),BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(Brushes.White,null,new Rect(0,0,700,360)); for(int i=0;i<14;i++) dc.DrawText(new FormattedText("Beispieltext fuer den Editor, Zeile "+i+" mit einigen Woertern",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),14,Brushes.DimGray,1),new Point(30,20+i*23)); }
  var rt=new RenderTargetBitmap(700,360,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  var w=new EditorWindow(img,new AppSettings()); w.Show();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  var s=(EditorCanvas)w.FindName("Surface"); var d=s.Document;
  void Drag(double x1,double y1,double x2,double y2,bool shift=false){ s.BeginDrag(s.ToView(new Point(x1,y1))); s.ContinueDrag(s.ToView(new Point((x1+x2)/2,(y1+y2)/2)),shift); s.ContinueDrag(s.ToView(new Point(x2,y2)),shift); s.EndDrag(); }
  void Shot(string n){ Idle(); var c=(FrameworkElement)w.Content; var r=new RenderTargetBitmap((int)c.ActualWidth,(int)c.ActualHeight,96,96,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }
  Console.WriteLine($"Fenster {w.ActualWidth}x{w.ActualHeight} Zoom {s.Zoom}");
  Check("unveraendertes Bild pixelgenau", Enumerable.Range(0,300).All(i=>Px(EditorRenderer.Render(d.State,false),i*2,(i*7)%360).SequenceEqual(Px(img,i*2,(i*7)%360))));

  Drag(60,60,220,140); Check("Pfeil angelegt+gewaehlt", d.State.Items.Count==1 && s.Selected is LineAnnotation{HasArrow:true});
  Shot("pfeil.png");
  s.Tool=EditorTool.Rectangle; Drag(260,50,400,120); var box=(BoxAnnotation)s.Selected!; Check("Rechteck 260,50 140x70", box.Box==new Rect(260,50,140,70));
  Drag(400,120,420,140); Check("Anfasser vergroessert", ((BoxAnnotation)s.Selected!).Box==new Rect(260,50,160,90) && d.State.Items.Count==2);
  Drag(260,50,440,150); Check("Anfasser ueber Gegenecke", ((BoxAnnotation)s.Selected!).Box==new Rect(420,140,20,10)); s.Undo();
  Check("Undo stellt Groesse her", ((BoxAnnotation)d.State.Items[1]).Box==new Rect(260,50,160,90));
  s.Redo(); s.Undo();
  s.Tool=EditorTool.Ellipse; Drag(460,50,560,90,true); Check("Umschalt ergibt Kreis", ((BoxAnnotation)s.Selected!).Box.Size==new Size(100,100));
  s.ChangeStyle(q=>q with{Size=6},"thickness"); s.ChangeStyle(q=>q with{Size=9},"thickness"); s.Undo();
  { int n=d.State.Items.Count; s.Tool=EditorTool.Rectangle; s.BeginDrag(s.ToView(new Point(600,200))); s.ContinueDrag(s.ToView(new Point(660,230)),false);
   void Key1(RoutedEvent ev)=>s.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,System.Windows.Input.Key.LeftShift){RoutedEvent=ev});
   Size Live()=>((BoxAnnotation)typeof(EditorCanvas).GetField("_live",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.GetValue(s)!).Box.Size;
   Key1(UIElement.KeyDownEvent); Check("Umschalt wirkt ohne Mausbewegung", Live()==new Size(60,60)); Key1(UIElement.KeyUpEvent); Check("Loslassen ebenfalls", Live()==new Size(60,30)); s.CancelDrag(); s.Tool=EditorTool.Ellipse; Check("nichts angelegt", d.State.Items.Count==n); }
  Check("Regler ist ein Undo-Schritt", d.State.Items[2].Style.Size==4);
  s.Tool=EditorTool.Pen; s.BeginDrag(s.ToView(new Point(60,200))); for(int i=0;i<60;i++) s.ContinueDrag(s.ToView(new Point(60+i*3,200+Math.Sin(i/5.0)*20)),false); s.EndDrag();
  Check("Freihand", d.State.Items[^1] is PenAnnotation{Points.Count:>30});
  s.BeginDrag(s.ToView(new Point(20,20))); s.EndDrag(); Check("Punkt per Klick sichtbar", Px(EditorRenderer.Render(d.State,false),20,20)[0]!=255); s.Undo();
  s.Tool=EditorTool.Line; Drag(60,250,240,262,true); Check("Linie rastet ein", s.Selected is LineAnnotation l && Math.Abs(l.End.Y-250)<0.01);
  int n0=d.State.Items.Count; s.BeginDrag(s.ToView(new Point(600,300))); s.EndDrag(); Check("Klick legt keine Linie an", d.State.Items.Count==n0);
  s.Tool=EditorTool.Rectangle; s.ChangeStyle(q=>q with{Color=Colors.Black,Fill=FillMode.Color},"fill"); Drag(300,200,420,240);
  var o1=EditorRenderer.Render(d.State,false); Check("Schwaerzen deckt bis zur Kante", new[]{(300,200),(419,239),(360,220),(300,239)}.All(p=>Px(o1,p.Item1,p.Item2).SequenceEqual(new byte[]{0,0,0,255})));
  s.ChangeStyle(q=>q with{Fill=FillMode.Erase},"fill"); // the selected rectangle turns into an eraser
  Drag(460,200,600,260); // new eraser rectangle
  var png=Decode(ImageExport.Encode(d.State,false)); var jpg=Decode(ImageExport.Encode(d.State,true));
  Check("Entfernen: PNG transparent", Px(png,460,200)[3]==0 && Px(png,599,259)[3]==0 && Px(png,459,230)[3]==255 && Px(png,600,230)[3]==255);
  Check("Entfernen: JPG weiss", Px(jpg,530,230).Take(3).All(v=>v>=250));
  Check("Groesse erhalten", png.PixelWidth==700&&png.PixelHeight==360);
  s.Tool=EditorTool.Select; Drag(260,95,280,105); Check("Auswahl verschiebt Rahmen", ((BoxAnnotation)d.State.Items[1]).Box==new Rect(280,60,160,90));
  Shot("auswahl.png");
  int n1=d.State.Items.Count; s.DeleteSelected(); Check("Loeschen", d.State.Items.Count==n1-1); s.Undo(); Check("Loeschen rueckgaengig", d.State.Items.Count==n1);
  var data=ImageExport.CreateClipboardData(d.State); Check("Zwischenablageformate", data.GetDataPresent("PNG")&&data.GetDataPresent(DataFormats.Bitmap));
  var before=s.ToImage(new Point(s.ActualWidth/2,s.ActualHeight/2)); s.ZoomBy(2); Check("Zoom um die Mitte", (s.ToImage(new Point(s.ActualWidth/2,s.ActualHeight/2))-before).Length<1 && s.Zoom==2);
  s.ToggleFit(); Check("Einpassen", s.Zoom==1);
  w.Width=820; w.Height=520; s.Tool=EditorTool.Rectangle; Drag(100,300,200,340); Shot("klein.png");
  while(d.CanUndo) s.Undo(); Check("Alles rueckgaengig", d.State.Items.Count==0 && ReferenceEquals(d.State, typeof(EditorWindow).GetField("_exportedState",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(w)));
  w.Close(); Check("Schliessen ohne Rueckfrage", !app.Windows.OfType<EditorWindow>().Any());
  var big=new EditorWindow(new TransformedBitmap(img,new ScaleTransform(5,5)),new AppSettings()); big.Show(); big.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); var bs=(EditorCanvas)big.FindName("Surface"); Console.WriteLine($"Grosses Bild: Fenster {big.ActualWidth}x{big.ActualHeight}, Zoom {bs.Zoom:0.00}"); Check("grosses Bild eingepasst", bs.Zoom<1); big.Close();
  Console.WriteLine("Fehlgeschlagen: "+fails); return fails;
 }}
