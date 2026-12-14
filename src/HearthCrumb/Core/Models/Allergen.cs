using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// A major food allergen declared per item (glossary: Allergen). Wire format (API, seed, AutomationId keys) is
/// kebab-case. Display text: x:Uid <c>Allergen.&lt;Value&gt;</c> (NFR-L10N-01). MENU-FR-004, MENU-FR-014.
/// </summary>
public enum Allergen
{
    [JsonStringEnumMemberName("milk")] Milk,
    [JsonStringEnumMemberName("eggs")] Eggs,
    [JsonStringEnumMemberName("fish")] Fish,
    [JsonStringEnumMemberName("shellfish")] Shellfish,
    [JsonStringEnumMemberName("tree-nuts")] TreeNuts,
    [JsonStringEnumMemberName("peanuts")] Peanuts,
    [JsonStringEnumMemberName("wheat")] Wheat,
    [JsonStringEnumMemberName("soybeans")] Soybeans,
    [JsonStringEnumMemberName("sesame")] Sesame,
}
