namespace PXB.Desktop.Models;

public sealed class BookmarkItem
{
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime SavedAt { get; set; } = DateTime.Now;
}
