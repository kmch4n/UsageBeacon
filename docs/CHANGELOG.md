# Changelog

All notable user-visible changes to UsageBeacon will be documented in this file.

## Unreleased

### Added

- Dashboard prices for Claude Opus 5.6, Sonnet 5.6, Haiku 5.5, Fable and Mythos 5.1/5.2, GPT-6.1 Sol/Terra, GPT-6.2 Sol/Astra, GPT-6.3 Astra, and Gemini 4 Carbon, Argon, Neon, Hydrogen, and Helium. Haiku 5.5 requests with prompts over 100,000 tokens use its higher long-prompt prices.
- Price override files can define long-prompt prices with an optional `longPrompt` object.

### Fixed

- Corrected dashboard prices, which also changes estimates for past usage: Claude Sonnet 5 stays at $2/$10 because the September 2026 increase was cancelled, Claude Sonnet 5.5 cache hits cost $0.10, and GPT-5.6 Sol costs $5/$30 outside its promotion from August 21 to November 30, 2026.

## 1.6.2 - 2026-10-27

### Fixed

- Antigravity usage now includes the separate Gemini 4 Argon weekly quota that agy 1.4 reports. The popup adds a "Weekly (Argon)" row, the widget's Gemini weekly value shows whichever of the shared Gemini and Argon weekly limits is fuller, the widget tooltip lists both, and usage alerts cover Argon. Previously only the shared Flash/Pro limits were read, so Gemini showed 0% while Argon was in use.

## 1.6.1 - 2026-10-16

### Fixed

- With Antigravity usage shown, a console window no longer flashes about every 15 minutes. UsageBeacon now starts agy with its auto-update check disabled; agy still updates itself when you use it directly.

## 1.6.0 - 2026-10-04

### Added

- Usage alerts: a notification appears the first time a five-hour or weekly limit reaches 80% and again at 95% in each limit window, for Claude, Codex, and (when shown) Gemini. They are on by default and can be turned off in the popup. Alerts are not repeated after a restart inside the same window.
- The taskbar widget tooltip lists each service's five-hour and weekly percentages with the time left until each resets, whether or not the weekly widget layout is enabled.
- The tray menu can hide the widget for one hour or until restart, for screen sharing. Usage keeps updating while it is hidden.

### Changed

- Popup accessibility: settings pickers and checkboxes are announced with their row labels, the refresh and close glyph buttons and the value buttons have spoken names, keyboard focus shows a themed ring, Tab cycles within the popup, and Escape closes it.
- CI builds now treat compiler warnings as errors.

## 1.5.0 - 2026-10-03

### Added

- The usage dashboard includes Antigravity CLI usage from `~/.gemini/antigravity-cli/brain` transcripts in its cost cards, daily chart, selected-day details, and model table. The model is inferred from Antigravity's model-selection notices, so the split is an estimate.
- Added prices for `gpt-6-luna`, `gemini-3.1-pro`, Gemini 3.6/3.7/3.8 Flash (with the 2027-01-01 increase), `claude-opus-5-5`, and `claude-sonnet-5-5`.

### Fixed

- Claude Opus 5.5 usage was priced at the Claude Opus 5 rate through the prefix fallback; it now uses its own lower rate.
- Aligned `gpt-5.6-sol`, `gpt-5.6-terra`, and `gpt-5.6-luna` with OpenAI's published rates ($4/$20, $2/$12, and $0.20/$1.20 per million input/output tokens). Retained usage is repriced, so Codex estimates are lower than before.

## 1.4.0 - 2026-10-03

### Added

- An optional setting shows the Antigravity (agy) Gemini model quota, with five-hour and weekly limits, in the popup, the taskbar widget, and the notification-area tooltip. It reads `agy -p /usage --output-format json`, which needs agy 1.1.11 or later and does not send a prompt; older agy releases are refused before the report runs. The separate quota for Claude and GPT models inside Antigravity is not shown.

### Changed

- Replaced the usage popup's placeholder service symbols with the bundled official Claude and OpenAI images, and added them to the dashboard cost breakdowns, chart legend, and model table.

