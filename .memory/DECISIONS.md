# Decision Log

## D-001: Maintain an independent unofficial fork

- Date: 2026-07-18
- Status: Active
- Decision: Develop the fork independently while preserving respectful upstream attribution and avoiding any implication of endorsement.
- Reason: Upstream contributions were not being accepted, but continued Windows-focused maintenance is desired.
- Consequences: Fork status must remain prominent in the README and attribution documentation. The upstream MIT License remains unchanged.
- Evidence: [`README.md`](../README.md) and [`docs/NOTICE.md`](../docs/NOTICE.md).

## D-002: Rename the product and .NET projects to UsageBeacon

- Date: 2026-07-18
- Status: Active
- Decision: Use `UsageBeacon` for the product, executable, solution, projects, namespaces, application data, startup registration, and primary mutex.
- Reason: The fork needs a distinct identity while continuing the original product direction.
- Consequences: Legacy `TokenChecker` names remain only where required for migration, compatibility, history, and attribution.
- Evidence: [`UsageBeacon.sln`](../UsageBeacon.sln), [`UsageBeacon/UsageBeacon.csproj`](../UsageBeacon/UsageBeacon.csproj), and [`COMPATIBILITY.md`](COMPATIBILITY.md).

## D-003: Keep repository documentation in English

- Date: 2026-07-18
- Status: Active
- Decision: Keep `README.md` at the repository root and place other public documentation under `docs/`. Repository-facing templates and agent guidance are also English.
- Reason: A consistent public language and predictable documentation layout make the fork easier to maintain and contribute to.
- Consequences: The Japanese application UI is not translated by this decision.
- Evidence: [`README.md`](../README.md), [`docs/`](../docs/), and [`.github/`](../.github/).

## D-004: Preserve legacy installations during the rename

- Date: 2026-07-18
- Status: Active
- Decision: Migrate legacy application data and startup registration automatically, fall back safely when data migration is blocked, and hold the legacy mutex.
- Reason: Existing Token Checker for Windows users must not lose settings or accidentally run both applications after upgrading.
- Consequences: Compatibility identifiers cannot be removed as cosmetic leftovers without an explicit migration plan.
- Evidence: [`COMPATIBILITY.md`](COMPATIBILITY.md).

## D-005: Version repository knowledge explicitly

- Date: 2026-07-18
- Status: Active
- Decision: Store non-obvious repository knowledge in `.memory/` and prohibit reliance on unrecorded agent context.
- Reason: Decisions and constraints must survive tool changes, new sessions, and contributor handoffs.
- Consequences: Every change that introduces or invalidates a non-obvious constraint must update `.memory/` in the same work.
- Evidence: [`.memory/README.md`](README.md) and [`.codex/AGENTS.md`](../.codex/AGENTS.md).

## D-006: Prefer Claude Code native rate-limit data

- Date: 2026-07-18
- Amended: 2026-07-19
- Status: Active
- Decision: Prefer the `rate_limits` values delivered to Claude Code status line commands, and retain Anthropic's undocumented OAuth usage endpoint only as a low-frequency fallback.
- Reason: The OAuth usage endpoint applies strict request limits and can remain unavailable while first-party Claude surfaces still display usage. Native rate-limit data arrives with normal Claude Code responses and requires no additional usage request.
- Consequences: Status line integration must be opt-in, preserve and forward an existing command, discard unrelated session metadata, and restore settings only when doing so cannot overwrite later user changes. OAuth fallback must honor server cooldowns. Because refresh tokens can rotate, refreshed credentials must be persisted before restart when the source is a supported local Windows file. Persistence must use typed source metadata, full OAuth-state comparison, unknown-field and access-rule preservation, replacement with backup recovery, and an in-memory pending state after temporary failures. Sources without a safe writer must not be refreshed. When a pending credential expires before persistence succeeds, renewal must continue from the pending rotated token while the on-disk state still matches the pending original; a changed on-disk state supersedes the pending update. WSL credentials must be read by bounded `wsl.exe` calls per distribution so each distribution resolves its own `HOME`; UNC credential paths are prohibited because their existence and read operations cannot be cancelled reliably. Standard output may contain credentials and must never be logged. The status line bridge must forward a preserved command through `cmd.exe` so its Windows semantics are kept regardless of which shells are on `PATH`.
- Evidence: [`docs/CLAUDE_USAGE.md`](../docs/CLAUDE_USAGE.md), [`UsageBeacon/Services/ClaudeCredentialFileStore.cs`](../UsageBeacon/Services/ClaudeCredentialFileStore.cs), [`UsageBeacon/Services/ClaudeStatusLineIntegration.cs`](../UsageBeacon/Services/ClaudeStatusLineIntegration.cs), and [`UsageBeacon/ViewModels/UsageViewModel.cs`](../UsageBeacon/ViewModels/UsageViewModel.cs).

