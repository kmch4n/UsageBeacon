# Usage Dashboard

The dashboard window (popup settings → "Usage dashboard", or the tray menu) shows the estimated lifetime cost retained on this computer and estimates for today, the last 7 days, and the last 30 days above its daily charts. The lifetime card splits the estimate into Claude, Codex, and, when its logs contain usage, Antigravity. A per-model breakdown is available below the daily charts.

The dashboard uses an integrated, theme-aware title bar with the usual drag, resize, minimize, maximize, and close controls. Its upper toolbar switches estimated costs among USD, JPY, and EUR; the preference is saved with the other application settings. All calculations and cached costs remain in USD. JPY and EUR are display-only approximations using fixed rates of 1 USD = 150 JPY = 0.90 EUR, shown in the dashboard. Two aligned daily charts show known-price API-equivalent cost (Claude/Codex/Antigravity split) and total tokens (input/output split) for 7 or 30 days. Their tick intervals and upper bounds are rounded from the maximum in the displayed range. A numeric day grid under the plots makes every day's cost and token count visible without hover. Selecting a bar or numeric day shows its exact values in one detail area. Peak-day shortcuts identify the highest known cost and highest token volume. The model breakdown is collapsed initially.

Unknown-priced models still contribute to token totals, but cannot contribute to cost estimates. The dashboard uses an explicit coverage note wherever cost totals may be partial; it does not use an unexplained `+` suffix.

## Data sources

Costs cannot be derived from the utilization percentages the providers expose, so the dashboard reads the session logs the CLIs already write locally:

- Claude Code: `%USERPROFILE%\.claude\projects\**\*.jsonl` — assistant records carry `message.usage` token counts and the model name. Repeated emissions of the same message are deduplicated by message id and request id.
- Codex: `%USERPROFILE%\.codex\sessions\**\*.jsonl` — usage is derived from the deltas of consecutive cumulative `total_token_usage` values (summing `last_token_usage` over-counts), with the model tracked from the preceding `turn_context` record.
- Antigravity CLI: `%USERPROFILE%\.gemini\antigravity-cli\brain\<conversation>\.system_generated\logs\transcript.jsonl` — each `PLANNER_RESPONSE` line carries `input_tokens`, `cache_read_tokens`, and `output_tokens`. `transcript_full.jsonl` repeats the same steps and is not read. Lines do not name a model, so the model comes from the "changed setting `Model Selection` from X to Y" notice in `USER_INPUT` content; steps before the first notice use its "from" model. Conversations without a notice use the `model` currently set in `%USERPROFILE%\.gemini\antigravity-cli\settings.json`. Display names are mapped to price keys (`Gemini 3.1 Pro (High)` → `gemini-3.1-pro`, `Claude Opus 5.5 (High)` → `claude-opus-5-5`). This attribution is an estimate. The Antigravity IDE does not write these transcripts.

Only numeric usage values, timestamps, model names, and identifiers are extracted. Message content is never read into the application state and never persisted.

WSL-side logs are not scanned in this version.

## Incremental cache

Parsed results are cached at `%LOCALAPPDATA%\UsageBeacon\insights-cache.json`, keyed by file path, size, write time, and parser revision, so only new or changed logs are reparsed. Entries of deleted log files are retained on purpose: Claude Code prunes transcripts after roughly 30 days (`cleanupPeriodDays`), so the cache is the primary source for older days. Deleting the cache file forces a full rescan and loses history whose logs were already pruned.

### Retention

Detailed cached entries older than 180 days are moved into a path-independent archive. Each archived usage event retains its exact timestamp, service, model, five token buckets, and identity hash, but no message content. Repeated model names are stored once in a model table, and event fields use compact positional rows. This pricing-neutral format lets the lifetime Claude/Codex estimates be recalculated after a price-table update and lets future-dated records remain excluded. Identity hashes prevent a modified file or parser migration from counting the same usage twice. The per-file record is also kept after compaction, because removing it would make the next scan reparse a file that may be hundreds of megabytes.

The detailed window supports the daily charts and per-model table. Both detailed and archived events are priced for the "Recorded on this PC" lifetime card. The cache is rewritten only when a file or archive changed, and serialization streams directly to a temporary file before the atomic replacement.

The lifetime card is the history UsageBeacon can still observe, not an account-level total. Logs deleted before UsageBeacon scanned them, history lost before this format was introduced, cache deletion or corruption, and unreadable files can leave gaps. The earliest retained record shown in the card is therefore a lower bound, not a guarantee of continuous coverage. Schema-v1 token-only archives are reparsed once when their source logs still exist. Any legacy totals whose source logs are gone remain explicitly unpriced, with a written coverage note rather than an invented Claude/Codex split.

