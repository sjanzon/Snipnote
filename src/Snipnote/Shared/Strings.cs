using System.Globalization;
using Snipnote.Settings;

namespace Snipnote.Shared;

/// <summary>All texts of the user interface in German and English.</summary>
/// <remarks>XAML reads them once when a window is created, so a language change only affects windows opened afterwards.</remarks>
public static class Strings
{
    private static readonly CultureInfo SystemCulture = CultureInfo.CurrentUICulture;

    public static bool IsGerman { get; private set; } = IsGermanFor(AppLanguage.System);

    /// <summary>Whether a setting results in German. Windows languages other than German result in English.</summary>
    public static bool IsGermanFor(AppLanguage language) =>
        language == AppLanguage.German
        || (language == AppLanguage.System && SystemCulture.TwoLetterISOLanguageName == "de");

    public static void Use(AppLanguage language)
    {
        IsGerman = IsGermanFor(language);
        // Also covers what WPF provides itself, such as the context menu of input fields
        var culture = language == AppLanguage.System ? SystemCulture : CultureInfo.GetCultureInfo(IsGerman ? "de" : "en");
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    internal static string Pick(string german, string english) => IsGerman ? german : english;

    // ---- General ----

    public static string Cancel => Pick("Abbrechen", "Cancel");
    public static string Close => Pick("Schließen", "Close");
    public static string Copy => Pick("Kopieren", "Copy");
    public static string Save => Pick("Speichern", "Save");
    public static string SettingsTitle => Pick("Einstellungen", "Settings");
    public static string StartWithWindows => Pick("Mit Windows starten", "Start with Windows");

    // ---- Tray ----

    public static string TrayCapture => Pick("Bereich oder Fenster aufnehmen", "Capture region or window");
    public static string TrayRepeat => Pick("Letzten Bereich erneut aufnehmen", "Capture last region again");
    public static string TrayScreen => Pick("Ganzen Bildschirm aufnehmen", "Capture entire screen");
    public static string TrayAppend => Pick("An letzten Screenshot anhängen", "Append to last screenshot");
    public static string TrayDelayed(int seconds) => Pick($"In {seconds} Sekunden aufnehmen", $"Capture in {seconds} seconds");
    public static string TraySettings => Pick("Einstellungen …", "Settings…");
    public static string TrayExit => Pick("Beenden", "Exit");

    public static string HotkeyBlockedAtStart(Hotkey? hotkey) => Pick(
        $"{hotkey} ist durch ein anderes Programm belegt. Sobald das Tastenkürzel frei ist, übernimmt {AppInfo.Name} es automatisch.",
        $"{hotkey} is in use by another program. {AppInfo.Name} will take over the shortcut as soon as it becomes available.");

    // ---- Keys ----

    public static string KeyControl => Pick("Strg", "Ctrl");
    public static string KeyShift => Pick("Umschalt", "Shift");
    public static string KeyPrintScreen => Pick("Druck", "PrtScn");
    public static string KeyScrollLock => Pick("Rollen", "Scroll Lock");
    public static string KeyInsert => Pick("Einfg", "Insert");
    public static string KeyHome => Pick("Pos1", "Home");
    public static string KeyEnd => Pick("Ende", "End");
    public static string KeyPageUp => Pick("Bild auf", "Page Up");
    public static string KeyPageDown => Pick("Bild ab", "Page Down");

    // ---- Capture and appending ----

    public static string Edit => Pick("Bearbeiten", "Edit");
    public static string Discard => Pick("Verwerfen", "Discard");
    public static string DiscardToolTip => Pick("Verwerfen (Esc)", "Discard (Esc)");
    public static string ClipboardBusyEditor => Pick(
        "Die Zwischenablage ist gerade belegt. Die Aufnahme öffnet sich deshalb im Editor.",
        "The clipboard is in use right now, so the capture opens in the editor.");

    public static string AppendNothingCaptured => Pick(
        "Öffne zuerst eine Aufnahme im Editor. Danach kannst du weiterscrollen und anhängen.",
        "Open a capture in the editor first. Then you can scroll on and append.");
    public static string AppendOwnWindowActive => Pick(
        "Klicke zuerst in das Fenster, das du aufnehmen möchtest, und scrolle weiter.",
        "First click into the window you want to capture and scroll on.");
    public static string AppendJoined => Pick(
        "Angehängt. Weiterscrollen und erneut anhängen oder zum Editor wechseln.",
        "Appended. Scroll on and append again, or switch to the editor.");
    public static string AppendUncertain => Pick(
        "Angehängt, aber die Stelle war nicht eindeutig. Bitte im Editor prüfen.",
        "Appended, but the position was ambiguous. Please check it in the editor.");
    public static string AppendNoOverlap => Pick(
        "Keine Überlappung gefunden. Die Aufnahme steht jetzt vollständig darunter.",
        "No overlap found. The entire capture has been placed below.");
    public static string AppendUnchanged => Pick(
        "Nichts Neues zu sehen. Scrolle erst weiter.",
        "Nothing new to see. Scroll on first.");
    public static string AppendTooLarge => Pick(
        "Das Bild ist zu hoch, um noch mehr anzuhängen.",
        "The image is too tall to append any more.");
    public static string AppendNotPossible => Pick(
        "Nach dem Zuschneiden oder Drehen lässt sich nichts mehr anhängen.",
        "Nothing can be appended after cropping or rotating.");

    // ---- Tools ----

    public static string ShiftSquare => Pick("Umschalt: Quadrat", "Shift: square");
    public static string ShiftCircle => Pick("Umschalt: Kreis", "Shift: circle");
    public static string ShiftLine => Pick("Umschalt: waagerecht, senkrecht oder 45°", "Shift: horizontal, vertical or 45°");

    // ---- Colors ----

    public static string Red => Pick("Rot", "Red");
    public static string Orange => "Orange";
    public static string Yellow => Pick("Gelb", "Yellow");
    public static string Green => Pick("Grün", "Green");
    public static string Blue => Pick("Blau", "Blue");
    public static string Purple => Pick("Violett", "Purple");
    public static string Black => Pick("Schwarz", "Black");
    public static string White => Pick("Weiß", "White");
    public static string CustomColor => Pick("Eigene Farbe", "Custom color");

    // ---- Editor: header ----

    public static string Undo => Pick("Rückgängig", "Undo");
    public static string UndoToolTip => Pick("Rückgängig (Strg+Z)", "Undo (Ctrl+Z)");
    public static string Redo => Pick("Wiederholen", "Redo");
    public static string RedoToolTip => Pick("Wiederholen (Strg+Y)", "Redo (Ctrl+Y)");
    public static string ZoomOut => Pick("Verkleinern", "Zoom out");
    public static string ZoomOutToolTip => Pick("Verkleinern (Strg+Mausrad)", "Zoom out (Ctrl+mouse wheel)");
    public static string ZoomIn => Pick("Vergrößern", "Zoom in");
    public static string ZoomInToolTip => Pick("Vergrößern (Strg+Mausrad)", "Zoom in (Ctrl+mouse wheel)");
    public static string ZoomToggleToolTip => Pick("Originalgröße oder einpassen", "Original size or fit to window");
    public static string CopyToolTip => Pick("In die Zwischenablage (Strg+C)", "Copy to clipboard (Ctrl+C)");
    public static string SaveToolTip => Pick("Als PNG oder JPG speichern (Strg+S)", "Save as PNG or JPG (Ctrl+S)");
    public static string Minimize => Pick("Minimieren", "Minimize");
    public static string Maximize => Pick("Maximieren", "Maximize");
    public static string Restore => Pick("Verkleinern", "Restore");
    public static string Image => Pick("Bild", "Image");

    // ---- Editor: options ----

    public static string RotateLeft => Pick("Gegen den Uhrzeigersinn drehen", "Rotate counterclockwise");
    public static string RotateRight => Pick("Im Uhrzeigersinn drehen", "Rotate clockwise");
    public static string Scale => Pick("Bild skalieren", "Scale the image");
    public static string ScaleReset => Pick("Zurück zur Originalgröße", "Back to the original size");
    public static string WidthToolTip => Pick("Breite in Pixeln, die Höhe folgt", "Width in pixels, the height follows");
    public static string HeightToolTip => Pick("Höhe in Pixeln, die Breite folgt", "Height in pixels, the width follows");
    public static string RotateHalf => Pick("Um 180° drehen", "Rotate by 180°");
    public static string FlipHorizontal => Pick("Horizontal spiegeln (links und rechts tauschen)", "Flip horizontally (swap left and right)");
    public static string FlipVertical => Pick("Vertikal spiegeln (oben und unten tauschen)", "Flip vertically (swap top and bottom)");
    public static string RotateFreely => Pick("Frei drehen, Elemente werden Teil des Bildes", "Rotate freely, elements become part of the image");
    public static string RotateReset => Pick("Freies Drehen auf 0° zurücksetzen", "Reset free rotation to 0°");
    public static string CropHint => Pick("Bereich zum Zuschneiden im Screenshot auswählen", "Select the area to keep in the screenshot");
    public static string CropApply => Pick("Zuschneiden", "Crop");
    public static string CropApplyToolTip => Pick("Übernehmen (Enter), verwerfen mit Esc", "Apply (Enter), discard with Esc");
    public static string Ocr => "OCR";
    public static string OcrHint => Pick("Bereich aufziehen, der Text wird kopiert", "Drag a region to copy its text");
    public static string OcrAll => Pick("Ganzes Bild", "Entire image");
    public static string OcrAllToolTip => Pick("Text im ganzen Bild erkennen und kopieren", "Recognize and copy the text in the entire image");
    public static string Text => "Text";
    public static string Background => Pick("Hintergrund", "Background");
    public static string Border => Pick("Rahmen", "Border");
    public static string TextColor => Pick("Textfarbe", "Text color");
    public static string BackgroundColor => Pick("Hintergrundfarbe", "Background color");
    public static string BorderColor => Pick("Rahmenfarbe", "Border color");
    public static string Transparent => "Transparent";
    public static string NoBorder => Pick("Kein Rahmen", "No border");
    public static string BackgroundColorNone => Pick("Hintergrundfarbe: transparent", "Background color: transparent");
    public static string BorderColorNone => Pick("Rahmenfarbe: kein Rahmen", "Border color: no border");
    public static string BorderRounded => Pick("Abgerundet", "Rounded");
    public static string BorderSolid => Pick("Durchgezogen", "Solid");
    public static string BorderSquare => Pick("Eckig", "Square");
    public static string BorderDashed => Pick("Gestrichelt", "Dashed");
    public static string BorderDotted => Pick("Gepunktet", "Dotted");
    public static string LineWidth => Pick("Strichstärke", "Line width");
    public static string FontSize => Pick("Schriftgröße", "Font size");
    public static string Size => Pick("Größe", "Size");
    public static string BlockSize => Pick("Blockgröße", "Block size");
    public static string ShapeRounded => Pick("Eckige Sprechblase", "Rectangular speech bubble");
    public static string ShapeOval => Pick("Ovale Sprechblase", "Oval speech bubble");
    public static string ShapeCloud => Pick("Wolke", "Cloud");
    public static string TailWedge => Pick("Anker als Dreieck", "Wedge tail");
    public static string TailLine => Pick("Anker als Strich", "Line tail");
    public static string TailDots => Pick("Anker als Blasen", "Bubble tail");
    public static string FillNone => Pick("Ohne Füllung", "No fill");
    public static string FillColor => Pick("Gefüllt", "Filled");
    public static string FillColorToolTip => Pick("Mit Farbe füllen, zum Beispiel zum Schwärzen", "Fill with color, for example to redact something");
    public static string FillErase => Pick("Fläche entfernen", "Remove area");
    public static string FillEraseToolTip => Pick("Fläche aus dem Bild entfernen", "Remove the area from the image");
    public static string DeleteElement => Pick("Element löschen", "Delete element");
    public static string DeleteElementToolTip => Pick("Element löschen (Entf)", "Delete element (Del)");

    // ---- Editor: messages ----

    public static string SaveChangesQuestion => Pick(
        "Möchtest du die Änderungen an diesem Screenshot speichern?",
        "Do you want to save the changes to this screenshot?");
    public static string CopiedToClipboard => Pick("In die Zwischenablage kopiert", "Copied to clipboard");
    public static string ClipboardBusy => Pick(
        "Die Zwischenablage wird gerade von einem anderen Programm verwendet. Bitte versuche es noch einmal.",
        "The clipboard is currently being used by another program. Please try again.");
    public static string OcrNoLanguage => Pick(
        "Windows hat keine Sprache für die Texterkennung installiert. Du kannst sie in den "
        + "Windows-Einstellungen unter „Zeit und Sprache“ bei den Sprachoptionen ergänzen.",
        "Windows has no language installed for text recognition. You can add one in the "
        + "Windows settings under “Time & language”, in the language options.");
    public static string OcrNoText => Pick("Kein Text erkannt", "No text found");
    public static string OcrCopied(string text) => Pick($"Text kopiert: {text}", $"Text copied: {text}");
    public static string OcrFailed(string reason) => Pick(
        $"Der Text konnte nicht erkannt werden.\n\n{reason}", $"The text could not be recognized.\n\n{reason}");
    public static string SaveDialogTitle => Pick("Screenshot speichern", "Save screenshot");
    public static string SaveDialogFilter => Pick(
        "PNG-Bild (*.png)|*.png|JPG-Bild (*.jpg)|*.jpg;*.jpeg", "PNG image (*.png)|*.png|JPG image (*.jpg)|*.jpg;*.jpeg");
    public static string SaveFailed(string reason) => Pick(
        $"Das Bild konnte nicht gespeichert werden.\n\n{reason}", $"The image could not be saved.\n\n{reason}");
    public static string Saved(string fileName) => Pick($"Gespeichert: {fileName}", $"Saved: {fileName}");

    // ---- Settings ----

    public static string General => Pick("Allgemein", "General");
    public static string Capture => Pick("Aufnahme", "Capture");
    public static string Magnifier => Pick("Lupe", "Magnifier");
    public static string Editor => "Editor";
    public static string Defaults => Pick("Standardwerte", "Restore defaults");
    public static string DefaultsToolTip => Pick("Setzt die angezeigte Seite zurück", "Resets the page shown");
    public static string SettingsNotSaved => Pick(
        "Die Einstellungen konnten nicht gespeichert werden. Sie gelten nur bis zum Beenden.",
        "The settings could not be saved. They only apply until you exit the app.");

    public static string Appearance => Pick("Darstellung", "Appearance");
    public static string Startup => Pick("Start", "Startup");
    public static string StartWithWindowsHint => Pick(
        $"{AppInfo.Name} wartet nach der Anmeldung im Infobereich der Taskleiste.",
        $"{AppInfo.Name} waits in the system tray after you sign in.");
    public static string Theme => Pick("Design", "Theme");
    public static string SameAsWindows => Pick("Wie Windows", "Same as Windows");
    public static string Light => Pick("Hell", "Light");
    public static string Dark => Pick("Dunkel", "Dark");
    public static string Language => Pick("Sprache", "Language");
    public static string LanguageHint => Pick("Bereits offene Editoren ändern sich nicht.", "Editors that are already open do not change.");

    public static string Shortcuts => Pick("Tastenkürzel", "Shortcuts");
    public static string Options => Pick("Optionen", "Options");
    public static string RegionOrWindow => Pick("Bereich oder Fenster", "Region or window");
    public static string RegionOrWindowHotkey => Pick("Tastenkürzel für Bereich oder Fenster", "Shortcut for region or window");
    public static string LastRegion => Pick("Letzter Bereich erneut", "Last region again");
    public static string LastRegionHotkey => Pick("Tastenkürzel für letzten Bereich", "Shortcut for last region");
    public static string EntireScreen => Pick("Ganzer Bildschirm", "Entire screen");
    public static string EntireScreenHotkey => Pick("Tastenkürzel für ganzen Bildschirm", "Shortcut for entire screen");
    public static string DelayedCapture => Pick("Verzögerte Aufnahme", "Delayed capture");
    public static string DelayedCaptureHotkey => Pick("Tastenkürzel für verzögerte Aufnahme", "Shortcut for delayed capture");
    public static string AppendAfterScrolling => Pick("Nach dem Scrollen anhängen", "Append after scrolling");
    public static string AppendAfterScrollingHotkey => Pick("Tastenkürzel zum Anhängen", "Shortcut for appending");
    public static string Delay => Pick("Wartezeit", "Delay");
    public static string DelayName => Pick("Wartezeit der verzögerten Aufnahme", "Delay of the delayed capture");
    public static string DelayHint => Pick(
        "Lässt bei der verzögerten Aufnahme Zeit, zum Beispiel Menüs zu öffnen.",
        "Leaves time to open menus, for example, before a delayed capture.");
    public static string Seconds(int seconds) => Pick($"{seconds} Sekunden", $"{seconds} seconds");
    public static string CaptureCursor => Pick("Mauszeiger mit aufnehmen", "Include mouse pointer");
    public static string AfterCapturing => Pick("Nach der Aufnahme", "After capturing");
    public static string AfterCapturingHint => Pick("Was mit einem neuen Screenshot passiert.", "What happens to a new screenshot.");
    public static string OpenEditor => Pick("Editor öffnen", "Open editor");
    public static string OpenEditorAndCopy => Pick("Editor öffnen und kopieren", "Open editor and copy");
    public static string CopyOnly => Pick("Nur kopieren", "Copy only");
    public static string AskEveryTime => Pick("Jedes Mal fragen", "Ask every time");

    public static string HotkeyHint => Pick("Klicke auf ein Tastenkürzel, um es zu ändern.", "Click a shortcut to change it.");
    public static string HotkeyBlocked(Hotkey hotkey) => Pick(
        $"{hotkey} ist gerade durch ein anderes Programm belegt. {HotkeyHint}",
        $"{hotkey} is currently in use by another program. {HotkeyHint}");
    public static string HotkeyPress => Pick("Tasten drücken …", "Press keys…");
    public static string HotkeyEscape => Pick("Esc bricht ab.", "Press Esc to cancel.");
    public static string HotkeyNotAllowed => Pick(
        "Das geht leider nicht. Möglich sind Druck, Pause, Rollen und F1 bis F24, andere Tasten nur mit "
        + "Strg+Umschalt oder Alt+Umschalt.",
        "Sorry, that does not work. You can use PrtScn, Pause, Scroll Lock and F1 to F24, other keys only with "
        + "Ctrl+Shift or Alt+Shift.");
    public static string HotkeyDuplicate(Hotkey hotkey) => Pick(
        $"{hotkey} ist schon für eine andere Aufnahme vergeben.", $"{hotkey} is already assigned to another capture.");
    public static string HotkeyTaken => Pick(
        "Das Tastenkürzel ist durch ein anderes Programm belegt. Es bleibt beim bisherigen.",
        "The shortcut is in use by another program. The previous one is kept.");

    public static string MagnifierSize => Pick("Größe der Lupe", "Magnifier size");
    public static string Magnification => Pick("Vergrößerung", "Magnification");
    public static string MagnificationName => Pick("Vergrößerung der Lupe", "Magnification of the magnifier");
    public static string MagnificationValue(int factor) => Pick($"{factor}-fach", $"{factor}×");
    public static string Crosshair => Pick("Fadenkreuz in der Lupe", "Crosshair in magnifier");
    public static string ScreenCrosshair => Pick("Fadenkreuz am Bildschirm", "Crosshair across screen");
    public static string ScreenCrosshairHint => Pick(
        "Linien über den ganzen Bildschirm zeigen beim Auswählen, womit der Mauszeiger auf einer Höhe liegt.",
        "While selecting, lines across the whole screen show what the pointer is level with.");
    public static string Preview => Pick("Vorschau", "Preview");
    public static string SampleTitle => Pick("Notizen", "Notes");
    public static string SampleItems => Pick("Milch\nBrot\nKaffee", "Milk\nBread\nCoffee");
    public static string SampleHeading => Pick("Einkaufsliste", "Shopping list");

    public static string View => Pick("Ansicht", "View");
    public static string OptionsBar => Pick("Werkzeugleiste", "Toolbar");
    public static string OptionsBarHint => Pick(
        "Position der Leiste mit Farbe, Größe und weiteren Optionen.", "Position of the bar with color, size and other options.");
    public static string AtBottom => Pick("Unten", "Bottom");
    public static string AtTop => Pick("Oben", "Top");
    public static string WhenOpening => Pick("Beim Öffnen", "When opening");
    public static string InitialTool => Pick("Werkzeug", "Tool");
    public static string DefaultColor => Pick("Standardfarbe", "Default color");
    public static string DefaultColorHint => Pick(
        "Für Formen, Text, Nummern und den Rahmen von Sprechblasen. Offene Editoren ändern sich nicht.",
        "For shapes, text, numbers and the border of speech bubbles. Open editors do not change.");
    public static string SaveFormat => Pick("Dateiformat", "File format");
    public static string JpegQuality => Pick("JPG-Qualität", "JPG quality");
    public static string JpegQualityHint => Pick(
        "Höhere Werte sehen besser aus und ergeben größere Dateien.", "Higher values look better and result in larger files.");
    public static string CloseAutomatically => Pick("Automatisch schließen", "Close automatically");
    public static string AfterCopying => Pick("Nach dem Kopieren", "After copying");
    public static string AfterSaving => Pick("Nach dem Speichern", "After saving");
    public static string CloseAfterCopy => Pick("Editor nach dem Kopieren schließen", "Close editor after copying");
    public static string CloseAfterSave => Pick("Editor nach dem Speichern schließen", "Close editor after saving");
}
