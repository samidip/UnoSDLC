using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HearthCrumb.Data.Mock.Seed;

/// <summary>
/// Reads the embedded seed files in Mock/Seed/*.json (F016). One shared scenario (visual-qa RC-5):
/// every area seeds from the same member, stores, menu and active order.
/// </summary>
public static class SeedLoader
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly ConcurrentDictionary<(string, Type), object> Cache = new();

    /// <summary>Loads <c>Mock/Seed/&lt;fileName&gt;</c>, e.g. <c>Load&lt;StoreSeed[]&gt;("stores.json")</c>.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Seed DTOs live in this assembly; LinkerConfig.xml keeps the HearthCrumb assembly untrimmed.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Reflection-based JSON on purpose for mock seed data; no NativeAOT target uses it.")]
    public static T Load<T>(string fileName) =>
        (T)Cache.GetOrAdd((fileName, typeof(T)), static key =>
        {
            var asm = typeof(SeedLoader).Assembly;
            var resource = $"{typeof(SeedLoader).Namespace}.{key.Item1}";
            using var stream = asm.GetManifestResourceStream(resource)
                ?? throw new FileNotFoundException($"Seed resource '{resource}' not found. Is Mock/Seed/{key.Item1} embedded?");
            return JsonSerializer.Deserialize(stream, key.Item2, Options)
                ?? throw new InvalidDataException($"Seed '{key.Item1}' is empty.");
        });

    public static IReadOnlyList<string> Available() =>
        typeof(SeedLoader).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(typeof(SeedLoader).Namespace + ".", StringComparison.Ordinal))
            .Select(n => n[(typeof(SeedLoader).Namespace!.Length + 1)..])
            .ToList();
}
