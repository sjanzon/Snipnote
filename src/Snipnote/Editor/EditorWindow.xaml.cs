using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Snipnote.Settings;
using Snipnote.Shared;

namespace Snipnote.Editor;

public partial class EditorWindow : Window
{
    private readonly EditorDocument _document;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _messageTimer = new() { Interval = TimeSpan.FromSeconds(2.5) };

    private EditorState _exportedState;
    private bool _updatingOptions;

    /// <summary>Captured region in desktop coordinates so that further captures hit the same spot.</summary>
    public Int32Rect? CaptureRegion { get; init; }

    /// <summary>The settings button was clicked.</summary>
    public event Action? SettingsRequested;

    public EditorWindow(BitmapSource image, AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        Theme.Apply(this, settings.Theme);
        _document = new EditorDocument(image);
        _exportedState = _document.State;

        Title = $"{AppInfo.Name} – {image.PixelWidth} × {image.PixelHeight}";
        HeaderName.Text = AppInfo.Name;
        // Otherwise WPF picks the smallest size from the file and the icon becomes blurry
        HeaderIcon.Source = BitmapDecoder.Create(new Uri("pack://application:,,,/Snipnote;component/Assets/Snipnote.ico"),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth);
        HeaderSize.Text = $"{image.PixelWidth} × {image.PixelHeight}";
        foreach (var (name, color) in ColorPalette.Colors) AddSwatches(name, color);

        _headerLabels = [.. new ContentControl[] { SettingsButton, SaveButton, CopyButton, OcrButton }.Select(b => (b, b.Content))];
        Header.SizeChanged += (_, _) => FitHeaderLabels();

        PlaceOptionsBar();
        Surface.Document = _document;
        Surface.UseDefaultColor(settings.DefaultColor);
        Surface.Tool = settings.DefaultTool;
        Surface.SelectionChanged += UpdateOptions;
        Surface.ToolChanged += UpdateOptions;
        Surface.CropChanged += UpdateOptions;
        Surface.OcrRequested += region => _ = CopyTextAsync(region);
        Surface.ZoomChanged += () => ZoomButton.Content = $"{Surface.Zoom:P0}";
        _document.Changed += () =>
        {
            UpdateOptions();
            HeaderSize.Text = $"{_document.State.Area.Width} × {_document.State.Area.Height}";
            FitHeaderLabels();
            CommandManager.InvalidateRequerySuggested();
        };

        foreach (var button in Tools.Children.OfType<RadioButton>())
        {
            var tool = (EditorTool)button.CommandParameter;
            LabelTool(button, tool);
            button.Click += (_, _) =>
            {
                Surface.Tool = tool;
                Surface.Focus();
            };
        }
        LabelTool(OcrButton, EditorTool.Ocr);
        ConnectFill(FillNone, FillMode.None);
        ConnectFill(FillColor, FillMode.Color);
        ConnectFill(FillErase, FillMode.Erase);
        ConnectColor(TextColorButton, ColorPart.Text);
        ConnectColor(BackgroundColorButton, ColorPart.Background);
        ConnectColor(BorderColorButton, ColorPart.Border);
        PopupNone.Click += (_, _) => ApplyPartColor(null);
        ConnectBorderType(BorderRounded, BorderType.Rounded);
        ConnectBorderType(BorderSquare, BorderType.Square);
        ConnectBorderType(BorderDashed, BorderType.Dashed);
        ConnectBorderType(BorderDotted, BorderType.Dotted);
        ColorPopup.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            ColorPopup.IsOpen = false;
            Surface.Focus();
        };
        Connect(ShapeRounded, () => Surface.ChangeBubbleShape(BubbleShape.Rounded));
        Connect(ShapeOval, () => Surface.ChangeBubbleShape(BubbleShape.Oval));
        Connect(ShapeCloud, () => Surface.ChangeBubbleShape(BubbleShape.Cloud));
        Connect(TailWedge, () => Surface.ChangeBubbleTail(BubbleTail.Wedge));
        Connect(TailLine, () => Surface.ChangeBubbleTail(BubbleTail.Line));
        Connect(TailDots, () => Surface.ChangeBubbleTail(BubbleTail.Dots));
        SizeSlider.ValueChanged += (_, e) =>
        {
            SizeText.Text = $"{e.NewValue:0} px";
            if (!_updatingOptions) Surface.ChangeStyle(s => s with { Size = e.NewValue }, "size");
        };
        ScaleSlider.ValueChanged += (_, e) =>
        {
            if (!_updatingOptions) Surface.ScaleImage(e.NewValue / 100);
        };
        ConnectSizeBox(WidthBox, area => area.Width);
        ConnectSizeBox(HeightBox, area => area.Height);
        AngleSlider.ValueChanged += (_, e) =>
        {
            AngleReset.Content = $"{e.NewValue:0}°";
            if (!_updatingOptions) Surface.RotateFreely(e.NewValue);
        };
        _messageTimer.Tick += (_, _) =>
        {
            _messageTimer.Stop();
            Message.Visibility = Visibility.Collapsed;
        };

