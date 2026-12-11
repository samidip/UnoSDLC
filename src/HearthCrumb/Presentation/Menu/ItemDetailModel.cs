using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Menu;

/// <summary>An item as shown on ItemDetail at the current Pickup Store (US-MENU-02, US-MENU-04).</summary>
public sealed record ItemDetailData(
    MenuItem Item,
    Store? Store,
    Availability? Status,
    DateTimeOffset? AvailableFrom,
    Money Price,
    bool IsFromPrice,
    AddDecision Decision,
    MenuItem? Alternative)
{
    public string? PhotoUrl => Item.PhotoUrls.FirstOrDefault();

    public string StoreName => Store?.Name ?? string.Empty;

    public bool HasStore => Store is not null;

    public bool HasOptions => Item.OptionGroups.Count > 0;

    public string Ingredients => Strings.Format("ItemDetail.IngredientsFormat", string.Join(", ", Item.Ingredients));

    public string Calories => Strings.Format("ItemDetail.CaloriesFormat", Item.CaloriesPerServing);

    /// <summary>"Sold out at Elm Street today." (add is blocked, MENU-FR-011).</summary>
    public string? SoldOutNotice => Decision is AddDecision.SoldOut && Store is not null ? Strings.Format("ItemDetail.SoldOutNoticeFormat", Store.Name) : null;

    /// <summary>PD-12 explanation for an item that is still baking (MENU-FR-012; scheduling is R2).</summary>
    public string? AvailableFromNotice => Decision is AddDecision.RequiresScheduledPickup r && Store is not null
        ? Strings.Format("ItemDetail.AvailableFromNoticeFormat", Store.Name, MenuKeys.Time(r.Earliest))
        : null;

    /// <summary>Same-category suggestion for a Sold Out item (US-MENU-04 S2, MENU-FR-011).</summary>
    public bool HasAlternative => Alternative is not null;

    public string AlternativeId => Alternative is null ? string.Empty : $"ItemDetail.AlternativeItem.{Alternative.Id}";

    public string AlternativeName => Alternative?.Name ?? string.Empty;

    public string AlternativePrice => Alternative is null ? string.Empty : PriceText.Format(PricingRules.FromPrice(Alternative).Price, PricingRules.FromPrice(Alternative).IsFrom);

    public string AlternativeLabel => Alternative is null ? string.Empty : Strings.Format("ItemDetail.AlternativeFormat", Alternative.Name);

    /// <summary>Store chosen and availability allows adding now (options are checked separately).</summary>
    public bool AvailabilityAllowsAdd => Store is not null && Decision is AddDecision.Allowed;
}

/// <summary>The configurable part of ItemDetail for the current selections and quantity (US-MENU-03). MENU-FR-006, MENU-FR-007.</summary>
public sealed record ItemConfiguration(Money Total, bool OptionsComplete, OptionGroup? FirstUnsatisfied, IImmutableList<CartLineOption> Options, Money UnitPrice);

/// <summary>
/// ItemDetail pushed page (US-MENU-02, US-MENU-03, US-MENU-04): photo, name, price, Availability, Allergens + disclaimer, Dietary
/// Tags, description, ingredients, calories, Option Groups with a live total, quantity and Add to cart (hand-off to 004
/// <see cref="ICartService.AddLineAsync"/>), or Update cart line in edit mode (result <see cref="CartLine"/> to 004).
/// Re-fetches the item for the current Pickup Store; None = removed from the menu. A Sold Out item offers a same-category
/// alternative. MENU-FR-003..MENU-FR-008, MENU-FR-011, MENU-FR-012.
/// </summary>
public partial record ItemDetailModel
{
    private readonly ItemDetailArgs _args;
    private readonly IMenuService _menu;
    private readonly IAvailabilityService _availability;
    private readonly IPickupStoreService _pickupStore;
    private readonly ICartService _cart;
    private readonly IClock _clock;
    private readonly ITelemetry _telemetry;
    private readonly INavigator _navigator;
    private readonly Signal _reload = new();

    /// <summary>One request id per add: a double tap never adds twice, a second add after success does (CART-FR-015, 004 R8).</summary>
    private Guid _requestId = Guid.NewGuid();
    private bool _viewTracked;
    private bool _selectionsInitialized;

    public ItemDetailModel(
        ItemDetailArgs args,
        IMenuService menu,
        IAvailabilityService availability,
        IPickupStoreService pickupStore,
        ICartService cart,
        IClock clock,
        ITelemetry telemetry,
        IMessenger messenger,
        INavigator navigator)
    {
        _args = args;
        _menu = menu;
        _availability = availability;
        _pickupStore = pickupStore;
        _cart = cart;
        _clock = clock;
        _telemetry = telemetry;
        _navigator = navigator;
        // Edge case "price differs by store": the open item updates in place when the Pickup Store changes.
        messenger.Register<ItemDetailModel, PickupStoreChangedMessage>(this, static (model, _) => model._reload.Raise());
    }

