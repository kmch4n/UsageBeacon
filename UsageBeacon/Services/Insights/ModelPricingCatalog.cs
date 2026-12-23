using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using UsageBeacon.Models.Insights;

namespace UsageBeacon.Services.Insights;

/// <summary>USD prices per million tokens for one model.</summary>
public sealed record ModelPricing(
    [property: JsonPropertyName("input")] decimal Input,
    [property: JsonPropertyName("cachedInput")] decimal CachedInput,
    [property: JsonPropertyName("cacheWrite5m")] decimal CacheWrite5m,
    [property: JsonPropertyName("cacheWrite1h")] decimal CacheWrite1h,
    [property: JsonPropertyName("output")] decimal Output)
{
    /// <summary>Rates that replace these for requests with a long prompt, if the model has any.</summary>
    [JsonIgnore]
    public LongPromptPricing? LongPrompt { get; init; }
}

/// <summary>
/// Rates for every token of a request whose prompt (uncached input, cache reads,
/// and cache writes together) is longer than <paramref name="AbovePromptTokens"/>.
/// </summary>
public sealed record LongPromptPricing(long AbovePromptTokens, ModelPricing Rates);

/// <summary>
/// Model price table used for cost estimation. Built from the embedded
/// <c>Resources/model-pricing.json</c>, optionally overlaid with a user file
/// so prices can be corrected without a new build. Unknown models yield a
/// null cost so the UI can flag incomplete estimates instead of guessing.
/// </summary>
public sealed class ModelPricingCatalog
{
    private readonly Dictionary<string, IReadOnlyList<PricingPeriod>> _models;

    public string AsOf { get; }