        UpdateOptions();
        Loaded += (_, _) => Surface.Focus();
    }

    private static void LabelTool(RadioButton button, EditorTool tool)
    {
        button.ToolTip = ToolLabels.ToolTip(tool);
        AutomationProperties.SetName(button, ToolLabels.Name(tool));
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        Surface.FinishText();
        SettingsRequested?.Invoke();
    }

    // ---- Window ----

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Open on the monitor with the mouse, in physical pixels because of differing scale factors
        var area = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        var handle = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowPos(handle, 0, area.X, area.Y, 800, 600, NativeMethods.SwpNoActivate);

        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var image = _document.State.Image;
        var (maxWidth, maxHeight) = (area.Width * 0.9, area.Height * 0.9);
        var width = (int)Math.Clamp(image.PixelWidth + 110 * dpi, Math.Min(900 * dpi, maxWidth), maxWidth);
        var height = (int)Math.Clamp(image.PixelHeight + 150 * dpi, Math.Min(560 * dpi, maxHeight), maxHeight);
        NativeMethods.SetWindowPos(handle, 0, area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2,
            width, height, NativeMethods.SwpNoActivate);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        var maximized = WindowState == WindowState.Maximized;
        MaximizeButton.Tag = FindResource(maximized ? "IconRestore" : "IconMaximize");
        var label = maximized ? Strings.Restore : Strings.Maximize;
        MaximizeButton.ToolTip = label;
        AutomationProperties.SetName(MaximizeButton, label);

        // Windows pushes the frame of maximized windows beyond the edge of the screen
        var border = 0.0;
        if (maximized)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            border = (NativeMethods.GetSystemMetricsForDpi(NativeMethods.SmCxSizeFrame, (uint)dpi.PixelsPerInchX)
                      + NativeMethods.GetSystemMetricsForDpi(NativeMethods.SmCxPaddedBorder, (uint)dpi.PixelsPerInchX)) / dpi.DpiScaleX;
        }
        Root.Margin = new Thickness(border);
    }

    /// <summary>Labeled buttons of the header, the first one loses its label first.</summary>
    private readonly (ContentControl Button, object Label)[] _headerLabels;

    /// <summary>Width of the right buttons with all labels, and what hiding each label saves. Null before the first layout.</summary>
    private (double Full, double[] Savings)? _headerWidths;

    /// <summary>Hides as many labels as necessary so that the size of the picture still fits between the buttons.</summary>
    private void FitHeaderLabels()
    {
        if (Header.ActualWidth == 0) return;
        // Measured only once with all labels: within a layout pass, measuring again would return outdated widths
        _headerWidths ??= (HeaderRight.DesiredSize.Width,
            [.. _headerLabels.Select(l => l.Button.DesiredSize.Width - l.Button.MinWidth - l.Button.Margin.Left - l.Button.Margin.Right)]);
        var (width, savings) = _headerWidths.Value;

        const double sizeMargin = 16;
        HeaderSize.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var room = Header.ActualWidth - HeaderLeft.DesiredSize.Width - HeaderSize.DesiredSize.Width - sizeMargin;
        for (var i = 0; i < savings.Length; i++)
        {
            var (button, label) = _headerLabels[i];
            var fits = width <= room;
            button.Content = fits ? label : null;
            if (!fits) width -= savings[i];
        }
        // The text was measured without its column
        Header.InvalidateMeasure();
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        FinishInput();
        if (e.Cancel || ReferenceEquals(_document.State, _exportedState)) return;

        var answer = MessageBox.Show(this, Strings.SaveChangesQuestion,
            AppInfo.Name, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        e.Cancel = answer == MessageBoxResult.Cancel || (answer == MessageBoxResult.Yes && !Save());
    }

    private void ShowMessage(string text)
    {
        MessageText.Text = text;
        Message.Visibility = Visibility.Visible;
        _messageTimer.Stop();
        _messageTimer.Start();
    }

    // ---- Options ----

    private enum ColorPart { Text, Background, Border }

    /// <summary>Part of the element the palette is currently open for.</summary>
    private ColorPart _colorPart;

    private void AddSwatches(string name, Color color)
    {
        AddSwatch(Swatches, "Color", name, color, () => ApplyColor(color));
        AddSwatch(PopupSwatches, "PopupColor", name, color, () => ApplyPartColor(color));
    }

    private void AddSwatch(Panel panel, string group, string name, Color color, Action apply)
    {
        var swatch = new RadioButton
        {
            Style = (Style)FindResource("Swatch"),
            GroupName = group,
            Background = new SolidColorBrush(color),
            ToolTip = name
        };
        AutomationProperties.SetName(swatch, name);
        swatch.Click += (_, _) => apply();
        panel.Children.Add(swatch);
    }

    /// <summary>Moves the options bar to the side chosen in the settings. Messages appear on the opposite side.</summary>
    public void PlaceOptionsBar()
    {
        var onTop = _settings.OptionsBarOnTop;
        OptionsBar.VerticalAlignment = onTop ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        Message.VerticalAlignment = onTop ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        Surface.OptionsOnTop = onTop;

        // The palette opens towards the picture, with its tip on the side of the bar
        ColorPopup.IsOpen = false;
        ColorPopup.Placement = onTop ? PlacementMode.Bottom : PlacementMode.Top;
        ColorPopup.VerticalOffset = onTop ? 14 : -14;
        PopupPointer.VerticalAlignment = OptionsBar.VerticalAlignment;
        PopupPointer.Margin = onTop ? new Thickness(0, -8, 0, 0) : new Thickness(0, 0, 0, -8);
        PopupPointer.RenderTransform = new ScaleTransform(1, onTop ? -1 : 1);
    }

    private void ConnectColor(Button button, ColorPart part)
    {
        button.Click += (_, _) =>
        {
            _colorPart = part;
            UpdateOptions();
            ColorPopup.PlacementTarget = button;
            // Otherwise the click that closes the palette would reopen it right away
            button.IsHitTestVisible = false;
            ColorPopup.IsOpen = true;
            PointPopupAt(button);
            var current = PopupSwatches.Children.OfType<RadioButton>().Prepend(PopupNone).FirstOrDefault(s => s.IsChecked == true);
            (current ?? PopupSwatches.Children[0]).Focus();
        };
        ColorPopup.Closed += (_, _) => button.IsHitTestVisible = true;
    }

    /// <summary>Puts the tip of the palette over the center of the button, even if the screen edge shifts the palette.</summary>
    private void PointPopupAt(Button button)
    {
        var palette = (FrameworkElement)ColorPopup.Child;
        // If the window is just losing focus, the palette is already closed again
        if (PresentationSource.FromVisual(palette) is null) return;
        palette.UpdateLayout();
        var center = palette.PointFromScreen(button.PointToScreen(new Point(button.ActualWidth / 2, 0))).X;
        var left = Math.Clamp(center - PopupPointer.Width / 2, 10, Math.Max(10, palette.ActualWidth - PopupPointer.Width - 10));
        PopupPointer.Margin = new Thickness(left, PopupPointer.Margin.Top, 0, PopupPointer.Margin.Bottom);
    }

    private Color? PartColor(AnnotationStyle style) => _colorPart switch
    {
        ColorPart.Background => style.Background,
        ColorPart.Border => style.Border,
        _ => style.Color
    };

    /// <summary>Sets text, background or border. Null means transparent or no border.</summary>
    private void ApplyPartColor(Color? color)
    {
        ColorPopup.IsOpen = false;
        Surface.ChangeStyle(s => _colorPart switch
        {
            ColorPart.Background => s.WithBackground(color),
            ColorPart.Border => s with { Border = color },
            _ => s with { Color = color ?? s.Color }
        }, $"color{_colorPart}");
        UpdateOptions();
        Surface.Focus();
    }

    /// <summary>The palette stays open so that type and color can be chosen together.</summary>
    private void ConnectBorderType(RadioButton button, BorderType type) => button.Click += (_, _) =>
    {
        Surface.ChangeStyle(s => s.WithBorderType(type), "borderType");
        UpdateOptions();
    };

    private void ApplyColor(Color color)
    {
        Surface.ChangeStyle(s => s with { Color = color }, "color");
        UpdateOptions();
        Surface.Focus();
    }

    private void ConnectFill(RadioButton button, FillMode fill) => button.Click += (_, _) =>
    {
        Surface.ChangeStyle(s => s with { Fill = fill }, "fill");
        Surface.Focus();
    };

    private void Connect(RadioButton button, Action action) => button.Click += (_, _) =>
    {
        action();
        Surface.Focus();
    };

    private sealed record ToolOptions(string? SizeLabel, double MinSize, double MaxSize,
        bool HasColor = true, bool HasFill = false, bool HasTextColors = false);

    private static ToolOptions OptionsFor(EditorTool tool) => tool switch
    {
        EditorTool.Rectangle or EditorTool.Ellipse => new(Strings.LineWidth, 1, 24, HasFill: true),
        EditorTool.Text or EditorTool.Bubble => new(Strings.FontSize, 10, 72, HasTextColors: true),
        EditorTool.Number => new(Strings.Size, 10, 72, HasTextColors: true),
        EditorTool.Marker => new(null, 1, 1),
        EditorTool.Pixelate => new(Strings.BlockSize, 6, 40, HasColor: false),
        EditorTool.Crop or EditorTool.Rotate or EditorTool.Ocr => new(null, 1, 1, HasColor: false),
        _ => new(Strings.LineWidth, 1, 24)
    };

    private void UpdateOptions()
    {
        _updatingOptions = true;
        var selected = Surface.Selected;
        var style = Surface.CurrentStyle;
        var options = OptionsFor(Surface.ActiveTool);

        foreach (var button in Tools.Children.OfType<RadioButton>())
            button.IsChecked = (EditorTool)button.CommandParameter == Surface.Tool;
        OcrButton.IsChecked = Surface.Tool == EditorTool.Ocr;
        foreach (var swatch in Swatches.Children.OfType<RadioButton>())
            swatch.IsChecked = ((SolidColorBrush)swatch.Background).Color == style.Color;
        UpdateTextColors(style);
        if (options.SizeLabel is { } label)
        {
            SizeSlider.Minimum = options.MinSize;
            SizeSlider.Maximum = options.MaxSize;
            SizeSlider.Value = style.Size;
            SizeSlider.ToolTip = label;
            AutomationProperties.SetName(SizeSlider, label);
        }
        FillNone.IsChecked = style.Fill == FillMode.None;
        ShapeRounded.IsChecked = Surface.BubbleShape == BubbleShape.Rounded;
        ShapeOval.IsChecked = Surface.BubbleShape == BubbleShape.Oval;
        ShapeCloud.IsChecked = Surface.BubbleShape == BubbleShape.Cloud;
        TailWedge.IsChecked = Surface.BubbleTail == BubbleTail.Wedge;
        TailLine.IsChecked = Surface.BubbleTail == BubbleTail.Line;
        TailDots.IsChecked = Surface.BubbleTail == BubbleTail.Dots;
        FillColor.IsChecked = style.Fill == FillMode.Color;
        FillErase.IsChecked = style.Fill == FillMode.Erase;

        Show(CropOptions, Surface.Tool == EditorTool.Crop);
        Show(ScaleOptions, !Surface.HasCrop);
        ScaleSlider.Value = Surface.ScaleFactor * 100;
        ScaleReset.Content = $"{Surface.ScaleFactor:P0}";
        WidthBox.Text = _document.State.Area.Width.ToString();
        HeightBox.Text = _document.State.Area.Height.ToString();
        AngleSlider.Value = Surface.RotationAngle;
        Show(RotateOptions, Surface.Tool == EditorTool.Rotate);
        Show(OcrOptions, Surface.Tool == EditorTool.Ocr);
        Show(CropHint, !Surface.HasCrop);
        Show(CropApply, Surface.HasCrop);
        Show(ColorOptions, options.HasColor && !options.HasTextColors);
        Show(TextColorOptions, options.HasTextColors);
        Show(SizeOptions, options.SizeLabel is not null);
        Show(SizeSeparator, options.HasColor);
        Show(FillOptions, options.HasFill);
        Show(ShapeOptions, Surface.ActiveTool == EditorTool.Bubble);
        Show(DeleteOption, selected is not null);
        Show(OptionsBar, selected is not null || Surface.Tool != EditorTool.Select);
        _updatingOptions = false;
    }

    private void UpdateTextColors(AnnotationStyle style)
    {
        SetColor(TextColorButton, Strings.TextColor, Strings.TextColor, style.Color);
        SetColor(BackgroundColorButton, Strings.BackgroundColor, Strings.BackgroundColorNone, style.Background);
        SetColor(BorderColorButton, Strings.BorderColor, Strings.BorderColorNone, style.Border);

        var current = PartColor(style);
        var noColor = _colorPart == ColorPart.Border ? Strings.NoBorder : Strings.Transparent;
        PopupNone.ToolTip = noColor;
        AutomationProperties.SetName(PopupNone, noColor);
        Show(PopupNone, _colorPart != ColorPart.Text);
        Show(PopupSeparator, _colorPart != ColorPart.Text);
        PopupNone.IsChecked = current is null;
        foreach (var swatch in PopupSwatches.Children.OfType<RadioButton>())
            swatch.IsChecked = ((SolidColorBrush)swatch.Background).Color == current;

        // Circles, ovals and clouds have no corners, so there is just one solid border
        var hasCorners = Surface.ActiveTool == EditorTool.Text
                         || (Surface.ActiveTool == EditorTool.Bubble && Surface.BubbleShape == BubbleShape.Rounded);
        Show(BorderTypes, _colorPart == ColorPart.Border);
        Show(BorderSquare, hasCorners);
        var solid = hasCorners ? Strings.BorderRounded : Strings.BorderSolid;
        BorderRounded.ToolTip = solid;
        AutomationProperties.SetName(BorderRounded, solid);
        // Without a border, only "no border" is marked
        BorderType? type = style.Border is null ? null
            : style.BorderType == BorderType.Square && !hasCorners ? BorderType.Rounded : style.BorderType;
        BorderRounded.IsChecked = type == BorderType.Rounded;
        BorderSquare.IsChecked = type == BorderType.Square;
        BorderDashed.IsChecked = type == BorderType.Dashed;
        BorderDotted.IsChecked = type == BorderType.Dotted;

        static void SetColor(Button button, string name, string none, Color? color)
        {
            button.Background = color is { } c ? AnnotationStyle.CreateBrush(c) : null;
            var text = color is null ? none : name;
            button.ToolTip = text;
            AutomationProperties.SetName(button, text);
        }
    }

    private static void Show(UIElement element, bool visible) =>
        element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private void OnCustomColor(object sender, RoutedEventArgs e)
    {
        if (PickColor(Surface.CurrentStyle.Color) is { } color) ApplyColor(color);
    }

    private void OnCustomPopupColor(object sender, RoutedEventArgs e)
    {
        ColorPopup.IsOpen = false;
        if (PickColor(PartColor(Surface.CurrentStyle) ?? Colors.White) is { } color) ApplyPartColor(color);
    }

    /// <summary>Asks for a custom color and adds it to the palettes. Null if canceled.</summary>
    private Color? PickColor(Color current)
    {
        using var dialog = new System.Windows.Forms.ColorDialog
        {
            FullOpen = true,
            Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B)
        };
        var owner = new System.Windows.Forms.NativeWindow();
        owner.AssignHandle(new WindowInteropHelper(this).Handle);
        try
        {
            if (dialog.ShowDialog(owner) != System.Windows.Forms.DialogResult.OK) return null;
        }
        finally
        {
            owner.ReleaseHandle();
        }

        var color = Color.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B);
        if (!Swatches.Children.OfType<RadioButton>().Any(s => ((SolidColorBrush)s.Background).Color == color))
        {
            // Keep only the most recently chosen custom color
            if (Swatches.Children.Count > ColorPalette.Colors.Length)
            {
                Swatches.Children.RemoveAt(ColorPalette.Colors.Length);
                PopupSwatches.Children.RemoveAt(ColorPalette.Colors.Length);
            }
            AddSwatches(Strings.CustomColor, color);
        }
        return color;
    }

    // ---- Commands ----

    private void OnUndo(object sender, ExecutedRoutedEventArgs e) => Surface.Undo();
    private void OnRedo(object sender, ExecutedRoutedEventArgs e) => Surface.Redo();

    // Already queried during InitializeComponent, when there is no document yet
    private void OnCanUndo(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _document?.CanUndo == true;
    private void OnCanRedo(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _document?.CanRedo == true;

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        Surface.DeleteSelected();
        Surface.Focus();
    }

    private void OnRotateLeft(object sender, RoutedEventArgs e) => Rotate(() => Surface.Rotate(clockwise: false));
    private void OnRotateRight(object sender, RoutedEventArgs e) => Rotate(() => Surface.Rotate(clockwise: true));
    private void OnRotateHalf(object sender, RoutedEventArgs e) => Rotate(() => Surface.RotateQuarters(2));
    private void OnFlipHorizontal(object sender, RoutedEventArgs e) => Rotate(() => Surface.Flip(horizontal: true));
    private void OnFlipVertical(object sender, RoutedEventArgs e) => Rotate(() => Surface.Flip(horizontal: false));
    private void OnResetAngle(object sender, RoutedEventArgs e) => Rotate(() => Surface.RotateFreely(0));

    private void Rotate(Action action)
    {
        action();
        Surface.Focus();
    }

    private void OnApplyCrop(object sender, RoutedEventArgs e)
    {
        Surface.ApplyCrop();
        Surface.Focus();
    }

    private void OnResetScale(object sender, RoutedEventArgs e)
    {
        Surface.ScaleImage(1);
        Surface.Focus();
    }

    /// <summary>Typed sizes apply with Enter or when leaving the field, the other side follows.</summary>
    private void ConnectSizeBox(TextBox box, Func<Int32Rect, int> side)
    {
        box.GotKeyboardFocus += (_, _) => box.SelectAll();
        box.LostKeyboardFocus += (_, _) => ApplySize(box, side);
        box.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Enter or Key.Escape)) return;
            e.Handled = true;
            if (e.Key == Key.Escape) UpdateOptions();
            else ApplySize(box, side);
            Surface.Focus();
        };
    }

    private void ApplySize(TextBox box, Func<Int32Rect, int> side)
    {
        var state = _document.State;
        if (int.TryParse(box.Text, out var size) && size > 0 && size != side(state.Area))
            Surface.ScaleImage(size / (double)side((state.ActiveScaling?.Base ?? state).Area));
        // Shows the actual size, also after invalid input
        UpdateOptions();
    }

    /// <summary>Takes over what is still being typed in the picture or in a size field.</summary>
    private void FinishInput()
    {
        if (WidthBox.IsKeyboardFocused || HeightBox.IsKeyboardFocused) Surface.Focus();
        Surface.FinishText();
    }

    private void OnZoomIn(object sender, RoutedEventArgs e) => Surface.ZoomBy(1.25);
    private void OnZoomOut(object sender, RoutedEventArgs e) => Surface.ZoomBy(0.8);
    private void OnToggleFit(object sender, RoutedEventArgs e) => Surface.ToggleFit();

    private void OnCopy(object sender, ExecutedRoutedEventArgs e)
    {
        if (CopyImage() && _settings.CloseAfterCopy) Close();
    }

    /// <summary>Copies the fresh capture. The editor always stays open.</summary>
    public void CopyCapture() => CopyImage();

    public StitchOutcome Append(BitmapSource capture) => Surface.Append(capture);

    private bool CopyImage()
    {
        FinishInput();
        if (!TryCopy(ImageExport.CreateClipboardData(_document.State))) return false;
        _exportedState = _document.State;
        ShowMessage(Strings.CopiedToClipboard);
        return true;
    }

    private bool TryCopy(DataObject data)
    {
        try
        {
            Clipboard.SetDataObject(data, copy: true);
            return true;
        }
        catch (ExternalException)
        {
            MessageBox.Show(this, Strings.ClipboardBusy,
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    // ---- Text recognition ----

    private bool _readingText;

    private void OnToggleOcr(object sender, RoutedEventArgs e)
    {
        Surface.Tool = Surface.Tool == EditorTool.Ocr ? EditorTool.Select : EditorTool.Ocr;
        Surface.Focus();
    }

    private void OnOcrAll(object sender, RoutedEventArgs e)
    {
        Surface.Focus();
        _ = CopyTextAsync(_document.State.Area);
    }

    /// <summary>Copies the text of a region. This does not count as saving the picture.</summary>
    private async Task CopyTextAsync(Int32Rect region)
    {
        if (_readingText) return;
        _readingText = true;
        try
        {
            var text = await TextRecognition.ReadAsync(_document.State, region);
            if (!IsLoaded) return;
            if (text is null)
            {
                MessageBox.Show(this, Strings.OcrNoLanguage, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (text.Length == 0) ShowMessage(Strings.OcrNoText);
            else if (TryCopy(new DataObject(DataFormats.UnicodeText, text)))
                ShowMessage(Strings.OcrCopied(text.ReplaceLineEndings(" ")));
        }
        catch (Exception ex)
        {
            // Nobody awaits this task, so an error would otherwise be lost
            if (IsLoaded)
                MessageBox.Show(this, Strings.OcrFailed(ex.Message),
                    AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _readingText = false;
        }
    }

    private void OnSave(object sender, ExecutedRoutedEventArgs e)
    {
        if (Save() && _settings.CloseAfterSave) Close();
    }

    private SaveFileDialog CreateSaveDialog() => new()
    {
        Title = Strings.SaveDialogTitle,
        Filter = Strings.SaveDialogFilter,
        FilterIndex = _settings.SaveAsJpeg ? 2 : 1,
        DefaultExt = _settings.SaveAsJpeg ? ".jpg" : ".png",
        FileName = $"{AppInfo.Name} {DateTime.Now:yyyy-MM-dd HH.mm.ss}",
        InitialDirectory = Directory.Exists(_settings.LastSaveFolder)
            ? _settings.LastSaveFolder
            : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
    };

    /// <summary>Returns false if the user cancels or saving fails.</summary>
    private bool Save()
    {
        FinishInput();
        var dialog = CreateSaveDialog();
        if (dialog.ShowDialog(this) != true) return false;

        var jpeg = Path.GetExtension(dialog.FileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => true,
            ".png" => false,
            _ => dialog.FilterIndex == 2
        };
        try
        {
            File.WriteAllBytes(dialog.FileName, ImageExport.Encode(_document.State, jpeg, _settings.JpegQuality));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, Strings.SaveFailed(ex.Message),
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        _exportedState = _document.State;
        _settings.LastSaveFolder = Path.GetDirectoryName(dialog.FileName);
        _settings.TrySave();
        ShowMessage(Strings.Saved(Path.GetFileName(dialog.FileName)));
        return true;
    }
}
