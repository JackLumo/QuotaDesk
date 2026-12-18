# QuotaDesk 文件导览

<p align="center" dir="ltr"><strong>简体中文</strong> · <a href="./FILES.en.md">English</a> · <a href="./FILES.ar.md">العربية</a> · <a href="./FILES.ja.md">日本語</a> · <a href="./FILES.es.md">Español</a> · <a href="./FILES.pt-BR.md">Português (Brasil)</a></p>

[返回首页](../README.md) · [使用说明](../使用说明-1.9.1.md) · [安全与隐私](../SECURITY.md)

修改窗口布局从 [Desk.xaml](../app/Desk.xaml) 开始，调整刷新间隔看 [RefreshSettings.cs](../app/RefreshSettings.cs)，排查本地同步看 [LiveUsage.cs](../app/LiveUsage.cs)。截图均使用模拟数据。

## 根目录

| 文件 | 用途 |
| --- | --- |
| [README.md](../README.md) | 项目首页，包含下载入口、运行条件和快速上手步骤。 |
| [使用说明-1.9.1.md](../使用说明-1.9.1.md) | 介绍升级、额度查询、窗口识别、账号切换和常见问题。 |
| [SECURITY.md](../SECURITY.md) | 说明授权凭据、缓存和会话文件如何处理，以及怎样报告安全问题。 |
| [LICENSE](../LICENSE) | MIT 许可条款和版权声明。 |
| [.gitignore](../.gitignore) | 列出 Git 默认忽略的本机配置、账号数据、日志、签名材料和编译结果。 |
| [README.en.md](../README.en.md) | 英文首页、下载与构建说明。 |
| [User-Guide-1.9.1.en.md](../User-Guide-1.9.1.en.md) | 英文操作手册，附中文界面标签对照。 |
| [SECURITY.en.md](../SECURITY.en.md) | 英文安全与隐私说明。 |
| [README.ar.md](../README.ar.md) | 项目首页 · العربية |
| [README.ja.md](../README.ja.md) | 项目首页 · 日本語 |
| [README.es.md](../README.es.md) | 项目首页 · Español |
| [README.pt-BR.md](../README.pt-BR.md) | 项目首页 · Português (Brasil) |
| [User-Guide-1.9.1.ar.md](../User-Guide-1.9.1.ar.md) | 使用说明 · العربية |
| [User-Guide-1.9.1.ja.md](../User-Guide-1.9.1.ja.md) | 使用说明 · 日本語 |
| [User-Guide-1.9.1.es.md](../User-Guide-1.9.1.es.md) | 使用说明 · Español |
| [User-Guide-1.9.1.pt-BR.md](../User-Guide-1.9.1.pt-BR.md) | 使用说明 · Português (Brasil) |
| [SECURITY.ar.md](../SECURITY.ar.md) | 安全与隐私 · العربية |
| [SECURITY.ja.md](../SECURITY.ja.md) | 安全与隐私 · 日本語 |
| [SECURITY.es.md](../SECURITY.es.md) | 安全与隐私 · Español |
| [SECURITY.pt-BR.md](../SECURITY.pt-BR.md) | 安全与隐私 · Português (Brasil) |

## 主窗口与交互

| 文件 | 用途 |
| --- | --- |
| [app/Desk.xaml](../app/Desk.xaml) | 定义 WPF 主窗口、控件布局和样式。 |
| [app/Desk.cs](../app/Desk.cs) | 启动程序，调度账号加载、添加、查询、切换和移除操作。 |
| [app/Views.cs](../app/Views.cs) | 绘制列表和卡片，处理排序、筛选、复制邮箱及账号详情弹窗。 |
| [app/Sky.cs](../app/Sky.cs) | 加载图标和背景，设置视图模式，识别并标记当前窗口。 |

## 额度与订阅

