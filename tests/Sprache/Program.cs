using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Automation; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Editor; using Snipnote.Settings; using Snipnote.Shared; using Snipnote.Shell;
// German and English: completeness of the texts, windows, tool keys and switching in the settings
static class P {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static int fails; static void Check(string n,bool ok){ Console.WriteLine((ok?"ok    ":"FEHLER ")+n); if(!ok) fails++; }
 static Dictionary<string,string> Texts(AppLanguage l){ Strings.Use(l); return typeof(Strings).GetProperties(BindingFlags.Public|BindingFlags.Static).Where(p=>p.PropertyType==typeof(string)).ToDictionary(p=>p.Name,p=>(string)p.GetValue(null)!); }
 // Every text that a window shows, including tooltips and names for screen readers
 static IEnumerable<string> Shown(DependencyObject o){
  if(o is TextBlock t) yield return t.Text; if(o is ContentControl{Content:string c}) yield return c; if(o is FrameworkElement{ToolTip:string tip}) yield return tip; yield return AutomationProperties.GetName(o);
  if(o is SettingRow row){ yield return row.Title??""; yield return row.Hint??""; }
  if(o is System.Windows.Controls.Primitives.Selector box) foreach(var i in box.ItemsSource) yield return (string)i.GetType().GetProperty("Name")!.GetValue(i)!;
  foreach(var child in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) foreach(var s in Shown(child)) yield return s; }
 [STAThread] static int Main(string[] a){
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var de=Texts(AppLanguage.German); var en=Texts(AppLanguage.English); string[] same=["Orange","Text","Editor","Transparent","Ocr"];
  Check($"{de.Count} Texte in beiden Sprachen verschieden", de.All(p=>p.Value.Length>0&&en[p.Key].Length>0&&(p.Value!=en[p.Key]||same.Contains(p.Key))));
  Check("keine Umlaute im Englischen", !en.Values.Any(v=>v.Any(c=>"äöüÄÖÜß".Contains(c))));
  var german=de.Where(p=>p.Value!=en[p.Key]).Select(p=>p.Value).ToHashSet();

  var img=BitmapSource.Create(900,480,96,96,PixelFormats.Bgr32,null,Enumerable.Repeat((byte)240,900*480*4).ToArray(),3600); img.Freeze();
  foreach(var language in new[]{AppLanguage.German,AppLanguage.English}){
   Strings.Use(language); bool isEn=language==AppLanguage.English; var w=new EditorWindow(img,new AppSettings()); w.Show(); w.Activate();
   void Idle()=>w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle); Idle(); var s=(EditorCanvas)w.FindName("Surface");
   void Shot(Window x,string n){ Idle(); var c=(FrameworkElement)x.Content; double z=1.5; var r=new RenderTargetBitmap((int)(c.ActualWidth*z),(int)(c.ActualHeight*z),96*z,96*z,PixelFormats.Pbgra32); r.Render(c); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o=File.Create(Path.Combine(a[0],$"{language}-{n}.png")); e.Save(o); }
   void Press(Key k){ s.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,k){RoutedEvent=Keyboard.KeyDownEvent}); }
   if(isEn){ var found=Shown(w).Where(german.Contains).Distinct().ToList(); Check("Editor ganz auf Englisch "+string.Join(", ",found), found.Count==0); }

   // Each key selects its tool, and the tooltip names exactly this key
   var map=ToolLabels.CreateKeyMap(); bool keys=map.Count==Enum.GetValues<EditorTool>().Length; foreach(var (key,tool) in map){ s.Tool=tool==EditorTool.Select?EditorTool.Line:EditorTool.Select; Press(key); keys&=s.Tool==tool&&ToolLabels.ToolTip(tool).Split('\n')[0].EndsWith($"({key})"); }
   Check("Tasten der Werkzeuge "+string.Join("",map.Keys), keys);
   // An open editor keeps the keys that its tooltips show
   Strings.Use(isEn?AppLanguage.German:AppLanguage.English); s.Tool=EditorTool.Select; Press(isEn?Key.A:Key.P); Check("offener Editor behaelt seine Tasten", s.Tool==EditorTool.Arrow); Strings.Use(language);

   // Widest options bar at the minimum size
   s.Tool=EditorTool.Bubble; s.BeginDrag(s.ToView(new Point(200,300))); s.ContinueDrag(s.ToView(new Point(350,150)),false); s.EndDrag(); ((TextBox)typeof(EditorCanvas).GetField("_textBox",F)!.GetValue(s)!).Text="Text"; s.FinishText();
   w.Width=880; w.Height=520; Shot(w,"editor"); var bar=(FrameworkElement)w.FindName("OptionsBar"); double cw=((FrameworkElement)w.Content).ActualWidth, x=bar.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)).X; Check($"Optionsleiste passt ({x:0}..{x+bar.ActualWidth:0} von {cw:0})", x>=66&&x+bar.ActualWidth<=cw-10&&bar.ActualWidth>=((FrameworkElement)VisualTreeHelper.GetChild(bar,0)).DesiredSize.Width-0.5);
   double X(string n)=>((FrameworkElement)w.FindName(n)).TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)).X; Check("Kopfzeile passt", X("HeaderSize")+((FrameworkElement)w.FindName("HeaderSize")).ActualWidth+8<X("OcrButton"));
   s.Tool=EditorTool.Crop; Shot(w,"zuschneiden"); x=bar.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)).X; Check($"Leiste Zuschneiden/Skalieren passt ({x:0}..{x+bar.ActualWidth:0} von {cw:0})", x>=66&&x+bar.ActualWidth<=cw-10&&bar.ActualWidth>=((FrameworkElement)VisualTreeHelper.GetChild(bar,0)).DesiredSize.Width-0.5); s.Tool=EditorTool.Rotate; Shot(w,"drehen"); x=bar.TransformToAncestor((Visual)w.Content).Transform(new Point(0,0)).X; Check($"Leiste Drehen/Spiegeln passt ({x:0}..{x+bar.ActualWidth:0} von {cw:0})", x>=66&&x+bar.ActualWidth<=cw-10); while(s.Document.CanUndo) s.Undo(); w.Close();

   var st=new AppSettings{Language=language}; using var hk=new HotkeyService(st); var sw=new SettingsWindow(st,hk); sw.Closing+=(_,e)=>e.Cancel=true; // Closing would overwrite the real settings
   sw.Show(); Idle(); if(isEn){ var found=Shown(sw).Where(german.Contains).Distinct().ToList(); Check("Einstellungen ganz auf Englisch "+string.Join(", ",found), found.Count==0); }
   foreach(var page in new[]{"General","Capture","Magnifier","Editor"}){ ((RadioButton)sw.FindName(page+"PageButton")).IsChecked=true; Shot(sw,"einstellungen-"+page);
    // Labels and controls share a row and must not be cut off
    var cut=new List<string>(); void Walk(DependencyObject o){ if(o is TextBlock{IsVisible:true,TextWrapping:TextWrapping.NoWrap} t){ var slot=System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(t); if(slot!=null) cut.Add(t.Text); } for(int i=0;i<VisualTreeHelper.GetChildrenCount(o);i++) Walk(VisualTreeHelper.GetChild(o,i)); } Walk(sw);
    Check($"Seite {page} nichts abgeschnitten {string.Join(", ",cut)}", cut.Count==0); }

   // Pages fit without scrolling, and clicking a row toggles its switch
   var view=(ScrollViewer)((FrameworkElement)((FrameworkElement)sw.FindName("CapturePage")).Parent).Parent; foreach(var page in new[]{"General","Capture","Magnifier","Editor"}){ ((RadioButton)sw.FindName(page+"PageButton")).IsChecked=true; Idle(); Check($"Seite {page} ohne Scrollen ({view.ExtentHeight:0} von {view.ViewportHeight:0})", view.ScrollableHeight==0); }
   var cursor=(CheckBox)sw.FindName("CursorBox"); ((UIElement)cursor.Parent).RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent}); Check("Klick auf die Zeile schaltet um", cursor.IsChecked==true&&st.CaptureCursor);

   // Switching in the settings
   int changed=0; sw.LanguageChanged+=()=>changed++; var choice=(ComboBox)sw.FindName("LanguageBox"); choice.SelectedValue=isEn?AppLanguage.German:AppLanguage.English;
   Check("Umschalten wirkt und meldet sich einmal", changed==1&&Strings.IsGerman==isEn&&st.Language==(isEn?AppLanguage.German:AppLanguage.English));
   choice.SelectedValue=AppLanguage.System; Check("Wie Windows", Strings.IsGerman==Strings.IsGermanFor(AppLanguage.System)); sw.Hide(); }

  var f=Path.Combine(a[0],"settings.json"); new AppSettings{Language=AppLanguage.English}.TrySave(f); Check("gespeichert und geladen", AppSettings.Load(f).Language==AppLanguage.English);
  File.WriteAllText(f,"{\"MagnifierSize\":240}"); Check("alte Datei: wie Windows", AppSettings.Load(f) is {Language:AppLanguage.System,MagnifierSize:240});
  File.WriteAllText(f,"{\"Language\":77}"); Check("ungueltige Sprache ersetzt", AppSettings.Load(f).Language==AppLanguage.System);
  Strings.Use(AppLanguage.English); Check("Kuerzel auf Englisch", Hotkey.DefaultAppend.ToString()=="Ctrl+Alt+PrtScn"&&Hotkey.DefaultRepeat.ToString()=="Shift+PrtScn");
  Console.WriteLine("Fehlgeschlagen: "+fails); Environment.Exit(fails); return 0;
 }}
