<p align="center"><img src="./app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk（额度管家）</h1>
<p align="center" dir="ltr"><strong>简体中文</strong> · <a href="./docs/en/README.md">English</a> · <a href="./docs/ar/README.md">العربية</a> · <a href="./docs/ja/README.md">日本語</a> · <a href="./docs/es/README.md">Español</a> · <a href="./docs/pt-BR/README.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · <a href="./LICENSE">MIT + Commons Clause 1.0</a></p>

<p align="center">在 Windows 上集中查看多个 Codex 账号的剩余额度和下次重置时间。</p>

<p align="center"><strong><a href="https://github.com/JackLumo/QuotaDesk/releases/download/v1.10.0/QuotaDesk-1.10.0-Windows.zip">下载 Windows 版 1.10.0（ZIP）</a></strong>　·　<a href="https://github.com/JackLumo/QuotaDesk/releases/download/v1.10.0/QuotaDesk-1.10.0.exe">独立 EXE</a>　·　<a href="https://github.com/JackLumo/QuotaDesk/releases/tag/v1.10.0">发布说明与校验值</a>　·　<a href="./docs/zh-CN/GUIDE.md">使用说明</a>　·　<a href="./docs/zh-CN/FILES.md">文件导览</a>　·　<a href="#联系与反馈">联系与反馈</a></p>