    public ModelPricingCatalog(string asOf, IReadOnlyDictionary<string, ModelPricing> models)
        : this(
            asOf,
            models.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<PricingPeriod>)
                    [new PricingPeriod(DateTime.MinValue, pair.Value)],
                StringComparer.OrdinalIgnoreCase))
    {
    }

    private ModelPricingCatalog(
        string asOf,
        IReadOnlyDictionary<string, IReadOnlyList<PricingPeriod>> models)
    {
        AsOf = asOf;
        _models = new Dictionary<string, IReadOnlyList<PricingPeriod>>(
            models,
            StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Resolves pricing by exact model name first, then by the longest
    /// catalog key that is a prefix of the model name at a "-" boundary
    /// (so "gpt-5" matches "gpt-5-codex" but never "gpt-5.5").
    /// </summary>
    public ModelPricing? Resolve(string model)
        => Resolve(model, DateTime.MaxValue);

    /// <summary>Resolves the rate effective at the usage event timestamp.</summary>
    public ModelPricing? Resolve(string model, DateTime timestampUtc)
    {
        var schedule = ResolveSchedule(model);
        if (schedule is null) return null;

        for (var i = schedule.Count - 1; i >= 0; i--)
        {
            if (schedule[i].EffectiveFromUtc <= timestampUtc)
                return schedule[i].Pricing;
        }
        return null;
    }

    private IReadOnlyList<PricingPeriod>? ResolveSchedule(string model)
    {
        if (_models.TryGetValue(model, out var exact)) return exact;

        IReadOnlyList<PricingPeriod>? best = null;
        var bestLength = -1;
        foreach (var (key, schedule) in _models)
        {
            if (key.Length <= bestLength || key.Length >= model.Length) continue;
            if (!model.StartsWith(key, StringComparison.OrdinalIgnoreCase)) continue;
            if (model[key.Length] != '-') continue;
            best = schedule;
            bestLength = key.Length;
        }
        return best;
    }

    /// <summary>Estimated USD cost of one entry, or null for unknown models.</summary>
    public decimal? TryGetCost(TokenUsageEntry entry)
        => TryGetCost(
            entry.Model,
            entry.TimestampUtc,
            entry.InputTokens,
            entry.CachedInputTokens,
            entry.CacheWrite5mTokens,
            entry.CacheWrite1hTokens,
            entry.OutputTokens);

    /// <summary>
    /// Estimated USD cost of the raw token buckets of a single request. Do not pass
    /// sums over several requests: long-prompt rates depend on each request's size.
    /// </summary>
    public decimal? TryGetCost(
        string model,
        DateTime timestampUtc,
        decimal inputTokens,
        decimal cachedInputTokens,
        decimal cacheWrite5mTokens,
        decimal cacheWrite1hTokens,
        decimal outputTokens)
    {
        var pricing = Resolve(model, timestampUtc);
        if (pricing is null) return null;
        if (pricing.LongPrompt is { } longPrompt &&
            inputTokens + cachedInputTokens + cacheWrite5mTokens + cacheWrite1hTokens >
            longPrompt.AbovePromptTokens)
            pricing = longPrompt.Rates;
        return (inputTokens * pricing.Input +
                cachedInputTokens * pricing.CachedInput +
                cacheWrite5mTokens * pricing.CacheWrite5m +
                cacheWrite1hTokens * pricing.CacheWrite1h +
                outputTokens * pricing.Output) / 1_000_000m;
    }

    /// <summary>Loads the embedded table merged with the optional user override file.</summary>
    public static ModelPricingCatalog LoadDefault(string? overridePath = null)
    {
        var catalog = ParseDocument(ReadEmbeddedJson())
            ?? throw new InvalidOperationException("The embedded model pricing table is invalid.");

        overridePath ??= Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "UsageBeacon",
            "model-pricing.json");
        return MergeOverride(catalog, overridePath);
    }

    internal static ModelPricingCatalog MergeOverride(ModelPricingCatalog catalog, string overridePath)
    {
        try
        {
            if (!File.Exists(overridePath)) return catalog;
            var overlay = ParseDocument(File.ReadAllText(overridePath));
            if (overlay is null) return catalog;

            var merged = new Dictionary<string, IReadOnlyList<PricingPeriod>>(
                catalog._models, StringComparer.OrdinalIgnoreCase);
            foreach (var (key, schedule) in overlay._models) merged[key] = schedule;
            var builtInDate = DateOnly.TryParseExact(catalog.AsOf, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBuiltIn)
                ? parsedBuiltIn : DateOnly.MinValue;
            var overrideDate = DateOnly.TryParseExact(overlay.AsOf, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedOverride)
                ? parsedOverride : DateOnly.MinValue;
            var asOf = overrideDate > builtInDate ? overlay.AsOf : catalog.AsOf;
            return new ModelPricingCatalog(asOf, merged);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A broken override must never take the dashboard down.
            return catalog;
        }
    }

    internal static ModelPricingCatalog? ParseDocument(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("models", out var modelsElement) ||
                modelsElement.ValueKind != JsonValueKind.Object)
                return null;

            var asOf = root.TryGetProperty("asOf", out var asOfElement) &&
                       asOfElement.ValueKind == JsonValueKind.String
                ? asOfElement.GetString() ?? ""
                : "";
            var models = new Dictionary<string, IReadOnlyList<PricingPeriod>>(
                StringComparer.OrdinalIgnoreCase);
            foreach (var modelProperty in modelsElement.EnumerateObject())
            {
                if (string.IsNullOrWhiteSpace(modelProperty.Name) ||
                    !TryParseSchedule(modelProperty.Value, out var schedule))
                    return null;
                models[modelProperty.Name] = schedule;
            }
            return new ModelPricingCatalog(asOf, models);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryParseSchedule(
        JsonElement element,
        out IReadOnlyList<PricingPeriod> schedule)
    {
        schedule = [];
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (!TryParsePricing(element, out var pricing)) return false;
            schedule = [new PricingPeriod(DateTime.MinValue, pricing)];
            return true;
        }
        if (element.ValueKind != JsonValueKind.Array) return false;

        var periods = new List<PricingPeriod>();
        foreach (var periodElement in element.EnumerateArray())
        {
            if (periodElement.ValueKind != JsonValueKind.Object ||
                !periodElement.TryGetProperty("effectiveFrom", out var effectiveElement) ||
                effectiveElement.ValueKind != JsonValueKind.String ||
                !TryParseEffectiveFrom(effectiveElement.GetString(), out var effectiveFromUtc) ||
                !TryParsePricing(periodElement, out var pricing))
                return false;
            periods.Add(new PricingPeriod(effectiveFromUtc, pricing));
        }
        if (periods.Count == 0) return false;

        periods.Sort((left, right) => left.EffectiveFromUtc.CompareTo(right.EffectiveFromUtc));
        if (periods.Zip(periods.Skip(1), (left, right) =>
                left.EffectiveFromUtc == right.EffectiveFromUtc).Any(equal => equal))
            return false;
        schedule = periods;
        return true;
    }

    private static bool TryParsePricing(JsonElement element, out ModelPricing pricing)
    {
        pricing = null!;
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("input", out _) ||
            !element.TryGetProperty("cachedInput", out _) ||
            !element.TryGetProperty("cacheWrite5m", out _) ||
            !element.TryGetProperty("cacheWrite1h", out _) ||
            !element.TryGetProperty("output", out _))
            return false;
        try
        {
            var parsed = element.Deserialize<ModelPricing>();
            if (parsed is null ||
                parsed.Input < 0 ||
                parsed.CachedInput < 0 ||
                parsed.CacheWrite5m < 0 ||
                parsed.CacheWrite1h < 0 ||
                parsed.Output < 0)
                return false;
            if (element.TryGetProperty("longPrompt", out var longPromptElement))
            {
                if (!TryParseLongPrompt(longPromptElement, out var longPrompt)) return false;
                parsed = parsed with { LongPrompt = longPrompt };
            }
            pricing = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryParseLongPrompt(JsonElement element, out LongPromptPricing longPrompt)
    {
        longPrompt = null!;
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("abovePromptTokens", out var threshold) ||
            threshold.ValueKind != JsonValueKind.Number ||
            !threshold.TryGetInt64(out var abovePromptTokens) ||
            abovePromptTokens <= 0 ||
            element.TryGetProperty("longPrompt", out _) ||
            !TryParsePricing(element, out var rates))
            return false;
        longPrompt = new LongPromptPricing(abovePromptTokens, rates);
        return true;
    }

    private static bool TryParseEffectiveFrom(string? value, out DateTime effectiveFromUtc)
    {
        if (DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out effectiveFromUtc))
            return true;

        if (DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var parsed))
        {
            effectiveFromUtc = parsed.UtcDateTime;
            return true;
        }
        effectiveFromUtc = default;
        return false;
    }

    private static string ReadEmbeddedJson()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Resources/model-pricing.json"))
            ?? throw new InvalidOperationException("The model pricing resource is missing.");
        using var reader = new StreamReader(resource.Stream);
        return reader.ReadToEnd();
    }

    private sealed record PricingPeriod(
        DateTime EffectiveFromUtc,
        ModelPricing Pricing);
}