## D-007: Use runtime localization with English as the neutral language

- Date: 2026-07-18
- Status: Active
- Decision: Store user-facing text in .NET resource files, support English and Japanese runtime switching, follow a supported Windows UI language by default, and fall back to English for unsupported languages.
- Reason: A fixed Japanese interface and mixed-language production source limited accessibility and made additional translations expensive.
- Consequences: Production C# and XAML must not contain translated UI literals. Source comments and diagnostics remain English. Every translation must contain the same keys and preserve format placeholders. A new language requires one resource file and one language catalog entry.
- Evidence: [`docs/LOCALIZATION.md`](../docs/LOCALIZATION.md), [`UsageBeacon/Localization/LocalizationService.cs`](../UsageBeacon/Localization/LocalizationService.cs), and [`UsageBeacon/Resources/Strings.resx`](../UsageBeacon/Resources/Strings.resx).

## D-008: Keep the notification-area icon static

- Date: 2026-07-19
- Status: Active
- Decision: Use the packaged UsageBeacon icon in the Windows notification area instead of rendering Claude and Codex utilization as two dynamic bars.
- Reason: The dynamic bar icon was unreliable and duplicated usage information already available in the taskbar widget, popup, and tray tooltip.
- Consequences: The tray icon must continue to provide popup access, localized commands, usage tooltip text, and exit control, but it must not be regenerated when usage changes.
- Evidence: [`UsageBeacon/App.xaml.cs`](../UsageBeacon/App.xaml.cs) and [`docs/CHANGELOG.md`](../docs/CHANGELOG.md).

## D-009: Provide runtime light and dark themes via per-window brush overwrite

- Date: 2026-07-20
- Status: Active
- Decision: Resolve the theme preference (System, Light, Dark) in a static `ThemeService` that mirrors `LocalizationService`, and re-theme each window by overwriting its own resource brushes from code instead of swapping application-level resource dictionaries.
- Reason: The popup already composes its surface color with the transparency setting at runtime, which a static dictionary cannot express, and only the popup and login windows are themed. The System option reads `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` (missing or unreadable values fall back to light) and re-resolves on `SystemEvents.UserPreferenceChanged` for the General category, raising `ThemeChanged` only when the effective appearance flips.
- Consequences: The taskbar widget intentionally stays taskbar-blended dark and does not follow the app theme. Accent colors (`#0078D4`, Claude `#D07A42`, Codex `#7A8EE0`) and the semantic green/amber/red utilization colors are theme-invariant. `UsageBar` resolves `UsageTrackBrush` from the hosting window and must not declare a local default, because a nearer resource dictionary would shadow the theme-swapped brush. The popup ComboBox chrome and dropdown are re-templated with theme brushes because the default template paints a system-colored (light) chrome that made dark mode unreadable; the dropdown surface uses the opaque `MenuBg` brush since it floats over arbitrary desktop content. Tests that mutate the process-global `ThemeService` must share the `ThemeServiceState` xUnit collection and restore the System preference.
- Evidence: [`UsageBeacon/Services/ThemeService.cs`](../UsageBeacon/Services/ThemeService.cs), [`UsageBeacon/Views/UsagePopupWindow.xaml.cs`](../UsageBeacon/Views/UsagePopupWindow.xaml.cs), and [`UsageBeacon/Views/LoginWindow.xaml.cs`](../UsageBeacon/Views/LoginWindow.xaml.cs).

