<p align="center" dir="ltr"><a href="./FILES.md">简体中文</a> · <a href="./FILES.en.md">English</a> · <a href="./FILES.ar.md">العربية</a> · <strong>日本語</strong> · <a href="./FILES.es.md">Español</a> · <a href="./FILES.pt-BR.md">Português (Brasil)</a></p>

# ファイル一覧 · QuotaDesk

[概要](../README.ja.md) · [使い方](../User-Guide-1.9.1.ja.md) · [安全とプライバシー](../SECURITY.ja.md)

## ルート

| ファイル | 役割 |
| --- | --- |
| [README.md](../README.md) | 概要 · 简体中文 |
| [README.en.md](../README.en.md) | 概要 · English |
| [README.ar.md](../README.ar.md) | 概要 · العربية |
| [README.ja.md](../README.ja.md) | 概要 · 日本語 |
| [README.es.md](../README.es.md) | 概要 · Español |
| [README.pt-BR.md](../README.pt-BR.md) | 概要 · Português (Brasil) |
| [使用说明-1.9.1.md](../使用说明-1.9.1.md) | 使い方 · 简体中文 |
| [User-Guide-1.9.1.en.md](../User-Guide-1.9.1.en.md) | 使い方 · English |
| [User-Guide-1.9.1.ar.md](../User-Guide-1.9.1.ar.md) | 使い方 · العربية |
| [User-Guide-1.9.1.ja.md](../User-Guide-1.9.1.ja.md) | 使い方 · 日本語 |
| [User-Guide-1.9.1.es.md](../User-Guide-1.9.1.es.md) | 使い方 · Español |
| [User-Guide-1.9.1.pt-BR.md](../User-Guide-1.9.1.pt-BR.md) | 使い方 · Português (Brasil) |
| [SECURITY.md](../SECURITY.md) | 安全とプライバシー · 简体中文 |
| [SECURITY.en.md](../SECURITY.en.md) | 安全とプライバシー · English |
| [SECURITY.ar.md](../SECURITY.ar.md) | 安全とプライバシー · العربية |
| [SECURITY.ja.md](../SECURITY.ja.md) | 安全とプライバシー · 日本語 |
| [SECURITY.es.md](../SECURITY.es.md) | 安全とプライバシー · Español |
| [SECURITY.pt-BR.md](../SECURITY.pt-BR.md) | 安全とプライバシー · Português (Brasil) |
| [LICENSE](../LICENSE) | MIT ライセンスと著作権表示 |
| [.gitignore](../.gitignore) | アカウント情報や生成ファイルの除外 |

## ウィンドウと操作

| ファイル | 役割 |
| --- | --- |
| [app/Desk.xaml](../app/Desk.xaml) | WPF の画面レイアウトとスタイル |
| [app/Desk.cs](../app/Desk.cs) | 起動、アカウント操作、照会の制御 |
| [app/Views.cs](../app/Views.cs) | 一覧、カード、絞り込み、詳細画面 |
| [app/Sky.cs](../app/Sky.cs) | 画像の読み込みとウィンドウ照合 |

## 利用枠と契約

| ファイル | 役割 |
| --- | --- |
| [app/Bridge.cs](../app/Bridge.cs) | 公式 CLI の検証と通信 |
| [app/Quota.cs](../app/Quota.cs) | 利用枠の解析と結果の保存 |
| [app/Diagnosis.cs](../app/Diagnosis.cs) | エラーと状態の判定 |
| [app/Subscription.cs](../app/Subscription.cs) | Plus の契約日と請求日の判別 |
| [app/Resets.cs](../app/Resets.cs) | リセットカードの枚数と期限 |
| [app/LiveUsage.cs](../app/LiveUsage.cs) | ローカル使用量イベントの監視と照合 |
| [app/LivePanel.cs](../app/LivePanel.cs) | ローカル同期の画面反映 |
| [app/RefreshSettings.cs](../app/RefreshSettings.cs) | 定期更新と切り替え後の更新 |

## 切り替えと履歴

| ファイル | 役割 |
| --- | --- |
| [app/Desktop.cs](../app/Desktop.cs) | プロセスの身元と起動時刻の確認 |
| [app/Switch.cs](../app/Switch.cs) | 切り替え処理と失敗時の復旧 |
| [app/WindowsHost.cs](../app/WindowsHost.cs) | Windows クライアントの検出と起動 |
| [app/AutoClose.cs](../app/AutoClose.cs) | 強制終了前のプロセス再確認 |
| [app/SharedHistory.cs](../app/SharedHistory.cs) | 履歴フォルダーの接続と解除 |

## ビルドと画像

| ファイル | 役割 |
| --- | --- |
| [app/build.ps1](../app/build.ps1) | コンパイルとリソースの埋め込み |
| [app/MakeIcon.cs](../app/MakeIcon.cs) | 複数サイズのアイコン生成 |
| [app/QuotaDesk.png](../app/QuotaDesk.png) | アプリアイコンの元画像 |
| [app/Icons.svg](../app/Icons.svg) | 操作と状態のアイコン |
| [app/Lake.png](../app/Lake.png) | 湖の背景 |
| [app/Balloon.png](../app/Balloon.png) | 気球の画像 |

## テスト

| ファイル | 役割 |
| --- | --- |
| [qa/check.ps1](../qa/check.ps1) | テストのビルドと実行 |
| [qa/test.cs](../qa/test.cs) | 利用枠、キャッシュ、診断のテスト |
| [qa/uitests.cs](../qa/uitests.cs) | 画面、同期、タイマーのテスト |
| [qa/switchtests.cs](../qa/switchtests.cs) | 切り替えと復旧のテスト |
| [qa/closetests.cs](../qa/closetests.cs) | プロセス終了の検証 |
| [qa/historytests.cs](../qa/historytests.cs) | 履歴共有の検証 |

## ドキュメントと表示例

| ファイル | 役割 |
| --- | --- |
| [docs/FILES.md](../docs/FILES.md) | ファイル一覧 · 简体中文 |
| [docs/FILES.en.md](../docs/FILES.en.md) | ファイル一覧 · English |
| [docs/FILES.ar.md](../docs/FILES.ar.md) | ファイル一覧 · العربية |
| [docs/FILES.ja.md](../docs/FILES.ja.md) | ファイル一覧 · 日本語 |
| [docs/FILES.es.md](../docs/FILES.es.md) | ファイル一覧 · Español |
| [docs/FILES.pt-BR.md](../docs/FILES.pt-BR.md) | ファイル一覧 · Português (Brasil) |
| [docs/overview.png](../docs/overview.png) | アカウント一覧の例 |
| [docs/cards.png](../docs/cards.png) | カードの例 |
| [docs/detail.png](../docs/detail.png) | 詳細画面の例 |
