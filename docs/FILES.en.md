# QuotaDesk file guide

<p align="center" dir="ltr"><a href="./FILES.md">简体中文</a> · <strong>English</strong> · <a href="./FILES.ar.md">العربية</a> · <a href="./FILES.ja.md">日本語</a> · <a href="./FILES.es.md">Español</a> · <a href="./FILES.pt-BR.md">Português (Brasil)</a></p>

[Home](../README.en.md) · [User guide](../User-Guide-1.9.1.en.md) · [Security](../SECURITY.en.md)

Start with [Desk.xaml](../app/Desk.xaml) for layout, [RefreshSettings.cs](../app/RefreshSettings.cs) for timing or [LiveUsage.cs](../app/LiveUsage.cs) for local events. Screenshots use sample data.

## Repository root

| File | Purpose |
| --- | --- |
| [README.md](../README.md) | Chinese overview, download, setup and build instructions. |
| [使用说明-1.9.1.md](../使用说明-1.9.1.md) | Chinese user guide and troubleshooting. |
| [SECURITY.md](../SECURITY.md) | Chinese security and privacy policy. |
| [LICENSE](../LICENSE) | MIT license and copyright notice. |
| [.gitignore](../.gitignore) | Exclusions for local accounts, secrets, logs and build output. |
| [README.en.md](../README.en.md) | English overview, download and build instructions. |
| [User-Guide-1.9.1.en.md](../User-Guide-1.9.1.en.md) | English guide with Chinese control labels. |
| [SECURITY.en.md](../SECURITY.en.md) | English security and privacy policy. |
| [README.ar.md](../README.ar.md) | Overview · العربية |
| [README.ja.md](../README.ja.md) | Overview · 日本語 |
| [README.es.md](../README.es.md) | Overview · Español |
| [README.pt-BR.md](../README.pt-BR.md) | Overview · Português (Brasil) |
| [User-Guide-1.9.1.ar.md](../User-Guide-1.9.1.ar.md) | User guide · العربية |
| [User-Guide-1.9.1.ja.md](../User-Guide-1.9.1.ja.md) | User guide · 日本語 |
| [User-Guide-1.9.1.es.md](../User-Guide-1.9.1.es.md) | User guide · Español |
| [User-Guide-1.9.1.pt-BR.md](../User-Guide-1.9.1.pt-BR.md) | User guide · Português (Brasil) |
| [SECURITY.ar.md](../SECURITY.ar.md) | Security and privacy · العربية |
| [SECURITY.ja.md](../SECURITY.ja.md) | Security and privacy · 日本語 |
| [SECURITY.es.md](../SECURITY.es.md) | Security and privacy · Español |
| [SECURITY.pt-BR.md](../SECURITY.pt-BR.md) | Security and privacy · Português (Brasil) |

## Window and controls

| File | Purpose |
| --- | --- |
| [app/Desk.xaml](../app/Desk.xaml) | Defines the WPF window, controls and styles. |
| [app/Desk.cs](../app/Desk.cs) | Starts the app and coordinates account operations and queries. |
| [app/Views.cs](../app/Views.cs) | Builds rows and cards, handles sorting, filters, copying and details. |
| [app/Sky.cs](../app/Sky.cs) | Loads visual assets and views and identifies the current window. |

## Usage and subscriptions

| File | Purpose |
| --- | --- |
| [app/Bridge.cs](../app/Bridge.cs) | Verifies the Codex CLI and handles sign-in, identity and requests. |
| [app/Quota.cs](../app/Quota.cs) | Parses limits and manages profiles and cached results. |
| [app/Diagnosis.cs](../app/Diagnosis.cs) | Maps errors and service responses to status messages. |
| [app/Subscription.cs](../app/Subscription.cs) | Fetches Plus dates and distinguishes period ends, renewals and billing. |
| [app/Resets.cs](../app/Resets.cs) | Reads reset credit counts and expiration dates. |
| [app/LiveUsage.cs](../app/LiveUsage.cs) | Watches local session changes and matches usage events. |
| [app/LivePanel.cs](../app/LivePanel.cs) | Controls local sync and applies events to the display. |
| [app/RefreshSettings.cs](../app/RefreshSettings.cs) | Stores the interval and schedules timed and post-switch refreshes. |

## Account switching and history

| File | Purpose |
| --- | --- |
| [app/Desktop.cs](../app/Desktop.cs) | Checks process IDs, start times and signatures against launch records. |
| [app/Switch.cs](../app/Switch.cs) | Validates the target and coordinates the switch and recovery. |
| [app/WindowsHost.cs](../app/WindowsHost.cs) | Finds the installed Windows client, checks windows and manages launches. |
| [app/AutoClose.cs](../app/AutoClose.cs) | Checks process identity again before forcing a timed-out client to exit. |
| [app/SharedHistory.cs](../app/SharedHistory.cs) | Checks history paths and creates or detaches junctions. |

## Build and visual assets

| File | Purpose |
| --- | --- |
| [app/build.ps1](../app/build.ps1) | Compiles the app and embeds icons, images and layout files. |
| [app/MakeIcon.cs](../app/MakeIcon.cs) | Produces a multi-size Windows icon from the source PNG. |
| [app/QuotaDesk.png](../app/QuotaDesk.png) | Source artwork for the application icon. |
| [app/Icons.svg](../app/Icons.svg) | Vector icons for actions and status indicators. |
| [app/Lake.png](../app/Lake.png) | Lake background. |
| [app/Balloon.png](../app/Balloon.png) | Balloon illustration. |

## Tests

| File | Purpose |
| --- | --- |
| [qa/check.ps1](../qa/check.ps1) | Builds and runs the test program. |
| [qa/test.cs](../qa/test.cs) | Test entry point covering usage, caches, dates and diagnostics. |
| [qa/uitests.cs](../qa/uitests.cs) | Tests dialogs, controls, window markers and refresh behavior. |
| [qa/switchtests.cs](../qa/switchtests.cs) | Simulates identity checks, cancellation and recovery. |
| [qa/closetests.cs](../qa/closetests.cs) | Uses temporary processes to check close behavior and safeguards. |
| [qa/historytests.cs](../qa/historytests.cs) | Tests history junctions and invalid paths in temporary folders. |

## Documentation and screenshots

| File | Purpose |
| --- | --- |
| [docs/overview.png](../docs/overview.png) | Account list with sample data. |
| [docs/cards.png](../docs/cards.png) | Card view with sample data. |
| [docs/detail.png](../docs/detail.png) | Account details dialog. |
| [docs/FILES.md](../docs/FILES.md) | Chinese guide to the repository. |
| [docs/FILES.en.md](../docs/FILES.en.md) | English guide to the repository. |
| [docs/FILES.ar.md](../docs/FILES.ar.md) | File guide · العربية |
| [docs/FILES.ja.md](../docs/FILES.ja.md) | File guide · 日本語 |
| [docs/FILES.es.md](../docs/FILES.es.md) | File guide · Español |
| [docs/FILES.pt-BR.md](../docs/FILES.pt-BR.md) | File guide · Português (Brasil) |
