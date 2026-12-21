<p align="center"><img src="../../app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="../../README.md">简体中文</a> · <strong>English</strong> · <a href="../ar/README.md">العربية</a> · <a href="../ja/README.md">日本語</a> · <a href="../es/README.md">Español</a> · <a href="../pt-BR/README.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · <a href="../../LICENSE">MIT + Commons Clause 1.0</a></p>

<p align="center">See how much Codex usage you have left across your accounts and when each limit resets.</p>

<p align="center"><strong><a href="https://github.com/JackLumo/QuotaDesk/releases/download/v1.10.0/QuotaDesk-1.10.0-Windows.zip">Download for Windows · 1.10.0 (ZIP)</a></strong> · <a href="https://github.com/JackLumo/QuotaDesk/releases/latest">Latest release</a> · <a href="./GUIDE.md">User guide</a> · <a href="./FILES.md">File guide</a> · <a href="#contact-and-feedback">Contact</a></p>

**Requirements**　Windows, Codex from the Microsoft Store, the officially signed Codex CLI and .NET Framework 4.8. Sharing history requires NTFS. The app interface is in Simplified Chinese. The English guide includes the labels you will see.

QuotaDesk is an independent community project unaffiliated with OpenAI. **The 1.10.0 EXE is unsigned.** Check the ZIP's SHA-256 against the [release page](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.10.0) or build from source.

![Account list with sample data showing usage windows, reset times and subscription dates](../overview.png)

[Card view](../cards.png) · [Account details](../detail.png) · [Security and privacy](./SECURITY.md)

**New in 1.10.0**　Switching reuses your local projects and sessions without creating projects or copying chats. Search compressed history under **本机任务** and select several accounts under [Token 统计](../token-usage.png) to estimate API costs in USD. [Upgrade and removal](./GUIDE.md#upgrade-and-removal)

## Get started

1. Exit any older copy of QuotaDesk, extract the ZIP and launch `QuotaDesk-1.10.0.exe`.
2. Select **添加账号** (Add account) and authorize your account on the official OpenAI website. QuotaDesk checks it once after authorization.
3. Click an avatar, email address or usage bar for the remaining percentages and reset times in the **5-hour and 7-day windows**. Times use your Windows time zone. Press **Ctrl + K** to search.

> **Save your work and let tasks finish before switching.** If prompted, use Ctrl+Q in ChatGPT or quit from the system tray. A timeout cancels the switch. Continuing a chat can send earlier context under the new account. Only use accounts that may share history, and verify the email and workspace afterwards.

## When does QuotaDesk go online?

| Action | What changes | Network request |
| --- | --- | --- |
| Launch | Loads the last saved results | No |
| Local sync, on by default | Updates usage and reset times for the matched window | No |
| Successful addition or switch | Checks the target account once | Yes |
| Manual refresh | Checks one account, filtered results or all accounts | Yes |
| Auto-refresh, off by default | Checks all accounts, including hidden rows | Yes |

Choose an interval of 1, 5, 10, 20, 30 or 60 minutes. Hover over 本地同步 · 等待 (Waiting) for details or refresh the row manually. The green monitor identifies a matching window. Check the signed-in identity in Codex.

Plus dates and reset credits require an online check. QuotaDesk distinguishes a period end from a renewal or billing date, leaves unavailable dates blank and never redeems credits. To retrieve subscription dates, it uses an access token in memory to request information from `chatgpt.com`. See [how data is handled](./SECURITY.md).

## Explore the project

| Path | Contents |
| --- | --- |
| [app/](../../app/) | Windows desktop code, interface, icons and build script |
| [docs/](./../) | [Guide to every file](./FILES.md) and screenshots with sample data |
| [qa/](../../qa/) | Automated checks and test runner |
| [User guide](./GUIDE.md) | Installation, account switching and troubleshooting |
| [Security](./SECURITY.md) | Authorization, shared history and private reports |
| [.gitignore](../../.gitignore) | Rules excluding private account state, logs, keys and build output |
| [License](../../LICENSE) | MIT + Commons Clause 1.0. Keep the copyright and license notice when redistributing. |

## Build and test

Run these commands from the repository root in Windows PowerShell. The build uses the .NET Framework C# compiler.

The build verifies pinned NuGet packages with SHA-256 and embeds the libraries in the EXE. The release’s **QuotaDesk-1.10.0-source.zip** includes the packages for offline builds.

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

The build produces `app\QuotaDesk（额度管家）.exe`. The tests use simulated accounts and temporary processes. They do not exercise end-to-end switching with real accounts.

## Contact and feedback

- **Licensing and partnerships** Contact the maintainer on [Telegram · @YingYingUu](https://t.me/YingYingUu).
- **Bugs and suggestions** [Open a GitHub issue](https://github.com/JackLumo/QuotaDesk/issues/new). For bugs, include the steps to reproduce and your Windows, Codex and QuotaDesk versions.
- **Security** Follow the [security policy](./SECURITY.md). Keep email addresses, credentials, raw logs and chats out of public reports.

## Licensing and commercial use

**[MIT + Commons Clause 1.0](../../LICENSE)**

Personal use, study, research, modification and internal business use are permitted at no charge. Keep the copyright, MIT license and Commons Clause notices when redistributing.

Direct resale, selling a reskinned copy or providing a product or service to third parties for consideration when its value comes entirely or substantially from this software’s functionality requires separate permission. [Contact the maintainer](#contact-and-feedback) for commercial licensing.

This source-available license applies from the commit that introduced it. Earlier MIT releases retain their terms, including [v1.9.1](https://github.com/JackLumo/QuotaDesk/blob/v1.9.1/LICENSE).
