<p align="center"><img src="./app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk（额度管家）</h1>
<p align="center" dir="ltr"><strong>简体中文</strong> · <a href="./docs/en/README.md">English</a> · <a href="./docs/ar/README.md">العربية</a> · <a href="./docs/ja/README.md">日本語</a> · <a href="./docs/es/README.md">Español</a> · <a href="./docs/pt-BR/README.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · <a href="./LICENSE">MIT + Commons Clause 1.0</a></p>

<p align="center">在 Windows 上集中查看多个 Codex 账号的剩余额度和下次重置时间。</p>

<p align="center"><strong><a href="https://github.com/JackLumo/QuotaDesk/releases/download/v1.11.1/QuotaDesk-1.11.1-Windows.zip">下载 Windows 版 1.11.1（ZIP）</a></strong>　·　<a href="https://github.com/JackLumo/QuotaDesk/releases/download/v1.11.1/QuotaDesk-1.11.1.exe">独立 EXE</a>　·　<a href="https://github.com/JackLumo/QuotaDesk/releases/tag/v1.11.1">发布说明与校验值</a>　·　<a href="./docs/zh-CN/GUIDE.md">使用说明</a>　·　<a href="./docs/zh-CN/FILES.md">文件导览</a>　·　<a href="#联系与反馈">联系与反馈</a></p>

**1.11.1** 点击「切换并重启」直接使用本机已保存的配置。即使正在刷新、网络超时或额度服务没有响应，也能切换已有账号。已有的项目、聊天、置顶和目录联接保持原样。

**运行环境**　Windows、Microsoft Store 版 Codex、经官方签名的 Codex CLI 和 .NET Framework 4.8。共享历史需要 NTFS 支持。

