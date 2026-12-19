using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Snipnote.Editor;

/// <summary>Text input directly in the picture.</summary>
public sealed partial class EditorCanvas
{
    private TextBox? _textBox;
    private TextualAnnotation? _editing;
    private int _editIndex;        // -1 for a new element

    protected override int VisualChildrenCount => _textBox is null ? 0 : 1;
    protected override Visual GetVisualChild(int index) => _textBox ?? throw new ArgumentOutOfRangeException(nameof(index));

    private void BeginTextEdit(TextualAnnotation annotation, int index)
    {
        FinishText();
        Select(index);
        _editing = annotation;
        _editIndex = index;

        _textBox = new TextBox
        {
            Style = (Style)FindResource("InlineTextBox"),
            FontFamily = TextTools.Font,
            FontWeight = TextTools.Weight,
            Foreground = annotation.TextBrush,
            CaretBrush = annotation.TextBrush,
            AcceptsReturn = true,
            ContextMenu = null,
            Text = annotation.Text
        };
        _textBox.TextChanged += (_, _) =>
        {
            if (_editing is null || _textBox is null) return;
            _editing = _editing with { Text = Normalize(_textBox.Text) };
            LayoutTextBox();
            InvalidateVisual();
        };
        _textBox.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape && !(e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)) return;
            e.Handled = true;
            FinishText();
        };
        _textBox.LostKeyboardFocus += (_, _) => FinishText();

        AddVisualChild(_textBox);
        AddLogicalChild(_textBox);
        LayoutTextBox();
        UpdateLayout();
        _textBox.Focus();
        _textBox.SelectAll();
        InvalidateVisual();
    }

    /// <summary>Commits a text input in progress. Without text the element disappears.</summary>
    public void FinishText()
    {
        if (_textBox is not { } box || _editing is not { } edited) return;
        var hadFocus = box.IsKeyboardFocusWithin;
        _textBox = null;
        _editing = null;
        RemoveVisualChild(box);
        RemoveLogicalChild(box);
        if (hadFocus) Focus();

        if (string.IsNullOrWhiteSpace(edited.Text))
        {
            if (_editIndex >= 0) DeleteSelected();
        }
        else if (_editIndex < 0)
        {
            var state = Document.State;
            Document.Commit(state with { Items = state.Items.Add(edited) });
            Select(state.Items.Count);
        }
        else if (edited != Selected)
        {
            Replace(edited with { IsClipped = false });
        }
        InvalidateVisual();
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n");

    private void LayoutTextBox()
    {
        if (_textBox is null || _editing is null) return;
        _textBox.FontSize = Math.Max(1, _editing.Style.Size * Scale);
        InvalidateMeasure();
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _textBox?.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return new Size(0, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_textBox is not null && _editing is not null)
        {
            // WPF always indents text in input fields by 2 units
            var origin = ToView(_editing.TextOrigin) - new Vector(2, 0);
            _textBox.Arrange(new Rect(origin, _textBox.DesiredSize));
        }
        return finalSize;
    }
}