    /// <summary>The item at the current Pickup Store; None when it was removed from the menu (edge case).</summary>
    public IFeed<ItemDetailData> Detail => Feed.Async(LoadAsync, _reload);

    /// <summary>Chosen options: the item's defaults (US-MENU-03 S4), or the Cart Line's options in edit mode. MENU-FR-005.</summary>
    public IState<IImmutableList<OptionSelection>> Selections => State.Value(this, () => (IImmutableList<OptionSelection>)ImmutableList<OptionSelection>.Empty);

    /// <summary>1..24 (D-06, MENU-FR-008); the Cart Line's quantity in edit mode.</summary>
    public IState<int> Quantity => State.Value(this, () => _args.EditLine is { } line ? ItemSelectionRules.ClampQuantity(line.Quantity).Value : 1);

    /// <summary>True after the stepper hit 24 (US-MENU-03 S5).</summary>
    public IState<bool> QuantityLimited => State.Value(this, () => false);

    /// <summary>Option Groups with selection state (US-MENU-03 S1, S3, S4). MENU-FR-005, MENU-FR-007.</summary>
    public IListFeed<OptionGroupView> OptionGroups =>
        Feed.Combine(Detail, Selections).Select(t => OptionGroupView.Build(t.Item1.Item, t.Item2)).AsListFeed();

    /// <summary>Unit price with options × quantity, and whether required groups are satisfied. MENU-FR-006, MENU-FR-007.</summary>
    public IFeed<ItemConfiguration> Configuration =>
        Feed.Combine(Detail, Selections, Quantity).Select(t => Configure(t.Item1.Item, t.Item2, t.Item3));

    /// <summary>Live total (US-MENU-03 S2). MENU-FR-006.</summary>
    public IFeed<string> Total => Configuration.Select(c => c.Total.Format());

    /// <summary>Store chosen, availability allows it, required groups satisfied (US-MENU-03 S1, US-MENU-04 S2). MENU-FR-007, MENU-FR-011.</summary>
    public IFeed<bool> CanAdd => Feed.Combine(Detail, Configuration).Select(t => t.Item1.AvailabilityAllowsAdd && t.Item2.OptionsComplete);

    /// <summary>"Add to cart · $5.60", or the reason it is disabled ("Choose a milk · $4.25", "Add to cart from 11:00 AM").</summary>
    public IFeed<string> AddLabel => Feed.Combine(Detail, Configuration).Select(t => AddText(t.Item1, t.Item2));

    /// <summary>Edit mode (opened from a Cart Line): shows <c>ItemDetail.UpdateCartLine</c> instead of Add to cart.</summary>
    public IFeed<bool> IsEditMode => Feed.Async(ct => ValueTask.FromResult(_args.EditLine is not null));

    /// <summary>Edit mode: required groups satisfied. MENU-FR-007.</summary>
    public IFeed<bool> CanUpdate => Configuration.Select(c => c.OptionsComplete);

    /// <summary>"Update cart line · $5.60", or the reason it is disabled.</summary>
    public IFeed<string> UpdateLabel => Feed.Combine(Detail, Configuration).Select(t => UpdateText(t.Item1, t.Item2));

    /// <summary>Selects or clears an option (single-select replaces, multi-select refuses beyond Max). US-MENU-03. MENU-FR-005.</summary>
    public async ValueTask ToggleOption(OptionView option, CancellationToken ct)
    {
        if (option is null) return;
        var detail = await Detail;
        if (detail is null) return;
        var current = await Selections ?? ImmutableList<OptionSelection>.Empty;
        var change = ItemSelectionRules.Toggle(detail.Item, current, option.GroupId, option.Id);
        if (!ReferenceEquals(change.Selections, current)) await Selections.UpdateAsync(_ => change.Selections, ct);
        _telemetry.Track(TelemetryEvents.MenuOptionChanged, new Dictionary<string, object?>
        {
            ["menuItemId"] = detail.Item.Id,
            ["groupId"] = option.GroupId,
            ["maxReached"] = change.MaxReached,
        });
    }