## Cost estimation

Costs are **API-price equivalents**: tokens multiplied by published per-million-token API prices. Subscription plans (Claude Pro/Max, ChatGPT Plus/Pro) do not bill per token, so the numbers represent what the same usage would have cost on the API, not an invoice.

Vendor semantics differ and are normalized during parsing:

- Anthropic: `input_tokens`, cache writes (5m/1h), and cache reads are disjoint buckets, each billed at its own rate.
- OpenAI: `input_tokens` includes `cached_input_tokens` (billed as `(input - cached) + cached x cached rate`) and `output_tokens` already includes reasoning tokens.
- Antigravity: `input_tokens` excludes `cache_read_tokens` (cache reads are usually larger than the uncached input), so both map directly to the input and cached-input buckets. No cache writes are recorded.

The built-in price table is an embedded resource (`Resources/model-pricing.json`) with an "as of" date shown in the dashboard. Some values, notably for the newest models, are sourced from third-party price trackers rather than official price pages and may lag price changes. Rates can be a single timeless object or an effective-dated schedule. `gpt-5.6-sol`, for example, uses its promotional rate only for usage inside the promotion, without repricing other usage. A rate can also carry separate long-prompt prices, which are chosen per request. Models without a table entry are excluded from cost totals and listed in a notice. Adding a price later automatically reprices retained detailed and archived events.

