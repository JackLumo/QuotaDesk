# QuotaDesk file guide

<p align="center" dir="ltr"><a href="../zh-CN/FILES.md">简体中文</a> · <strong>English</strong> · <a href="../ar/FILES.md">العربية</a> · <a href="../ja/FILES.md">日本語</a> · <a href="../es/FILES.md">Español</a> · <a href="../pt-BR/FILES.md">Português (Brasil)</a></p>

[Home](./README.md) · [User guide](./GUIDE.md) · [Security](./SECURITY.md)

Start with [Desk.xaml](../../app/Desk.xaml) for layout, [RefreshSettings.cs](../../app/RefreshSettings.cs) for timing or [LiveUsage.cs](../../app/LiveUsage.cs) for local events. Screenshots use sample data.

## Repository root

| File | Purpose |
| --- | --- |
| [LICENSE](../../LICENSE) | MIT + Commons Clause 1.0 license and copyright notice. |
| [.gitignore](../../.gitignore) | Exclusions for local accounts, secrets, logs and build output. |

## Window and controls

| File | Purpose |
| --- | --- |
| [app/Desk.xaml](../../app/Desk.xaml) | Defines the WPF window, controls and styles. |
| [app/Desk.cs](../../app/Desk.cs) | Starts the app and coordinates account operations and queries. |
| [app/AppTray.cs](../../app/AppTray.cs) | Manages the tray icon, window, menus and exit. |
| [app/Uninstall.cs](../../app/Uninstall.cs) | Verifies the running EXE and prepares removal. |
| [app/Uninstall.ps1](../../app/Uninstall.ps1) | Embedded command to remove only the verified EXE after exit. |
| [app/Views.cs](../../app/Views.cs) | Builds rows and cards, handles sorting, filters, copying and details. |
| [app/Sky.cs](../../app/Sky.cs) | Loads visual assets and views and identifies the current window. |

## Usage and subscriptions

| File | Purpose |
| --- | --- |
| [app/Bridge.cs](../../app/Bridge.cs) | Verifies the Codex CLI and handles sign-in, identity and requests. |
| [app/Quota.cs](../../app/Quota.cs) | Parses limits and manages profiles and cached results. |
| [app/Diagnosis.cs](../../app/Diagnosis.cs) | Maps errors and service responses to status messages. |
| [app/Subscription.cs](../../app/Subscription.cs) | Fetches Plus dates and distinguishes period ends, renewals and billing. |
| [app/Resets.cs](../../app/Resets.cs) | Reads reset credit counts and expiration dates. |
| [app/LiveUsage.cs](../../app/LiveUsage.cs) | Watches local session changes and matches usage events. |
| [app/LivePanel.cs](../../app/LivePanel.cs) | Controls local sync and applies events to the display. |
| [app/TokenReader.cs](../../app/TokenReader.cs) | Reads and deduplicates usage events. |
| [app/TokenUsage.cs](../../app/TokenUsage.cs) | Groups usage and estimates API prices. |
| [app/TokenPanel.cs](../../app/TokenPanel.cs) | Selects accounts, dates and models. |
| [app/RefreshSettings.cs](../../app/RefreshSettings.cs) | Sets the refresh timer and restarts the interval after a switch. |

## Account switching and history

| File | Purpose |
| --- | --- |
| [app/Desktop.cs](../../app/Desktop.cs) | Checks process IDs, start times and signatures against launch records. |
| [app/Switch.cs](../../app/Switch.cs) | Validates the target and coordinates the switch and recovery. |
| [app/WindowsHost.cs](../../app/WindowsHost.cs) | Finds the installed Windows client, checks windows and manages launches. |
| [app/AutoClose.cs](../../app/AutoClose.cs) | Requests a normal exit and rechecks the main process before forced exit. Supports cancellation. |
| [app/SharedHistory.cs](../../app/SharedHistory.cs) | Checks history paths and handles explicit detachment of unused legacy junctions. |
| [app/SessionIndex.cs](../../app/SessionIndex.cs) | Opens the shared index read-only and validates session paths and headers. |
| [app/TaskHistory.cs](../../app/TaskHistory.cs) | Lists recent tasks and checks for missing files and previews. |
| [app/TaskPanel.cs](../../app/TaskPanel.cs) | Lists local tasks on request and produces a diagnostic summary without account or task details. |
| [app/LocalLibrary.cs](../../app/LocalLibrary.cs) | Reads local project membership and cached text. |
| [app/LibraryPanel.cs](../../app/LibraryPanel.cs) | Searches local tasks and displays cached text. |
| [app/CompressedHistory.cs](../../app/CompressedHistory.cs) | Reads compressed sessions in memory. |
| [app/ProjectHistory.cs](../../app/ProjectHistory.cs) | Reads project IDs, paths and chat membership. |
| [app/ProjectSettings.cs](../../app/ProjectSettings.cs) | Reads project settings from SQLite or legacy JSON. |
| [app/Sidebar.cs](../../app/Sidebar.cs) | Checks history and protects referenced junctions. |

## Build and visual assets

