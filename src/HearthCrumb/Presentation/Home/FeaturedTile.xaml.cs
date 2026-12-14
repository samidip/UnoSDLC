using System.Windows.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;
using HearthCrumb.Presentation.Controls;

namespace HearthCrumb.Presentation.Home;

/// <summary>
/// One featured tile on Home (US-HOME-01 S1, S3, S4). The tile itself is the focus and automation target: tap, Enter, Space
/// and the Invoke pattern all run <see cref="Command"/> (opens ItemDetail; I1 lessons DV-09/DV-10). Its accessible name is a
/// full sentence, e.g. "Cinnamon roll, $4.25, Only a few left". Reuses the shared PriceText and AvailabilityTag unchanged.
/// HOME-FR-001, HOME-FR-003.
/// </summary>
public sealed partial class FeaturedTile : UserControl
{
    public const string IdPrefix = "Home.Featured.Item.";

    public static readonly DependencyProperty ItemIdProperty = Register(nameof(ItemId), typeof(string));
    public static readonly DependencyProperty ItemNameProperty = Register(nameof(ItemName), typeof(string));
    public static readonly DependencyProperty PhotoUrlProperty = Register(nameof(PhotoUrl), typeof(object));
    public static readonly DependencyProperty PriceProperty = Register(nameof(Price), typeof(object));
    public static readonly DependencyProperty IsFromPriceProperty = Register(nameof(IsFromPrice), typeof(bool), false);
    public static readonly DependencyProperty StatusProperty = Register(nameof(Status), typeof(object));
    public static readonly DependencyProperty AvailableFromProperty = Register(nameof(AvailableFrom), typeof(object));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(FeaturedTile), new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(FeaturedTile), new PropertyMetadata(null));

    public FeaturedTile()
    {
        InitializeComponent();
        Tapped += (_, e) => { e.Handled = true; Invoke(); };
        KeyDown += (_, e) =>
        {
            if (e.Key is VirtualKey.Enter or VirtualKey.Space) { e.Handled = true; Invoke(); }
        };
        Update();
    }

    /// <summary>Opens the item (HomeModel.SelectFeatured).</summary>
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    public string? ItemId { get => (string?)GetValue(ItemIdProperty); set => SetValue(ItemIdProperty, value); }

    public string? ItemName { get => (string?)GetValue(ItemNameProperty); set => SetValue(ItemNameProperty, value); }

    /// <summary>A <see cref="Uri"/> or string; null shows the placeholder.</summary>
    public object? PhotoUrl { get => GetValue(PhotoUrlProperty); set => SetValue(PhotoUrlProperty, value); }

    /// <summary>A <see cref="Money"/>, or null to hide the price (no Pickup Store, HOME-FR-003).</summary>
    public object? Price { get => GetValue(PriceProperty); set => SetValue(PriceProperty, value); }

    public bool IsFromPrice { get => (bool)GetValue(IsFromPriceProperty); set => SetValue(IsFromPriceProperty, value); }

    /// <summary>An <see cref="Availability"/>, or null to hide the tag (no Pickup Store, HOME-FR-003).</summary>
    public object? Status { get => GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

    /// <summary>A <see cref="DateTimeOffset"/> (store-local) for Available From.</summary>
    public object? AvailableFrom { get => GetValue(AvailableFromProperty); set => SetValue(AvailableFromProperty, value); }

    private void Invoke()
    {
        var parameter = CommandParameter ?? DataContext;
        if (Command?.CanExecute(parameter) == true) Command.Execute(parameter);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new FeaturedTileAutomationPeer(this);

    private sealed partial class FeaturedTileAutomationPeer(FeaturedTile owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

        protected override string GetClassNameCore() => nameof(FeaturedTile);

        protected override object? GetPatternCore(PatternInterface patternInterface) =>
            patternInterface == PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);

        public void Invoke() => owner.Invoke();
    }

    private static DependencyProperty Register(string name, Type type, object? defaultValue = null) =>
        DependencyProperty.Register(name, type, typeof(FeaturedTile), new PropertyMetadata(defaultValue, (d, _) => ((FeaturedTile)d).Update()));

    private void Update()
    {
        if (NameText is null) return; // before InitializeComponent

        NameText.Text = ItemName ?? string.Empty;

        // HOME-FR-003: no price and no availability without a Pickup Store; the elements are absent, not empty.
        PriceValue.IsFrom = IsFromPrice;
        PriceValue.Price = Price;
        PriceValue.Visibility = Price is Money ? Visibility.Visible : Visibility.Collapsed;
        AvailabilityValue.AvailableFrom = AvailableFrom;
        AvailabilityValue.Status = Status;
        AvailabilityValue.Visibility = Status is Availability ? Visibility.Visible : Visibility.Collapsed;

        PhotoImage.Source = PhotoUrl switch
        {
            Uri uri when uri.IsAbsoluteUri => new BitmapImage(uri),
            string s when Uri.TryCreate(s, UriKind.Absolute, out var parsed) => new BitmapImage(parsed),
            _ => null,
        };

        var id = $"{IdPrefix}{ItemId}";
        AutomationProperties.SetAutomationId(this, id);
        AutomationProperties.SetAutomationId(Photo, $"{id}.Image");
        AutomationProperties.SetAutomationId(NameText, $"{id}.Name");
        PriceValue.TextAutomationId = $"{id}.Price";
        AvailabilityValue.TextAutomationId = $"{id}.Availability";
        AutomationProperties.SetName(Photo, ItemName ?? string.Empty);

        var price = Price is Money m ? PriceText.Format(m, IsFromPrice) : null;
        var availability = Status is Availability s2 ? AvailabilityTag.Text(s2, AvailableFrom as DateTimeOffset?) : null;
        AutomationProperties.SetName(this, string.Join(", ", new[] { ItemName, price, availability }.Where(t => !string.IsNullOrEmpty(t))));
    }
}
