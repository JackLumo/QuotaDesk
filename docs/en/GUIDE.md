# QuotaDesk 1.10.0 · User guide

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <strong>English</strong> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <a href="../es/GUIDE.md">Español</a> · <a href="../pt-BR/GUIDE.md">Português (Brasil)</a></p>

[Security and privacy](https://github.com/JackLumo/QuotaDesk/blob/main/docs/en/SECURITY.md)

Save your work and wait for tasks to finish before switching. QuotaDesk 1.10.0 reuses the local sessions and checks the task index in read-only mode. It leaves chat files, previews, paths, project membership and pins intact.

## Find local projects and recent chats after a switch

Each profile has its own sidebar. The option under **本机任务 → 切换时补齐已有本机项目的侧栏记录** is on by default. With Codex stopped, QuotaDesk checks registered local projects in the shared index and adds missing display entries to the target profile. Existing names and order take priority.

Turn this off to leave all project display settings untouched during a switch. Existing sections and pins stay in place. You can remove pins left by earlier versions in Codex. Switching does not open chats or send messages.

Codex controls visibility. Check collapsed sections and account filters. Cloud, remote, pending removal, missing-folder and conflicting projects are skipped. Switching cannot restore missing files or unsaved tasks.

## Upgrade and removal

**Upgrade** by closing QuotaDesk and replacing the EXE. Keep `%LOCALAPPDATA%\QuotaDesk` to retain accounts and settings. No registry changes are needed.

**Remove local profiles** by saving work, exiting Codex and choosing **••• → 退出并移除** for each account before closing QuotaDesk. Removed profiles may leave `removed-…` folders. Delete the EXE and its extraction folder. Delete remaining app data only after checking for work files and ensuring all junctions and symbolic links are gone. Stop if removal fails. Never empty linked session folders, delete `%USERPROFILE%\.codex` or purge unrelated Windows credentials.

## Local history and token totals

Search **本机任务** by title or project. Select **含归档** to include archives. A Codex account filter can hide other accounts’ chats in the sidebar. **只读查看** shows cached text, which may be incomplete. **在 Codex 打开** passes the original session ID to Codex, which decides whether you can resume it. **复制排查结果** copies only version, status and counts.

Open **Token 统计**, choose **清空选择** and tick one or more accounts. **本机全部** includes unmatched usage. **全选账号** excludes it. **分模型查看** breaks down the selected dates by model. Attribution by reset window is approximate. Grouping by creator counts the entire chat under its original account. The USD estimate uses [standard text rates](https://developers.openai.com/api/docs/pricing) for input, cache and output. Actual charges may differ.

## Install or upgrade

Extract the ZIP, close any older copy of QuotaDesk, and double-click `QuotaDesk-1.10.0.exe`. Codex can stay open during the upgrade. Existing profiles and recent results normally carry over. Administrator privileges are not required. The EXE is unsigned. Use the official project release and verify the ZIP checksum before opening it.

Version 1.10.0 uses a light theme and Chinese labels. Select **添加账号** to authorize an account on the official OpenAI site. **连续授权** opens the website for each account in turn. Use **••• → 重新授权** to sign in again. Never give QuotaDesk your password, two-factor secret or recovery codes.

## Read the dashboard

- **当前窗口** (Current window) and the green monitor mark a profile whose local launch record, process ID, start time, program signature and window match a running client. This does not confirm that authorization is valid. If Codex was launched from the Start menu or has exited, the window may be unidentified.
- The header, list and cards show remaining percentages for the 5-hour and 7-day windows. Reset times use your Windows time zone. Select a bar, time or usage ring to highlight that period. Details include the year. **重置时间未知** means the service did not return a time.
- Click an avatar, email, account name or **••• → 账号详情** for details. Press **Esc**, click the close button or click outside to dismiss. Selecting a blank part of the row does not open details.
- Switch list and card views beside the search box. Press **Ctrl + K** to search by email, account number, plan or workspace. **Esc** clears the search and filters. Click a header to sort, reverse or reset. These controls never switch accounts.
- **低额度** selects available accounts with 20% or less remaining in either period. Click the filter again to clear it, or choose **全部账号** for all accounts.
- The eye icon hides addresses on screen. Copying still places the full address on the system clipboard, where clipboard history or sync may keep a copy.

## Refresh usage

**本地同步** (Local sync) — Local sync starts enabled. When Codex records matching usage, the list, cards and open details show the current profile’s five-hour and seven-day balances and reset times. Five-hour usage can change while the week still reads 100%. Other profiles, subscription dates and credits rely on online refresh.

Local sync makes no network requests. It watches for file changes, checks recent files every 12 seconds and checks older active sessions about once a minute. On startup it loads the encrypted cache and checks unexpired events since the current window opened, up to six hours back. Missing or ambiguous events leave existing values in place. Hover over **本地同步 · 等待** for details or refresh the row manually.

**手动刷新** (Manual refresh) checks one row, **刷新筛选结果** checks filtered accounts and **刷新全部** checks all accounts. Up to six usage checks can run at once, with visible rows prioritized. Results appear as they arrive. Plus dates are retrieved separately. **取消** stops pending work, but requests already sent can still consume data.

**自动刷新** (Auto-refresh) is off by default. The menu remembers 1, 5, 10, 20, 30 or 60 minutes. The first check waits one interval. It covers all accounts even when filtered. If details are open or a switch or refresh is in progress, that interval is skipped. Disabling the timer does not cancel requests in flight.

Adding an account or switching successfully checks the target once, even with the timer off. A successful switch or full manual refresh restarts the timer. Cancelled or failed switches and selecting the current window do not trigger an extra check.

## Switch accounts safely

**Save your work and wait for running tasks to finish.** The double arrow **切换并重启** (Switch and restart) asks the desktop app to quit. Progress appears at the bottom of the window.

1. Verify the target email and account number. QuotaDesk uses the official CLI to check the profile identity and workspace before switching.
2. QuotaDesk checks the target process and foreground window before requesting a normal exit with Ctrl+Q. If prompted, quit from the system tray. Cancel at any time while waiting. Switching stops after about a minute if exit cannot be confirmed.
3. QuotaDesk launches the same Microsoft Store app with the selected profile. Check the active email and workspace in Codex. Revoked authorization can require a new sign-in.
4. To use the default Windows profile, fully exit Codex and start it from the Start menu. QuotaDesk does not overwrite the default `auth.json`.

## Shared chat history

Only use profiles that are allowed to share conversations. Directory junctions can point to the original sessions and archives. A process-specific `CODEX_SQLITE_HOME` can share the original local index. Continuing, archiving or deleting a chat can affect the original. Continuing can send earlier context under another account. Cloud access, extensions and preferences may differ. Restoration of every tab or conversation is not guaranteed.

QuotaDesk stops if the target contains conflicting sessions, unexpected links or a custom database location. Only use profiles allowed to share history. Switching leaves existing session junctions in place. **断开本机历史目录联接** protects paths that tasks still reference. When removing an account, the app marks the profile as removed in place if a junction is still needed. Keep that directory so existing tasks can open. Do not recursively delete or upload a profile directory.

## Understand status messages

| Message | Meaning and next step |
| --- | --- |
| 普通用量可用 | The service allowed ordinary usage at the time checked. Individual models may still be limited. |
| 额度可查 | Usage was retrieved, but ordinary access was not explicitly confirmed. |
| 用量受限 | Check reset times, spending limits and workspace settings. |
| 账号已停用 / 已暂停 / 已删除 | The service explicitly reported deactivation, suspension or deletion. Check official notices for details. |
| 删除或停用 | The service did not distinguish between deletion and deactivation. |
| 工作区停用 | The workspace is inactive. Verify the personal account separately. |
| 需登录 | Identity is missing or authorization has expired or been revoked. An empty identity alone does not explain why. |
| 续期冲突 | A refresh credential may have already been used. Refresh once, then authorize again if needed. |
| 认证未通过 / 访问被拒 | Check the login and workspace. A 401 or 403 alone does not prove suspension. |
| 请求受限 / 超时 / 服务异常 | Retry later after a rate limit, timeout or service error. |

## Reset credits and Plus dates

**有重置卡** filters for available reset credits. Zero means the service returned zero. A dash means the count was unavailable. The list shows the earliest known expiry. Details can contain fewer entries than the total. QuotaDesk does not claim, purchase or redeem credits.

Plus dates distinguish the current period end, renewal and next billing date. A period end alone does not establish cancellation or a future charge. Check your original billing provider. The date may be unavailable when the workspace cannot be matched or the service changes.

## Requirements and verification

Use Windows with the Microsoft Store Codex app, the officially signed CLI and .NET Framework 4.8. History sharing requires NTFS. The CLI manages authorization through the Windows credential store. Display results are encrypted for the current Windows user. Subscription checks use an in-memory access token and HTTPS to chatgpt.com. See the [security policy](https://github.com/JackLumo/QuotaDesk/blob/main/docs/en/SECURITY.md).

The [source repository](https://github.com/JackLumo/QuotaDesk/blob/main/docs/en/README.md) includes build and test instructions. Tests use synthetic profiles, not live end-to-end account switching. Screenshot data and timings are illustrative.
