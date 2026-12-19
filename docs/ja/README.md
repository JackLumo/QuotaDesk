<p align="center"><img src="../../app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="../../README.md">简体中文</a> · <a href="../en/README.md">English</a> · <a href="../ar/README.md">العربية</a> · <strong>日本語</strong> · <a href="../es/README.md">Español</a> · <a href="../pt-BR/README.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · <a href="../../LICENSE">MIT + Commons Clause 1.0</a></p>

Windows 向けの Codex 利用枠管理ツール。複数のアカウントで、5 時間と 7 日間の残り利用枠、リセット時刻、Plus の契約期間、リセットカードを確認できます。

**[Windows 版をダウンロード · 1.9.5 (ZIP)](https://github.com/JackLumo/QuotaDesk/releases/download/v1.9.5/QuotaDesk-1.9.5-Windows.zip)** · [SHA-256](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.9.5)

[使い方](./GUIDE.md) · [安全とプライバシー](./SECURITY.md) · [ファイル一覧](./FILES.md) · [お問い合わせ](#お問い合わせとフィードバック)

Microsoft Store 版 Codex、公式署名付きの Codex CLI、.NET Framework 4.8 が必要です。履歴の共有には NTFS を使用します。画面は簡体字中国語で、ガイドにボタン名と日本語の説明を併記しています。OpenAI とは独立したコミュニティプロジェクトです。

**実行ファイルは未署名です。** 配布ページの SHA-256 と ZIP の値を照合してから展開し、旧版を終了して `QuotaDesk（额度管家）.exe` を起動します。「添加账号」で公式サイトにログインします。

> **切り替える前に作業を保存してください。** 「切换并重启」は確認なしで Codex を閉じ、必要に応じて強制終了して再起動します。会話を続けると以前の文脈が切り替え先に送信されることがあります。履歴の共有が許可されたアカウント間でのみ使用してください。

「本地同步」は既定でオンです。現在のアカウントに一致するローカルイベントを利用し、追加通信は行いません。「自动刷新」は既定でオフです。アカウントの追加または切り替えが成功すると、対象だけを一度オンラインで確認します。

![利用枠とリセット時刻の表示例](../overview.png)

[カード表示](../cards.png) · [アカウントの詳細](../detail.png)

**1.9.5 の新機能**　プロジェクトの会話を元の場所に残し、最新の単独チャットを別にピン留めします。アカウントの切り替え時に所属を確認し、既存の順序、手動のピン留め、カスタムセクションを維持します。 [更新とアンインストール](./GUIDE.md#更新とアンインストール)

## ビルドとテスト

リポジトリのルートで Windows PowerShell を開き、順に実行します。出力先は `app\QuotaDesk（额度管家）.exe` です。テストには模擬データを使用し、実アカウント間の切り替えは対象外です。

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

## お問い合わせとフィードバック

- **商用ライセンス・提携**　[Telegram · @YingYingUu](https://t.me/YingYingUu) から管理者にご連絡ください。
- **不具合・ご要望**　[GitHub Issues](https://github.com/JackLumo/QuotaDesk/issues/new) にお寄せください。不具合の報告には再現手順と Windows、Codex、QuotaDesk のバージョンを添えてください。
- **セキュリティ**　[報告手順](./SECURITY.md)に従ってください。メールアドレス、認証情報、ログ全文、会話履歴は公開しないでください。

## ライセンスと商用利用

**[MIT + Commons Clause 1.0](../../LICENSE)**

個人利用、学習、研究、改変、社内利用は無料です。再配布時は著作権表示、MIT ライセンス、Commons Clause の条件を残してください。

そのままの転売、外観のみを変えた有償販売、価値の全部または大部分が本ソフトウェアの機能に由来する製品やサービスの第三者への有償提供には、別途許諾が必要です。商用ライセンスは[管理者にお問い合わせください](#お問い合わせとフィードバック)。

新条件は導入コミット以降に適用されます。以前の MIT 版の許諾は有効です。対象例は [v1.9.1](https://github.com/JackLumo/QuotaDesk/blob/v1.9.1/LICENSE) です。