### Fixed

- Restyled the dashboard's minimize, maximize, and close buttons as standard Windows caption buttons, including a red close hover and a restore glyph while maximized, and kept them on screen when the dashboard is maximized.
- Keep the widget inside the taskbar: hide it when no safe slot exists, restore it when space returns, and correct DPI rounding from its actual window bounds.
- Size the widget window to its measured content with small, balanced padding on both sides.

### Documentation

- Recaptured the README widget, popup, and dashboard screenshots from the running app with real usage.

## 1.3.0 - 2026-10-01

### Added

- An optional taskbar widget setting shows each service's five-hour and weekly utilization side by side at the same text size.

### Changed

- Replaced the widget's placeholder symbols with bundled official Claude and OpenAI images.
- Replaced the application and notification-area icon with a transparent multi-size beacon mark, and displayed it in the dashboard taskbar entry and custom title bar.

### Fixed

- The taskbar widget checks the live notification-area bounds before reasserting topmost, keeps a 26 px clearance, and moves outside the taskbar when no safe inline slot can be verified.
- Left-side widget placement retreats outside the taskbar when button boundaries cannot be verified.
- The popup now selects the saved language on first display instead of leaving its language field blank.
- Unexpected startup and Claude integration dialogs and popup error messages no longer display raw exception details that may contain local paths or credentials.
- Claude transcript scans include files still held open by a writing process.
- A failed Codex app-server initialization discards the process and allows the next connection attempt to start cleanly.
- Claude usage follows account changes and sign-out instead of reusing a cached credential; an unpersisted rotated token remains usable when its source is temporarily unreadable.
- Canceling a usage refresh no longer publishes a network error.
- Startup settings detect registrations pointing to an old executable, and legacy registrations repair a stale entry during migration.
- The dashboard rebuilds from available logs when a syntactically valid insights cache has the wrong JSON root or schema-version type.
- Retained recent and lifetime usage remains visible when both source log directories are missing.
- Incomplete pricing overrides no longer replace built-in rates with implicit zero prices; explicitly specified zero rates remain valid.
- Settings pickers return to their accepted value after a failed save and can retry the same choice once saving succeeds.

## 1.2.0 - 2026-09-25

### Added

- Aligned daily charts for estimated cost by service and input/output token volume, with 7-day and 30-day views, rounded axes, peak-day shortcuts, and a selectable daily numeric grid.
- USD, JPY, and EUR dashboard display options. JPY and EUR use fixed approximate rates while stored estimates remain in USD.
- Published Standard short-context API rates for GPT-6 Astra and GPT-6 Sol, so their locally recorded usage contributes to cost estimates.

### Changed

- The dashboard now uses a theme-aware integrated title bar and keeps the lifetime, today, 7-day, and 30-day cards above the daily analysis.
- Cost coverage is stated explicitly where model prices or older source logs are unavailable; ambiguous `+` suffixes were removed.
- Dashboard screenshots now use illustrative usage data and show both the chart overview and daily figures.

### Fixed

- Claude usage and OAuth responses now apply the configured timeout and 64 KiB size limit to the complete response body, preventing a stalled body from indefinitely blocking usage refreshes.
- Crash logs now mask complete quoted credential values, including whitespace and escaped quotes. Compound or escaped credential representations omit the remaining record conservatively. Log-sharing guidance now explains that redaction is best effort.

## 1.1.0 - 2026-07-31

### Added

- Usage dashboard window showing estimated USD costs for today, the last 7 days, and the last 30 days, with a daily chart and per-model breakdown computed from local Claude Code and Codex session logs.
- "Recorded on this PC" lifetime cost card on the dashboard, split into Claude and Codex. It covers all usage UsageBeacon has retained locally and reports the earliest retained record as a lower bound, not an account-level total.
- Local crash log at `%LOCALAPPDATA%\UsageBeacon\logs\crash.log` for unhandled exceptions. It is size-capped, redacted for local paths, account name, and credential-shaped values, and is never transmitted.
- Releases are now built by GitHub Actions from the tagged source and published with a SHA-256 checksum.