## D-010: Estimate dashboard costs from local session logs

- Date: 2026-07-20
- Amended: 2026-07-27
- Status: Active
- Decision: Compute the usage dashboard's token totals and USD estimates by parsing the local Claude Code transcript files (`~/.claude/projects/**/*.jsonl`) and Codex rollout files (`~/.codex/sessions/**/*.jsonl`), priced against an embedded per-model table with an optional user override file.
- Reason: The providers only expose utilization percentages; neither vendor offers a server-side history or cost API for subscription accounts. The session logs both CLIs already write are the only local source of per-request token counts.
- Consequences: Codex usage must be derived from deltas of consecutive cumulative `total_token_usage` values (summing `last_token_usage` over-counts, verified ~+3.7% on real data; a negative delta means a baseline reset). Malformed counters, wrong JSON types, fractional values, negative values, overflows, and cached counts greater than inclusive input counts invalidate only that line and must not advance the Codex baseline. Vendor token semantics must stay normalized at parse time: OpenAI `input_tokens` includes `cached_input_tokens` and `output_tokens` includes reasoning tokens, while Anthropic buckets are disjoint. Claude assistant records repeat within a file and are deduplicated by message id + request id; `<synthetic>` models are skipped. The parse cache (`%LOCALAPPDATA%\UsageBeacon\insights-cache.json`) retains entries of deleted files because Claude Code prunes transcripts after ~30 days, making the cache the primary history source; detailed retention and lifetime compaction follow D-015. It stores only numeric usage, timestamps, model names, identity hashes, and file paths — never message content — and the pipeline performs no network access. Pricing matches exactly, then by longest key prefix at a `-` boundary only (so `gpt-5` never claims `gpt-5.5`); after model resolution, the latest rate whose UTC effective time is at or before the usage timestamp applies. A legacy single-object override remains timeless, while an override array replaces the model's complete schedule. Unknown models are excluded from totals and surfaced in the UI rather than guessed. The per-model table uses `ItemsControl`, not `DataGrid`, because the default DataGrid chrome cannot follow D-009 theming.
- Evidence: [`UsageBeacon/Services/Insights/`](../UsageBeacon/Services/Insights/), [`UsageBeacon/ViewModels/DashboardViewModel.cs`](../UsageBeacon/ViewModels/DashboardViewModel.cs), [`UsageBeacon/Views/DashboardWindow.xaml.cs`](../UsageBeacon/Views/DashboardWindow.xaml.cs), and [`docs/DASHBOARD.md`](../docs/DASHBOARD.md).

## D-011: Bound the insights cache by dropping entries, not by compacting them

- Date: 2026-07-27
- Status: Superseded by D-015
- Decision: Drop cached `TokenUsageEntry` values older than 180 days at the end of every dashboard scan, keeping the per-file record itself. Reject the lossy alternative of compacting old entries into per-day, per-model totals.
- Reason: D-010 retains entries of deleted files indefinitely, which has no bounded steady state. A lossy rollup was designed first and rejected during review: it required a monotonic local-day watermark that forward clock skew (dead RTC, bad NTP sync, restored VM snapshot, mistyped date) could raise permanently, after which every later scan would silently discard legitimate in-window entries with no way to recover; a build downgrade that dropped the watermark would have reparsed still-present logs into raw entries that could not deduplicate against the synthetic rollup identities, double counting totals. It would also have bet irreversibly on `ModelPricingCatalog.TryGetCost` staying linear per token bucket, because once rows are rolled up the raw counts needed to reprice them are gone.
- Consequences: The cutoff is compared against UTC timestamps because 180 days dwarfs any time zone offset, so the cache needs no `TimeZoneInfo`. The window sits far outside the 30-day aggregation window, so pruning can never change a displayed figure. The `CachedFile` record is kept with its original length and write time even when all of its entries are dropped, because removing the key would make `GetEntries` reparse a file that may be hundreds of megabytes on every scan and discard the whole result; the surviving shells are bounded by the number of log files ever seen. Pruning is idempotent, and a modified file that is later reparsed simply re-ingests raw entries that the existing `IdHash` deduplication handles, so there is no double-count path. No schema version change and no new JSON fields, so cache files stay compatible in both directions. Restoring a longer-than-30-day view later means revisiting this decision, not reviving the rollup design.
- Evidence: [`UsageBeacon/Services/Insights/UsageLogCache.cs`](../UsageBeacon/Services/Insights/UsageLogCache.cs), [`UsageBeacon/ViewModels/DashboardViewModel.cs`](../UsageBeacon/ViewModels/DashboardViewModel.cs), and [`docs/DASHBOARD.md`](../docs/DASHBOARD.md).

