namespace HearthCrumb.Presentation;

/// <summary>
/// The responsive shell's model (F022, F023). Partial per owner so areas never edit one file:
/// 003 adds <c>MainModel.Stores.cs</c> with <c>IFeed&lt;string&gt; StoreName</c> (the header StoreChip), and
/// 004 adds <c>MainModel.Cart.cs</c> with <c>IFeed&lt;int&gt; CartCount</c> (the header CartBadge).
/// Until then the bindings in MainPage.xaml resolve to nothing and the chip shows "Choose store".
/// </summary>
public partial record MainModel
{
}
