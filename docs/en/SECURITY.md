# Security and privacy

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <strong>English</strong> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <a href="../es/SECURITY.md">Español</a> · <a href="../pt-BR/SECURITY.md">Português (Brasil)</a></p>

[User guide](./GUIDE.md)

Version 1.9.5 checks recent task IDs against local files and the shared index. It corrects verified paths and fills missing previews without rewriting conversations, account ownership or project assignments. Local quota sync can replay up to 90 seconds of events.

Project checks are on by default. The setting is stored in `%LOCALAPPDATA%\QuotaDesk\keep-projects.txt`. With Codex stopped, QuotaDesk adds missing local project entries, order, ID mappings and chat assignments to the target profile. Before a write, it saves the previous values of changed fields in `quotadesk-projects.bak` in that profile, protected by Windows for the current user. Use only where sharing project names, paths and chat titles is permitted. Permissions stay unchanged. Cloud and remote projects stay separate.

Automatic pinning is on by default. `%LOCALAPPDATA%\QuotaDesk\sidebar-pin.txt` stores the setting and, for a managed pin, its task ID, time and position. The shared local sidebar may show the title. This feature leaves messages, ownership and account filters intact. Use it only where sharing history is allowed. Any pin left after uninstalling can be removed in Codex.

## Account data and requests

- Sign in on the official site. QuotaDesk uses the official Codex CLI and the Windows credential store. Never share passwords, one-time codes, two-factor secrets or recovery codes with the app or maintainers.
- Usage checks go through the CLI. For Plus dates, QuotaDesk requests an access token from the CLI and uses it in memory for read-only HTTPS requests to `chatgpt.com`. The web endpoint can change. See [Subscription.cs](../../app/Subscription.cs).
- Display data, including email addresses, account identifiers and recent results, is encrypted for the current Windows user. Other programs running as the same user may be able to read it.
- Hiding an email affects the display only. Copying puts the complete address on the clipboard. Clipboard history and sync may retain it.

## Refresh behavior

After a successful addition or switch, the target account is checked once. Scheduled refresh is off by default. When enabled, it checks every account at the chosen interval. QuotaDesk stores the interval in `refresh-minutes.txt` under the current user's QuotaDesk directory. Disabling it prevents future scheduled checks.

## Local sync

Local sync is enabled by default. The app remembers when you turn it off. Monitoring requires a uniquely identifiable desktop window.

Windows file notifications indicate changes in the default Codex session directory. QuotaDesk reads at most 128 KiB from the end of a changed rollout file. Those bytes can contain chat text. The app filters for usage events in memory and parses only matching `token_count` records. It does not save, log or transmit chat text through this feature. Local sync updates the display in memory without modifying the session or the saved online result.

Local events lack a reliable account ID. The app checks window ownership, plan and reset times, accounting for provisional resets as described above. A match cannot authenticate an account. Refresh manually when the event is missing or ambiguous.

## Switching and shared history

Switching closes and relaunches Codex. Save work and wait for tasks to complete. Verify the email and workspace inside the relaunched client.

Profiles may share the local index and access original sessions through directory junctions. Deleting, archiving or continuing a chat can affect the original data. Continuing a conversation may transmit prior context under the newly selected account. Avoid sharing history across confidentiality boundaries.

**Never upload or recursively delete** `%LOCALAPPDATA%\QuotaDesk` or `%USERPROFILE%\.codex`. Junctions can point to real conversations. Use the row menu **断开本机历史目录联接** to detach them.

## Report a security issue

If private vulnerability reporting is available, use the repository's private reporting form. Otherwise, request a private contact method in an issue without disclosing sensitive details.

Only share redacted steps and necessary version information. Omit account directories, credential store contents, session files, full logs and screenshots with personal data.
