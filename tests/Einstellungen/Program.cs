using System; using System.IO; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading; using System.Windows.Controls;
using System.Linq; using System.Windows.Controls.Primitives; using System.Windows.Input; using Snipnote.Settings; using Snipnote.Editor; using Snipnote.Shell; using Snipnote.Capture;
static class P {
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte k,byte s,uint f,nint e);
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static void Check2(bool fits){ if(!fits) Check("Lupe ganz in der Vorschau",false); }
 [STAThread] static void Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; Snipnote.Shared.Strings.Use(Snipnote.Settings.AppLanguage.German);
  var dir=a[0]; var f=Path.Combine(dir,"settings.json");
  var s=new AppSettings{MagnifierSize=300,MagnifierZoom=9,ShowMagnifierCrosshair=false}; Console.WriteLine("save "+s.TrySave(f));
  var l=AppSettings.Load(f); Console.WriteLine($"load {l.MagnifierSize} {l.MagnifierZoom} {l.ShowMagnifierCrosshair}");
  File.WriteAllText(f,"{kaputt"); Console.WriteLine("defekt -> "+AppSettings.Load(f).MagnifierSize);
  File.WriteAllText(f,"{\"MagnifierZoom\":0}"); Console.WriteLine("zoom 0 -> "+AppSettings.Load(f).MagnifierZoom);
  var dv=new DrawingVisual(); using(var dc=dv.RenderOpen()){ dc.DrawRectangle(Brushes.White,null,new Rect(0,0,400,400)); for(int i=0;i<12;i++) dc.DrawText(new FormattedText("Beispieltext Snipnote 1234567890 Beispieltext",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),14,i%2==0?Brushes.Black:Brushes.SeaGreen,1),new Point(20,60+i*24)); }
  var img=new RenderTargetBitmap(400,400,96,96,PixelFormats.Pbgra32); img.Render(dv);
  var st=new AppSettings(); var hk=new HotkeyService(st); var w=new SettingsWindow(st,hk); w.Closing+=(_,e)=>e.Cancel=true; // Closing would overwrite the real settings
  w.Show();
  void Shot(string n,Window? x=null){ x??=w; x.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); var c=(FrameworkElement)x.Content; var r=new RenderTargetBitmap((int)x.ActualWidth,(int)x.ActualHeight,96,96,PixelFormats.Pbgra32); var bg=new DrawingVisual(); using(var dc=bg.RenderOpen()) dc.DrawRectangle(Brushes.DimGray,null,new Rect(0,0,x.ActualWidth,x.ActualHeight)); r.Render(bg); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(dir,n)); e.Save(o);}
  Shot("allgemein.png"); ((RadioButton)w.FindName("CapturePageButton")).IsChecked=true; Shot("aufnahme.png"); ((RadioButton)w.FindName("EditorPageButton")).IsChecked=true; Shot("editor.png");
  ((RadioButton)w.FindName("MagnifierPageButton")).IsChecked=true; Shot("standard.png");
  ((Slider)w.FindName("SizeSlider")).Value=400; ((Slider)w.FindName("ZoomSlider")).Value=3; Console.WriteLine($"Regler -> {st.MagnifierSize} {st.MagnifierZoom} {st.ShowMagnifierCrosshair}");
  Shot("gross.png");
  ((Slider)w.FindName("SizeSlider")).Value=120; ((Slider)w.FindName("ZoomSlider")).Value=16; Shot("klein.png");

  // Magnifier: on screen, every block must match the pixel of the sample picture exactly
  w.Topmost=true; w.Activate(); ((CheckBox)w.FindName("CrosshairBox")).IsChecked=false; st.ShowMagnifierCrosshair=false; var pv=(MagnifierPreview)w.FindName("Preview"); double sc=VisualTreeHelper.GetDpi(pv).DpiScaleX; ((Slider)w.FindName("SizeSlider")).Value=120; ((Slider)w.FindName("ZoomSlider")).Value=2; Wait(600);
  foreach(var size in new[]{120,220,300,400}) for(int zoom=2;zoom<=16;zoom++){ ((Slider)w.FindName("SizeSlider")).Value=size; ((Slider)w.FindName("ZoomSlider")).Value=zoom; Wait(60);
   var mg=new Magnifier(st,sc); int z=(int)Math.Round(zoom*sc), n=(int)mg.Size.Width, arm=(n-z)/2; if(n!=(int)Math.Round(size*sc)) Check($"Lupe {size} px bleibt bei {zoom}-fach gleich gross",false); var o0=pv.PointToScreen(new Point(0,0)); int ox=(int)Math.Round(o0.X+pv.MagnifierPosition.X), oy=(int)Math.Round(o0.Y+pv.MagnifierPosition.Y);
   using var bmp=new System.Drawing.Bitmap(n,n); using(var g=System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(ox,oy,0,0,bmp.Size);
   if(size==300&&zoom==3) bmp.Save(Path.Combine(dir,"lupe300_3.png"));
   int iw=pv.Image!.PixelWidth, ih=pv.Image.PixelHeight; var src=new int[iw*ih]; pv.Image.CopyPixels(src,iw*4,0); Check2(ox+mg.Size.Width<=o0.X+iw&&oy+mg.Size.Height<=o0.Y+ih); int bad=0; for(int y=0;y<n;y++) for(int x=0;x<n;x++){ int cx=(int)Math.Floor((x-arm)/(double)z),cy=(int)Math.Floor((y-arm)/(double)z); if((Math.Abs(cx)<=1&&Math.Abs(cy)<=1)||((x<20||x>=n-20)&&y<20)) continue; if(((bmp.GetPixel(x,y).ToArgb()^src[(pv.Target.Y+cy)*iw+pv.Target.X+cx])&0xFFFFFF)!=0) bad++; }
   if(bad>0||zoom==16) Check($"Lupe {size} px bis {zoom}-fach pixelgenau, falsch: {bad}", bad==0); }
  w.Topmost=false;

  // Saving and loading
  var q=new AppSettings{CaptureHotkey=new(ModifierKeys.Control|ModifierKeys.Shift,Key.S),RepeatHotkey=new(ModifierKeys.None,Key.F9),CaptureCursor=true,DefaultTool=EditorTool.Number,DefaultColor=Colors.Black,JpegQuality=70,Theme=AppTheme.Dark,AfterCapture=AfterCapture.Ask,CaptureDelay=10,CloseAfterCopy=true,CloseAfterSave=true,SaveAsJpeg=true,ShowScreenCrosshair=true,OptionsBarOnTop=true};
  q.TrySave(f); Console.WriteLine(File.ReadAllText(f)); l=AppSettings.Load(f);
  var old=Path.Combine(dir,"alt.json"); File.WriteAllText(old,"{\"CopyOnCapture\":true}"); var m=AppSettings.Load(old); Check("alter Schalter wird uebernommen", m.AfterCapture==AfterCapture.EditorAndCopy); m.AfterCapture=AfterCapture.Copy; m.TrySave(old); Check("und verschwindet beim Speichern", !File.ReadAllText(old).Contains("CopyOnCapture")&&AppSettings.Load(old).AfterCapture==AfterCapture.Copy);
  Check("alles wieder geladen", l.CaptureHotkey==q.CaptureHotkey&&l.RepeatHotkey==q.RepeatHotkey&&l.CaptureCursor&&l.DefaultTool==EditorTool.Number&&l.DefaultColor==Colors.Black&&l.JpegQuality==70&&l.Theme==AppTheme.Dark&&l.AfterCapture==AfterCapture.Ask&&l.CaptureDelay==10&&l.CloseAfterCopy&&l.CloseAfterSave&&l.SaveAsJpeg&&l.ShowScreenCrosshair&&l.OptionsBarOnTop);
  File.WriteAllText(f,"{\"MagnifierSize\":240,\"MagnifierZoom\":2,\"LastSaveFolder\":\"C:/x\"}"); l=AppSettings.Load(f); Check("alte Datei bleibt gueltig", l.MagnifierSize==240&&l.LastSaveFolder=="C:/x"&&l.DelayedHotkey==Hotkey.DefaultDelayed&&l.CaptureHotkey==Hotkey.DefaultCapture&&l.JpegQuality==92);
  File.WriteAllText(f,"{\"JpegQuality\":5,\"DefaultTool\":\"Crop\",\"CaptureDelay\":-4,\"Theme\":77,\"CaptureHotkey\":null}"); l=AppSettings.Load(f); Check("ungueltige Werte ersetzt", l.JpegQuality==50&&l.CaptureDelay==3&&l.Theme==AppTheme.System&&l.DefaultTool==EditorTool.Arrow&&l.CaptureHotkey==Hotkey.DefaultCapture);
  new AppSettings{CaptureHotkey=Hotkey.DefaultDelayed}.TrySave(f); l=AppSettings.Load(f); Check("Strg+Druck schon vergeben: anderes Kuerzel", l.CaptureHotkey==Hotkey.DefaultDelayed&&l.ScreenHotkey==Hotkey.DefaultScreen&&l.DelayedHotkey.IsAllowed&&new[]{l.CaptureHotkey,l.RepeatHotkey,l.DelayedHotkey,l.ScreenHotkey}.Distinct().Count()==4);
  File.WriteAllText(f,"{\"DefaultColor\":\"quatsch\"}"); Check("ungueltige Farbe ohne Absturz", AppSettings.Load(f).DefaultColor==new AppSettings().DefaultColor);

  // Keyboard shortcuts
  const ModifierKeys C=ModifierKeys.Control,A=ModifierKeys.Alt,S=ModifierKeys.Shift; bool Ok(ModifierKeys m,Key k)=>new Hotkey(m,k).IsAllowed;
  Check("erlaubte Kuerzel", Ok(0,Key.Snapshot)&&Ok(0,Key.F9)&&Ok(C|S,Key.S)&&Ok(A|S,Key.D4)&&Ok(A,Key.Snapshot));
  Check("gesperrte Kuerzel", !Ok(0,Key.A)&&!Ok(C,Key.C)&&!Ok(C|A,Key.Q)&&!Ok(A,Key.F4)&&!Ok(S,Key.A)&&!Ok(C|S,Key.Space));
  Check("Namen", new Hotkey(C|S,Key.D4).ToString()=="Strg+Umschalt+4"&&Hotkey.DefaultRepeat.ToString()=="Umschalt+Druck");
  ((RadioButton)w.FindName("CapturePageButton")).IsChecked=true; w.Activate(); w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
  var b1=(Button)w.FindName("CaptureHotkeyButton"); var b2=(Button)w.FindName("RepeatHotkeyButton"); var hint=(TextBlock)w.FindName("HotkeyHint");
  void Press(Button b,Key k){ b.Focus(); b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); foreach(var ev in new[]{Keyboard.PreviewKeyDownEvent,Keyboard.PreviewKeyUpEvent}) b.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,k){RoutedEvent=ev}); }
  Press(b1,Key.F22); Press(b2,Key.F23); Check("Kuerzel geaendert und belegt", st.CaptureHotkey.Key==Key.F22&&st.RepeatHotkey.Key==Key.F23&&hk.IsActive(HotkeyAction.Capture)&&hk.IsActive(HotkeyAction.Repeat)&&(string)b1.Content=="F22");
  Press(b1,Key.F23); Check("doppelt abgelehnt", st.CaptureHotkey.Key==Key.F22&&hint.Text.Contains("schon"));
  Press(b1,Key.A); Check("A abgelehnt", st.CaptureHotkey.Key==Key.F22&&hint.Text.Contains("leider")); Shot("abgelehnt.png");
  Press(b1,Key.Escape); Check("Esc bricht ab, Fenster bleibt", st.CaptureHotkey.Key==Key.F22&&w.IsVisible&&hk.Interceptor is null&&(string)b1.Content=="F22");
  using(var other=new HotkeyService(new AppSettings{CaptureHotkey=new(0,Key.F21),RepeatHotkey=new(0,Key.F20)})){ other.TryRegister(); Press(b1,Key.F21); Check("belegtes Kuerzel abgelehnt, altes bleibt aktiv", st.CaptureHotkey.Key==Key.F22&&hk.IsActive(HotkeyAction.Capture)&&hk.IsActive(HotkeyAction.Repeat)&&hint.Text.Contains("belegt")); }
  Check("Tausch moeglich", hk.TryChange((HotkeyAction.Capture,new(0,Key.F23)),(HotkeyAction.Repeat,new(0,Key.F22)))&&hk.IsActive(HotkeyAction.Capture)&&hk.IsActive(HotkeyAction.Repeat));
  void Wait(int ms)
  { var fr=new DispatcherFrame(); var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)}; t.Tick+=(_,_)=>{t.Stop();fr.Continue=false;}; t.Start(); Dispatcher.PushFrame(fr); }
  void F23(){ keybd_event(0x86,0,0,0); keybd_event(0x86,0,2,0); Wait(300); }
  int shots=0, delays=0; hk.Pressed+=x=>{ if(x==HotkeyAction.Capture) shots++; else if(x==HotkeyAction.Delayed) delays++; };
  F23(); Check("echter Tastendruck loest aus", shots==1);
  b1.Focus(); b1.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); F23(); Check("waehrend der Eingabe keine Aufnahme", shots==1&&hk.Interceptor is null&&st.CaptureHotkey.Key==Key.F23);
  Press((Button)w.FindName("DelayedHotkeyButton"),Key.F24); keybd_event(0x87,0,0,0); keybd_event(0x87,0,2,0); Wait(300); Check("Kuerzel fuer verzoegerte Aufnahme", st.DelayedHotkey.Key==Key.F24&&delays==1&&shots==1);
  Press((Button)w.FindName("DelayedHotkeyButton"),Key.F22); Check("drittes Kuerzel doppelt abgelehnt", st.DelayedHotkey.Key==Key.F24&&hint.Text.Contains("schon"));
  hk.Dispose();

  // Effect in the editor and on export
  foreach(var (name,color) in new[]{("Blau",Color.FromRgb(0x2F,0x6F,0xEB)),("Weiss",Colors.White)}){
   var ed=new EditorWindow(img,new AppSettings{DefaultTool=EditorTool.Number,DefaultColor=color}); ed.Show(); ed.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); var sf=(EditorCanvas)ed.FindName("Surface");
   Check("Editor startet mit Werkzeug und "+name, sf.Tool==EditorTool.Number&&sf.CurrentStyle.Background==color&&sf.CurrentStyle.Color!=color);
   sf.Tool=EditorTool.Rectangle; bool same=sf.CurrentStyle.Color==color; sf.Tool=EditorTool.Bubble; same&=sf.CurrentStyle.Border==color; sf.Tool=EditorTool.Marker; Check("Farbe je Werkzeug", same&&sf.CurrentStyle.Color!=color); ed.Close(); }
  var es=new EditorState(img,[]); Check("JPG-Qualitaet wirkt", ImageExport.Encode(es,true,50).Length<ImageExport.Encode(es,true,100).Length);

  // Opening the window with custom values must not change anything
  string Json(AppSettings x){ x.TrySave(f); return File.ReadAllText(f); }
  var before=Json(q); using(var hq=new HotkeyService(q)){ var wq=new SettingsWindow(q,hq); wq.Closing+=(_,e)=>e.Cancel=true; wq.Show(); wq.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Check("Oeffnen aendert nichts", Json(q)==before);
   void Page(string n)=>((RadioButton)wq.FindName(n)).IsChecked=true;
   void Reset(){ var m=typeof(SettingsWindow).GetMethod("OnReset",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!; wq.UpdateLayout(); m.Invoke(wq,new object?[]{null,null}); }
   Page("EditorPageButton"); { var eb=new EditorWindow(img,q); eb.Show(); var bar=(FrameworkElement)eb.FindName("OptionsBar"); bool top=bar.VerticalAlignment==VerticalAlignment.Top; ((ComboBox)wq.FindName("OptionsBarBox")).SelectedValue=false; Check("Leiste wechselt sofort im offenen Editor", top&&!q.OptionsBarOnTop&&bar.VerticalAlignment==VerticalAlignment.Bottom); ((ComboBox)wq.FindName("OptionsBarBox")).SelectedValue=true; eb.Close(); }
   Reset(); Check("Standardwerte Editor", !q.OptionsBarOnTop&&!q.SaveAsJpeg&&!q.CloseAfterCopy&&!q.CloseAfterSave&&q.DefaultTool==EditorTool.Arrow&&q.JpegQuality==92&&q.AfterCapture==AfterCapture.Ask&&q.Theme==AppTheme.Dark);
   // The theme switches immediately, also in open editors
   var ew=new EditorWindow(img,q); ew.Show(); Color Back(Window x)=>((SolidColorBrush)x.FindResource("SolidBackgroundFillColorBaseBrush")).Color;
   Page("GeneralPageButton"); wq.UpdateLayout(); bool dark=Back(ew).R<80&&Back(wq).R<80; Wait(200); var wt=w; w=wq; Shot("dunkel.png"); w=wt; ((Selector)wq.FindName("ThemeBox")).SelectedValue=AppTheme.Light; Wait(200); Check("Design dunkel und sofort hell", dark&&Back(ew).R>200&&Back(wq).R>200); Reset(); Check("Standardwerte Allgemein", q.Theme==AppTheme.System); ew.Close(); }

  // Named themes: readable, applied to both windows and completely removed again
  static double Lum(Color c){ double L(byte b){ var v=b/255.0; return v<=0.03928?v/12.92:Math.Pow((v+0.055)/1.055,2.4); } return 0.2126*L(c.R)+0.7152*L(c.G)+0.0722*L(c.B); } static double Contrast(Color x,Color y){ double p=Lum(x),q=Lum(y); return (Math.Max(p,q)+0.05)/(Math.Min(p,q)+0.05); }
  { var tq=new AppSettings(); using var th=new HotkeyService(tq); var tw=new SettingsWindow(tq,th); tw.Closing+=(_,e)=>e.Cancel=true; tw.Show(); var te=new EditorWindow(img,tq); te.Show(); var box=(Selector)tw.FindName("ThemeBox"); Color C2(Window x,string k)=>((SolidColorBrush)x.FindResource(k)).Color;
   string[] ks=["SolidBackgroundFillColorBaseBrush","TextFillColorPrimaryBrush","ComboBoxForeground","SliderThumbBackground","AccentBrush"]; box.SelectedValue=AppTheme.Light; Wait(50); var plain=ks.Select(k=>C2(te,k)).ToArray();
   foreach(var (id,name,p) in Snipnote.Shared.Theme.Named){ box.SelectedValue=id; Wait(120); var min=new[]{Contrast(p.Text,p.Background),Contrast(p.Text,p.Surface),Contrast(p.SubtleText,p.Background),Contrast(p.SubtleText,p.Surface),Contrast(p.OnAccent,p.Accent)}.Min(); var acc=Math.Min(Contrast(p.Accent,p.Surface),Contrast(p.Accent,p.Background)); Check($"{name}: Kontrast Text {min:0.0}, Akzent {acc:0.0}", min>=4.5&&acc>=3); Check($"{name} wirkt in beiden Fenstern", new Window[]{tw,te}.All(x=>C2(x,ks[0])==p.Background&&C2(x,"AccentBrush")==p.Accent)&&tq.Theme==id); Shot($"theme-{id}.png",tw); Shot($"theme-{id}-editor.png",te); }
   // A window that opens with a theme needs the right base as well, for everything the palette does not list
   foreach(var id in Enum.GetValues<AppTheme>().Where(t=>t!=AppTheme.System)){ var so=new AppSettings{Theme=id}; using var ho=new HotkeyService(so); Window[] fresh=[new SettingsWindow(so,ho),new EditorWindow(img,so)]; fresh[0].Closing+=(_,e)=>e.Cancel=true; foreach(var x in fresh) x.Show(); Wait(80); bool isDark=id!=AppTheme.Light&&(id==AppTheme.Dark||Snipnote.Shared.Theme.Named.Single(t=>t.Theme==id).Palette.IsDark); Check($"Start mit {id}", fresh.All(x=>C2(x,"TextFillColorTertiaryBrush").R>128==isDark&&C2(x,ks[0]).R<128==isDark)); fresh[0].Hide(); fresh[1].Close(); }
   box.SelectedValue=AppTheme.Light; Wait(100); Check("danach wieder Originalfarben", ks.Select(k=>C2(te,k)).SequenceEqual(plain)); te.Close(); tw.Hide(); }

  // Default when saving
  foreach(var jpeg in new[]{false,true}){ var ed=new EditorWindow(img,new AppSettings{SaveAsJpeg=jpeg}); var dlg=(Microsoft.Win32.SaveFileDialog)typeof(EditorWindow).GetMethod("CreateSaveDialog",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.Invoke(ed,null)!; Check("Dialog schlaegt "+(jpeg?"JPG":"PNG")+" vor", dlg.FilterIndex==(jpeg?2:1)&&dlg.DefaultExt.TrimStart('.')==(jpeg?"jpg":"png")); ed.Close(); }

  // Mouse pointer: differences only close to it
  var back=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,WindowState=WindowState.Maximized,Background=Brushes.SteelBlue,Topmost=true,ShowInTaskbar=false}; back.Show(); Wait(600);
  var without=ScreenSnapshot.Take(); var with=ScreenSnapshot.Take(true); var pos=System.Windows.Forms.Cursor.Position; back.Close();
  int bw=with.Image.PixelWidth,bh=with.Image.PixelHeight; var p1=new int[bw*bh]; var p2=new int[bw*bh]; without.Image.CopyPixels(p1,bw*4,0); with.Image.CopyPixels(p2,bw*4,0); var diff=Enumerable.Range(0,p1.Length).Where(i=>((p1[i]^p2[i])&0xFFFFFF)!=0).ToList();
  Console.WriteLine($"Maus {pos}, geaenderte Pixel {diff.Count}"+(diff.Count>0?$", x {diff.Min(i=>i%bw)}..{diff.Max(i=>i%bw)}, y {diff.Min(i=>i/bw)}..{diff.Max(i=>i/bw)}":""));
  Check("Mauszeiger im Bild", diff.Count>0&&diff.All(i=>Math.Abs(i%bw+with.Bounds.X-pos.X)<100&&Math.Abs(i/bw+with.Bounds.Y-pos.Y)<100));
  if(with.Crop(new Int32Rect(pos.X-60,pos.Y-60,120,120)) is { } cut){ var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(cut)); using var o=File.Create(Path.Combine(dir,"zeiger.png")); e.Save(o); }
  Console.WriteLine("Fehlgeschlagen: "+fails);
  Environment.Exit(fails); // without closing so that the real settings stay untouched
 }}
