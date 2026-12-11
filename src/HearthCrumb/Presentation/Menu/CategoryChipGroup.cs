using Uno.Toolkit.UI;

namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// Attached behavior for the Compact/Medium category <see cref="ChipGroup"/> (US-MENU-01 S1, S3): a single choice that can never
/// become "none". The group stays <c>SingleOrNone</c> rather than <c>Single</c>, because <c>Single</c> re-selects the first chip
/// whenever the items change, which overwrote the session's category on a store change (O-2). Toolkit has no cancelable uncheck
/// (ChipGroup forwards only ItemClick / ItemChecked / ItemUnchecked), so when a tap or a UIA Toggle unchecks the selected chip and
/// no other chip is checked, the chip is checked again on the next dispatcher tick. View-only: the model's selector-write rules
/// (MenuCatalogRules.ClassifySelectorWrite) already ignore the transient null.
/// </summary>
/// <remarks>An earlier ChipGroup/Chip subclass (overriding GetContainerForItemOverride) rendered an empty chip row, so this uses the stock controls.</remarks>
public static class CategoryChips
{
    public static readonly DependencyProperty KeepSelectionProperty = DependencyProperty.RegisterAttached(
        "KeepSelection", typeof(bool), typeof(CategoryChips), new PropertyMetadata(false, OnKeepSelectionChanged));

    public static bool GetKeepSelection(ChipGroup group) => (bool)group.GetValue(KeepSelectionProperty);

    public static void SetKeepSelection(ChipGroup group, bool value) => group.SetValue(KeepSelectionProperty, value);

    private static void OnKeepSelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ChipGroup group) return;
        group.ItemUnchecked -= OnItemUnchecked;
        if (e.NewValue is true) group.ItemUnchecked += OnItemUnchecked;
    }

    private static void OnItemUnchecked(object sender, ChipItemEventArgs e)
    {
        if (sender is not ChipGroup group) return;
        var item = e.Item;
        group.DispatcherQueue.TryEnqueue(() =>
        {
            if (AnyChecked(group)) return; // another chip took the selection: a normal switch
            var chip = item as Chip ?? group.ContainerFromItem(item) as Chip;
            if (chip is not null && group.IndexFromContainer(chip) >= 0) chip.IsChecked = true;
        });
    }

    private static bool AnyChecked(ChipGroup group)
    {
        for (var i = 0; i < group.Items.Count; i++)
        {
            if (group.ContainerFromIndex(i) is Chip { IsChecked: true }) return true;
        }
        return false;
    }
}
