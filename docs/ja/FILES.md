<p align="center" dir="ltr"><a href="../zh-CN/FILES.md">简体中文</a> · <a href="../en/FILES.md">English</a> · <a href="../ar/FILES.md">العربية</a> · <strong>日本語</strong> · <a href="../es/FILES.md">Español</a> · <a href="../pt-BR/FILES.md">Português (Brasil)</a></p>

# ファイル一覧 · QuotaDesk

[概要](./README.md) · [使い方](./GUIDE.md) · [安全とプライバシー](./SECURITY.md)

## ルート

| ファイル | 役割 |
| --- | --- |
| [LICENSE](../../LICENSE) | MIT + Commons Clause 1.0 ライセンスと著作権表示 |
| [.gitignore](../../.gitignore) | アカウント情報や生成ファイルの除外 |

## ウィンドウと操作

| ファイル | 役割 |
| --- | --- |
| [app/Desk.xaml](../../app/Desk.xaml) | WPF の画面レイアウトとスタイル |
| [app/Desk.cs](../../app/Desk.cs) | 起動、アカウント操作、照会の制御 |
| [app/AppTray.cs](../../app/AppTray.cs) | 通知領域のアイコン、ウィンドウ、メニュー、終了処理を管理。 |
| [app/Uninstall.cs](../../app/Uninstall.cs) | 実行中の EXE を検証して削除を準備。 |
| [app/Uninstall.ps1](../../app/Uninstall.ps1) | 終了後に検証済みの EXE だけを削除する埋め込みコマンド。 |
| [app/Views.cs](../../app/Views.cs) | 一覧、カード、絞り込み、詳細画面 |
| [app/Sky.cs](../../app/Sky.cs) | 画像の読み込みとウィンドウ照合 |

## 利用枠と契約

| ファイル | 役割 |
| --- | --- |
| [app/Bridge.cs](../../app/Bridge.cs) | 公式 CLI の検証と通信 |
| [app/Quota.cs](../../app/Quota.cs) | 利用枠の解析と結果の保存 |
| [app/Diagnosis.cs](../../app/Diagnosis.cs) | エラーと状態の判定 |
| [app/Subscription.cs](../../app/Subscription.cs) | Plus の契約日と請求日の判別 |
| [app/Resets.cs](../../app/Resets.cs) | リセットカードの枚数と期限 |
| [app/LiveUsage.cs](../../app/LiveUsage.cs) | ローカル使用量イベントの監視と照合 |
| [app/LivePanel.cs](../../app/LivePanel.cs) | ローカル同期の画面反映 |
| [app/TokenReader.cs](../../app/TokenReader.cs) | 使用量の読み取りと重複排除。 |
| [app/TokenUsage.cs](../../app/TokenUsage.cs) | 使用量の集計と API 料金の概算。 |
| [app/TokenPanel.cs](../../app/TokenPanel.cs) | アカウント、期間、モデルの選択。 |
| [app/RefreshSettings.cs](../../app/RefreshSettings.cs) | 更新間隔の設定と切り替え後のタイマー再設定。 |

## 切り替えと履歴

| ファイル | 役割 |
| --- | --- |
| [app/Desktop.cs](../../app/Desktop.cs) | プロセスの身元と起動時刻の確認 |
| [app/Switch.cs](../../app/Switch.cs) | 切り替え処理と失敗時の復旧 |
| [app/WindowsHost.cs](../../app/WindowsHost.cs) | Windows クライアントの検出と起動 |
| [app/AutoClose.cs](../../app/AutoClose.cs) | 通常終了を要求し、強制終了前に対象を再確認。待機中はキャンセル可能。 |
| [app/SharedHistory.cs](../../app/SharedHistory.cs) | 履歴のパスを確認し、明示的な操作で未使用の旧リンクを解除。 |
| [app/SessionIndex.cs](../../app/SessionIndex.cs) | 共有索引を読み取り専用で開き、パスとヘッダーを確認します。 |
| [app/TaskHistory.cs](../../app/TaskHistory.cs) | 最近のタスクと不足しているファイルやプレビューを確認します。 |
| [app/TaskPanel.cs](../../app/TaskPanel.cs) | 要求時にローカルタスクを表示し、アカウントや会話内容を含まない診断情報を作成します。 |
| [app/LocalLibrary.cs](../../app/LocalLibrary.cs) | ローカルプロジェクトとテキストキャッシュの読み取り。 |
| [app/LibraryPanel.cs](../../app/LibraryPanel.cs) | タスク検索とキャッシュの表示。 |
| [app/CompressedHistory.cs](../../app/CompressedHistory.cs) | 圧縮した会話をメモリ内で展開。 |
| [app/ProjectHistory.cs](../../app/ProjectHistory.cs) | プロジェクト ID、パス、会話の所属を読み取り。 |
| [app/ProjectSettings.cs](../../app/ProjectSettings.cs) | SQLite と旧 JSON のプロジェクト設定を読み取り。 |
| [app/Sidebar.cs](../../app/Sidebar.cs) | 履歴を確認し、参照中のリンクを保護。 |

## ビルドと画像