本项目由社区独立开发，与 OpenAI 无隶属关系。1.11.1 的 EXE 未签名。请对照 [SHA-256 清单](https://github.com/JackLumo/QuotaDesk/releases/download/v1.11.1/SHA256SUMS.txt) 核验下载文件，或自行构建。

![列表视图，使用模拟账号展示 5 小时与 7 天额度、重置时间和订阅信息](./docs/overview.png)

[查看卡片视图](./docs/cards.png)　·　[查看账号详情](./docs/detail.png)　·　[安全与隐私](./SECURITY.md)

## 第一次使用

1. 解压 Windows 包后双击 `QuotaDesk-1.11.1.exe`，也可以直接使用独立 EXE。左上角显示运行版本。
2. 点击「添加账号」，在 OpenAI 官方网页授权。添加成功后，程序会查询一次该账号。
3. 点击头像、邮箱或额度条，查看 **5 小时和 7 天**的剩余比例及重置时间。所有时间采用电脑本地时区。按 **Ctrl + K** 搜索账号。

> **请先保存工作。** 切换会取消额度刷新并重启 Codex，不等待正在运行的任务。请求正常退出后，若 2 秒内仍未退出，程序会复核身份并强制结束原主进程。等待期间可点「取消」。强制退出可能中断任务或丢失未保存的内容。启动后请在 Codex 头像处确认账号和工作区。

### 托盘与账号移除

- 右上角 **X** 收起到系统托盘。单击额度管家图标或再次运行 EXE 可恢复窗口。右键图标或点左上角徽标，选择「退出额度管家」才会退出。Codex 自己的图标由官方客户端控制。
- 在账号的「•••」菜单选择「仅从列表移除」，失效、离线或正在使用的账号也能移除。此操作保留登录授权。要同时退出该配置的登录，请选「退出并移除」。无法确认退出时，程序会让你选择是否只移除本地记录。

### 切换后从哪里找会话

已联接的旧配置继续使用原索引，未联接的配置保留独立历史。独立配置可在「本机任务」和「Token 统计」切换到「默认历史」。这只改变查看范围。「本机任务」可按项目和标题搜索，归档需勾选「含归档」。普通文件和压缩文件均可核对。在 [Codex 按账号筛选](https://github.com/openai/codex/blob/main/codex-rs/app-server/README.md#local-history-by-account) 时，其他账号创建的会话可能不显示在原生侧栏。额度管家保留原归属，可按需查看本地文字缓存。是否可以继续由官方客户端决定。

### 查看几个账号合计用了多少

打开「Token 统计」，点「清空选择」后勾选账号。点「本机全部」包含无法匹配的用量，点「全选账号」只合计匹配到的记录。「分模型查看」列出所选范围的模型用量和价格。按重置周期匹配只能估算，按会话创建者汇总会把换号续聊也记在创建者名下。金额按每次请求的普通输入、缓存、输出和长上下文档位估算，订阅实际费用请查账单。

![模拟账号的 Token 合计和 API 估价](./docs/token-usage.png)

## 升级与卸载

- **升级**　退出旧版额度管家，替换 EXE 或解压新版后运行。无需关闭 Codex。若有自建快捷方式，请确认它指向新版。
- **仅卸载程序**　右键托盘图标或点左上角徽标，选择「仅卸载此 EXE…」，核对路径后确认。程序退出后只删除当前 EXE，不关闭 Codex，不写入常驻卸载程序。旧版可先退出，再手动删除对应 EXE。
- **保留的数据**　删除整个解压文件夹也会保留 `%LOCALAPPDATA%\QuotaDesk` 的配置、Windows 密钥环授权和 `%USERPROFILE%\.codex` 的数据，另外下载的 ZIP、其他副本和快捷方式也会保留。**勿清空这些数据目录，旧版联接可能直达原会话。** 详见[升级与卸载](./docs/zh-CN/GUIDE.md#升级与卸载)。

## 哪些数据会自动更新？

| 操作 | 更新范围 | 是否额外联网 |
| --- | --- | --- |
| 启动额度管家 | 载入上次保存的额度，核对当前窗口的本地记录 | 否 |
| 本地同步，默认开启 | 只更新能匹配到当前窗口的额度和重置时间 | 否 |
| 本机任务和 Token 统计 | 按需读取本机索引、会话元数据、用量或文字缓存 | 否 |
| 添加或重新授权成功 | 查询该账号一次 | 是 |
| 切换已有账号 | 直接使用目标配置启动 Codex，不查额度 | 否 |
| 手动刷新 | 单个账号、筛选结果或全部账号 | 是 |
| 自动刷新，默认关闭 | 查询全部账号，包括筛选后隐藏的账号 | 是 |

**刷新超时怎么办？**　可以直接点「切换并重启」。额度管家会区分 CLI 启动、读取登录和额度查询超时。手动或定时刷新遇到超时会自动重试一次。若仍未成功，之前核对过的同账号额度会标明记录时间。批量刷新最多同时查 3 个账号，重置卡只取数量，单独刷新一行可查到期明细。

定时刷新可选 1、5、10、20、30 或 60 分钟。绿色电脑图标表示已匹配到窗口。实际登录和服务可用性仍需在 Codex 内确认。

Plus 订阅日期、重置卡数量和有效期以联网查询为准。服务可能只返回续费日或下次账单日，缺失的日期不会推算。程序不会使用重置卡。查询订阅日期时会在内存中使用访问令牌向 `chatgpt.com` 发出请求。详见[数据处理说明](./SECURITY.md)。

## 仓库里有什么？

| 入口 | 用途 |
| --- | --- |
| [app/](./app/) | Windows 桌面程序源码、图标、界面和构建脚本 |
| [docs/](./docs/) | [逐文件说明](./docs/zh-CN/FILES.md)与模拟数据截图 |
| [qa/](./qa/) | 自动化测试和运行脚本 |
| [使用说明](./docs/zh-CN/GUIDE.md) | 安装、升级、账号切换和常见问题 |
| [SECURITY.md](./SECURITY.md) | 授权、缓存、联网请求、共享历史及安全反馈 |
| [.gitignore](./.gitignore) | 排除本地账号数据、日志、密钥和构建产物 |
| [LICENSE](./LICENSE) | MIT + Commons Clause 1.0 许可证，分发时请保留版权与许可声明 |

## 从源码构建

在仓库根目录打开 Windows PowerShell。构建脚本使用 .NET Framework 自带的 C# 编译器。首次构建从 NuGet 获取固定版本的 ZstdSharp.Port 及其依赖，按 SHA-256 核验后嵌入 EXE。如需离线构建，可下载已附带 6 个依赖包的 [源码压缩包](https://github.com/JackLumo/QuotaDesk/releases/download/v1.11.1/QuotaDesk-1.11.1-source.zip)。运行时无需另装解压库。若本机脚本策略限制执行，按设备管理要求使用获准的 PowerShell 环境。

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
```

生成的程序位于 `app\QuotaDesk（额度管家）.exe`。在同一目录运行 `powershell.exe -NoProfile -File .\qa\check.ps1`。测试需要有托盘的 Windows 桌面，使用模拟账号、临时进程和可自行卸载的测试副本，未覆盖真实账号的端到端切换。若已安装官方 CLI，可先在 PowerShell 设置 `$env:QD_QA_OFFICIAL="1"`，再运行测试，在隔离目录中验证项目显示、重复切换、索引只读和置顶保护。

## 联系与反馈

- **商业授权与合作**　通过 [Telegram · @YingYingUu](https://t.me/YingYingUu) 联系维护者。
- **问题与建议**　请在 [GitHub Issues](https://github.com/JackLumo/QuotaDesk/issues/new) 提交。报告故障时请附上 Windows、Codex 和 QuotaDesk 版本及复现步骤。
- **安全问题**　请按[安全说明](./SECURITY.md)报告。请勿公开邮箱、凭据、完整日志或聊天记录。

## 授权与商业使用

**[MIT + Commons Clause 1.0](./LICENSE)**

可免费用于个人使用、学习、研究、二次开发和企业内部使用。分发时请保留版权声明、MIT 许可及 Commons Clause 条款。

未经另行授权，不得直接倒卖、简单换皮后收费出售，或有偿向第三方提供价值全部或主要来自本软件功能的产品或服务。商业授权请[联系维护者](#联系与反馈)。

此限制从引入新条款的提交起生效。此前按 MIT 发布的版本，包括 [v1.9.1](https://github.com/JackLumo/QuotaDesk/blob/v1.9.1/LICENSE)，仍适用原 MIT 许可。