| 文件 | 用途 |
| --- | --- |
| [app/Bridge.cs](../app/Bridge.cs) | 查找并核验 Codex CLI，处理登录、身份读取和请求响应。 |
| [app/Quota.cs](../app/Quota.cs) | 解析额度数据，维护账号列表，加载和保存本地查询快照。 |
| [app/Diagnosis.cs](../app/Diagnosis.cs) | 根据返回的错误码、网络响应和异常生成账号状态及提示。 |
| [app/Subscription.cs](../app/Subscription.cs) | 查询并区分 Plus 本期截止日、续费日和下次账单日。 |
| [app/Resets.cs](../app/Resets.cs) | 读取可用重置卡的数量和有效期，生成列表摘要及详情。 |
| [app/LiveUsage.cs](../app/LiveUsage.cs) | 监听本机会话文件变化，提取额度事件并判断能否匹配账号。 |
| [app/LivePanel.cs](../app/LivePanel.cs) | 控制本地同步开关、等待提示和当前账号的界面更新。 |
| [app/RefreshSettings.cs](../app/RefreshSettings.cs) | 保存刷新间隔，控制定时查询和切换成功后的单次刷新。 |

## 账号切换与本机历史

| 文件 | 用途 |
| --- | --- |
| [app/Desktop.cs](../app/Desktop.cs) | 读取配置的进程标记，核对进程编号、启动时间和程序签名。 |
| [app/Switch.cs](../app/Switch.cs) | 检查目标账号，协调关闭旧客户端、启动目标配置和失败恢复。 |
| [app/WindowsHost.cs](../app/WindowsHost.cs) | 定位 Windows 客户端，判断窗口归属，执行关闭与启动操作。 |
| [app/AutoClose.cs](../app/AutoClose.cs) | 请求窗口退出，超时后再次核验原进程，符合条件才尝试强制结束。 |
| [app/SharedHistory.cs](../app/SharedHistory.cs) | 检查共享历史路径，建立或断开本机会话目录联接。 |

## 构建与视觉资源

| 文件 | 用途 |
| --- | --- |
| [app/build.ps1](../app/build.ps1) | 调用 C# 编译器，生成图标并把界面和图片资源嵌入 EXE。 |
| [app/MakeIcon.cs](../app/MakeIcon.cs) | 将方形 PNG 转为多尺寸 Windows ICO 图标。 |
| [app/QuotaDesk.png](../app/QuotaDesk.png) | 应用图标原图，供图标生成工具使用。 |
| [app/Icons.svg](../app/Icons.svg) | 界面操作与状态使用的矢量图标集合。 |
| [app/Lake.png](../app/Lake.png) | 主界面的湖景背景。 |
| [app/Balloon.png](../app/Balloon.png) | 界面的热气球装饰图。 |

## 测试

| 文件 | 用途 |
| --- | --- |
| [qa/check.ps1](../qa/check.ps1) | 编译并运行测试程序，检查编译和测试退出状态。 |
| [qa/test.cs](../qa/test.cs) | 测试入口，检查额度解析、旧版缓存、订阅日期和错误判断。 |
| [qa/uitests.cs](../qa/uitests.cs) | 检查弹窗、额度点击区域、窗口标记、本地事件和定时刷新。 |
| [qa/switchtests.cs](../qa/switchtests.cs) | 模拟账号切换，检查身份核对、取消和失败恢复。 |
| [qa/closetests.cs](../qa/closetests.cs) | 用临时进程验证客户端关闭、等待和进程身份保护。 |
| [qa/historytests.cs](../qa/historytests.cs) | 在临时目录验证历史共享联接及异常路径处理。 |

## 文档与截图

| 文件 | 用途 |
| --- | --- |
| [docs/overview.png](../docs/overview.png) | 首页使用的账号列表截图，包含模拟额度和重置时间。 |
| [docs/cards.png](../docs/cards.png) | 同一组信息在卡片视图中的展示示例。 |
| [docs/detail.png](../docs/detail.png) | 查看单个账号额度和订阅信息的详情弹窗。 |
| [docs/FILES.md](../docs/FILES.md) | 本页，按功能列出文件用途和源码链接。 |
| [docs/FILES.en.md](../docs/FILES.en.md) | 英文文件导览。 |
| [docs/FILES.ar.md](../docs/FILES.ar.md) | 文件导览 · العربية |
| [docs/FILES.ja.md](../docs/FILES.ja.md) | 文件导览 · 日本語 |
| [docs/FILES.es.md](../docs/FILES.es.md) | 文件导览 · Español |
| [docs/FILES.pt-BR.md](../docs/FILES.pt-BR.md) | 文件导览 · Português (Brasil) |
