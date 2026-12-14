using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>Shape of Seed/content.json: Home content for the shared scenario (001 quickstart §2). US-HOME-01, WI-HOME-04.</summary>
public sealed record ContentSeed(IImmutableList<FeaturedPlacement> FeaturedPlacements, IImmutableList<Announcement> Announcements);
