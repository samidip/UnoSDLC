namespace HearthCrumb.Presentation.Home;

/// <summary>Home tab root (US-HOME-01). View only: data, commands and navigation live in <see cref="HomeModel"/>.</summary>
public sealed partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// The shell builds a new HomePage (and HomeViewModel) at startup for each attached navigator and again whenever it
    /// returns from a pushed page; an unloaded HomePage is never shown again. Navigation doesn't dispose the replaced
    /// ViewModel, so without this its feeds stayed subscribed: every orphan reloaded Home on each Pickup Store change
    /// (extra content requests) and could take a failure meant for the visible page (HOME-FR-010).
    /// </summary>
    private async void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Unloaded -= OnUnloaded;
        if (DataContext is IAsyncDisposable viewModel)
        {
            try { await viewModel.DisposeAsync(); }
            catch (Exception) { /* best effort: the page is gone either way */ }
        }
    }
}
