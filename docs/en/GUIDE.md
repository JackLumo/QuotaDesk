# QuotaDesk 1.9.5 · User guide

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <strong>English</strong> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <a href="../es/GUIDE.md">Español</a> · <a href="../pt-BR/GUIDE.md">Português (Brasil)</a></p>

[Security and privacy](https://github.com/JackLumo/QuotaDesk/blob/main/docs/en/SECURITY.md)

Version 1.9.5 checks recent task IDs against local files and the shared index. It corrects verified paths and fills missing previews without rewriting conversations, account ownership or project assignments. Local quota sync can replay up to 90 seconds of events.

## Find local projects and recent chats after a switch

Save your work and select **切换并重启**. After the old window closes, QuotaDesk checks newly saved tasks and fills gaps in the local project list and chat assignments using verified project IDs from the shared index. Existing names, order, manual pins and custom sections take priority. Projects that share a folder stay separate.

Expand the original project in the Codex sidebar. On supported versions, the latest standalone chat appears under **Pinned**. QuotaDesk only removes a previous automatic pin if its position is unchanged. If you unpin it, the next switch respects that choice. No chat opens and no message is sent automatically.

The two switches at the bottom of **本机任务** default to on and apply on the next switch. This panel groups up to 32 recent unarchived tasks by project. Checks cover local records. Account filters, collapsed sections, unsaved files or client display issues can still hide tasks. Cloud, remote, pending deletion, missing and conflicting projects are skipped.

## Upgrade and removal

**Upgrade** by closing QuotaDesk and replacing the EXE. Keep `%LOCALAPPDATA%\QuotaDesk` to retain accounts and settings. No registry changes are needed.

**Remove local profiles** by saving work, exiting Codex and choosing **••• → 退出并移除** for each account before closing QuotaDesk. Removed profiles may leave `removed-…` folders. Delete the EXE and its extraction folder. Delete remaining app data only after checking for work files and ensuring all junctions and symbolic links are gone. Stop if removal fails. Never empty linked session folders, delete `%USERPROFILE%\.codex` or purge unrelated Windows credentials.

**本机任务** lists up to 32 recent local tasks. It may show titles from other accounts. An account filter may hide a task even when the file exists. Use **在 Codex 打开** only if you may share the history. **复制排查结果** copies version, status and counts only. Unsaved tasks or missing files may be unrecoverable.

## Install or upgrade

Extract the ZIP, close any older copy of 余量 or 额度管家, and double-click `QuotaDesk（额度管家）.exe`. Codex can stay open during the upgrade. Existing profiles and recent results normally carry over. Administrator privileges are not required. The EXE is unsigned. Use the official project release and verify the ZIP checksum before opening it.

Version 1.9.5 uses a light theme and Chinese labels. Select **添加账号** to authorize an account on the official OpenAI site. **连续授权** opens the website for each account in turn. Use **••• → 重新授权** to sign in again. Never give QuotaDesk your password, two-factor secret or recovery codes.

## Read the dashboard

- **当前窗口** (Current window) and the green monitor mark a profile whose local launch record, process ID, start time, program signature and window match a running client. This does not confirm that authorization is valid. If Codex was launched from the Start menu or has exited, the window may be unidentified.
- The header, list and cards show remaining percentages for the 5-hour and 7-day windows. Reset times use your Windows time zone. Select a bar, time or usage ring to highlight that period. Details include the year. **重置时间未知** means the service did not return a time.
- Click an avatar, email, account name or **••• → 账号详情** for details. Press **Esc**, click the close button or click outside to dismiss. Selecting a blank part of the row does not open details.
- Switch list and card views beside the search box. Press **Ctrl + K** to search by email, account number, plan or workspace. **Esc** clears the search and filters. Click a header to sort, reverse or reset. These controls never switch accounts.
- **低额度** selects available accounts with 20% or less remaining in either period. Click the filter again to clear it, or choose **全部账号** for all accounts.
- The eye icon hides addresses on screen. Copying still places the full address on the system clipboard, where clipboard history or sync may keep a copy.

## Refresh usage

**本地同步** (Local sync) starts enabled. Use the bottom-left control to pause or resume it. When Codex appends usage events to local session files, QuotaDesk checks for a unique window, matching plan and compatible reset times. Only the matching account's usage and reset times change. The display shows 本地 and a timestamp. Updates wait while a details dialog is open.

Local sync makes no additional network request. Other accounts, plan dates, credits and account status keep the last online result. If no event matches, the previous numbers remain. Hover over **本地同步 · 等待** for the reason. Restarting loads the last online data and waits for new events.

**手动刷新** (Manual refresh) checks one row, **刷新筛选结果** checks filtered accounts and **刷新全部** checks all accounts. Up to six usage checks can run at once, with visible rows prioritized. Results appear as they arrive. Plus dates are retrieved separately. **取消** stops pending work, but requests already sent can still consume data.

**自动刷新** (Auto-refresh) is off by default. The menu remembers 1, 5, 10, 20, 30 or 60 minutes. The first check waits one interval. It covers all accounts even when filtered. If details are open or a switch or refresh is in progress, that interval is skipped. Disabling the timer does not cancel requests in flight.

Adding an account or switching successfully checks the target once, even with the timer off. A successful switch or full manual refresh restarts the timer. Cancelled or failed switches and selecting the current window do not trigger an extra check.

## Switch accounts safely

**Save your work and wait for running tasks to finish.** The double arrow **切换并重启** (Switch and restart) closes Codex without another confirmation. Progress appears at the bottom of the window.

1. Verify the target email and account number. QuotaDesk uses the official CLI to check the profile identity and workspace before switching.
2. The current client receives a normal close request. After three seconds, QuotaDesk may force the original process to exit after checking its identity again. An old instance for the target profile may also need to close. If exit cannot be verified, switching stops.
3. QuotaDesk launches the same Microsoft Store app with the selected profile. Check the active email and workspace in Codex. Revoked authorization can require a new sign-in.
4. To use the default Windows profile, fully exit Codex and start it from the Start menu. QuotaDesk does not overwrite the default `auth.json`.

## Shared chat history

Only use profiles that are allowed to share conversations. Directory junctions can point to the original sessions and archives. A process-specific `CODEX_SQLITE_HOME` can share the original local index. Continuing, archiving or deleting a chat can affect the original. Continuing can send earlier context under another account. Cloud access, extensions and preferences may differ. Restoration of every tab or conversation is not guaranteed.

QuotaDesk stops if the target contains conflicting sessions, unexpected links or a custom database location. Junctions may remain after a restart. Use **••• → 断开本机历史目录联接** to unlink without deleting original conversations. **退出并移除** checks for active use and detaches links before signing out. Do not recursively delete, upload or back up the full QuotaDesk profile directory. Avoid running an older version against the same profile.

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