## D-012: Log crashes locally and redacted, with no telemetry

- Date: 2026-07-27
- Amended: 2026-09-12
- Status: Active
- Decision: Write unhandled exceptions to a rotating, size-capped `crash.log` under `%LOCALAPPDATA%\UsageBeacon\logs`. Crash records only, always enabled, never transmitted, and with no settings surface.
- Reason: The error dialog deliberately shows only `ex.Message` because a full stack exposes local paths, which left no diagnosable record anywhere. Two of the four fault channels were also unwired: `AppDomain.UnhandledException` covers the single-instance and settings work that runs before `DispatcherUnhandledException` is attached, and `TaskScheduler.UnobservedTaskException` backstops fire-and-forget refreshes whose `RefreshCoreAsync` has no catch-all of its own. The bug report template already asked contributors for sanitized logs that did not exist.
- Consequences: Nothing leaves the machine, so the no-telemetry statement in the README still holds. Every record is redacted before it reaches disk: the user profile directory in both separator forms, the account name matched at word boundaries only (a substring replace would corrupt stack frames for ordinary short account names), and API-key, bearer, JWT, and `key=value` credential shapes. Redaction regexes carry timeouts. A timeout must fail closed by writing only a fixed omission reason, exception type, timestamp, and application version; the original rendered record, source tag, message, and stack must not be written. `Write` still swallows every writer failure because diagnostics must never mask the exception being reported. The writer appends rather than using the tmp-and-move idiom the other stores use, since a dying process is better served by a partial line than by a lost record; that difference is intentional. The constructor creates no directory, so a healthy install never grows a logs folder. `SetObserved` is not called on unobserved task exceptions, keeping the logging behavior-neutral. `%LOCALAPPDATA%\UsageBeacon` is now a documented second data location that uninstall instructions must cover.
- Evidence: [`UsageBeacon/Services/CrashLogWriter.cs`](../UsageBeacon/Services/CrashLogWriter.cs), [`UsageBeacon/App.xaml.cs`](../UsageBeacon/App.xaml.cs), and [`.github/ISSUE_TEMPLATE/bug_report.yml`](../.github/ISSUE_TEMPLATE/bug_report.yml).

The 2026-09-12 amendment for #18 covers recognized credential keys in quoted structured fields as well as unquoted assignments. Quoted values are consumed completely, including whitespace and escaped quotes. Unterminated strings, compound values, and escaped representations conservatively omit the remaining record rather than guessing where the value ends. Existing unquoted values retain punctuation-inclusive masking. Redaction remains best effort over arbitrary exception text, not a guarantee that a log is safe to publish; attachment guidance requires reviewing the complete record. No telemetry or additional logging mode is introduced.

## D-013: Build and publish releases from CI, gated on the tag

