# QuotaDesk 文件导览

<p align="center" dir="ltr"><strong>简体中文</strong> · <a href="../en/FILES.md">English</a> · <a href="../ar/FILES.md">العربية</a> · <a href="../ja/FILES.md">日本語</a> · <a href="../es/FILES.md">Español</a> · <a href="../pt-BR/FILES.md">Português (Brasil)</a></p>

[返回首页](../../README.md) · [使用说明](./GUIDE.md) · [安全与隐私](../../SECURITY.md)

修改窗口布局从 [Desk.xaml](../../app/Desk.xaml) 开始，调整刷新间隔看 [RefreshSettings.cs](../../app/RefreshSettings.cs)，排查本地同步看 [LiveUsage.cs](../../app/LiveUsage.cs)。截图均使用模拟数据。

## 根目录

| 文件 | 用途 |
| --- | --- |
| [LICENSE](../../LICENSE) | MIT + Commons Clause 1.0 许可条款和版权声明。 |
| [.gitignore](../../.gitignore) | 列出 Git 默认忽略的本机配置、账号数据、日志、签名材料和编译结果。 |

## 主窗口与交互

| 文件 | 用途 |
| --- | --- |
| [app/Desk.xaml](../../app/Desk.xaml) | 定义 WPF 主窗口、控件布局和样式。 |
| [app/Desk.cs](../../app/Desk.cs) | 启动程序，调度账号加载、添加、查询、切换和移除操作。 |
| [app/AppTray.cs](../../app/AppTray.cs) | 创建和恢复托盘图标，管理窗口收起、唤醒、退出和卸载确认。 |
| [app/Uninstall.cs](../../app/Uninstall.cs) | 校验当前 EXE 路径和内容，启动卸载并等待准备确认。 |
| [app/Uninstall.ps1](../../app/Uninstall.ps1) | 内嵌命令，核对原进程退出和文件内容，只删除当前 EXE。 |
| [app/Views.cs](../../app/Views.cs) | 绘制列表和卡片，处理排序、筛选、复制邮箱及账号详情弹窗。 |
| [app/Sky.cs](../../app/Sky.cs) | 加载图标和背景，设置视图模式，识别并标记当前窗口。 |

## 额度与订阅

| 文件 | 用途 |
| --- | --- |
| [app/Bridge.cs](../../app/Bridge.cs) | 查找并核验 Codex CLI，处理登录、身份读取和请求响应。 |
| [app/Quota.cs](../../app/Quota.cs) | 解析额度数据，维护账号列表，加载和保存本地查询快照。 |
| [app/Diagnosis.cs](../../app/Diagnosis.cs) | 根据返回的错误码、网络响应和异常生成账号状态及提示。 |
| [app/Subscription.cs](../../app/Subscription.cs) | 查询并区分 Plus 本期截止日、续费日和下次账单日。 |
| [app/Resets.cs](../../app/Resets.cs) | 读取可用重置卡的数量和有效期，生成列表摘要及详情。 |
| [app/LiveUsage.cs](../../app/LiveUsage.cs) | 监听本机会话文件变化，提取额度事件并判断能否匹配账号。 |
| [app/LivePanel.cs](../../app/LivePanel.cs) | 控制本地同步开关、等待提示和当前账号的界面更新。 |
| [app/TokenReader.cs](../../app/TokenReader.cs) | 逐条读取用量，核对同一会话的历史片段，跳过重复请求。 |
| [app/TokenUsage.cs](../../app/TokenUsage.cs) | 核对重置周期、按账号和模型汇总，并按标准文本价估算费用。 |
| [app/TokenPanel.cs](../../app/TokenPanel.cs) | 提供多账号勾选、日期范围、子任务开关与分模型明细。 |
| [app/RefreshSettings.cs](../../app/RefreshSettings.cs) | 管理定时刷新，切换后只重新计时。 |

## 账号切换与本机历史

