using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// A positive dietary claim on an item (glossary: Dietary Tag). Wire format is kebab-case. Display text: x:Uid
/// <c>DietaryTag.&lt;Value&gt;</c>. MENU-FR-014.
/// </summary>
public enum DietaryTag
{
    [JsonStringEnumMemberName("vegan")] Vegan,
    [JsonStringEnumMemberName("vegetarian")] Vegetarian,
    [JsonStringEnumMemberName("gluten-free")] GlutenFree,
    [JsonStringEnumMemberName("dairy-free")] DairyFree,
    [JsonStringEnumMemberName("nut-free")] NutFree,
}
