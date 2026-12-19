using System.Windows.Media;

namespace Snipnote.Shared;

/// <summary>Fixed colors offered by the editor and the settings.</summary>
internal static class ColorPalette
{
    public static (string Name, Color Color)[] Colors =>
    [
        (Strings.Red, Color.FromRgb(0xE5, 0x48, 0x4D)),
        (Strings.Orange, Color.FromRgb(0xF7, 0x7F, 0x1E)),
        (Strings.Yellow, Color.FromRgb(0xF9, 0xC8, 0x2B)),
        (Strings.Green, Color.FromRgb(0x1F, 0xA9, 0x71)),
        (Strings.Blue, Color.FromRgb(0x2F, 0x6F, 0xEB)),
        (Strings.Purple, Color.FromRgb(0x8E, 0x4E, 0xC6)),
        (Strings.Black, System.Windows.Media.Colors.Black),
        (Strings.White, System.Windows.Media.Colors.White)
    ];
}
