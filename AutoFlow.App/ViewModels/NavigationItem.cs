namespace AutoFlow.App.ViewModels;

public sealed class NavigationItem
{
    public NavigationItem(string title, string description, string glyphGeometry)
    {
        Title = title;
        Description = description;
        GlyphGeometry = glyphGeometry;
    }

    public string Title { get; set; }

    public string Description { get; set; }

    /// <summary>
    /// WPF Geometry 资源键，用于 Path.Data 绑定。
    /// 替换了原来的 Segoe Fluent Icons Unicode 字符。
    /// </summary>
    public string GlyphGeometry { get; }
}
