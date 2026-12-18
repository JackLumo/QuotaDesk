<p align="center"><img src="./app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ar.md">العربية</a> · <a href="./README.ja.md">日本語</a> · <a href="./README.es.md">Español</a> · <strong>Português (Brasil)</strong></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · MIT</p>

Gerenciador de cotas do Codex para Windows. Acompanhe o saldo de várias contas nas janelas de 5 horas e 7 dias, os horários de renovação, as datas do Plus e os créditos de redefinição.

**[Baixar para Windows · 1.9.1 (ZIP)](https://github.com/JackLumo/QuotaDesk/releases/download/v1.9.1/QuotaDesk-1.9.1-Windows.zip)** · [SHA-256](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.9.1)

[Guia de uso](./User-Guide-1.9.1.pt-BR.md) · [Segurança e privacidade](./SECURITY.pt-BR.md) · [Guia de arquivos](./docs/FILES.pt-BR.md)

Você precisa do Codex da Microsoft Store, da CLI do Codex com assinatura oficial e do .NET Framework 4.8. O compartilhamento de histórico exige NTFS. A interface está em chinês simplificado. O guia explica os botões em português. Este projeto é independente da OpenAI.

**O executável não tem assinatura digital.** Confira o SHA-256 do ZIP na página da versão. Feche a versão anterior do QuotaDesk, extraia o arquivo e execute `QuotaDesk（额度管家）.exe`. Selecione **添加账号** para autorizar sua conta no site oficial.

> **Salve seu trabalho antes de trocar de conta.** 切换并重启 fecha e reinicia o Codex sem pedir confirmação. O fechamento pode ser forçado. Continuar uma conversa pode enviar o contexto anterior pela nova conta. Use o recurso apenas entre contas que possam compartilhar o histórico.

A sincronização local vem ativada e atualiza a conta identificada sem tráfego adicional. A atualização automática pela internet vem desativada. Ao adicionar uma conta ou concluir uma troca, o aplicativo consulta a conta de destino uma vez.

![Lista de contas com cotas e horários de exemplo](./docs/overview.png)

[Exibição em cartões](./docs/cards.png) · [Detalhes da conta](./docs/detail.png)

## Compilação e testes

Execute os comandos no Windows PowerShell na raiz do repositório. O executável será gerado em `app\QuotaDesk（额度管家）.exe`. Os testes usam perfis simulados e não cobrem a troca completa entre contas reais.

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

[Relatar um problema](https://github.com/JackLumo/QuotaDesk/issues/new) · [MIT](./LICENSE)

Remova endereços de e-mail, credenciais, registros e conversas. Ao redistribuir o programa, mantenha o aviso de direitos autorais e a licença.