| File | Purpose |
| --- | --- |
| [app/build.ps1](../../app/build.ps1) | Compiles the app and embeds icons, images and layout files. |
| [app/dependencies.ps1](../../app/dependencies.ps1) | Verifies and embeds pinned dependencies. |
| [app/THIRD-PARTY-NOTICES.txt](../../app/THIRD-PARTY-NOTICES.txt) | Third-party licenses and notices. |
| [app/MakeIcon.cs](../../app/MakeIcon.cs) | Produces a multi-size Windows icon from the source PNG. |
| [app/QuotaDesk.png](../../app/QuotaDesk.png) | Source artwork for the application icon. |
| [app/Icons.svg](../../app/Icons.svg) | Vector icons for actions and status indicators. |
| [app/Lake.png](../../app/Lake.png) | Lake background. |
| [app/Balloon.png](../../app/Balloon.png) | Balloon illustration. |

## Tests

| File | Purpose |
| --- | --- |
| [qa/check.ps1](../../qa/check.ps1) | Builds and runs the test program. |
| [qa/test.cs](../../qa/test.cs) | Test entry point covering usage, caches, dates and diagnostics. |
| [qa/tokentests.cs](../../qa/tokentests.cs) | Checks totals, account attribution, compression and pricing. |
| [qa/uitests.cs](../../qa/uitests.cs) | Tests dialogs, controls, window markers and refresh behavior. |
| [qa/switchtests.cs](../../qa/switchtests.cs) | Tests local switching, cancellation and recovery. |
| [qa/offlinetests.cs](../../qa/offlinetests.cs) | Tests timeouts, retries and switching during a stalled refresh. |
| [qa/removaltests.cs](../../qa/removaltests.cs) | Checks offline removal, identity mismatches and preserved data. |
| [qa/traytests.cs](../../qa/traytests.cs) | Tests tray behavior and self-removal of a disposable EXE. |
| [qa/closetests.cs](../../qa/closetests.cs) | Uses temporary processes to check close behavior and safeguards. |
| [qa/historytests.cs](../../qa/historytests.cs) | Tests history junctions and invalid paths in temporary folders. |
| [qa/sidebartests.cs](../../qa/sidebartests.cs) | Compares shared index contents, project membership and manual pins. |
| [qa/projecttests.cs](../../qa/projecttests.cs) | Tests shared folders, repeated switches, protected settings and the native project list. |

## Documentation and screenshots

| File | Purpose |
| --- | --- |
| [docs/overview.png](../overview.png) | Account list with sample data. |
| [docs/cards.png](../cards.png) | Card view with sample data. |
| [docs/detail.png](../detail.png) | Account details dialog. |
| [docs/token-usage.png](../token-usage.png) | Token totals with simulated accounts. |

## Documentation by language

| File | Purpose |
| --- | --- |
| [README.md](../../README.md) | Chinese overview, download, setup and build instructions. |
| [SECURITY.md](../../SECURITY.md) | Chinese security and privacy policy. |
| [docs/ar/FILES.md](../ar/FILES.md) | File guide · العربية |
| [docs/ar/GUIDE.md](../ar/GUIDE.md) | User guide · العربية |
| [docs/ar/README.md](../ar/README.md) | Overview · العربية |
| [docs/ar/SECURITY.md](../ar/SECURITY.md) | Security and privacy · العربية |
| [docs/en/FILES.md](./FILES.md) | English guide to the repository. |
| [docs/en/GUIDE.md](./GUIDE.md) | English guide with Chinese control labels. |
| [docs/en/README.md](./README.md) | English overview, download and build instructions. |
| [docs/en/SECURITY.md](./SECURITY.md) | English security and privacy policy. |
| [docs/es/FILES.md](../es/FILES.md) | File guide · Español |
| [docs/es/GUIDE.md](../es/GUIDE.md) | User guide · Español |
| [docs/es/README.md](../es/README.md) | Overview · Español |
| [docs/es/SECURITY.md](../es/SECURITY.md) | Security and privacy · Español |
| [docs/ja/FILES.md](../ja/FILES.md) | File guide · 日本語 |
| [docs/ja/GUIDE.md](../ja/GUIDE.md) | User guide · 日本語 |
| [docs/ja/README.md](../ja/README.md) | Overview · 日本語 |
| [docs/ja/SECURITY.md](../ja/SECURITY.md) | Security and privacy · 日本語 |
| [docs/pt-BR/FILES.md](../pt-BR/FILES.md) | File guide · Português (Brasil) |
| [docs/pt-BR/GUIDE.md](../pt-BR/GUIDE.md) | User guide · Português (Brasil) |
| [docs/pt-BR/README.md](../pt-BR/README.md) | Overview · Português (Brasil) |
| [docs/pt-BR/SECURITY.md](../pt-BR/SECURITY.md) | Security and privacy · Português (Brasil) |
| [docs/zh-CN/FILES.md](../zh-CN/FILES.md) | Chinese guide to the repository. |
| [docs/zh-CN/GUIDE.md](../zh-CN/GUIDE.md) | Chinese user guide and troubleshooting. |