- Date: 2026-07-27
- Status: Active
- Decision: Run build and test on every push to `main` and every pull request, and publish releases from a tag-triggered workflow that verifies the tag against `<Version>`, produces the self-contained single-file executable, and attaches it with a SHA-256 checksum.
- Reason: v1.0.0 was built, tested, published, and uploaded by hand, so nothing tied a release asset to its tagged source. The README already told users to review release "checks" that had never been published, and the pull request template's three commands were enforced only by convention.
- Consequences: Workflows must run on `windows-latest` because both projects target `net8.0-windows`. The release job uses the preinstalled GitHub CLI with the automatic token rather than a third-party action, so no additional secret exists and the supply-chain surface stays minimal. The tag must equal the project version with a leading `v`, and the workflow fails before building on a mismatch; `ReleaseMetadataTests` enforces the matching invariant between `<Version>` and the newest `docs/CHANGELOG.md` heading locally. Since 2026-10-04 the CI Debug and Release builds pass `-warnaserror`, so a compiler warning fails CI (Issue #13); the release workflow does not rebuild with that flag because it only publishes commits CI has already built. The procedure lives in `docs/RELEASE.md`; changing the asset name would break the checksum instructions in the README.
- Evidence: [`.github/workflows/ci.yml`](../.github/workflows/ci.yml), [`.github/workflows/release.yml`](../.github/workflows/release.yml), [`docs/RELEASE.md`](../docs/RELEASE.md), and [`UsageBeacon.Tests/ReleaseMetadataTests.cs`](../UsageBeacon.Tests/ReleaseMetadataTests.cs).

## D-014: Roll back failed settings and expose the widget as a button

- Date: 2026-07-29
- Status: Active
- Decision: Treat settings persistence and startup registration as transactional UI operations, and expose the taskbar widget through standard WPF button semantics.
- Reason: Previously the view model accepted a changed value before a failed file or registry write and silently kept the misleading UI state. The widget was a mouse-only `Border`, so keyboard and UI Automation users could not invoke it.
- Consequences: A settings or startup change becomes visible only after the backing operation succeeds; failure restores the previous value and retains a localized inline error until a later successful operation. A malformed settings file is moved to a timestamped `.corrupt-*` backup before defaults can later be saved. The startup abstraction must verify the requested registry state after writing. The widget root must remain a real `Button` with Enter/Space activation, a visible keyboard focus ring, a localized Automation name, and the UIA Invoke pattern.
- Evidence: [`UsageBeacon/ViewModels/UsageViewModel.cs`](../UsageBeacon/ViewModels/UsageViewModel.cs), [`UsageBeacon/Services/AppSettingsStore.cs`](../UsageBeacon/Services/AppSettingsStore.cs), [`UsageBeacon/Services/StartupManager.cs`](../UsageBeacon/Services/StartupManager.cs), and [`UsageBeacon/Views/TaskbarWidget.xaml`](../UsageBeacon/Views/TaskbarWidget.xaml).

## D-015: Retain pricing-neutral usage for lifetime cost estimates

- Date: 2026-07-29
- Amended: 2026-07-30
- Status: Active
- Decision: Keep per-file `TokenUsageEntry` values for 180 days, then move older events into a path-independent archive that retains the exact timestamp, service, model, five token buckets, and `IdHash`. Recalculate the locally retained lifetime Claude and Codex USD estimates from this pricing-neutral history whenever the dashboard loads.
- Reason: D-011 deliberately bounded the cache when only 30-day views existed. A lifetime cost split cannot be reconstructed from token-only totals because service, model, price-effective timestamp, and cache-token categories all affect the result. Persisting calculated dollars would also freeze old results when the pricing catalog is corrected. Exact usage fields are therefore the smallest representation that preserves historical repricing, arbitrary effective-time boundaries, future-record exclusion, and service separation.
- Consequences: Archiving uses deterministic case-insensitive path order and retains each identity once. A later parser migration or modified file may reintroduce an old event, but its archived identity prevents double counting. Schema v2 reparses schema-v1 files once to recover token-only archive identities into exact events; totals whose source logs no longer exist remain explicitly unpriced, and the UI shows an explicit coverage note instead of inventing an allocation. Repeated archived model names are table-encoded and event fields use compact positional JSON rows. The archive still grows linearly with unique old usage events, so SQLite should be reconsidered if measured load/save latency becomes material. Cache writes occur only after a change and serialize directly to a temporary stream before replacement. The UI says "Recorded on this PC" and discloses that deleted-before-scan logs, prior cache loss, unreadable files, and unrecoverable pre-migration history can leave gaps.
- Evidence: [`UsageBeacon/Services/Insights/UsageLogCache.cs`](../UsageBeacon/Services/Insights/UsageLogCache.cs), [`UsageBeacon/Services/Insights/UsageAggregator.cs`](../UsageBeacon/Services/Insights/UsageAggregator.cs), [`UsageBeacon/Views/DashboardWindow.xaml`](../UsageBeacon/Views/DashboardWindow.xaml), and [`docs/DASHBOARD.md`](../docs/DASHBOARD.md).

## D-016: Bound complete Claude HTTP responses

- Date: 2026-09-12
- Status: Active
- Decision: Both Claude HTTP clients use `ResponseContentRead` so HttpClient enforces its existing timeout and 64 KiB buffer limit through the end of the response body. Defaults remain 10 seconds for usage and 30 seconds for OAuth refresh.
- Reason: `ResponseHeadersRead` applied those limits only to headers and allowed body reads to hold the shared refresh gate indefinitely (#17).
- Consequences: Caller cancellation remains cancellation, client deadlines become `DomainError.Timeout`, and oversized bodies become `DomainError.Network`. Normal HTTP errors keep their status and Retry-After mapping. Since error bodies are buffered too, an error body that stalls or exceeds the cap becomes a transport error before status classification. Endpoints, redirect rejection, and polling cooldown policy remain unchanged. No request or response body is logged.
- Evidence: [`UsageBeacon/Services/AnthropicUsageApiClient.cs`](../UsageBeacon/Services/AnthropicUsageApiClient.cs), [`UsageBeacon/Services/ClaudeOAuthClient.cs`](../UsageBeacon/Services/ClaudeOAuthClient.cs), [`UsageBeacon.Tests/ClaudeHttpResponseTests.cs`](../UsageBeacon.Tests/ClaudeHttpResponseTests.cs), and [`UsageBeacon.Tests/UsageViewModelTests.cs`](../UsageBeacon.Tests/UsageViewModelTests.cs).

## D-017: Offer an optional weekly taskbar widget layout

- Date: 2026-10-01
- Amended: 2026-10-02
- Status: Active
- Decision: Keep Claude and Codex as two horizontal groups, with each five-hour percentage to the left of its weekly percentage. Show the weekly values only when the user enables the persisted setting; keep all four numbers at the existing 14 DIP font size and omit visible period labels. Use packaged official Claude and OpenAI images for the service marks.
- Reason: The compact widget should expose weekly limits for users with taskbar space without reducing number legibility for other users.
- Consequences: The setting defaults off. A wider inline layout needs verified free space; otherwise the widget hides until space returns. It never retreats into the desktop. Unknown left-side button boundaries cannot establish free space. The widget window is sized to its measured content with 10 DIP of padding on each side, so its hover surface has balanced spacing without a large empty area. Right placement retains the separate 26 physical pixel clearance before the notification area; actual HWND bounds correct DPI rounding before the widget is shown. The tooltip and accessible name identify each period, and icon attribution remains in `docs/NOTICE.md`.
- Evidence: [`UsageBeacon/Views/TaskbarWidget.xaml`](../UsageBeacon/Views/TaskbarWidget.xaml), [`UsageBeacon/Views/TaskbarWidget.xaml.cs`](../UsageBeacon/Views/TaskbarWidget.xaml.cs), and [`UsageBeacon/Views/UsagePopupWindow.xaml`](../UsageBeacon/Views/UsagePopupWindow.xaml).

## D-018: Show only the Antigravity Gemini quota, through the agy usage report

- Amendment (2026-10-27): agy 1.4.7 added a separate "Gemini 4 Argon" group (bucket `gemini-argon-wtu-weekly`, weekly only) that also matches the Gemini checks. The parser now identifies it first (name contains "Argon" or a bucket id contains `argon`) and stores its weekly bucket in `ServiceUsage.WeeklyArgon`; the shared group still fills `FiveHour`/`Weekly`. The popup shows a separate "Weekly (Argon)" row, the widget's single Gemini weekly slot shows the higher of the two weekly utilizations, the widget tooltip lists both, and alerts track `UsageAlertPeriod.ArgonWeekly` separately (key `Agy.ArgonWeekly`) so the two windows never re-arm each other. A report with only an Argon group is accepted. Reason: the maintainer's agy default model is Gemini 4 Argon, so all usage landed in that group and UsageBeacon showed 0%. Unused windows report a reset time of now + window on every fetch, so a 0% row's countdown does not move.

- Date: 2026-10-03
- Status: Active
- Decision: Read Antigravity quota from `agy -p /usage --output-format json` and keep only the group whose bucket ids start with `gemini` (fallback: group name contains "Gemini"). Ignore the separate "Claude and GPT models" group. The feature is behind the persisted `showAgyUsage` setting, which defaults off. Verify `agy --version` >= 1.1.11 before running the report, and re-verify when the executable's write time changes.
- Reason: The maintainer uses Antigravity mainly for Gemini; third-party model usage there is small and was explicitly scoped out. agy 1.1.11 added the non-interactive `/usage` answer (no agent turn, no quota, no conversation). Older releases forward `/usage` to the model as a literal prompt, which a polling loop would turn into repeated paid requests. This was observed on 2026-10-03 when Git Bash rewrote `/usage` into a path and agy answered it as a prompt.
- Consequences: The report takes about 6 seconds, so it runs at most every two minutes unless the user forces a refresh, and Claude and Codex are published before it finishes. Missing or unsupported agy hides stale values; timeouts and other failures keep the last cached value with an error. The cache is `agy-gemini-usage-cache.json` (a plain `ServiceUsage`). The widget shows Gemini in the wide and compact layouts only; the vertical fallback stays at two rows to fit the taskbar height. The bundled `antigravity.png` is the unmodified logo from antigravity.google; the earlier Google "G" image was not used. Antigravity transcripts were initially left out of the dashboard; D-019 supersedes that part. Since 2026-10-06 every agy invocation sets `AGY_CLI_DISABLE_AUTO_UPDATE=true`: otherwise agy, at most every 15 minutes, spawns a detached `agy --bg-updater` that runs `agy --version` in a new console, which flashed a Windows Terminal window despite `CreateNoWindow`. agy 1.3.0 accepts only `true` (`1` was ignored, verified by process tracing and the agy log line "Auto-update disabled via environment variable").
- Evidence: [`UsageBeacon/Providers/AgyUsageProvider.cs`](../UsageBeacon/Providers/AgyUsageProvider.cs), [`UsageBeacon/ViewModels/UsageViewModel.cs`](../UsageBeacon/ViewModels/UsageViewModel.cs), [`UsageBeacon.Tests/AgyUsageProviderTests.cs`](../UsageBeacon.Tests/AgyUsageProviderTests.cs), and the `agy changelog` entry for 1.1.11.

## D-019: Estimate Antigravity CLI usage in the dashboard from transcripts

- Date: 2026-10-03
- Status: Active
- Decision: Scan only `transcript.jsonl` under `~/.gemini/antigravity-cli/brain/<conversation>/.system_generated/logs/` as `UsageService.Agy`. Take tokens from `PLANNER_RESPONSE` lines (`input_tokens` is uncached input; `cache_read_tokens` is the cached bucket). Infer the model from the `Model Selection` notice in `USER_INPUT` content only, apply the first notice's "from" model to earlier steps, and fall back to the current agy `settings.json` model. Identity is `agy:<conversation>:<step_index>`.
- Reason: The maintainer wants a rough estimate; the dashboard already presents API-price equivalents. Transcripts have no per-line model, and `transcript_full.jsonl` duplicates the steps. A notice quoted inside tool output (for example when an agent reads these logs) must not switch the model.
- Consequences: Attribution can be wrong when a conversation never logged a notice and the setting changed later. `AgyTranscriptReader.ParserRevision` starts at 2 because an unreleased build wrote revision 1 entries with display-name models into local caches. Antigravity UI elements stay hidden until its logs contribute usage. Adding exact `claude-opus-5-5` and `claude-sonnet-5-5` prices also lowered Claude Code estimates that the prefix rule had priced as Opus 5.
- Evidence: [`UsageBeacon/Services/Insights/AgyTranscriptReader.cs`](../UsageBeacon/Services/Insights/AgyTranscriptReader.cs), [`UsageBeacon/ViewModels/DashboardViewModel.cs`](../UsageBeacon/ViewModels/DashboardViewModel.cs), [`UsageBeacon.Tests/AgyTranscriptReaderTests.cs`](../UsageBeacon.Tests/AgyTranscriptReaderTests.cs), and [`docs/DASHBOARD.md`](../docs/DASHBOARD.md).

## D-020: Alert on usage thresholds through the tray balloon, once per limit window

- Date: 2026-10-04
- Status: Active
- Decision: Notify when a Claude, Codex, or shown Gemini five-hour or weekly limit first reaches 80%, and again at 95%, using the existing `NotifyIcon` balloon. `UsageAlertTracker` identifies a window by its reset time (drift up to 10 minutes is the same window), reports only the highest newly reached threshold per limit, ignores limits without a future reset time, and persists its state in `usage-alert-state.json` in the roaming data directory. The thresholds are fixed and the setting (`usageAlertsEnabled`) defaults on.
- Reason: The widget color change at 75%/90% was easy to miss (Issue #7). Windows shows balloons as toasts, so no notification package is needed. Persisting the state keeps a restart inside a window from repeating alerts.
- Consequences: Snapshots restored from caches at startup (`FetchedAt` is `MinValue`) are not evaluated. The tracker keeps recording while alerts are off, so enabling them later does not report thresholds crossed in the meantime. A toast shows about four body lines, so several simultaneous alerts omit the countdown. Configurable thresholds and reset notifications are not implemented.
- Evidence: [`UsageBeacon/Services/UsageAlertTracker.cs`](../UsageBeacon/Services/UsageAlertTracker.cs), [`UsageBeacon/App.xaml.cs`](../UsageBeacon/App.xaml.cs), and [`UsageBeacon.Tests/UsageAlertTrackerTests.cs`](../UsageBeacon.Tests/UsageAlertTrackerTests.cs).

## D-021: Price long prompts per request, and alias agy display names in the price table

- Date: 2026-12-23
- Status: Active
- Decision: A rate may carry an optional `longPrompt` object (`abovePromptTokens` plus all five rates) that replaces the base rates when one request's uncached input, cache reads, and cache writes add up to more than the threshold. Only `claude-haiku-5-5` uses it. agy display names without the generation number ("Gemini Neon") are separate price-table keys (`gemini-neon`) instead of being rewritten in `AgyTranscriptReader.NormalizeModel`.
- Reason: Haiku 5.5 costs five times more above 100,000 prompt tokens, so one flat rate would be badly wrong. Rewriting names in the reader would need a parser revision bump to repair cached entries, and that reparse would reattribute conversations without a model notice to whatever model agy is set to now.
- Consequences: `ModelPricingCatalog.TryGetCost` is no longer linear and must receive one request at a time, never sums; D-015's per-event archive makes this possible for old usage. The breakdown lists both agy spellings as separate rows, and both keys must be updated together. OpenAI and Gemini 3.1 Pro long-context tiers are still not applied. A new Claude release needs its own key immediately, because the prefix rule otherwise silently prices `claude-opus-5-6` as `claude-opus-5`.
- Evidence: [`UsageBeacon/Services/Insights/ModelPricingCatalog.cs`](../UsageBeacon/Services/Insights/ModelPricingCatalog.cs), [`UsageBeacon/Resources/model-pricing.json`](../UsageBeacon/Resources/model-pricing.json), [`UsageBeacon.Tests/ModelPricingCatalogTests.cs`](../UsageBeacon.Tests/ModelPricingCatalogTests.cs), and [`docs/DASHBOARD.md`](../docs/DASHBOARD.md).
