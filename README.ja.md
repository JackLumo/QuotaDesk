<p align="center"><img src="./app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ar.md">العربية</a> · <strong>日本語</strong> · <a href="./README.es.md">Español</a> · <a href="./README.pt-BR.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · MIT</p>

Windows 向けの Codex 利用枠管理ツール。複数のアカウントで、5 時間と 7 日間の残り利用枠、リセット時刻、Plus の契約期間、リセットカードを確認できます。

**[Windows 版をダウンロード · 1.9.1 (ZIP)](https://github.com/JackLumo/QuotaDesk/releases/download/v1.9.1/QuotaDesk-1.9.1-Windows.zip)** · [SHA-256](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.9.1)

[使い方](./User-Guide-1.9.1.ja.md) · [安全とプライバシー](./SECURITY.ja.md) · [ファイル一覧](./docs/FILES.ja.md)

Microsoft Store 版 Codex、公式署名付きの Codex CLI、.NET Framework 4.8 が必要です。履歴の共有には NTFS を使用します。画面は簡体字中国語で、ガイドにボタン名と日本語の説明を併記しています。OpenAI とは独立したコミュニティプロジェクトです。

**実行ファイルは未署名です。** 配布ページの SHA-256 と ZIP の値を照合してから展開し、旧版を終了して `QuotaDesk（额度管家）.exe` を起動します。「添加账号」で公式サイトにログインします。

> **切り替える前に作業を保存してください。** 「切换并重启」は確認なしで Codex を閉じ、必要に応じて強制終了して再起動します。会話を続けると以前の文脈が切り替え先に送信されることがあります。履歴の共有が許可されたアカウント間でのみ使用してください。

「本地同步」は既定でオンです。現在のアカウントに一致するローカルイベントを利用し、追加通信は行いません。「自动刷新」は既定でオフです。アカウントの追加または切り替えが成功すると、対象だけを一度オンラインで確認します。

![利用枠とリセット時刻の表示例](./docs/overview.png)

[カード表示](./docs/cards.png) · [アカウントの詳細](./docs/detail.png)

## ビルドとテスト

リポジトリのルートで Windows PowerShell を開き、順に実行します。出力先は `app\QuotaDesk（额度管家）.exe` です。テストには模擬データを使用し、実アカウント間の切り替えは対象外です。

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

[不具合を報告](https://github.com/JackLumo/QuotaDesk/issues/new) · [MIT](./LICENSE)

公開する情報からメールアドレス、認証情報、会話、ログを除いてください。再配布時は著作権表示とライセンスを残してください。
