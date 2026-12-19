using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Snipnote.Settings;

namespace Snipnote.Editor;

public static class ImageExport
{
    public static byte[] Encode(EditorState state, bool jpeg, int quality = AppSettings.DefaultJpegQuality)
    {
        BitmapEncoder encoder = jpeg ? new JpegBitmapEncoder { QualityLevel = quality } : new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(EditorRenderer.Render(state, opaque: jpeg)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>PNG for programs that support transparency, plus a regular picture on white for all others.</summary>
    public static DataObject CreateClipboardData(EditorState state)
    {
        var data = new DataObject();
        data.SetData("PNG", new MemoryStream(Encode(state, jpeg: false)), false);
        data.SetImage(EditorRenderer.Render(state, opaque: true));
        return data;
    }
}
