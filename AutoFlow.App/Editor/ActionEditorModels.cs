namespace AutoFlow.App.Editor;

public enum EditorActionKind
{
    Mouse,
    Keyboard,
    TextInput,
    Delay,
    Group
}

public enum DropPreviewKind
{
    None,
    Before,
    Inside
}

public sealed record ActionPaletteItem(
    EditorActionKind Kind,
    string Label,
    string Description,
    string GlyphGeometryKey);

public sealed record EditorOption<T>(T Value, string Label);
