<p align="center"><img src="../../app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="../../README.md">简体中文</a> · <a href="../en/README.md">English</a> · <a href="../ar/README.md">العربية</a> · <a href="../ja/README.md">日本語</a> · <a href="../es/README.md">Español</a> · <strong>Português (Brasil)</strong></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · <a href="../../LICENSE">MIT + Commons Clause 1.0</a></p>

Gerenciador de cotas do Codex para Windows. Acompanhe o saldo de várias contas nas janelas de 5 horas e 7 dias, os horários de renovação, as datas do Plus e os créditos de redefinição.

**[Baixar para Windows · 1.11.1 (ZIP)](https://github.com/JackLumo/QuotaDesk/releases/download/v1.11.1/QuotaDesk-1.11.1-Windows.zip)** · [SHA-256](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.11.1)

[Guia de uso](./GUIDE.md) · [Segurança e privacidade](./SECURITY.md) · [Guia de arquivos](./FILES.md) · [Contato](#contato-e-sugestões)

Você precisa do Codex da Microsoft Store, da CLI do Codex com assinatura oficial e do .NET Framework 4.8. O compartilhamento de histórico exige NTFS. A interface está em chinês simplificado. O guia explica os botões em português. Este projeto é independente da OpenAI.

**O executável não tem assinatura digital.** Confira o SHA-256 do ZIP na página da versão. Feche a versão anterior do QuotaDesk, extraia o arquivo e execute `QuotaDesk-1.11.1.exe`. Selecione **添加账号** para autorizar sua conta no site oficial.

> **Salve o trabalho. A troca reinicia o Codex com o perfil local escolhido sem esperar pelas tarefas ou consultas de cota. Após dois segundos, o QuotaDesk pode verificar de novo o processo principal e forçar o encerramento. Alterações não salvas podem ser perdidas.**

O **X** oculta o QuotaDesk na bandeja. Clique no ícone ou execute o EXE de novo para restaurar a janela. Para sair, clique com o botão direito no ícone ou use o logotipo no canto superior esquerdo e escolha **退出额度管家**.

Escolha **仅卸载此 EXE…** no menu da bandeja ou do logotipo e confira o caminho. Ao sair, só esse EXE será excluído. Outras cópias, downloads, atalhos, contas e conversas permanecem.

Por padrão, a sincronização local vem ativada e a atualização automática vem desativada. A conta é consultada uma vez ao ser adicionada. A troca cancela a atualização em andamento e não inicia outra. A troca bem-sucedida e a atualização manual completa reiniciam o temporizador.

![Lista de contas com cotas e horários de exemplo](../overview.png)

[Exibição em cartões](../cards.png) · [Detalhes da conta](../detail.png)

**1.11.1**　Remova contas da lista offline, mantenha o QuotaDesk na bandeja e desinstale apenas o EXE em execução. A troca preserva projetos, conversas e itens fixados.

## Compilação e testes

Execute os comandos no Windows PowerShell na raiz do repositório. O executável será gerado em `app\QuotaDesk（额度管家）.exe`. Os testes usam perfis simulados e não cobrem a troca completa entre contas reais.

A compilação verifica os pacotes do NuGet com SHA-256 e incorpora as bibliotecas ao EXE. **QuotaDesk-1.11.1-source.zip** inclui os pacotes para compilar offline.

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

## Contato e sugestões

- **Licenciamento comercial e parcerias** Fale com o responsável pelo projeto no [Telegram · @YingYingUu](https://t.me/YingYingUu).
- **Erros e sugestões** [Abra uma issue no GitHub](https://github.com/JackLumo/QuotaDesk/issues/new). Ao relatar um erro, inclua os passos para reproduzi-lo e as versões do Windows, do Codex e do QuotaDesk.
- **Segurança** Siga a [política de segurança](./SECURITY.md). Não publique endereços de e-mail, credenciais, registros completos ou conversas.

## Licença e uso comercial

**[MIT + Commons Clause 1.0](../../LICENSE)**

O uso pessoal, o estudo, a pesquisa, a modificação e o uso interno por empresas são gratuitos. Ao redistribuir, mantenha o aviso de direitos autorais, a licença MIT e a condição Commons Clause.

É necessária uma autorização separada para a revenda direta, a venda de cópias com alterações apenas visuais e a oferta a terceiros, mediante pagamento ou outra contrapartida, de produtos ou serviços cujo valor derive integralmente ou em grande parte das funções deste software. Para licenciamento comercial, [entre em contato com o responsável pelo projeto](#contato-e-sugestões).

A condição vale a partir do commit que a introduziu. As versões anteriores sob a licença MIT mantêm os termos originais, inclusive [v1.9.1](https://github.com/JackLumo/QuotaDesk/blob/v1.9.1/LICENSE).