**1.10.0** 切换账号时沿用原项目编号、名称和本机会话，不建项目、不复制聊天。支持搜索压缩会话和归档，勾选多个账号即可查看 Token 合计和按 [OpenAI API 标准价](https://developers.openai.com/api/docs/pricing) 估算的美元金额。

**运行环境**　Windows、Microsoft Store 版 Codex、经官方签名的 Codex CLI 和 .NET Framework 4.8。共享历史需要 NTFS 支持。

本项目由社区独立开发，与 OpenAI 无隶属关系。1.10.0 的 EXE 未签名。请对照 [SHA-256 清单](https://github.com/JackLumo/QuotaDesk/releases/download/v1.10.0/SHA256SUMS.txt) 核验下载文件，或自行构建。

![列表视图，使用模拟账号展示 5 小时与 7 天额度、重置时间和订阅信息](./docs/overview.png)

[查看卡片视图](./docs/cards.png)　·　[查看账号详情](./docs/detail.png)　·　[安全与隐私](./SECURITY.md)

## 第一次使用

1. 解压 Windows 包后双击 `QuotaDesk-1.10.0.exe`，也可以直接使用独立 EXE。左上角显示运行版本。
2. 点击「添加账号」，在 OpenAI 官方网页授权。添加成功后，程序会查询一次该账号。
3. 点击头像、邮箱或额度条，查看 **5 小时和 7 天**的剩余比例及重置时间。所有时间采用电脑本地时区。按 **Ctrl + K** 搜索账号。

> **切换前请保存工作并等正在运行的任务结束。** 额度管家请求 ChatGPT 正常退出。若窗口已隐藏，请根据提示按 Ctrl+Q 或从托盘退出。超时或取消会停止切换。继续旧会话时，先核对目标账号和工作区是否允许接收历史上下文。

### 切换后从哪里找会话

「本机任务」按项目和标题搜索本机共享索引里的用户会话，归档需勾选「含归档」。普通文件和压缩文件均可核对。在 [Codex 按账号筛选](https://github.com/openai/codex/blob/main/codex-rs/app-server/README.md#local-history-by-account) 时，其他账号创建的会话可能不显示在原生侧栏。额度管家保留原归属，可按需查看本地文字缓存。是否可以继续由官方客户端决定。

### 查看几个账号合计用了多少

打开「Token 统计」，点「清空选择」后勾选账号。点「本机全部」包含无法匹配的用量，点「全选账号」只合计匹配到的记录。「分模型查看」列出所选范围的模型用量和价格。按重置周期匹配只能估算，按会话创建者汇总会把换号续聊也记在创建者名下。金额按每次请求的普通输入、缓存、输出和长上下文档位估算，订阅实际费用请查账单。

![模拟账号的 Token 合计和 API 估价](./docs/token-usage.png)

## 升级与卸载

- **保留账号升级**　退出旧版 QuotaDesk，替换 EXE 或解压新版后运行。保留 `%LOCALAPPDATA%\QuotaDesk`，无需修改注册表。
- **只移除程序**　退出 QuotaDesk，删除 EXE 或只含程序文件的解压目录。账号和设置会保留。
- **同时清除本地配置**　先保存工作并退出 Codex，在 QuotaDesk 中逐个账号选择「••• → 退出并移除」，再退出程序。清理残留数据前按[卸载步骤](./docs/zh-CN/GUIDE.md#升级与卸载)核对目录联接。**不要直接清空会话文件夹或删除 `%USERPROFILE%\.codex`。**

## 哪些数据会自动更新？

| 操作 | 更新范围 | 是否额外联网 |
| --- | --- | --- |
| 启动额度管家 | 载入上次保存的额度，核对当前窗口的本地记录 | 否 |
| 本地同步，默认开启 | 只更新能匹配到当前窗口的额度和重置时间 | 否 |
| 本机任务和 Token 统计 | 按需读取本机索引、会话元数据、用量或文字缓存 | 否 |
| 添加或切换成功 | 查询目标账号一次 | 是 |
| 手动刷新 | 单个账号、筛选结果或全部账号 | 是 |
| 自动刷新，默认关闭 | 查询全部账号，包括筛选后隐藏的账号 | 是 |

定时刷新可选 1、5、10、20、30 或 60 分钟。看到「本地同步 · 等待」时，可悬停查看原因，或手动刷新当前行。绿色电脑图标表示已匹配到窗口，登录状态仍需在 Codex 内确认。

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

在仓库根目录打开 Windows PowerShell。构建脚本使用 .NET Framework 自带的 C# 编译器。首次构建从 NuGet 获取固定版本的 ZstdSharp.Port 及其依赖，按 SHA-256 核验后嵌入 EXE。如需离线构建，可下载已附带 6 个依赖包的 [源码压缩包](https://github.com/JackLumo/QuotaDesk/releases/download/v1.10.0/QuotaDesk-1.10.0-source.zip)。运行时无需另装解压库。若本机脚本策略限制执行，按设备管理要求使用获准的 PowerShell 环境。

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
```

生成的程序位于 `app\QuotaDesk（额度管家）.exe`。在同一目录运行 `powershell.exe -NoProfile -File .\qa\check.ps1`。测试使用模拟账号和临时进程，未覆盖真实账号的端到端切换。若已安装官方 CLI，可先在 PowerShell 设置 `$env:QD_QA_OFFICIAL="1"`，再运行测试，在隔离目录中验证项目显示、重复切换、索引只读和置顶保护。

## 联系与反馈

- **商业授权与合作**　通过 [Telegram · @YingYingUu](https://t.me/YingYingUu) 联系维护者。
- **问题与建议**　请在 [GitHub Issues](https://github.com/JackLumo/QuotaDesk/issues/new) 提交。报告故障时请附上 Windows、Codex 和 QuotaDesk 版本及复现步骤。
- **安全问题**　请按[安全说明](./SECURITY.md)报告。请勿公开邮箱、凭据、完整日志或聊天记录。

## 授权与商业使用

**[MIT + Commons Clause 1.0](./LICENSE)**

可免费用于个人使用、学习、研究、二次开发和企业内部使用。分发时请保留版权声明、MIT 许可及 Commons Clause 条款。

未经另行授权，不得直接倒卖、简单换皮后收费出售，或有偿向第三方提供价值全部或主要来自本软件功能的产品或服务。商业授权请[联系维护者](#联系与反馈)。

此限制从引入新条款的提交起生效。此前按 MIT 发布的版本，包括 [v1.9.1](https://github.com/JackLumo/QuotaDesk/blob/v1.9.1/LICENSE)，仍适用原 MIT 许可。
