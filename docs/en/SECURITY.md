# Security and privacy

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <strong>English</strong> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <a href="../es/SECURITY.md">Español</a> · <a href="../pt-BR/SECURITY.md">Português (Brasil)</a></p>

[User guide](./GUIDE.md)

Save your work and wait for tasks to finish before switching. QuotaDesk 1.10.0 reuses the local sessions and checks the task index in read-only mode. It leaves chat files, previews, paths, project membership and pins intact.

Usage statistics stream local plain and Zstandard-compressed sessions on demand. No billing request is sent. The Windows DPAPI-protected cache stores up to 160 reset windows per account to estimate usage. The read-only viewer can show user messages and assistant replies from other accounts on this Windows profile. Treat this text as private.

Project checks are on by default. The setting is stored in `%LOCALAPPDATA%\QuotaDesk\keep-projects.txt`. With Codex stopped, QuotaDesk adds missing local project entries, order, ID mappings and chat assignments to the target profile. Before a write, it saves the previous values of changed fields in `quotadesk-projects.bak` in that profile, protected by Windows for the current user. Use only where sharing project names, paths and chat titles is permitted. Permissions stay unchanged. Cloud and remote projects stay separate.

Only use profiles allowed to share history. Switching leaves existing session junctions in place. **断开本机历史目录联接** protects paths that tasks still reference. When removing an account, the app marks the profile as removed in place if a junction is still needed. Keep that directory so existing tasks can open.

## Account data and requests

- Sign in on the official site. QuotaDesk uses the official Codex CLI and the Windows credential store. Never share passwords, one-time codes, two-factor secrets or recovery codes with the app or maintainers.
- Usage checks go through the CLI. For Plus dates, QuotaDesk requests an access token from the CLI and uses it in memory for read-only HTTPS requests to `chatgpt.com`. The web endpoint can change. See [Subscription.cs](../../app/Subscription.cs).
- Display data, including email addresses, account identifiers and recent results, is encrypted for the current Windows user. Other programs running as the same user may be able to read it.
- Hiding an email affects the display only. Copying puts the complete address on the clipboard. Clipboard history and sync may retain it.

## Refresh behavior

After a successful addition or switch, the target account is checked once. Scheduled refresh is off by default. When enabled, it checks every account at the chosen interval. QuotaDesk stores the interval in `refresh-minutes.txt` under the current user's QuotaDesk directory. Disabling it prevents future scheduled checks.

## Local sync

Local sync is enabled by default. The app remembers when you turn it off. Monitoring requires a uniquely identifiable desktop window.

Local events lack a reliable account ID. QuotaDesk checks the window, plan and reset times and skips ambiguous matches. It reads up to 1 MiB from the end of each changed file per pass. This may include chat text. Local sync filters usage events in memory and does not cache, log or send chat text. It saves changed balances and the local timestamp in the Windows user’s encrypted cache, keeping the last online check time.

A match does not authenticate an account. If there is no recent event or the match is ambiguous, refresh that row manually.

## Switching and shared history

Switching closes and relaunches Codex. Save work and wait for tasks to complete. Verify the email and workspace inside the relaunched client.

Profiles may share the local index and access original sessions through directory junctions. Deleting, archiving or continuing a chat can affect the original data. Continuing a conversation may transmit prior context under the newly selected account. Avoid sharing history across confidentiality boundaries.

**Never upload or recursively delete** `%LOCALAPPDATA%\QuotaDesk` or `%USERPROFILE%\.codex`. Junctions can point to real conversations. Use the row menu **断开本机历史目录联接** to detach them.

## Report a security issue

If private vulnerability reporting is available, use the repository's private reporting form. Otherwise, request a private contact method in an issue without disclosing sensitive details.

Only share redacted steps and necessary version information. Omit account directories, credential store contents, session files, full logs and screenshots with personal data.
