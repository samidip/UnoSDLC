using System.Windows.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Microsoft.UI.Xaml.Media.Imaging;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared product card (US-MENU-01 S2; reused by Home). AutomationIds follow <c>&lt;IdPrefix&gt;.Item.&lt;id&gt;</c>,
/// <c>.ItemPhoto.</c>, <c>.ItemName.</c>, <c>.ItemDescription.</c>, <c>.ItemPrice.</c>, <c>.ItemAvailability.</c>
/// (002 ui-contract). The availability tag is hidden when <see cref="Status"/> is null (no Pickup Store, US-MENU-01 S4).
/// MENU-FR-002, MENU-FR-010. The card itself is the focus and automation target: tap, Enter, Space and the
/// Invoke pattern all run <see cref="Command"/> with <see cref="CommandParameter"/> (DV-10, caught in I1).
/// </summary>
public sealed partial class ProductCard : UserControl
{
    public static readonly DependencyProperty ItemIdProperty = Register(nameof(ItemId), typeof(string));
    public static readonly DependencyProperty ItemNameProperty = Register(nameof(ItemName), typeof(string));
    public static readonly DependencyProperty DescriptionProperty = Register(nameof(Description), typeof(string));
    public static readonly DependencyProperty PhotoUrlProperty = Register(nameof(PhotoUrl), typeof(string));
    public static readonly DependencyProperty PriceProperty = Register(nameof(Price), typeof(object));
    public static readonly DependencyProperty IsFromPriceProperty = Register(nameof(IsFromPrice), typeof(bool), false);
    public static readonly DependencyProperty StatusProperty = Register(nameof(Status), typeof(object));
    public static readonly DependencyProperty AvailableFromProperty = Register(nameof(AvailableFrom), typeof(object));
    public static readonly DependencyProperty IdPrefixProperty = Register(nameof(IdPrefix), typeof(string), "Menu");

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(ProductCard), new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(ProductCard), new PropertyMetadata(null));

    public ProductCard()
    {
        InitializeComponent();
        Tapped += (_, e) => { e.Handled = true; Invoke(); };
        KeyDown += (_, e) =>
        {
            if (e.Key is VirtualKey.Enter or VirtualKey.Space) { e.Handled = true; Invoke(); }
        };
    }

    /// <summary>Opens the item (Menu: <c>OpenItem</c>).</summary>
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    private void Invoke()
    {
        var parameter = CommandParameter ?? DataContext;
        if (Command?.CanExecute(parameter) == true) Command.Execute(parameter);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ProductCardAutomationPeer(this);

    private sealed partial class ProductCardAutomationPeer(ProductCard owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

        protected override string GetClassNameCore() => nameof(ProductCard);

        protected override object? GetPatternCore(PatternInterface patternInterface) =>
            patternInterface == PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);

        public void Invoke() => owner.Invoke();
    }

    public string? ItemId { get => (string?)GetValue(ItemIdProperty); set => SetValue(ItemIdProperty, value); }

    public string? ItemName { get => (string?)GetValue(ItemNameProperty); set => SetValue(ItemNameProperty, value); }

    public string? Description { get => (string?)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    public string? PhotoUrl { get => (string?)GetValue(PhotoUrlProperty); set => SetValue(PhotoUrlProperty, value); }

    /// <summary>A <see cref="Money"/>.</summary>
    public object? Price { get => GetValue(PriceProperty); set => SetValue(PriceProperty, value); }

    public bool IsFromPrice { get => (bool)GetValue(IsFromPriceProperty); set => SetValue(IsFromPriceProperty, value); }

    /// <summary>An <see cref="Availability"/>, or null to hide the tag.</summary>
    public object? Status { get => GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

    /// <summary>A <see cref="DateTimeOffset"/> for Available From.</summary>
    public object? AvailableFrom { get => GetValue(AvailableFromProperty); set => SetValue(AvailableFromProperty, value); }

    /// <summary>AutomationId prefix (route), "Menu" by default.</summary>
    public string IdPrefix { get => (string)GetValue(IdPrefixProperty); set => SetValue(IdPrefixProperty, value); }

    private static DependencyProperty Register(string name, Type type, object? defaultValue = null) =>
        DependencyProperty.Register(name, type, typeof(ProductCard), new PropertyMetadata(defaultValue, (d, _) => ((ProductCard)d).Update()));

    private void Update()
    {
        NameText.Text = ItemName ?? string.Empty;
        DescriptionText.Text = Description ?? string.Empty;
        PriceValue.IsFrom = IsFromPrice;
        PriceValue.Price = Price;
        AvailabilityValue.AvailableFrom = AvailableFrom;
        AvailabilityValue.Status = Status;
        Body.Opacity = Status is Availability.SoldOut ? 0.6 : 1.0;

        PhotoImage.Source = Uri.TryCreate(PhotoUrl, UriKind.Absolute, out var uri) ? new BitmapImage(uri) : null;

        var id = ItemId ?? string.Empty;
        AutomationProperties.SetAutomationId(this, $"{IdPrefix}.Item.{id}");
        AutomationProperties.SetAutomationId(Photo, $"{IdPrefix}.ItemPhoto.{id}");
        AutomationProperties.SetName(Photo, ItemName ?? string.Empty);
        AutomationProperties.SetAutomationId(NameText, $"{IdPrefix}.ItemName.{id}");
        AutomationProperties.SetAutomationId(DescriptionText, $"{IdPrefix}.ItemDescription.{id}");
        PriceValue.TextAutomationId = $"{IdPrefix}.ItemPrice.{id}";
        AvailabilityValue.TextAutomationId = $"{IdPrefix}.ItemAvailability.{id}";

        // One announcement per card: name, price, availability (US-MENU-02 S4 order applies on cards too).
        var price = Price is Money m ? PriceText.Format(m, IsFromPrice) : string.Empty;
        var availability = Status is Availability s && s != Availability.NotOffered
            ? AvailabilityTag.Text(s, AvailableFrom as DateTimeOffset?)
            : null;
        AutomationProperties.SetName(this, string.Join(", ", new[] { ItemName, price, availability }.Where(t => !string.IsNullOrEmpty(t))));
    }
}
