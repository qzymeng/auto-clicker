namespace AutoFlow.App.ViewModels;

public sealed class NavigationItem
{
    public NavigationItem(string title, string description, string glyph)
    {
        Title = title;
        Description = description;
        Glyph = glyph;
    }

    public string Title { get; set; }

    public string Description { get; set; }

    public string Glyph { get; }
}
