using System; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Snipnote.Capture; using Snipnote.Editor; using Snipnote.Settings; using Snipnote.Shared; using Snipnote.Shell;

// Creates the pictures for the README in both languages. Not a test: run it with "bash tests/run.sh Readmebilder"
// and copy tests/out/Readmebilder/bilder to docs/images. Everything shown is made up, the real desktop is never captured.
static class P
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Color Ink = Color.FromRgb(0x1E, 0x1F, 0x26), Muted = Color.FromRgb(0x6B, 0x72, 0x80), Accent = Color.FromRgb(0x4F, 0x6B, 0xFF);
    static double scale;
    static bool german;
    static string dir = "";

    static string T(string de, string en) => german ? de : en;
    static Brush B(Color c) => new SolidColorBrush(c);
    static Brush B(byte r, byte g, byte b) => new SolidColorBrush(Color.FromRgb(r, g, b));

    static void Text(DrawingContext dc, string s, double size, Color color, double x, double y, bool bold = false, double right = 0)
    {
        var t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, B(color), scale);
        dc.DrawText(t, new Point(right > 0 ? right - t.Width : x, y));
    }

    /// <summary>Renders a drawing in DIP the way a screen with the current scale factor would show it.</summary>
    static BitmapSource Draw(double width, double height, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) { dc.PushTransform(new ScaleTransform(scale, scale)); draw(dc); dc.Pop(); }
        var r = new RenderTargetBitmap((int)(width * scale), (int)(height * scale), 96, 96, PixelFormats.Pbgra32);
        r.Render(v);
        var f = new FormatConvertedBitmap(r, PixelFormats.Bgr32, null, 0);
        f.Freeze();
        return f;
    }

    static void Invoice(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 860, 470));
        dc.DrawRectangle(B(0x24, 0x2B, 0x4D), null, new Rect(0, 0, 860, 46));
        dc.DrawEllipse(B(0xF9, 0xC8, 0x2B), null, new Point(32, 23), 9, 9);
        Text(dc, T("Beispiel-Kaffee", "Example Coffee"), 15, Colors.White, 50, 12, true);
        Text(dc, T("Bestellungen", "Orders"), 13, Colors.White, 640, 14);
        Text(dc, T("Konto", "Account"), 13, Colors.White, 760, 14);
        Text(dc, T("Rechnung 2026-0417", "Invoice 2026-0417"), 24, Ink, 32, 66, true);
        Text(dc, T("Kundin", "Customer"), 12, Muted, 32, 112);
        Text(dc, T("Erika Mustermann", "Jane Doe"), 14, Ink, 32, 130);
        Text(dc, T("Kartennummer", "Card number"), 12, Muted, 250, 112);
        Text(dc, "4000 1234 5678 9010", 14, Ink, 250, 130);
        Text(dc, T("Fällig am", "Due date"), 12, Muted, 470, 112);
        Text(dc, T("31. Januar 2027", "January 31, 2027"), 14, Ink, 470, 130);
        dc.DrawRectangle(B(0xF1, 0xF3, 0xF8), null, new Rect(32, 170, 560, 30));
        Text(dc, T("Artikel", "Item"), 12, Muted, 44, 177);
        Text(dc, T("Menge", "Qty"), 12, Muted, 0, 177, right: 420);
        Text(dc, T("Preis", "Price"), 12, Muted, 0, 177, right: 580);
        (string, string, string)[] rows =
        [
            (T("Espressobohnen, 1 kg", "Espresso beans, 1 kg"), "2", T("37,80 €", "€37.80")),
            (T("Filterpapier, 100 Stück", "Paper filters, pack of 100"), "3", T("8,70 €", "€8.70")),
            (T("Handmühle", "Hand grinder"), "1", T("49,00 €", "€49.00")),
            (T("Versand", "Shipping"), "1", T("4,90 €", "€4.90"))
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 209 + i * 36;
            Text(dc, rows[i].Item1, 14, Ink, 44, y);
            Text(dc, rows[i].Item2, 14, Ink, 0, y, right: 420);
            Text(dc, rows[i].Item3, 14, Ink, 0, y, right: 580);
            dc.DrawRectangle(B(0xE4, 0xE7, 0xEE), null, new Rect(32, y + 27, 560, 1));
        }
        Text(dc, T("Gesamt", "Total"), 16, Ink, 44, 362, true);
        Text(dc, T("100,40 €", "€100.40"), 16, Ink, 0, 362, true, 580);
        dc.DrawRoundedRectangle(B(0x1F, 0xA9, 0x71), null, new Rect(432, 408, 160, 38), 6, 6);
        Text(dc, T("Jetzt bezahlen", "Pay now"), 14, Colors.White, german ? 465 : 486, 417, true);
    }

    static void Save(BitmapSource image, string name)
    {
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(image));
        using var o = File.Create(Path.Combine(dir, name + ".png"));
        e.Save(o);
    }

    /// <summary>Window content with rounded corners and a fine border on a transparent background.</summary>
    static void SaveWindow(Window w, string name)
    {
        Idle(w);
        var c = (FrameworkElement)w.Content;
        var size = new Rect(0, 0, c.ActualWidth, c.ActualHeight);
        var content = new RenderTargetBitmap((int)(size.Width * scale), (int)(size.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        content.Render(c);
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
        {
            dc.DrawRoundedRectangle(new ImageBrush(content), null, size, 8, 8);
            size.Inflate(-0.5, -0.5);
            dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(0x70, 0x80, 0x80, 0x80)), 1), size, 8, 8);
        }
        var r = new RenderTargetBitmap(content.PixelWidth, content.PixelHeight, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        r.Render(v);
        Save(r, name);
    }

    static void Idle(Window w) => w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    static EditorWindow Open(BitmapSource image, double width, double height)
    {
        var w = new EditorWindow(image, new AppSettings { Theme = AppTheme.Light });
        w.Show();
        (w.Width, w.Height) = (width, height);
        Idle(w);
        return w;
    }

    static void Close(EditorWindow w)
    {
        var s = (EditorCanvas)w.FindName("Surface");
        s.FinishText();
        while (s.Document.CanUndo) s.Undo();
        w.Close();
    }

    static void Editor()
    {
        var w = Open(Draw(860, 470, Invoice), 1010, 660);
        var s = (EditorCanvas)w.FindName("Surface");
        Point At(double x, double y) => s.ToView(new Point(x * scale, y * scale));
        void Drag(EditorTool tool, double x1, double y1, double x2, double y2)
        {
            s.Tool = EditorTool.Select;
            s.Tool = tool;
            s.BeginDrag(At(x1, y1));
            s.ContinueDrag(At(x2, y2), false);
            s.EndDrag();
        }
        void Type(string t)
        {
            ((TextBox)typeof(EditorCanvas).GetField("_textBox", F)!.GetValue(s)!).Text = t;
            s.FinishText();
        }
        void Size(EditorTool tool, double size)
        {
            s.Tool = EditorTool.Select;
            s.Tool = tool;
            s.ChangeStyle(q => q with { Size = size * scale }, "size");
        }

        Drag(EditorTool.Marker, 38, 242, 586, 268);
        Size(EditorTool.Pixelate, 8);
        Drag(EditorTool.Pixelate, 246, 130, 390, 152);
        Size(EditorTool.Rectangle, 2.5);
        Drag(EditorTool.Rectangle, 424, 400, 600, 454);
        Size(EditorTool.Arrow, 3.5);
        Drag(EditorTool.Arrow, 690, 428, 612, 428);
        Size(EditorTool.Number, 15);
        foreach (var (x, y) in new[] { (412.0, 141.0), (612.0, 255.0), (712.0, 428.0) })
        {
            s.Tool = EditorTool.Select;
            s.Tool = EditorTool.Number;
            s.BeginDrag(At(x, y));
            s.EndDrag();
        }
        Size(EditorTool.Bubble, 16);
        Drag(EditorTool.Bubble, 592, 372, 715, 318);
        Type(T("Stimmt der\nBetrag so?", "Is this amount\ncorrect?"));
        SaveWindow(w, "editor");
        Close(w);
    }

    static void Capture()
    {
        // A desktop with one window
        var image = Draw(1000, 625, dc =>
        {
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x2B, 0x3A, 0x8C), Color.FromRgb(0x7A, 0xB8, 0xD9), 60), null, new Rect(0, 0, 1000, 625));
            dc.DrawRoundedRectangle(B(0xE9, 0xEC, 0xF3), null, new Rect(70, 50, 860, 500), 8, 8);
            dc.DrawGeometry(null, new Pen(B(Muted), 1), Geometry.Parse("M836,65.5 H846 M866.5,60.5 H875.5 V69.5 H866.5 Z M896,60 L906,70 M906,60 L896,70"));
            dc.PushTransform(new TranslateTransform(70, 80));
            Invoice(dc);
            dc.Pop();
        });
        var bounds = new Int32Rect(0, 0, image.PixelWidth, image.PixelHeight);
        var snapshot = (ScreenSnapshot)typeof(ScreenSnapshot).GetConstructors(F).Single().Invoke([bounds, image]);
        var overlay = new SelectionOverlay(snapshot, [], new AppSettings { MagnifierSize = 180 });
        object Pixel(double x, double y)
        {
            var p = Activator.CreateInstance(typeof(SelectionOverlay).GetField("_cursor", F)!.FieldType)!;
            p.GetType().GetField("X")!.SetValue(p, (int)(x * scale));
            p.GetType().GetField("Y")!.SetValue(p, (int)(y * scale));
            return p;
        }
        void Set(string field, object value) => typeof(SelectionOverlay).GetField(field, F)!.SetValue(overlay, value);
        Set("_dragStart", Pixel(96, 480));
        Set("_cursor", Pixel(664, 248));
        Set("_isDragging", true);
        // Never shown, so nothing covers the screen
        var content = (FrameworkElement)overlay.Content;
        overlay.Content = null;
        content.Measure(new Size(1000, 625));
        content.Arrange(new Rect(0, 0, 1000, 625));
        content.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(content).DpiScaleX;
        var r = new RenderTargetBitmap(image.PixelWidth, image.PixelHeight, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
        r.Render(content);
        Save(r, "capture");
    }

    static void Ocr()
    {
        var w = Open(Draw(860, 470, Invoice), 1010, 650);
        var s = (EditorCanvas)w.FindName("Surface");
        var region = new Int32Rect((int)(36 * scale), (int)(204 * scale), (int)(230 * scale), (int)(140 * scale));
        var frame = new DispatcherFrame();
        var task = TextRecognition.ReadAsync(s.Document.State, region);
        task.ContinueWith(_ => frame.Continue = false);
        Dispatcher.PushFrame(frame);
        s.Tool = EditorTool.Ocr;
        typeof(EditorWindow).GetMethod("ShowMessage", F)!.Invoke(w, [Strings.OcrCopied((task.Result ?? "").ReplaceLineEndings(" "))]);
        s.BeginDrag(s.ToView(new Point(region.X, region.Y)));
        s.ContinueDrag(s.ToView(new Point(region.X + region.Width, region.Y + region.Height)), false);
        SaveWindow(w, "ocr");
        s.EndDrag();
        Close(w);
    }

    static void Scroll()
    {
        // Two captures of the same spot and what Snipnote makes of them
        const double width = 300, height = 250, offset = 150;
        var page = Draw(width, height + offset, dc =>
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height + offset));
            Text(dc, T("Rezept: Cold Brew", "Recipe: cold brew"), 18, Ink, 20, 14, true);
            string[] steps = german
                ? ["80 g Kaffee grob mahlen", "1 Liter kaltes Wasser zugeben", "Gut umrühren", "Abdecken und kalt stellen", "12 Stunden ziehen lassen", "Durch einen Filter gießen", "Mit Eis servieren"]
                : ["Coarsely grind 80 g of coffee", "Add 1 liter of cold water", "Stir well", "Cover and put in the fridge", "Let it steep for 12 hours", "Pour through a filter", "Serve with ice"];
            for (var i = 0; i < steps.Length; i++)
            {
                var y = 56 + i * 48;
                dc.DrawRoundedRectangle(B(0xF1, 0xF3, 0xF8), null, new Rect(20, y, width - 40, 38), 6, 6);
                dc.DrawEllipse(B(Accent), null, new Point(40, y + 19), 10, 10);
                Text(dc, $"{i + 1}", 12, Colors.White, 36.5, y + 11, true);
                Text(dc, steps[i], 13, Ink, 60, y + 10);
            }
        });
        BitmapSource Part(double y)
        {
            var f = new FormatConvertedBitmap(new CroppedBitmap(page, new Int32Rect(0, (int)(y * scale), page.PixelWidth, (int)(height * scale))), PixelFormats.Bgr32, null, 0);
            f.Freeze();
            return f;
        }
        var (first, second) = (Part(0), Part(offset));
        var (state, outcome) = Stitcher.Append(new EditorDocument(first).State, second);
        if (outcome != StitchOutcome.Joined || state.Image.PixelHeight != page.PixelHeight) throw new InvalidOperationException($"{outcome}");

        Save(Draw(1060, 470, dc =>
        {
            dc.DrawRectangle(B(0xEE, 0xF1, 0xF6), null, new Rect(0, 0, 1060, 470));
            void Panel(BitmapSource image, double x, string label)
            {
                var r = new Rect(x, 50, image.PixelWidth / scale, image.PixelHeight / scale);
                Text(dc, label, 15, Ink, x, 18, true);
                dc.DrawImage(image, r);
                dc.DrawRectangle(null, new Pen(B(0xC3, 0xC8, 0xD4), 1), r);
            }
            Panel(first, 30, T($"1. Aufnehmen ({Hotkey.DefaultCapture})", $"1. Capture ({Hotkey.DefaultCapture})"));
            Panel(second, 370, T($"2. Scrollen, {Hotkey.DefaultAppend}", $"2. Scroll, {Hotkey.DefaultAppend}"));
            Panel(state.Image, 730, T("3. Ein zusammenhängendes Bild", "3. One continuous image"));
            var pen = new Pen(B(Accent), 4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(null, pen, Geometry.Parse("M684,175 H714 M704,165 L714,175 L704,185"));
        }), "scrolling");
    }

    static void Settings()
    {
        // Never closed: SettingsWindow would save into the real settings file
        var settings = new AppSettings { Theme = AppTheme.Dark };
        var w = new SettingsWindow(settings, new HotkeyService(settings));
        w.Closing += (_, e) => e.Cancel = true;
        w.Show();
        ((RadioButton)w.FindName("CapturePageButton")).IsChecked = true;
        // The shortcuts are not registered here, which would otherwise be reported as a conflict
        typeof(SettingsWindow).GetMethod("ShowHint", F)!.Invoke(w, [Strings.HotkeyHint, false]);
        SaveWindow(w, "settings");
        ((RadioButton)w.FindName("GeneralPageButton")).IsChecked = true;
        ((System.Windows.Controls.Primitives.Selector)w.FindName("ThemeBox")).SelectedValue = AppTheme.Nord;
        SaveWindow(w, "themes");
        w.Hide();
    }

    [STAThread]
    static void Main(string[] a)
    {
        _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        scale = VisualTreeHelper.GetDpi(new DrawingVisual()).DpiScaleX;
        foreach (var (name, language) in new[] { ("de", AppLanguage.German), ("en", AppLanguage.English) })
        {
            Strings.Use(language);
            german = Strings.IsGerman;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(german ? "de-DE" : "en-US");
            Directory.CreateDirectory(dir = Path.Combine(a[0], name));
            Editor();
            Capture();
            Ocr();
            Scroll();
            Settings();
        }
        Console.WriteLine($"ok    Bilder bei {scale:P0} Skalierung erzeugt");
        Environment.Exit(0);
    }
}