`claude-opus-5` uses Anthropic's published standard price of $5 input and $25 output per million tokens. Anthropic documents this as unchanged from Opus 4.8, so the table also uses the published Opus 4.8 prompt-cache rates: $6.25 for 5-minute writes, $10 for 1-hour writes, and $0.50 for cache hits. See [What's new in Claude Opus 5](https://platform.claude.com/docs/en/about-claude/models/whats-new-opus-5) and [Claude pricing](https://platform.claude.com/docs/en/about-claude/pricing).

`gpt-5.2-codex` uses OpenAI's published API rates of $1.75 input, $0.175 cached input, and $14 output per million tokens. See [GPT-5.2-Codex model](https://developers.openai.com/api/docs/models/gpt-5.2-codex).

`gpt-6-astra` and `gpt-6-sol` use OpenAI's Standard short-context API rates as of 2026-09-25. Astra is $10 input, $1 cached input, and $50 output per million tokens; Sol is $2 input, $0.20 cached input, and $10 output. Codex logs do not reveal whether a request entered the long-context tier, so the estimator applies the short-context rate. See [OpenAI API pricing](https://developers.openai.com/api/docs/pricing), [GPT-6 Astra](https://developers.openai.com/api/docs/models/gpt-6-astra), and [GPT-6 Sol](https://developers.openai.com/api/docs/models/gpt-6-sol).

`gpt-6.3-astra` and `gpt-6.2-astra` ($8 input, $0.40 cached input, $40 output), `gpt-6.2-sol` and `gpt-6.1-sol` ($2, $0.10, $10), and `gpt-6.1-terra` ($1, $0.05, $5) use OpenAI's Standard short-context rates as of 2026-12-23.

`gpt-5.6-sol` is $5 input, $0.50 cached input, and $30 output, except during the promotion from 2026-08-21 through 2026-11-30, when it was $4, $0.40, and $20. OpenAI's changelog confirms the start and its pricing page shows the restored rate; the last day comes from secondary reports, which differ by a day. `gpt-5.6-terra` is $2, $0.20, and $12 and `gpt-5.6-luna` is $0.20, $0.02, and $1.20; both were higher before 2026-07-30, and that earlier usage is priced at the current rates.

`gpt-6-luna` uses OpenAI's Standard short-context rates as of 2026-10-03: $0.10 input, $0.01 cached input, and $0.50 output per million tokens. See [OpenAI API pricing](https://developers.openai.com/api/docs/pricing).

The current Claude models use the rates on Anthropic's pricing page as of 2026-12-23, in USD per million tokens:

| Models | Input | 5m write | 1h write | Cache hit | Output |
| --- | --- | --- | --- | --- | --- |
| `claude-fable-5-2`, `claude-mythos-5-2` | 8 | 10 | 16 | 0.20 | 40 |
| `claude-fable-5-1`, `claude-mythos-5-1` | 10 | 12.50 | 20 | 0.25 | 50 |
| `claude-opus-5-6`, `claude-opus-5-5` | 4 | 5 | 8 | 0.20 | 20 |
| `claude-sonnet-5-6`, `claude-sonnet-5-5` | 2 | 2.50 | 4 | 0.10 | 10 |
| `claude-sonnet-5` | 2 | 2.50 | 4 | 0.20 | 10 |
| `claude-haiku-5-5`, prompt up to 100,000 tokens | 0.10 | 0.125 | 0.20 | 0.01 | 0.50 |
| `claude-haiku-5-5`, prompt over 100,000 tokens | 0.50 | 0.625 | 1 | 0.05 | 2.50 |

Each release needs its own entry: without one, the prefix rule prices, for example, Opus 5.6 at the Opus 5 rate. Anthropic cancelled the Sonnet 5 increase to $3/$15 that had been announced for 2026-09-01, so its $2/$10 launch rate applies to all usage. For Haiku 5.5, prompt length counts uncached input, cache reads, and cache writes, and the higher prices apply to every token of that request, including output.

Gemini 4 models use Google's paid-tier Standard rates as of 2026-12-23: `gemini-4-carbon` and `gemini-4-argon` are $4 input, $0.20 cached input, and $20 output, after an introductory $2, $0.10, and $10 through 2026-11-30 (the introductory cached rate assumes the same 95% discount); `gemini-4-neon` is $3, $0.15, and $15; `gemini-4-hydrogen` and `gemini-helium` are $1.50, $0.075, and $7.50. Recent agy releases show these models without the "4" ("Gemini Neon"), so the table also has `gemini-carbon`, `gemini-neon`, and `gemini-hydrogen`. The two spellings appear as separate rows in the model breakdown. The agy "Orchestrator" choices have no published per-token price and stay unpriced.

Older Antigravity models use Google's paid-tier Gemini API rates for prompts up to 200k tokens, as of 2026-10-03: `gemini-3.1-pro` is $2 input, $0.20 cached input, and $12 output. `gemini-3.8-flash`, `gemini-3.7-flash`, and `gemini-3.6-flash` are $0.75, $0.075, and $3.75 through 2026-12-31 and $1.50, $0.15, and $7.50 from 2027-01-01. Claude models used through Antigravity use the Anthropic rates. `gpt-oss-120b` has no entry. Antigravity bills these through plan quotas, not per token, so the figures are API-price equivalents only. See [Gemini API pricing](https://ai.google.dev/gemini-api/docs/pricing).

Known estimation gaps (these cause **under**-estimation):

- OpenAI bills prompt-cache **writes** separately (1.25x input), but the estimator does not read cache writes. Recent Codex rollouts have a `cache_write_input_tokens` field, which was 0 in every log checked on 2026-12-23.
- OpenAI long-context tiers (higher rates above the model's short-context threshold) are not applied because the logs do not mark which requests crossed the threshold.
- Google bills cache writes on Gemini 4 models at 1.25x input from 2027-01-12, but Antigravity transcripts do not record cache-write token counts.
- Anthropic records are unaffected: cache writes are logged explicitly, and long prompts cost more only on Haiku 5.5, whose higher prices are applied per request.

### Overriding prices

Create `%LOCALAPPDATA%\UsageBeacon\model-pricing.json` to correct or extend prices without a new build. Entries replace the complete built-in schedule for that model; unknown names are added. A legacy object remains a timeless rate. Use an array with `effectiveFrom` dates for historical rates. Dates without an offset start at 00:00 UTC. All values are USD per million tokens:

Every rate object must explicitly include `input`, `cachedInput`, `cacheWrite5m`, `cacheWrite1h`, and `output`, including rates that are intentionally zero. An incomplete override is ignored so it cannot silently replace a built-in rate with zero.

The dashboard's displayed price-table date is the later of the built-in and override `asOf` dates, so an old local override does not hide newer built-in pricing updates.

```json
{
    "asOf": "2027-01-01",
    "models": {
        "example-model": [
            { "effectiveFrom": "0001-01-01", "input": 2, "cachedInput": 0.2, "cacheWrite5m": 2.5, "cacheWrite1h": 4, "output": 10 },
            { "effectiveFrom": "2027-01-01", "input": 3, "cachedInput": 0.3, "cacheWrite5m": 3.75, "cacheWrite1h": 6, "output": 15 }
        ]
    }
}
```

A rate object may include an optional `longPrompt` object with `abovePromptTokens` (a positive integer) and all five rates. It replaces the base rates for a request whose input, cache reads, and cache writes add up to more than that number. An invalid `longPrompt` invalidates the override.

Schedule entries may be in any order, but duplicate effective dates invalidate the override. Model names match exactly first, then by the longest table key that is a prefix of the model name at a `-` boundary (`gpt-5` matches `gpt-5-codex` but never `gpt-5.5`).