    public async ValueTask Increase(CancellationToken ct)
    {
        // Atomic read-modify-write: a quick − then + must not lose a step (integration I2).
        var limited = false;
        await Quantity.UpdateAsync(q => { var (v, l) = ItemSelectionRules.ClampQuantity(q + 1); limited = l; return v; }, ct);
        await QuantityLimited.SetAsync(limited, ct);
        if (limited) _telemetry.Track(TelemetryEvents.MenuQuantityLimited, new Dictionary<string, object?> { ["menuItemId"] = _args.MenuItemId });
    }

    public async ValueTask Decrease(CancellationToken ct)
    {
        await Quantity.UpdateAsync(q => ItemSelectionRules.ClampQuantity(q - 1).Item1, ct);
        await QuantityLimited.SetAsync(false, ct);
    }

    /// <summary>
    /// Builds the 004 <see cref="AddToCartRequest"/> with the chosen options and adds it; the page hosts 004's confirmation.
    /// Availability is checked again first, so an item that sold out while open is not added (SC-MENU-002).
    /// </summary>
    public async ValueTask AddToCart(CancellationToken ct)
    {
        var detail = await Detail;
        if (detail is null) return;
        var quantity = await Quantity;
        var selections = await Selections ?? ImmutableList<OptionSelection>.Empty;
        var config = Configure(detail.Item, selections, quantity);

        var decision = detail.Store is null ? detail.Decision : await CurrentDecisionAsync(detail.Store.Id, detail.Item.Id, ct);
        if (decision is not AddDecision.Allowed && decision != detail.Decision) _reload.Raise(); // show the new state

        if (detail.Store is null || decision is not AddDecision.Allowed || !config.OptionsComplete)
        {
            TrackBlocked(detail.Item.Id, detail.Store is null ? (object)"no-store" : decision, config);
            return;
        }

        var request = new AddToCartRequest(
            _requestId,
            detail.Store.Id,
            detail.Item.Id,
            detail.Item.Name,
            detail.PhotoUrl,
            config.Options,
            quantity,
            config.UnitPrice);
        var result = await _cart.AddLineAsync(request, ct);
        if (result.Outcome is CartMutationOutcome.Added or CartMutationOutcome.Merged) _requestId = Guid.NewGuid();
    }

    /// <summary>Edit mode: returns the edited Cart Line (same LineId) to 004, which replaces it in place (US-CART-02 S3).</summary>
    public async ValueTask UpdateCartLine(CancellationToken ct)
    {
        if (_args.EditLine is not { } line) return;
        var detail = await Detail;
        if (detail is null) return;
        var quantity = await Quantity;
        var config = Configure(detail.Item, await Selections ?? ImmutableList<OptionSelection>.Empty, quantity);
        if (!config.OptionsComplete)
        {
            TrackBlocked(detail.Item.Id, "required-options", config);
            return;
        }

        var edited = line with
        {
            Options = config.Options,
            Quantity = quantity,
            UnitPrice = config.UnitPrice,
            PreviousUnitPrice = null,
            UpdatedAt = _clock.Now,
        };
        await _navigator.NavigateBackWithResultAsync(this, data: edited, cancellation: ct);
    }

    /// <summary>Opens the suggested alternative of a Sold Out item (US-MENU-04 S2).</summary>
    public async ValueTask OpenAlternative(CancellationToken ct)
    {
        var detail = await Detail;
        if (detail?.Alternative is not { } alternative) return;
        _telemetry.Track(TelemetryEvents.MenuAlternativeSelected, new Dictionary<string, object?> { ["fromItemId"] = detail.Item.Id, ["toItemId"] = alternative.Id });
        await _navigator.NavigateDataAsync(this, new ItemDetailArgs(alternative.Id), cancellation: ct);
    }

    /// <summary>"Choose a store" → 003 StorePicker (US-MENU-01 S4 applies on detail too).</summary>
    public async ValueTask ChooseStore(CancellationToken ct) =>
        await _navigator.NavigateRouteAsync(this, "StorePicker", cancellation: ct);

    /// <summary>Removed-item state: back to the Menu.</summary>
    public async ValueTask BackToMenu(CancellationToken ct) =>
        await _navigator.NavigateBackAsync(this, cancellation: ct);

