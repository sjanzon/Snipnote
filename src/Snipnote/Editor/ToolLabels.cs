using System.Windows.Input;
using Snipnote.Shared;

namespace Snipnote.Editor;

/// <summary>Names and keys of the tools. The keys follow the initials in each language.</summary>
public static class ToolLabels
{
    private sealed record Label(EditorTool Tool, string German, Key GermanKey, string English, Key EnglishKey);

    private static readonly Label[] Labels =
    [
        new(EditorTool.Select, "Auswahl", Key.A, "Select", Key.S),
        new(EditorTool.Arrow, "Pfeil", Key.P, "Arrow", Key.A),
        new(EditorTool.Line, "Linie", Key.L, "Line", Key.L),
        new(EditorTool.Rectangle, "Rechteck", Key.R, "Rectangle", Key.R),
        new(EditorTool.Ellipse, "Ellipse", Key.E, "Ellipse", Key.E),
        new(EditorTool.Pen, "Freihand", Key.F, "Freehand", Key.F),
        new(EditorTool.Text, "Text", Key.T, "Text", Key.T),
        new(EditorTool.Bubble, "Sprechblase", Key.S, "Speech bubble", Key.B),
        new(EditorTool.Number, "Nummerierung", Key.N, "Numbering", Key.N),
        new(EditorTool.Marker, "Textmarker", Key.M, "Highlighter", Key.H),
        new(EditorTool.Pixelate, "Verpixeln", Key.V, "Pixelate", Key.P),
        new(EditorTool.Crop, "Zuschneiden/Skalieren", Key.Z, "Crop/Scale", Key.C),
        // R is taken by the rectangle in English
        new(EditorTool.Rotate, "Drehen/Spiegeln", Key.D, "Rotate/Flip", Key.D),
        new(EditorTool.Ocr, "Text erkennen und kopieren", Key.O, "Recognize and copy text", Key.O)
    ];

    public static IEnumerable<EditorTool> Tools => Labels.Select(l => l.Tool);

    public static string Name(EditorTool tool) => Strings.IsGerman ? Find(tool).German : Find(tool).English;

    public static string ToolTip(EditorTool tool)
    {
        var shift = tool switch
        {
            EditorTool.Rectangle => Strings.ShiftSquare,
            EditorTool.Ellipse => Strings.ShiftCircle,
            EditorTool.Line or EditorTool.Arrow => Strings.ShiftLine,
            _ => null
        };
        var label = $"{Name(tool)} ({KeyOf(Find(tool))})";
        return shift is null ? label : $"{label}\n{shift}";
    }

    /// <summary>Keys in the current language. An editor keeps them so that they always match its tooltips.</summary>
    public static Dictionary<Key, EditorTool> CreateKeyMap() => Labels.ToDictionary(KeyOf, l => l.Tool);

    private static Label Find(EditorTool tool) => Labels.First(l => l.Tool == tool);

    private static Key KeyOf(Label label) => Strings.IsGerman ? label.GermanKey : label.EnglishKey;
}