| 文件 | 用途 |
| --- | --- |
| [app/Desktop.cs](../../app/Desktop.cs) | 读取配置的进程标记，核对进程编号、启动时间和程序签名。 |
| [app/Switch.cs](../../app/Switch.cs) | 检查目标账号，协调关闭旧客户端、启动目标配置和失败恢复。 |
| [app/WindowsHost.cs](../../app/WindowsHost.cs) | 定位 Windows 客户端，判断窗口归属，执行关闭与启动操作。 |
| [app/AutoClose.cs](../../app/AutoClose.cs) | 优先正常退出，支持取消，超时复核后强制关闭原主进程。 |
| [app/SharedHistory.cs](../../app/SharedHistory.cs) | 验证历史路径。仅按用户独立请求断开无引用的旧联接。 |
| [app/SessionIndex.cs](../../app/SessionIndex.cs) | 只读核对共享索引、会话路径和文件头。 |
| [app/TaskHistory.cs](../../app/TaskHistory.cs) | 读取近期任务并检查文件和预览是否存在。 |
| [app/CompressedHistory.cs](../../app/CompressedHistory.cs) | 从 EXE 加载固定版本的 Zstandard 解压库，在内存中解压。 |
| [app/LocalLibrary.cs](../../app/LocalLibrary.cs) | 合并已核实的本机项目和归属，只读选中对话的本机文字。 |
| [app/LibraryPanel.cs](../../app/LibraryPanel.cs) | 搜索、分页、筛选本机任务，按需阅读缓存。 |
| [app/TaskPanel.cs](../../app/TaskPanel.cs) | 按需列出本机任务，生成不含账号和任务内容的核对结果。 |
| [app/ProjectHistory.cs](../../app/ProjectHistory.cs) | 只读核对本机项目编号、目录和聊天归属。 |
| [app/ProjectSettings.cs](../../app/ProjectSettings.cs) | 只读解析桌面项目设置，兼容 SQLite 和旧版 JSON。 |
| [app/Sidebar.cs](../../app/Sidebar.cs) | 识别空历史，保护仍被引用的目录联接。 |

## 构建与视觉资源

| 文件 | 用途 |
| --- | --- |
| [app/build.ps1](../../app/build.ps1) | 调用 C# 编译器，生成图标并把界面和图片资源嵌入 EXE。 |
| [app/dependencies.ps1](../../app/dependencies.ps1) | 获取固定版本依赖包并按 SHA-256 校验，交给编译器嵌入。 |
| [app/THIRD-PARTY-NOTICES.txt](../../app/THIRD-PARTY-NOTICES.txt) | 第三方代码版权和许可证。 |
| [app/MakeIcon.cs](../../app/MakeIcon.cs) | 将方形 PNG 转为多尺寸 Windows ICO 图标。 |
| [app/QuotaDesk.png](../../app/QuotaDesk.png) | 应用图标原图，供图标生成工具使用。 |
| [app/Icons.svg](../../app/Icons.svg) | 界面操作与状态使用的矢量图标集合。 |
| [app/Lake.png](../../app/Lake.png) | 主界面的湖景背景。 |
| [app/Balloon.png](../../app/Balloon.png) | 界面的热气球装饰图。 |

## 测试

| 文件 | 用途 |
| --- | --- |
| [qa/check.ps1](../../qa/check.ps1) | 编译并运行测试程序，检查编译和测试退出状态。 |
| [qa/test.cs](../../qa/test.cs) | 测试入口，检查额度解析、旧版缓存、订阅日期和错误判断。 |
| [qa/offlinetests.cs](../../qa/offlinetests.cs) | 模拟 CLI 和额度服务超时，检查重试、缓存与刷新期间切换。 |
| [qa/removaltests.cs](../../qa/removaltests.cs) | 测试离线移除、授权不符、取消及保留历史。 |
| [qa/traytests.cs](../../qa/traytests.cs) | 测试真实托盘图标、收起和恢复、测试副本自卸载。 |
| [qa/uitests.cs](../../qa/uitests.cs) | 检查弹窗、额度点击区域、窗口标记、本地事件和定时刷新。 |
| [qa/switchtests.cs](../../qa/switchtests.cs) | 模拟本机配置切换、取消及进程保护。 |
| [qa/closetests.cs](../../qa/closetests.cs) | 用临时进程验证客户端关闭、等待和进程身份保护。 |
| [qa/historytests.cs](../../qa/historytests.cs) | 在临时目录验证历史共享联接及异常路径处理。 |
| [qa/tokentests.cs](../../qa/tokentests.cs) | 覆盖额度周期匹配、跨账号合计、去重、压缩归档、长上下文和标准价。 |
| [qa/sidebartests.cs](../../qa/sidebartests.cs) | 比对共享索引、项目归属和手动置顶位置。 |
| [qa/projecttests.cs](../../qa/projecttests.cs) | 验证同名项目、同目录项目、往返切换、配置保护和原生项目列表。 |