| ファイル | 役割 |
| --- | --- |
| [app/build.ps1](../../app/build.ps1) | コンパイルとリソースの埋め込み |
| [app/dependencies.ps1](../../app/dependencies.ps1) | 依存パッケージの検証と埋め込み。 |
| [app/THIRD-PARTY-NOTICES.txt](../../app/THIRD-PARTY-NOTICES.txt) | 第三者のライセンス表記。 |
| [app/MakeIcon.cs](../../app/MakeIcon.cs) | 複数サイズのアイコン生成 |
| [app/QuotaDesk.png](../../app/QuotaDesk.png) | アプリアイコンの元画像 |
| [app/Icons.svg](../../app/Icons.svg) | 操作と状態のアイコン |
| [app/Lake.png](../../app/Lake.png) | 湖の背景 |
| [app/Balloon.png](../../app/Balloon.png) | 気球の画像 |

## テスト

| ファイル | 役割 |
| --- | --- |
| [qa/check.ps1](../../qa/check.ps1) | テストのビルドと実行 |
| [qa/test.cs](../../qa/test.cs) | 利用枠、キャッシュ、診断のテスト |
| [qa/tokentests.cs](../../qa/tokentests.cs) | 集計、帰属、圧縮、料金の検証。 |
| [qa/uitests.cs](../../qa/uitests.cs) | 画面、同期、タイマーのテスト |
| [qa/switchtests.cs](../../qa/switchtests.cs) | ローカル切り替え、キャンセル、復旧をテスト。 |
| [qa/offlinetests.cs](../../qa/offlinetests.cs) | タイムアウト、再試行、更新中のアカウント切り替えをテスト。 |
| [qa/removaltests.cs](../../qa/removaltests.cs) | オフライン削除、本人確認、データ保護を検証。 |
| [qa/traytests.cs](../../qa/traytests.cs) | 通知アイコンとテスト用 EXE の自己削除を検証。 |
| [qa/closetests.cs](../../qa/closetests.cs) | プロセス終了の検証 |
| [qa/historytests.cs](../../qa/historytests.cs) | 履歴共有の検証 |
| [qa/sidebartests.cs](../../qa/sidebartests.cs) | 共有索引、プロジェクトの所属、手動のピンを比較します。 |
| [qa/projecttests.cs](../../qa/projecttests.cs) | 同一フォルダー、再切り替え、設定の保護、プロジェクト一覧を検証します。 |

## ドキュメントと表示例

| ファイル | 役割 |
| --- | --- |
| [docs/overview.png](../overview.png) | アカウント一覧の例 |
| [docs/cards.png](../cards.png) | カードの例 |
| [docs/detail.png](../detail.png) | 詳細画面の例 |
| [docs/token-usage.png](../token-usage.png) | 模擬アカウントでのトークン集計。 |

## 言語別ドキュメント

| ファイル | 役割 |
| --- | --- |
| [README.md](../../README.md) | 概要 · 简体中文 |
| [SECURITY.md](../../SECURITY.md) | 安全とプライバシー · 简体中文 |
| [docs/ar/FILES.md](../ar/FILES.md) | ファイル一覧 · العربية |
| [docs/ar/GUIDE.md](../ar/GUIDE.md) | 使い方 · العربية |
| [docs/ar/README.md](../ar/README.md) | 概要 · العربية |
| [docs/ar/SECURITY.md](../ar/SECURITY.md) | 安全とプライバシー · العربية |
| [docs/en/FILES.md](../en/FILES.md) | ファイル一覧 · English |
| [docs/en/GUIDE.md](../en/GUIDE.md) | 使い方 · English |
| [docs/en/README.md](../en/README.md) | 概要 · English |
| [docs/en/SECURITY.md](../en/SECURITY.md) | 安全とプライバシー · English |
| [docs/es/FILES.md](../es/FILES.md) | ファイル一覧 · Español |
| [docs/es/GUIDE.md](../es/GUIDE.md) | 使い方 · Español |
| [docs/es/README.md](../es/README.md) | 概要 · Español |
| [docs/es/SECURITY.md](../es/SECURITY.md) | 安全とプライバシー · Español |
| [docs/ja/FILES.md](./FILES.md) | ファイル一覧 · 日本語 |
| [docs/ja/GUIDE.md](./GUIDE.md) | 使い方 · 日本語 |
| [docs/ja/README.md](./README.md) | 概要 · 日本語 |
| [docs/ja/SECURITY.md](./SECURITY.md) | 安全とプライバシー · 日本語 |
| [docs/pt-BR/FILES.md](../pt-BR/FILES.md) | ファイル一覧 · Português (Brasil) |
| [docs/pt-BR/GUIDE.md](../pt-BR/GUIDE.md) | 使い方 · Português (Brasil) |
| [docs/pt-BR/README.md](../pt-BR/README.md) | 概要 · Português (Brasil) |
| [docs/pt-BR/SECURITY.md](../pt-BR/SECURITY.md) | 安全とプライバシー · Português (Brasil) |
| [docs/zh-CN/FILES.md](../zh-CN/FILES.md) | ファイル一覧 · 简体中文 |
| [docs/zh-CN/GUIDE.md](../zh-CN/GUIDE.md) | 使い方 · 简体中文 |
