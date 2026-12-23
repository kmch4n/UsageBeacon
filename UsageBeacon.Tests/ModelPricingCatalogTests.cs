using UsageBeacon.Models.Insights;
using UsageBeacon.Services.Insights;

namespace UsageBeacon.Tests;

public sealed class ModelPricingCatalogTests
{
    private static ModelPricingCatalog CreateCatalog() => new("2026-07-20",
        new Dictionary<string, ModelPricing>
        {
            ["gpt-5"] = new(1.25m, 0.125m, 0m, 0m, 10m),
            ["gpt-5.5"] = new(5m, 0.5m, 0m, 0m, 30m),
            ["claude-fable-5"] = new(10m, 1m, 12.5m, 20m, 50m),
        });

    [Fact]
    public void Resolve_PrefersExactMatch()
        => Assert.Equal(5m, CreateCatalog().Resolve("gpt-5.5")!.Input);

    [Fact]
    public void Resolve_MatchesPrefixOnlyAtDashBoundary()
    {
        var catalog = CreateCatalog();

        // "gpt-5" may claim "gpt-5-codex" but never the dotted "gpt-5.6" family.
        Assert.Equal(1.25m, catalog.Resolve("gpt-5-codex")!.Input);
        Assert.Null(catalog.Resolve("gpt-5.6-sol"));
        Assert.Equal(10m, catalog.Resolve("claude-fable-5-20260101")!.Input);
    }

    [Fact]
    public void Resolve_ReturnsNullForUnknownModel()
        => Assert.Null(CreateCatalog().Resolve("gemini-3-flash"));

    [Fact]
    public void TryGetCost_AppliesPerMillionRatesToEachBucket()
    {
        var entry = new TokenUsageEntry(
            IdHash: 1,
            TimestampUtc: DateTime.UtcNow,
            Service: UsageService.Claude,
            Model: "claude-fable-5",
            InputTokens: 1_000_000,
            CachedInputTokens: 1_000_000,
            CacheWrite5mTokens: 1_000_000,
            CacheWrite1hTokens: 1_000_000,
            OutputTokens: 1_000_000);

        Assert.Equal(93.5m, CreateCatalog().TryGetCost(entry));
    }

    [Fact]
    public void TryGetCost_ReturnsNullForUnknownModel()
    {
        var entry = new TokenUsageEntry(
            2, DateTime.UtcNow, UsageService.Codex, "mystery-model", 100, 0, 0, 0, 10);

        Assert.Null(CreateCatalog().TryGetCost(entry));
    }