    private async ValueTask<ItemDetailData> LoadAsync(CancellationToken ct)
    {
        var store = await _pickupStore.GetPickupStoreAsync(ct);
        var item = await _menu.GetMenuItemAsync(_args.MenuItemId, store?.Id, ct);
        if (item is null) return null!; // None → ItemDetail.Removed

        IReadOnlyDictionary<string, StoreAvailability>? rows = null;
        if (store is not null)
            rows = (await _availability.GetAvailabilityAsync(store.Id, ct)).ToDictionary(a => a.MenuItemId, StringComparer.Ordinal);
        var row = rows?.GetValueOrDefault(item.Id);

        var now = _clock.Now;
        var status = store is null ? (Availability?)null : AvailabilityRules.Effective(row, now);
        var (price, isFrom) = PricingRules.FromPrice(item);
        var decision = AvailabilityRules.EvaluateAdd(row, scheduledPickup: null, now); // ASAP until US-ORDER-03 (R2, PD-12)

        // US-MENU-04 S2, MENU-FR-011: a same-category alternative for a Sold Out item.
        MenuItem? alternative = null;
        if (store is not null && decision is AddDecision.SoldOut && rows is not null)
            alternative = AvailabilityRules.SuggestAlternative(item, await _menu.GetMenuAsync(store.Id, ct), rows);

        if (!_selectionsInitialized)
        {
            _selectionsInitialized = true;
            var initial = _args.EditLine is { } line
                ? ItemSelectionRules.Sanitize(item, ItemSelectionRules.FromCartLineOptions(line.Options))
                : ItemSelectionRules.Defaults(item); // US-MENU-03 S4
            await Selections.UpdateAsync(_ => initial, ct);
        }

        if (!_viewTracked)
        {
            _viewTracked = true;
            _telemetry.Track(TelemetryEvents.MenuItemViewed, new Dictionary<string, object?> { ["menuItemId"] = item.Id, ["entry"] = _args.EditLine is null ? "menu" : "cart" });
            // The allergen section sits right below price and availability, inside the first viewport (SC-MENU-001).
            _telemetry.Track(TelemetryEvents.MenuAllergensViewed, new Dictionary<string, object?> { ["menuItemId"] = item.Id, ["aboveFold"] = true });
        }

        return new ItemDetailData(item, store, status, status == Availability.AvailableFrom ? row?.AvailableFrom : null, price, isFrom, decision, alternative);
    }

    private async ValueTask<AddDecision> CurrentDecisionAsync(string storeId, string itemId, CancellationToken ct)
    {
        var row = (await _availability.GetAvailabilityAsync(storeId, ct)).FirstOrDefault(a => a.MenuItemId == itemId);
        return AvailabilityRules.EvaluateAdd(row, scheduledPickup: null, _clock.Now);
    }

    private static ItemConfiguration Configure(MenuItem item, IImmutableList<OptionSelection> selections, int quantity)
    {
        var valid = ItemSelectionRules.Sanitize(item, selections);
        var unsatisfied = ItemSelectionRules.UnsatisfiedRequiredGroups(item, valid);
        return new ItemConfiguration(
            PricingRules.Total(item, valid, quantity),
            ItemSelectionRules.CanAdd(item, valid, quantity),
            unsatisfied.FirstOrDefault(),
            ItemSelectionRules.ToCartLineOptions(item, valid),
            PricingRules.UnitPrice(item, valid));
    }

    private void TrackBlocked(string itemId, object reason, ItemConfiguration config) =>
        _telemetry.Track(TelemetryEvents.MenuItemAddBlocked, new Dictionary<string, object?>
        {
            ["menuItemId"] = itemId,
            ["reason"] = reason switch
            {
                AddDecision.SoldOut => "sold-out",
                AddDecision.NotOffered => "not-offered",
                AddDecision.RequiresScheduledPickup => "available-from",
                string s => s,
                _ when !config.OptionsComplete => "required-options",
                _ => "unknown",
            },
        });

    private static string AddText(ItemDetailData d, ItemConfiguration c) => d switch
    {
        { Store: null } => Strings.Get("ItemDetail.AddNeedsStore"),
        { Decision: AddDecision.SoldOut } => Strings.Get("ItemDetail.AddSoldOut"),
        { Decision: AddDecision.RequiresScheduledPickup r } => Strings.Format("ItemDetail.AddFromFormat", MenuKeys.Time(r.Earliest)),
        _ when c.FirstUnsatisfied is { } g => ChooseText(g, c),
        _ => Strings.Format("ItemDetail.AddToCartFormat", c.Total.Format()),
    };

    private static string UpdateText(ItemDetailData d, ItemConfiguration c) =>
        c.FirstUnsatisfied is { } g ? ChooseText(g, c) : Strings.Format("ItemDetail.UpdateCartLineFormat", c.Total.Format());

    /// <summary>"Choose a milk · $4.25" (design: the disabled label states the reason). US-MENU-03 S1.</summary>
    private static string ChooseText(OptionGroup group, ItemConfiguration c) =>
        Strings.Format("ItemDetail.AddChooseFormat", group.Name.ToLower(System.Globalization.CultureInfo.CurrentCulture), c.Total.Format());
}
