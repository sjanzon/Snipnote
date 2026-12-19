using System; using System.IO; using System.Linq; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings;
// Simulates screenshots of a scrollable page. The joined result must match the real long page.
static class P {
 const int W=700,H=500;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static FormattedText T(string s,double size,Brush b)=>new(s,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,b,1);
 static BitmapSource Render(int w,int h,Action<DrawingContext> draw){ var v=new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.NearestNeighbor); using(var dc=v.RenderOpen()) draw(dc); var r=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32); r.Render(v); var f=new FormatConvertedBitmap(r,PixelFormats.Bgr32,null,0); f.Freeze(); return f; }
 static int[] Px(BitmapSource s){ var p=new int[s.PixelWidth*s.PixelHeight]; new FormatConvertedBitmap(s,PixelFormats.Bgr32,null,0).CopyPixels(p,s.PixelWidth*4,0); for(int i=0;i<p.Length;i++) p[i]&=0xFFFFFF; return p; }
 static BitmapSource Page(int height,int seed,bool table=false){ var rnd=new Random(seed); string[] words="Haus Baum lernen schnell Wasser Straße über und der die das Bild Text Seite groß klein weiter Abschnitt Beispiel 2026".Split(' ');
  return Render(W,height,dc=>{ dc.DrawRectangle(Brushes.White,null,new Rect(0,0,W,height)); for(int y=10,n=0;y<height-30;y+=24,n++){
    if(table){ dc.DrawRectangle(Brushes.LightGray,null,new Rect(20,y,600,1)); dc.DrawRectangle(Brushes.DimGray,null,new Rect(30,y+8,90,9)); dc.DrawRectangle(Brushes.DimGray,null,new Rect(200,y+8,140,9)); continue; }
    if(n%13==12){ dc.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)rnd.Next(256),(byte)rnd.Next(256),(byte)rnd.Next(256))),null,new Rect(160,y,300,60)); y+=60; continue; }
    if(n%7==6) continue; dc.DrawText(T(string.Join(" ",Enumerable.Range(0,rnd.Next(1,9)).Select(_=>words[rnd.Next(words.Length)])),15,Brushes.Black),new Point(160,y)); } }); }
 // Section with fixed parts, as on a real page
 static BitmapSource Shot(BitmapSource page,int at,bool header=false,bool footer=false,bool side=false,bool bar=false,bool button=false,int video=-1)=>Render(W,H,dc=>{
  dc.DrawImage(page,new Rect(0,-at,page.PixelWidth,page.PixelHeight));
  if(video>=0){ var rnd=new Random(at); for(int i=0;i<40;i++) dc.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)rnd.Next(256),(byte)rnd.Next(256),0)),null,new Rect(480+rnd.Next(150),video-at+rnd.Next(80),20,20)); }
  if(side){ dc.DrawRectangle(Brushes.WhiteSmoke,null,new Rect(0,0,140,H)); for(int i=0;i<12;i++) dc.DrawText(T("Menuepunkt "+i,13,Brushes.Navy),new Point(10,60+i*30)); }
  if(button) dc.DrawEllipse(Brushes.Crimson,null,new Point(640,450),28,28);
  if(header){ dc.DrawRectangle(Brushes.MidnightBlue,null,new Rect(0,0,W,50)); dc.DrawText(T("Meine Seite",20,Brushes.White),new Point(20,10)); }
  if(footer){ dc.DrawRectangle(Brushes.DarkGreen,null,new Rect(0,H-40,W,40)); dc.DrawText(T("Hinweis unten",16,Brushes.White),new Point(20,H-32)); }
  if(bar){ dc.DrawRectangle(Brushes.Gainsboro,null,new Rect(W-14,0,14,H)); dc.DrawRectangle(Brushes.Gray,null,new Rect(W-12,at*H/(double)page.PixelHeight,10,H*H/(double)page.PixelHeight)); } });
 static EditorState Start(BitmapSource s)=>new EditorDocument(s).State;
 static int Wrong(BitmapSource got,BitmapSource want,int x0,int x1,int y0,int y1){ var a=Px(got); var b=Px(want); int n=0; for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++) if(a[y*W+x]!=b[y*W+x]) n++; return n; }
 static void Save(BitmapSource s,string path){ var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(s)); using var o=File.Create(path); e.Save(o); }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German); var page=Page(4000,1);
  (EditorState,StitchOutcome[]) Run(int[] at,Func<int,BitmapSource> shot){ var s=Start(shot(at[0])); var o=new StitchOutcome[at.Length-1]; for(int i=1;i<at.Length;i++) (s,o[i-1])=Stitcher.Append(s,shot(at[i])); return (s,o); }

  int[] at=[0,300,437,800,1250,1251,1600]; var (r,o)=Run(at,y=>Shot(page,y));
  Check($"einfache Seite {string.Join(",",o)}, {r.Image.PixelHeight} hoch", o.Where((_,i)=>i!=4).All(x=>x==StitchOutcome.Joined)&&r.Image.PixelHeight==2100&&Wrong(r.Image,page,0,W,0,2100)==0);
  at=[0,350,700,1000,1330]; (r,o)=Run(at,y=>Shot(page,y,header:true,footer:true,bar:true)); Save(r.Image,Path.Combine(a[0],"kopf_fuss.png"));
  Check($"feste Kopf- und Fusszeile {string.Join(",",o)}", o.All(x=>x==StitchOutcome.Joined)&&r.Image.PixelHeight==1830&&Wrong(r.Image,page,0,W-14,50,1790)==0);
  (r,o)=Run(at,y=>Shot(page,y,side:true,button:true,bar:true)); Save(r.Image,Path.Combine(a[0],"seitenleiste.png"));
  Check($"Seitenleiste und Bildlaufleiste {string.Join(",",o)}", o.All(x=>x==StitchOutcome.Joined)&&r.Image.PixelHeight==1830&&Wrong(r.Image,page,140,600,0,1830)==0);
  at=[0,200,400,600]; (r,o)=Run(at,y=>Shot(page,y,button:true)); Check("schwebender Knopf nur einmal", o.All(x=>x==StitchOutcome.Joined)&&Wrong(r.Image,page,0,W,0,1000)==0&&r.Image.PixelHeight==1100);
  (r,o)=Run([0,250],y=>Shot(page,y,video:300)); Check($"mit bewegtem Bild {o[0]}", o[0]==StitchOutcome.Joined&&r.Image.PixelHeight==750&&Wrong(r.Image,page,0,470,0,750)==0);
  int bad=0; var rnd=new Random(5); for(int i=0;i<40;i++){ var pg=Page(1200,100+i); int y0=rnd.Next(100), d=rnd.Next(20,400); var (s1,o1)=Run([y0,y0+d],y=>Shot(pg,y,header:i%2==0,bar:i%3==0)); if(o1[0]!=StitchOutcome.Joined||s1.Image.PixelHeight!=H+d){ bad++; Console.WriteLine($"       Seite {i}: {o1[0]} {s1.Image.PixelHeight-H} statt {d}"); } } Check($"40 zufaellige Seiten, falsch: {bad}", bad==0);

  (r,o)=Run([0,0],y=>Shot(page,y,bar:true)); Check("ohne Scrollen unveraendert", o[0]==StitchOutcome.Unchanged&&r.Image.PixelHeight==H);
  (r,o)=Run([0,900],y=>Shot(page,y,header:true)); Check($"ohne Ueberlappung darunter gesetzt ({o[0]})", o[0]==StitchOutcome.Appended&&r.Image.PixelHeight==2*H);
  var (r2,o2)=Run([0,2000],y=>Shot(page,y)); Check($"ganz andere Stelle ({o2[0]})", o2[0]==StitchOutcome.Appended);
  var table=Page(3000,1,table:true); (r,o)=Run([0,100],y=>Shot(table,y)); Save(r.Image,Path.Combine(a[0],"tabelle.png")); Check($"gleichfoermige Tabelle als unsicher gemeldet ({o[0]})", o[0]==StitchOutcome.Uncertain);
  var st=Start(Shot(page,0)); Check("nach Zuschneiden nicht moeglich", Stitcher.Append(ImageTransforms.Crop(st,new Int32Rect(0,0,300,300)),Shot(page,100)).Outcome==StitchOutcome.NotPossible);

  // Large region: duration
  var big=new TransformedBitmap(page,new ScaleTransform(2.7,1)); BitmapSource Big(int y){ var c=new FormatConvertedBitmap(new CroppedBitmap(big,new Int32Rect(0,y,1880,1100)),PixelFormats.Bgr32,null,0); c.Freeze(); return c; }
  var bs=Start(Big(0)); Stitcher.Append(bs,Big(500)); var sw=System.Diagnostics.Stopwatch.StartNew(); var (b2,bo)=Stitcher.Append(bs,Big(700)); Console.WriteLine($"1880x1100: {sw.ElapsedMilliseconds} ms"); Check("grosser Bereich", bo==StitchOutcome.Joined&&b2.Image.PixelHeight==1800&&sw.ElapsedMilliseconds<1500);

  // In the editor: elements stay, one step in the history
  var w=new EditorWindow(Shot(page,0),new AppSettings()); w.Show(); w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); var sf=(EditorCanvas)w.FindName("Surface");
  sf.BeginDrag(sf.ToView(new Point(60,60))); sf.ContinueDrag(sf.ToView(new Point(200,200)),false); sf.EndDrag(); var arrow=sf.Document.State.Items[0];
  Check("Editor haengt an", w.Append(Shot(page,300))==StitchOutcome.Joined&&sf.Document.State.Image.PixelHeight==800&&ReferenceEquals(sf.Document.State.Items.Single(),arrow));
  sf.Undo(); Check("ein Schritt zurueck", sf.Document.State.Image.PixelHeight==500&&sf.Document.State.Items.Count==1); Check("danach wieder anhaengbar", w.Append(Shot(page,100))==StitchOutcome.Joined&&sf.Document.State.Image.PixelHeight==600);
  while(sf.Document.CanUndo) sf.Undo(); w.Close();

  // Very tall picture: display, export and text recognition
  var tall=new EditorState(Page(12000,9),[]); Check("hohes Bild exportieren", BitmapFrame.Create(new MemoryStream(ImageExport.Encode(tall,true)),BitmapCreateOptions.None,BitmapCacheOption.OnLoad).PixelHeight==12000);
  var fr=new DispatcherFrame(); System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext()); var task=TextRecognition.ReadAsync(tall,tall.Area); task.ContinueWith(_=>fr.Continue=false); Dispatcher.PushFrame(fr);
  int lines=task.Result?.Split("\r\n").Length??0; Console.WriteLine($"Zeilen im hohen Bild erkannt: {lines}"); Check("Texterkennung im hohen Bild", lines>300);
  Console.WriteLine("Fehlgeschlagen: "+fails); return fails;
 }}
