namespace HearthCrumb.Presentation.Menu;

/// <summary>Session-scoped Menu state (singleton): the last selected category survives navigation. US-MENU-01.</summary>
public sealed class MenuSession
{
    public string? SelectedCategoryId { get; set; }
}
