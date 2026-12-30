# Security and privacy

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <strong>English</strong> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <a href="../es/SECURITY.md">Español</a> · <a href="../pt-BR/SECURITY.md">Português (Brasil)</a></p>

[User guide](./GUIDE.md)

Save your work. Switching starts Codex with the selected local profile without waiting for tasks or quota checks. If Codex is still running after two seconds, QuotaDesk may force the verified main process to exit. This can interrupt work and discard unsaved changes.

Usage statistics stream local plain and Zstandard-compressed sessions on demand. No billing request is sent. The Windows DPAPI-protected cache stores up to 160 reset windows per account to estimate usage. The read-only viewer can show user messages and assistant replies from other accounts on this Windows profile. Treat this text as private.

Switching leaves projects, chats, previews, pins and sidebar settings untouched. Existing history links stay in place. Profiles without links keep their own history. The old keep-projects.txt option is ignored.

**••• → 仅从列表移除** removes the row and its cached quota even offline, preserving authorization. **退出并移除** also asks the official CLI to sign out after checking the identity. Neither action deletes chats or projects.

Choose **仅卸载此 EXE…** in the tray or logo menu and verify the full path. Only this EXE is deleted after exit. Other copies, downloads, shortcuts, accounts and conversations remain.

For older versions, quit QuotaDesk and delete the old EXE. Never recursively delete %LOCALAPPDATA%\QuotaDesk or %USERPROFILE%\.codex. Junctions can lead to original conversations. Windows credentials are kept.

## Account data and requests

- Sign in on the official site. QuotaDesk uses the official Codex CLI and the Windows credential store. Never share passwords, one-time codes, two-factor secrets or recovery codes with the app or maintainers.
- Usage checks go through the CLI. For Plus dates, QuotaDesk requests an access token from the CLI and uses it in memory for read-only HTTPS requests to `chatgpt.com`. The web endpoint can change. See [Subscription.cs](../../app/Subscription.cs).
- Display data, including email addresses, account identifiers and recent results, is encrypted for the current Windows user. Other programs running as the same user may be able to read it.
- Hiding an email affects the display only. Copying puts the complete address on the clipboard. Clipboard history and sync may retain it.

## Refresh behavior

Adding an account triggers one check. Switching interrupts any active quota refresh and never starts one. The timer restarts after a successful switch or full manual refresh. Scheduled refresh is off by default. When enabled, it checks every account at the chosen interval.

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