    [Fact]
    public void ParseDocument_UsesTheRateEffectiveAtTheUsageTimestamp()
    {
        var catalog = ModelPricingCatalog.ParseDocument(
            """
            {
                "asOf": "2026-07-29",
                "models": {
                    "scheduled": [
                        { "effectiveFrom": "2026-09-01", "input": 3, "cachedInput": 0.3, "cacheWrite5m": 0, "cacheWrite1h": 0, "output": 15 },
                        { "effectiveFrom": "2026-01-01", "input": 2, "cachedInput": 0.2, "cacheWrite5m": 0, "cacheWrite1h": 0, "output": 10 }
                    ]
                }
            }
            """);

        Assert.NotNull(catalog);
        Assert.Equal(2m, catalog!.Resolve(
            "scheduled",
            new DateTime(2026, 8, 31, 23, 59, 59, DateTimeKind.Utc))!.Input);
        Assert.Equal(3m, catalog.Resolve(
            "scheduled",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc))!.Input);
        Assert.Null(catalog.Resolve(
            "scheduled",
            new DateTime(2025, 12, 31, 23, 59, 59, DateTimeKind.Utc)));
    }

    [Fact]
    public void ParseDocument_RejectsDuplicateEffectiveDates()
    {
        var catalog = ModelPricingCatalog.ParseDocument(
            """
            {"models":{"scheduled":[
                {"effectiveFrom":"2026-09-01","input":2,"cachedInput":0,"cacheWrite5m":0,"cacheWrite1h":0,"output":10},
                {"effectiveFrom":"2026-09-01","input":3,"cachedInput":0,"cacheWrite5m":0,"cacheWrite1h":0,"output":15}
            ]}}
            """);

        Assert.Null(catalog);
    }

    [Fact]
    public void EmbeddedPricing_IncludesVerifiedLifetimeModelRates()
    {
        var path = Path.Combine(
            RepositoryRoot(),
            "UsageBeacon",
            "Resources",
            "model-pricing.json");
        var catalog = ModelPricingCatalog.ParseDocument(File.ReadAllText(path));

        Assert.NotNull(catalog);
        Assert.Equal("2026-12-23", catalog!.AsOf);
        Assert.Equal(
            new ModelPricing(5m, 0.5m, 6.25m, 10m, 25m),
            catalog.Resolve("claude-opus-5"));

        var entry = new TokenUsageEntry(
            IdHash: 3,
            TimestampUtc: DateTime.UtcNow,
            Service: UsageService.Claude,
            Model: "claude-opus-5",
            InputTokens: 1_000_000,
            CachedInputTokens: 1_000_000,
            CacheWrite5mTokens: 1_000_000,
            CacheWrite1hTokens: 1_000_000,
            OutputTokens: 1_000_000);
        Assert.Equal(46.75m, catalog.TryGetCost(entry));
        Assert.Equal(
            new ModelPricing(1.75m, 0.175m, 0m, 0m, 14m),
            catalog.Resolve("gpt-5.2-codex"));
    }

    [Fact]
    public void EmbeddedPricing_PricesGpt6AstraAndSolUsage()
    {
        var path = Path.Combine(RepositoryRoot(), "UsageBeacon", "Resources", "model-pricing.json");
        var catalog = ModelPricingCatalog.ParseDocument(File.ReadAllText(path));

        Assert.NotNull(catalog);
        Assert.Equal(new ModelPricing(10m, 1m, 0m, 0m, 50m),
            catalog!.Resolve("gpt-6-astra"));
        Assert.Equal(new ModelPricing(2m, 0.2m, 0m, 0m, 10m),
            catalog.Resolve("gpt-6-sol"));
        Assert.Equal(61m, catalog.TryGetCost(new TokenUsageEntry(
            1, DateTime.UtcNow, UsageService.Codex, "gpt-6-astra",
            1_000_000, 1_000_000, 0, 0, 1_000_000)));
        Assert.Equal(12.2m, catalog.TryGetCost(new TokenUsageEntry(
            2, DateTime.UtcNow, UsageService.Codex, "gpt-6-sol",
            1_000_000, 1_000_000, 0, 0, 1_000_000)));
    }

    [Fact]
    public void EmbeddedPricing_PricesGpt6LunaUsage()
    {
        var catalog = EmbeddedCatalog();

        Assert.Equal(new ModelPricing(0.1m, 0.01m, 0m, 0m, 0.5m), catalog.Resolve("gpt-6-luna"));
        Assert.Equal(0.61m, catalog.TryGetCost(new TokenUsageEntry(
            1, DateTime.UtcNow, UsageService.Codex, "gpt-6-luna",
            1_000_000, 1_000_000, 0, 0, 1_000_000)));
    }

    [Fact]
    public void EmbeddedPricing_MatchesOpenAiGpt56StandardRates()
    {
        var catalog = EmbeddedCatalog();

        // The $4/$20 rate was a promotion between two periods of the $5/$30 list price.
        var list = new ModelPricing(5m, 0.5m, 0m, 0m, 30m);
        var promotion = new ModelPricing(4m, 0.4m, 0m, 0m, 20m);
        Assert.Equal(list, catalog.Resolve("gpt-5.6-sol", Utc(2026, 8, 20)));
        Assert.Equal(promotion, catalog.Resolve("gpt-5.6-sol", Utc(2026, 8, 21)));
        Assert.Equal(promotion, catalog.Resolve("gpt-5.6-sol", Utc(2026, 11, 30)));
        Assert.Equal(list, catalog.Resolve("gpt-5.6-sol", Utc(2026, 12, 1)));
        Assert.Equal(new ModelPricing(2m, 0.2m, 0m, 0m, 12m), catalog.Resolve("gpt-5.6-terra"));
        Assert.Equal(new ModelPricing(0.2m, 0.02m, 0m, 0m, 1.2m), catalog.Resolve("gpt-5.6-luna"));
    }

    [Fact]
    public void EmbeddedPricing_PricesClaude55ModelsSeparatelyFromClaude5()
    {
        var catalog = EmbeddedCatalog();

        Assert.Equal(new ModelPricing(4m, 0.2m, 5m, 8m, 20m), catalog.Resolve("claude-opus-5-5"));
        Assert.Equal(new ModelPricing(2m, 0.1m, 2.5m, 4m, 10m), catalog.Resolve("claude-sonnet-5-5"));
        Assert.Equal(new ModelPricing(5m, 0.5m, 6.25m, 10m, 25m), catalog.Resolve("claude-opus-5"));
    }

    [Fact]
    public void EmbeddedPricing_PricesAntigravityGeminiModels()
    {
        var catalog = EmbeddedCatalog();
        var december = new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc);
        var january = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new ModelPricing(2m, 0.2m, 0m, 0m, 12m), catalog.Resolve("gemini-3.1-pro"));
        foreach (var flash in new[] { "gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.6-flash" })
        {
            Assert.Equal(new ModelPricing(0.75m, 0.075m, 0m, 0m, 3.75m), catalog.Resolve(flash, december));
            Assert.Equal(new ModelPricing(1.5m, 0.15m, 0m, 0m, 7.5m), catalog.Resolve(flash, january));
        }
    }

    private static ModelPricingCatalog EmbeddedCatalog()
        => ModelPricingCatalog.ParseDocument(File.ReadAllText(Path.Combine(
               RepositoryRoot(), "UsageBeacon", "Resources", "model-pricing.json")))
           ?? throw new InvalidOperationException("The embedded pricing table did not parse.");

    private static DateTime Utc(int year, int month, int day)
        => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void EmbeddedPricing_KeepsClaudeSonnet5AtTheLaunchRate_AfterTheIncreaseWasCancelled()
    {
        var catalog = EmbeddedCatalog();
        var expected = new ModelPricing(2m, 0.2m, 2.5m, 4m, 10m);

        Assert.Equal(expected, catalog.Resolve("claude-sonnet-5", Utc(2026, 8, 31)));
        Assert.Equal(expected, catalog.Resolve("claude-sonnet-5", Utc(2026, 9, 1)));
    }

    [Theory]
    [InlineData("claude-opus-5-6", 4, 0.2, 5, 8, 20)]
    [InlineData("claude-sonnet-5-6", 2, 0.1, 2.5, 4, 10)]
    [InlineData("claude-fable-5-2", 8, 0.2, 10, 16, 40)]
    [InlineData("claude-mythos-5-2", 8, 0.2, 10, 16, 40)]
    [InlineData("claude-fable-5-1", 10, 0.25, 12.5, 20, 50)]
    [InlineData("claude-mythos-5-1", 10, 0.25, 12.5, 20, 50)]
    [InlineData("gpt-6.3-astra", 8, 0.4, 0, 0, 40)]
    [InlineData("gpt-6.2-astra", 8, 0.4, 0, 0, 40)]
    [InlineData("gpt-6.2-sol", 2, 0.1, 0, 0, 10)]
    [InlineData("gpt-6.1-sol", 2, 0.1, 0, 0, 10)]
    [InlineData("gpt-6.1-terra", 1, 0.05, 0, 0, 5)]
    [InlineData("gemini-4-carbon", 4, 0.2, 0, 0, 20)]
    [InlineData("gemini-4-argon", 4, 0.2, 0, 0, 20)]
    [InlineData("gemini-4-neon", 3, 0.15, 0, 0, 15)]
    [InlineData("gemini-4-hydrogen", 1.5, 0.075, 0, 0, 7.5)]
    [InlineData("gemini-helium", 1.5, 0.075, 0, 0, 7.5)]
    public void EmbeddedPricing_PricesDecember2026Models(
        string model, decimal input, decimal cached, decimal write5m, decimal write1h, decimal output)
        => Assert.Equal(
            new ModelPricing(input, cached, write5m, write1h, output),
            EmbeddedCatalog().Resolve(model));

    [Theory]
    [InlineData("gemini-4-carbon")]
    [InlineData("gemini-4-argon")]
    public void EmbeddedPricing_AppliesTheGemini4IntroductoryRateThroughNovember(string model)
    {
        var catalog = EmbeddedCatalog();

        Assert.Equal(new ModelPricing(2m, 0.1m, 0m, 0m, 10m), catalog.Resolve(model, Utc(2026, 11, 30)));
        Assert.Equal(new ModelPricing(4m, 0.2m, 0m, 0m, 20m), catalog.Resolve(model, Utc(2026, 12, 1)));
    }

    [Theory]
    [InlineData("Gemini Carbon (High)", "gemini-4-carbon")]
    [InlineData("Gemini Neon (XHigh)", "gemini-4-neon")]
    [InlineData("Gemini Hydrogen (Medium)", "gemini-4-hydrogen")]
    [InlineData("Gemini 4 Hydrogen (XHigh)", "gemini-4-hydrogen")]
    [InlineData("Gemini Helium (Low)", "gemini-helium")]
    public void EmbeddedPricing_PricesAgyDisplayNamesLikeTheirApiModel(string displayName, string apiModel)
    {
        var catalog = EmbeddedCatalog();
        var model = AgyTranscriptReader.NormalizeModel(displayName)!;

        foreach (var timestamp in new[] { Utc(2026, 11, 30), Utc(2026, 12, 1) })
        {
            Assert.NotNull(catalog.Resolve(model, timestamp));
            Assert.Equal(catalog.Resolve(apiModel, timestamp), catalog.Resolve(model, timestamp));
        }
    }

    [Theory]
    // 60k + 30k + 6k + 4k = exactly 100k: base rates.
    [InlineData(60_000, 30_000, 6_000, 4_000, 0.01285)]
    // One more cached token crosses the threshold and reprices every bucket.
    [InlineData(60_000, 30_001, 6_000, 4_000, 0.06425005)]
    // A request that is almost entirely cache reads still counts as a long prompt.
    [InlineData(0, 200_000, 0, 0, 0.035)]
    public void EmbeddedPricing_AppliesHaiku55LongPromptRatesAbove100kInputTokens(
        long input, long cached, long write5m, long write1h, decimal expected)
        => Assert.Equal(expected, EmbeddedCatalog().TryGetCost(new TokenUsageEntry(
            1, Utc(2026, 12, 23), UsageService.Claude, "claude-haiku-5-5",
            input, cached, write5m, write1h, 10_000)));

    [Theory]
    [InlineData("""{"input":1,"cachedInput":1,"cacheWrite5m":1,"cacheWrite1h":1,"output":1}""")]
    [InlineData("""{"abovePromptTokens":0,"input":1,"cachedInput":1,"cacheWrite5m":1,"cacheWrite1h":1,"output":1}""")]
    [InlineData("""{"abovePromptTokens":1000,"input":1,"cachedInput":1,"cacheWrite5m":1,"cacheWrite1h":1}""")]
    [InlineData("""{"abovePromptTokens":1000,"input":-1,"cachedInput":1,"cacheWrite5m":1,"cacheWrite1h":1,"output":1}""")]
    [InlineData("null")]
    [InlineData("5")]
    public void ParseDocument_RejectsInvalidLongPromptRates(string longPrompt)
        => Assert.Null(ModelPricingCatalog.ParseDocument(
            """{"models":{"m":{"input":1,"cachedInput":1,"cacheWrite5m":1,"cacheWrite1h":1,"output":1,"longPrompt":"""
            + longPrompt + "}}}"));

    [Fact]
    public void MergeOverride_ReplacesAndAddsModels()
    {
        using var directory = new TempDirectory();
        var overridePath = Path.Combine(directory.Path, "model-pricing.json");
        File.WriteAllText(overridePath,
            """
            {"asOf":"2026-08-01","models":{"gpt-5.5":{"input":4,"cachedInput":0.4,"cacheWrite5m":0,"cacheWrite1h":0,"output":24},"gemini-3-flash":{"input":0.3,"cachedInput":0.03,"cacheWrite5m":0,"cacheWrite1h":0,"output":2.5}}}
            """);

        var merged = ModelPricingCatalog.MergeOverride(CreateCatalog(), overridePath);

        Assert.Equal("2026-08-01", merged.AsOf);
        Assert.Equal(4m, merged.Resolve("gpt-5.5")!.Input);
        Assert.Equal(0.3m, merged.Resolve("gemini-3-flash")!.Input);
        Assert.Equal(10m, merged.Resolve("claude-fable-5")!.Input);
    }

    [Fact]
    public void MergeOverride_DoesNotShowAnOlderDateThanTheBuiltInRates()
    {
        using var directory = new TempDirectory();
        var overridePath = Path.Combine(directory.Path, "model-pricing.json");
        File.WriteAllText(overridePath,
            """{"asOf":"2026-07-29","models":{"claude-opus-5":{"input":5,"cachedInput":0.5,"cacheWrite5m":6.25,"cacheWrite1h":10,"output":25}}}""");
        var builtIn = new ModelPricingCatalog("2026-09-25",
            new Dictionary<string, ModelPricing> { ["gpt-6-astra"] = new(10, 1, 0, 0, 50) });

        var merged = ModelPricingCatalog.MergeOverride(builtIn, overridePath);

        Assert.Equal("2026-09-25", merged.AsOf);
    }

    [Fact]
    public void MergeOverride_IgnoresMissingOrBrokenOverrideFile()
    {
        using var directory = new TempDirectory();
        var missing = Path.Combine(directory.Path, "missing.json");
        var broken = Path.Combine(directory.Path, "broken.json");
        File.WriteAllText(broken, "{not json");

        Assert.Equal(5m, ModelPricingCatalog.MergeOverride(CreateCatalog(), missing).Resolve("gpt-5.5")!.Input);
        Assert.Equal(5m, ModelPricingCatalog.MergeOverride(CreateCatalog(), broken).Resolve("gpt-5.5")!.Input);
    }

    [Theory]
    [InlineData("{\"models\":{\"gpt-5.5\":{}}}")]
    [InlineData("{\"models\":{\"gpt-5.5\":{\"input\":0,\"output\":0}}}")]
    [InlineData("{\"models\":{\"gpt-5.5\":[{\"effectiveFrom\":\"2026-01-01\",\"input\":0,\"cachedInput\":0,\"cacheWrite5m\":0,\"output\":0}]}}")]
    public void MergeOverride_PreservesBuiltInRates_WhenPriceFieldsAreMissing(string json)
    {
        using var directory = new TempDirectory();
        var overridePath = Path.Combine(directory.Path, "model-pricing.json");
        File.WriteAllText(overridePath, json);
        var entry = new TokenUsageEntry(
            1, new DateTime(2026, 7, 20, 0, 0, 0, DateTimeKind.Utc),
            UsageService.Codex, "gpt-5.5", 1_000_000, 0, 0, 0, 1_000_000);

        var merged = ModelPricingCatalog.MergeOverride(CreateCatalog(), overridePath);

        Assert.Equal(5m, merged.Resolve("gpt-5.5")!.Input);
        Assert.Equal(35m, merged.TryGetCost(entry));
    }

    [Fact]
    public void MergeOverride_AcceptsExplicitZeroRates()
    {
        using var directory = new TempDirectory();
        var overridePath = Path.Combine(directory.Path, "model-pricing.json");
        File.WriteAllText(overridePath,
            """{"models":{"gpt-5.5":{"input":0,"cachedInput":0,"cacheWrite5m":0,"cacheWrite1h":0,"output":0}}}""");

        var merged = ModelPricingCatalog.MergeOverride(CreateCatalog(), overridePath);

        Assert.Equal(0m, merged.Resolve("gpt-5.5")!.Input);
        Assert.Equal(0m, merged.Resolve("gpt-5.5")!.Output);
    }

    [Fact]
    public void MergeOverride_ScheduleReplacesTheWholeBuiltInModelSchedule()
    {
        using var directory = new TempDirectory();
        var overridePath = Path.Combine(directory.Path, "model-pricing.json");
        File.WriteAllText(overridePath,
            """
            {"models":{"gpt-5.5":[
                {"effectiveFrom":"2026-10-01","input":7,"cachedInput":0.7,"cacheWrite5m":0,"cacheWrite1h":0,"output":42}
            ]}}
            """);

        var merged = ModelPricingCatalog.MergeOverride(CreateCatalog(), overridePath);

        Assert.Null(merged.Resolve(
            "gpt-5.5",
            new DateTime(2026, 9, 30, 23, 59, 59, DateTimeKind.Utc)));
        Assert.Equal(7m, merged.Resolve(
            "gpt-5.5",
            new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc))!.Input);
    }

    private sealed class TempDirectory : IDisposable
    {
        private readonly DirectoryInfo _directory =
            Directory.CreateTempSubdirectory("UsageBeaconTests-");

        public string Path => _directory.FullName;

        public void Dispose()
        {
            try { _directory.Delete(recursive: true); } catch { }
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "UsageBeacon.sln")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