### Changed

- The usage dashboard's parse cache now keeps 180 days of detailed history and archives older usage in a compact, pricing-neutral form instead of discarding it, so the cache stays bounded while lifetime estimates survive log pruning and are recalculated after a price-table update.
- Cached parse results are refreshed automatically when the log parser itself changes, so a parser fix applies to logs that were already scanned.
- Model prices may now use effective-dated schedules, so historical usage keeps the rate that applied when it occurred.
- The taskbar widget now supports keyboard activation, a visible focus indicator, and UI Automation Invoke.

### Fixed

- The usage dashboard no longer fails to load when a session log directory cannot be read. Unreadable directories are skipped instead of ending the whole scan.
- Claude Opus 5 session usage is now included in dashboard cost estimates.
- GPT-5.2 Codex usage is now priced instead of being excluded from cost totals.
- Usage from an in-progress Codex session is now counted. Rollout files still held open by the CLI are read instead of skipped.
- Codex usage recorded before a session declares its model is now attributed to the first model observed in that session instead of being reported as unknown.
- The Claude Sonnet 5 introductory price now changes automatically to its standard rate on 2026-09-01 UTC.
- Malformed token counters and wrong-typed JSONL fields are skipped without aborting a scan or corrupting Codex cumulative baselines.
- WSL credential discovery no longer blocks indefinitely on process output or UNC file access, and resolves each distribution's own home directory.
- Crash redaction timeouts now omit the original crash details instead of risking an unredacted log record.
- OAuth credential replacement preserves the destination DACL without relying on unstable SDDL string formatting.
- Failed settings and start-at-sign-in changes now roll back in the UI and show a localized error; malformed settings files are preserved for recovery.

## 1.0.0 - 2026-07-20

First release under the UsageBeacon name. Version numbering restarts at 1.0.0 because this fork diverged from upstream before its v0.3.0 and v0.4.0 releases and does not contain them.

### Added

- Automatic migration of the legacy Token Checker settings directory and startup registration.
- English project documentation for contributing, security reporting, and attribution.
- Optional Claude Code status line integration for native five-hour and weekly usage data.
- Automated tests for Claude OAuth refresh, usage responses, rate-limit cooldowns, credential expiry, and status line preservation.
- Runtime-selectable English and Japanese interfaces with system-language detection and English fallback.
- Runtime-selectable light and dark theme with a system-default option that follows the Windows app theme.

### Changed

- Renamed the application, solution, projects, executable, and namespaces to UsageBeacon.
- Reframed the repository as an independent, unofficial community fork with explicit upstream credit.
- Reduced automatic Claude OAuth usage polling to a minimum interval of 30 minutes.
- Preserved server-provided rate-limit cooldowns during manual refresh.
- Recorded Claude cache freshness and data source only after successful retrieval.
- Moved user-facing text into extensible .NET localization resources and standardized production source comments in English.
- Replaced language-dependent taskbar clock detection with geometry-based detection.
- Persisted rotated OAuth credentials safely so authentication survives application and Windows restarts.
- Prevented refresh attempts for credential sources that cannot safely store rotated tokens.

### Fixed

- Renewed an unpersisted rotated credential from its own refresh token instead of reusing the stale on-disk token.
- Kept the background polling loop alive when a UI subscriber fails.
- Fetched Claude usage immediately after a restart when a cooldown is active but no cached usage exists.
- Forwarded a preserved status line command through cmd.exe so its quoting and syntax survive on machines with other shells installed.
- Reduced idle CPU usage by caching taskbar UI Automation measurements and rescanning only on geometry changes.
- Showed "no recent usage" instead of "Reset soon" when Codex reports no reset time.
- Restyled the settings drop-downs so their box and list follow the selected theme instead of staying white.

### Removed

- Removed the dynamic system-tray usage bars and retained a stable application icon for tray navigation.

## Upstream history

Changes made before the UsageBeacon rename belong to the history of [satonico/Token-Checker-win](https://github.com/satonico/Token-Checker-win) and this repository's Git history.
