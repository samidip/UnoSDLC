using HearthCrumb.Presentation.Menu;
using Microsoft.UI.Xaml.Automation;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared allergen section (US-MENU-02 S1–S3; MENU-FR-004): each Allergen is a text label
/// (<c>&lt;IdPrefix&gt;.Allergen.&lt;allergen&gt;</c>, may-contain <c>&lt;IdPrefix&gt;.MayContainAllergen.&lt;allergen&gt;</c>),
/// "No major allergens declared" when none (<c>&lt;IdPrefix&gt;.NoAllergens</c>), and the disclaimer always
/// (<c>&lt;IdPrefix&gt;.AllergenDisclaimer</c>).
/// </summary>
public sealed partial class AllergenList : UserControl
{
    public static readonly DependencyProperty AllergensProperty =
        DependencyProperty.Register(nameof(Allergens), typeof(object), typeof(AllergenList), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty MayContainProperty =
        DependencyProperty.Register(nameof(MayContain), typeof(object), typeof(AllergenList), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty IdPrefixProperty =
        DependencyProperty.Register(nameof(IdPrefix), typeof(string), typeof(AllergenList), new PropertyMetadata("ItemDetail", Changed));

    public AllergenList()
    {
        InitializeComponent();
        Update();
    }

    /// <summary>An <c>IEnumerable&lt;Allergen&gt;</c> the item contains.</summary>
    public object? Allergens { get => GetValue(AllergensProperty); set => SetValue(AllergensProperty, value); }

    /// <summary>An <c>IEnumerable&lt;Allergen&gt;</c> the item may contain (cross-contact).</summary>
    public object? MayContain { get => GetValue(MayContainProperty); set => SetValue(MayContainProperty, value); }

    public string IdPrefix { get => (string)GetValue(IdPrefixProperty); set => SetValue(IdPrefixProperty, value); }

    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((AllergenList)d).Update();

    private void Update()
    {
        var contains = Ordered(Allergens);
        var mayContain = Ordered(MayContain);

        Fill(ContainsPanel, contains, "Allergen", dashed: false);
        Fill(MayContainPanel, mayContain, "MayContainAllergen", dashed: true);
        ContainsRow.Visibility = contains.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        MayContainRow.Visibility = mayContain.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoAllergens.Visibility = contains.Count == 0 && mayContain.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        AutomationProperties.SetAutomationId(ContainsPanel, $"{IdPrefix}.Allergens");
        AutomationProperties.SetAutomationId(MayContainPanel, $"{IdPrefix}.MayContain");
        AutomationProperties.SetAutomationId(NoAllergens, $"{IdPrefix}.NoAllergens");
        AutomationProperties.SetAutomationId(Disclaimer, $"{IdPrefix}.AllergenDisclaimer");
    }

    private static List<Allergen> Ordered(object? value) =>
        value is IEnumerable<Allergen> items ? items.OrderBy(a => a).ToList() : [];

    private void Fill(Panel panel, List<Allergen> allergens, string idKind, bool dashed)
    {
        panel.Children.Clear();
        foreach (var allergen in allergens)
        {
            var text = new TextBlock { Text = MenuKeys.Name(allergen), Style = Resource<Style>("LabelLarge") };
            var label = new Border
            {
                Child = text,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 4, 10, 4),
                BorderThickness = new Thickness(dashed ? 1 : 1.5),
                BorderBrush = Resource<Brush>(dashed ? "OutlineVariantBrush" : "OutlineBrush"),
            };
            AutomationProperties.SetAutomationId(text, $"{IdPrefix}.{idKind}.{MenuKeys.Key(allergen)}");
            panel.Children.Add(label);
        }
    }

    private static T? Resource<T>(string key) where T : class =>
        Application.Current.Resources.TryGetValue(key, out var value) ? value as T : null;
}
