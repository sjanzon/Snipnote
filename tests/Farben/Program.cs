using System; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Controls.Primitives; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
// Text, background and border color through the real buttons of the options bar
static class P {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static byte[] Px(BitmapSource s,double x,double y){ var b=new byte[4]; s.CopyPixels(new Int32Rect((int)x,(int)y,1,1),b,4,0); return b; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()) dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xEE,0xF1,0xF6)),null,new Rect(0,0,900,480));
  var rt=new RenderTargetBitmap(900,480,96,96,PixelFormats.Pbgra32); rt.Render(dv); BitmapSource img=new FormatConvertedBitmap(rt,PixelFormats.Bgr32,null,0); img.Freeze();
  var w=new EditorWindow(img,new AppSettings()); w.Show(); w.Activate();
  void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle();
  var s=(EditorCanvas)w.FindName("Surface"); var d=s.Document; var pop=(Popup)w.FindName("ColorPopup"); var none=(RadioButton)w.FindName("PopupNone"); var sw=(Panel)w.FindName("PopupSwatches");
  void Save(FrameworkElement c,string n){ Idle(); double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],n)); e.Save(o); }
  void Click(ButtonBase b)=>typeof(ButtonBase).GetMethod("OnClick",F)!.Invoke(b,null);
  void Open(string part){ var b=(Button)w.FindName(part+"ColorButton"); b.Focus(); Click(b); Idle(); }
  void Pick(string part,string? color){ Open(part); if(!pop.IsOpen) Check("Palette offen",false); Click(color==null?none:sw.Children.OfType<RadioButton>().First(r=>(string)r.ToolTip==color)); Idle(); if(pop.IsOpen) Check("Palette zu",false); }
  void At(double x,double y,double dx=0,double dy=0){ s.BeginDrag(s.ToView(new Point(x,y))); if(dx!=0) s.ContinueDrag(s.ToView(new Point(x+dx,y+dy)),false); s.EndDrag(); }
  void Type(string t){ ((TextBox)typeof(EditorCanvas).GetField("_textBox",F)!.GetValue(s)!).Text=t; }
  Color C(string n)=>((SolidColorBrush)sw.Children.OfType<RadioButton>().First(r=>(string)r.ToolTip==n).Background).Color;

  s.Tool=EditorTool.Number; At(100,60); Check("Nummer ist anfangs gefuellt", s.Selected!.Style is {Background:not null,Border:not null});
  Pick("Background",null); var st=s.Selected!.Style; Check("Nummer transparent, Schrift und Rahmen rot", st.Background==null&&st.Color==C("Rot")&&st.Border==C("Rot"));
  var b=s.Selected.Bounds; Check("Bild scheint durch", Px(EditorRenderer.Render(d.State,false),b.X+b.Width/2,b.Y+4).SequenceEqual(new byte[]{0xF6,0xF1,0xEE,255}));
  s.Undo(); Check("in einem Schritt rueckgaengig", d.State.Items[0].Style is {Background:not null}&&d.State.Items[0].Style.Color==Colors.White);
  s.Tool=EditorTool.Select; s.Tool=EditorTool.Number; At(160,60); Check("neue Nummer uebernimmt den Stil", s.Selected!.Style.Background==null);
  Pick("Background","Rot"); Check("Schrift auf gleicher Farbe bleibt lesbar", s.Selected!.Style.Color==Colors.White);
  Pick("Text","Gelb"); Pick("Background","Blau"); Pick("Border","Schwarz"); st=s.Selected!.Style; Check("Nummer: drei Farben", st.Color==C("Gelb")&&st.Background==C("Blau")&&st.Border==C("Schwarz"));
  At(220,60); Pick("Border",null); Check("Nummer ohne Rahmen", s.Selected!.Style.Border==null);

  s.Tool=EditorTool.Text; At(40,130); Type("Tippen"); Pick("Text","Violett"); Check("Farbe waehrend der Eingabe", s.Selected is TextAnnotation{Text:"Tippen"} t&&t.Style.Color==C("Violett"));
  Pick("Background","Gelb"); Pick("Border","Grün"); st=s.Selected!.Style; Check("Text: drei Farben", st.Color==C("Violett")&&st.Background==C("Gelb")&&st.Border==C("Grün"));
  s.Tool=EditorTool.Bubble; Check("Sprechblase hat eigene Farben", s.CurrentStyle.Background==Colors.White);
  At(60,330,120,-90); Type("Blase"); s.FinishText(); Pick("Text","Blau"); Pick("Background","Gelb"); Pick("Border","Violett"); st=s.Selected!.Style; Check("Blase: drei Farben", st.Color==C("Blau")&&st.Background==C("Gelb")&&st.Border==C("Violett"));
  s.Tool=EditorTool.Select; s.Tool=EditorTool.Bubble; Pick("Background",null); s.ChangeBubbleTail(BubbleTail.Line); At(350,330,120,-90); Type("Transparent"); s.FinishText();
  s.Tool=EditorTool.Select; s.Tool=EditorTool.Bubble; Pick("Border",null); At(620,330,120,-90); Type("Nur Strich"); s.FinishText(); Save((FrameworkElement)w.Content,"farben.png");
  var bg=(Button)w.FindName("BackgroundColorButton"); Check("Knopf zeigt transparent", bg.Background==null&&((string)bg.ToolTip).Contains("transparent"));
  Open("Background"); Check("Transparent ist markiert", none.IsChecked==true&&none.IsVisible); Save((FrameworkElement)pop.Child,"palette.png"); pop.IsOpen=false; Idle();
  Open("Text"); Check("Schrift kennt kein Transparent", !none.IsVisible); pop.IsOpen=false; Idle(); Check("Knoepfe wieder anklickbar", ((Button)w.FindName("TextColorButton")).IsHitTestVisible);
  // Border type: next to "no border" in the border palette, which stays open
  var types=(UIElement)w.FindName("BorderTypes"); RadioButton T(string n)=>(RadioButton)w.FindName("Border"+n);
  void Kind(string n){ Open("Border"); Click(T(n)); Idle(); Check($"{n}: Palette bleibt offen, Typ markiert", pop.IsOpen&&T(n).IsChecked==true); pop.IsOpen=false; Idle(); }
  s.Tool=EditorTool.Select; s.Tool=EditorTool.Text; At(300,40); Type("Abgerundet"); s.FinishText(); Pick("Background",null); Pick("Border",null);
  Open("Background"); Check("Rahmentyp nur beim Rahmen", !types.IsVisible); pop.IsOpen=false; Idle();
  Open("Border"); Check("ohne Rahmen ist nur das markiert", none.IsChecked==true&&new[]{"Rounded","Square","Dashed","Dotted"}.All(n=>T(n).IsChecked==false)); Save((FrameworkElement)pop.Child,"rahmen-ohne.png"); pop.IsOpen=false; Idle();
  Kind("Dashed"); st=s.Selected!.Style; Check("Typ ohne Rahmen ergibt Rahmen in Textfarbe", st.BorderType==BorderType.Dashed&&st.Border==st.Color);
  Open("Border"); Save((FrameworkElement)pop.Child,"rahmentyp.png"); pop.IsOpen=false; Idle();
  s.Undo(); Check("Rahmentyp rueckgaengig", s.Document.State.Items[^1].Style is {Border:null,BorderType:BorderType.Rounded}); s.Redo();
  int ty=0; foreach(var n in new[]{"Rounded","Square","Dashed","Dotted"}){ s.Tool=EditorTool.Select; s.Tool=EditorTool.Text; At(480,30+ty*50); Type(n); s.FinishText(); Pick("Background",ty%2==0?"Gelb":null); Kind(n);
   var box=s.Selected!.Bounds; var corner=Px(EditorRenderer.Render(d.State,false),box.X,box.Y); Check($"{n}: Ecke "+(n=="Square"?"gefuellt":"frei"), corner.SequenceEqual(new byte[]{0xF6,0xF1,0xEE,255})!=(n=="Square"));
   s.Tool=EditorTool.Select; s.Tool=EditorTool.Bubble; s.ChangeBubbleShape(BubbleShape.Rounded); s.ChangeBubbleTail(ty==3?BubbleTail.Line:BubbleTail.Wedge); Pick("Background","Weiß"); Pick("Border","Rot"); At(640,60+ty*95,90,-35); Type(n); s.FinishText(); Kind(n); ty++; }
  s.Tool=EditorTool.Select; s.Tool=EditorTool.Number; At(300,100); Pick("Background","Weiß"); Pick("Border","Rot"); Kind("Dotted"); Open("Border"); Check("Nummer kennt kein Eckig", !T("Square").IsVisible&&(string)T("Rounded").ToolTip=="Durchgezogen"); pop.IsOpen=false; Idle();
  Save((FrameworkElement)w.Content,"rahmentypen.png");
  // Position on screen: the palette must not cover the options bar
  Rect On(FrameworkElement e)=>new(e.PointToScreen(new Point(0,0)),e.PointToScreen(new Point(e.ActualWidth,e.ActualHeight)));
  foreach(var max in new[]{false,true}){ w.WindowState=max?WindowState.Maximized:WindowState.Normal; Idle();
   foreach(var part in new[]{"Text","Background","Border"}){ Open(part); System.Threading.Thread.Sleep(300); Idle(); var r=On((FrameworkElement)pop.Child); var l=On((FrameworkElement)w.FindName("OptionsBar"));
    if(part=="Background"){ using var bmp=new System.Drawing.Bitmap((int)l.Width+80,320); using(var g=System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen((int)l.X-40,(int)l.Bottom-300,0,0,bmp.Size); bmp.Save(Path.Combine(a[0],max?"lage-max.png":"lage.png")); }
    Check($"Palette {part} ueber der Leiste (Palette bis {r.Bottom:0}, Leiste ab {l.Top:0}, links {r.Left:0}/{l.Left:0})", r.Bottom<=l.Top); var kn=(Button)w.FindName(part+"ColorButton"); var k=On(kn); var sp=On((FrameworkElement)w.FindName("PopupPointer")); Check($"Spitze zeigt auf {part}", Math.Abs((sp.Left+sp.Right-k.Left-k.Right)/2)<=2&&!kn.IsHitTestVisible); if(part=="Border"&&!max){ using var bmp=new System.Drawing.Bitmap((int)r.Width+40,(int)(l.Bottom-r.Top)+20); using(var g=System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen((int)r.X-20,(int)r.Y,0,0,bmp.Size); bmp.Save(Path.Combine(a[0],"lage-rahmen.png")); } pop.IsOpen=false; Idle(); } }
  w.WindowState=WindowState.Normal; Idle();
  // Options bar on top: it keeps clear of the picture, and the palette opens below it
  { var tw=new EditorWindow(img,new AppSettings{OptionsBarOnTop=true}); tw.Show(); tw.Activate(); Idle(); var ts=(EditorCanvas)tw.FindName("Surface"); ts.Tool=EditorTool.Text; Idle(); var bar=On((FrameworkElement)tw.FindName("OptionsBar")); var area=On(ts);
   Check("Leiste oben", bar.Top-area.Top<40&&ts.PointToScreen(ts.ToView(new Point(0,0))).Y>=bar.Bottom);
   var tp=(Popup)tw.FindName("ColorPopup"); foreach(var part in new[]{"Text","Background","Border"}){ var kn=(Button)tw.FindName(part+"ColorButton"); kn.Focus(); Click(kn); Idle(); System.Threading.Thread.Sleep(300); Idle(); var r=On((FrameworkElement)tp.Child); var k=On(kn); var sp=On((FrameworkElement)tw.FindName("PopupPointer"));
    Check($"Leiste oben: Palette {part} darunter, Spitze zeigt auf den Knopf", r.Top>=bar.Bottom&&Math.Abs((sp.Left+sp.Right-k.Left-k.Right)/2)<=2);
    if(part=="Border"){ using var bmp=new System.Drawing.Bitmap((int)area.Width,(int)area.Height); using(var g=System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen((int)area.X,(int)area.Y,0,0,bmp.Size); bmp.Save(Path.Combine(a[0],"leiste-oben.png")); } tp.IsOpen=false; Idle(); }
   tw.Close(); w.Activate(); Idle(); }
  s.Tool=EditorTool.Rectangle; Check("Rechteck behaelt die Farbreihe", ((UIElement)w.FindName("ColorOptions")).IsVisible&&!((UIElement)w.FindName("TextColorOptions")).IsVisible);
  Console.WriteLine("Fehlgeschlagen: "+fails); Environment.Exit(fails); return 0;
 }}