## 文档与截图

| 文件 | 用途 |
| --- | --- |
| [docs/overview.png](../overview.png) | 首页使用的账号列表截图，包含模拟额度和重置时间。 |
| [docs/cards.png](../cards.png) | 同一组信息在卡片视图中的展示示例。 |
| [docs/detail.png](../detail.png) | 查看单个账号额度和订阅信息的详情弹窗。 |
| [docs/token-usage.png](../token-usage.png) | 使用模拟账号展示多账号 Token 合计和 API 估价。 |

## 多语言文档

| 文件 | 用途 |
| --- | --- |
| [README.md](../../README.md) | 项目首页，包含下载入口、运行条件和快速上手步骤。 |
| [SECURITY.md](../../SECURITY.md) | 说明授权凭据、缓存和会话文件如何处理，以及怎样报告安全问题。 |
| [docs/ar/FILES.md](../ar/FILES.md) | 文件导览 · العربية |
| [docs/ar/GUIDE.md](../ar/GUIDE.md) | 使用说明 · العربية |
| [docs/ar/README.md](../ar/README.md) | 项目首页 · العربية |
| [docs/ar/SECURITY.md](../ar/SECURITY.md) | 安全与隐私 · العربية |
| [docs/en/FILES.md](../en/FILES.md) | 英文文件导览。 |
| [docs/en/GUIDE.md](../en/GUIDE.md) | 英文操作手册，附中文界面标签对照。 |
| [docs/en/README.md](../en/README.md) | 英文首页、下载与构建说明。 |
| [docs/en/SECURITY.md](../en/SECURITY.md) | 英文安全与隐私说明。 |
| [docs/es/FILES.md](../es/FILES.md) | 文件导览 · Español |
| [docs/es/GUIDE.md](../es/GUIDE.md) | 使用说明 · Español |
| [docs/es/README.md](../es/README.md) | 项目首页 · Español |
| [docs/es/SECURITY.md](../es/SECURITY.md) | 安全与隐私 · Español |
| [docs/ja/FILES.md](../ja/FILES.md) | 文件导览 · 日本語 |
| [docs/ja/GUIDE.md](../ja/GUIDE.md) | 使用说明 · 日本語 |
| [docs/ja/README.md](../ja/README.md) | 项目首页 · 日本語 |
| [docs/ja/SECURITY.md](../ja/SECURITY.md) | 安全与隐私 · 日本語 |
| [docs/pt-BR/FILES.md](../pt-BR/FILES.md) | 文件导览 · Português (Brasil) |
| [docs/pt-BR/GUIDE.md](../pt-BR/GUIDE.md) | 使用说明 · Português (Brasil) |
| [docs/pt-BR/README.md](../pt-BR/README.md) | 项目首页 · Português (Brasil) |
| [docs/pt-BR/SECURITY.md](../pt-BR/SECURITY.md) | 安全与隐私 · Português (Brasil) |
| [docs/zh-CN/FILES.md](./FILES.md) | 本页，按功能列出文件用途和源码链接。 |
| [docs/zh-CN/GUIDE.md](./GUIDE.md) | 介绍升级、额度查询、窗口识别、账号切换和常见问题。 |
