using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// Whether an item can be ordered at a store for a pickup time (glossary: Availability). Wire format is kebab-case
/// (menu-api.yaml). MENU-FR-009, MENU-FR-010, MENU-FR-011, MENU-FR-012.
/// </summary>
public enum Availability
{
    [JsonStringEnumMemberName("available")] Available,
    [JsonStringEnumMemberName("low-stock")] LowStock,
    [JsonStringEnumMemberName("sold-out")] SoldOut,
    /// <summary>Static per store; the item is hidden. MENU-FR-009.</summary>
    [JsonStringEnumMemberName("not-offered")] NotOffered,
    [JsonStringEnumMemberName("available-from")] AvailableFrom,
}
