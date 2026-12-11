using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// The chosen Options for one Option Group (hand-off from 002 ItemDetail). <see cref="OptionIds"/> are sorted on
/// construction, so equality is order-insensitive and 004 can merge identical configurations (US-CART-01 S2).
/// MENU-FR-005, MENU-FR-006, MENU-FR-007, MENU-FR-008.
/// </summary>
public sealed record OptionSelection
{
    [JsonConstructor]
    public OptionSelection(string OptionGroupId, IImmutableList<string> OptionIds)
    {
        this.OptionGroupId = OptionGroupId;
        this.OptionIds = OptionIds.OrderBy(id => id, StringComparer.Ordinal).ToImmutableList();
    }

    public OptionSelection(string optionGroupId, params IEnumerable<string> optionIds)
        : this(optionGroupId, optionIds.ToImmutableList())
    {
    }

    public string OptionGroupId { get; init; }

    public IImmutableList<string> OptionIds { get; init; }

    public bool Equals(OptionSelection? other) =>
        other is not null && OptionGroupId == other.OptionGroupId && OptionIds.SequenceEqual(other.OptionIds);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(OptionGroupId);
        foreach (var id in OptionIds) hash.Add(id);
        return hash.ToHashCode();
    }

    public void Deconstruct(out string optionGroupId, out IImmutableList<string> optionIds) =>
        (optionGroupId, optionIds) = (OptionGroupId, OptionIds);
}
