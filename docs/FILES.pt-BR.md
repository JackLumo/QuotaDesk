<p align="center" dir="ltr"><a href="./FILES.md">简体中文</a> · <a href="./FILES.en.md">English</a> · <a href="./FILES.ar.md">العربية</a> · <a href="./FILES.ja.md">日本語</a> · <a href="./FILES.es.md">Español</a> · <strong>Português (Brasil)</strong></p>

# Guia de arquivos · QuotaDesk

[Visão geral](../README.pt-BR.md) · [Guia de uso](../User-Guide-1.9.1.pt-BR.md) · [Segurança e privacidade](../SECURITY.pt-BR.md)

## Raiz

| Arquivo | Função |
| --- | --- |
| [README.md](../README.md) | Visão geral · 简体中文 |
| [README.en.md](../README.en.md) | Visão geral · English |
| [README.ar.md](../README.ar.md) | Visão geral · العربية |
| [README.ja.md](../README.ja.md) | Visão geral · 日本語 |
| [README.es.md](../README.es.md) | Visão geral · Español |
| [README.pt-BR.md](../README.pt-BR.md) | Visão geral · Português (Brasil) |
| [使用说明-1.9.1.md](../使用说明-1.9.1.md) | Guia de uso · 简体中文 |
| [User-Guide-1.9.1.en.md](../User-Guide-1.9.1.en.md) | Guia de uso · English |
| [User-Guide-1.9.1.ar.md](../User-Guide-1.9.1.ar.md) | Guia de uso · العربية |
| [User-Guide-1.9.1.ja.md](../User-Guide-1.9.1.ja.md) | Guia de uso · 日本語 |
| [User-Guide-1.9.1.es.md](../User-Guide-1.9.1.es.md) | Guia de uso · Español |
| [User-Guide-1.9.1.pt-BR.md](../User-Guide-1.9.1.pt-BR.md) | Guia de uso · Português (Brasil) |
| [SECURITY.md](../SECURITY.md) | Segurança e privacidade · 简体中文 |
| [SECURITY.en.md](../SECURITY.en.md) | Segurança e privacidade · English |
| [SECURITY.ar.md](../SECURITY.ar.md) | Segurança e privacidade · العربية |
| [SECURITY.ja.md](../SECURITY.ja.md) | Segurança e privacidade · 日本語 |
| [SECURITY.es.md](../SECURITY.es.md) | Segurança e privacidade · Español |
| [SECURITY.pt-BR.md](../SECURITY.pt-BR.md) | Segurança e privacidade · Português (Brasil) |
| [LICENSE](../LICENSE) | Licença MIT e direitos autorais |
| [.gitignore](../.gitignore) | Exclusão de dados privados e arquivos gerados |

## Janela e controles

| Arquivo | Função |
| --- | --- |
| [app/Desk.xaml](../app/Desk.xaml) | Layout e estilos da janela WPF |
| [app/Desk.cs](../app/Desk.cs) | Inicialização, contas e consultas |
| [app/Views.cs](../app/Views.cs) | Lista, cartões, filtros e detalhes |
| [app/Sky.cs](../app/Sky.cs) | Recursos visuais e identificação da janela |

## Cotas e assinatura

| Arquivo | Função |
| --- | --- |
| [app/Bridge.cs](../app/Bridge.cs) | Verificação da CLI e comunicação |
| [app/Quota.cs](../app/Quota.cs) | Leitura de cotas e cache |
| [app/Diagnosis.cs](../app/Diagnosis.cs) | Diagnóstico de erros e status |
| [app/Subscription.cs](../app/Subscription.cs) | Datas do Plus e de cobrança |
| [app/Resets.cs](../app/Resets.cs) | Créditos de redefinição e validade |
| [app/LiveUsage.cs](../app/LiveUsage.cs) | Leitura e associação de eventos locais |
| [app/LivePanel.cs](../app/LivePanel.cs) | Aplicação de eventos ao painel |
| [app/RefreshSettings.cs](../app/RefreshSettings.cs) | Intervalos e atualização após a troca |

## Contas e histórico

| Arquivo | Função |
| --- | --- |
| [app/Desktop.cs](../app/Desktop.cs) | Verificação do processo e da hora de início |
| [app/Switch.cs](../app/Switch.cs) | Troca de conta e recuperação |
| [app/WindowsHost.cs](../app/WindowsHost.cs) | Detecção e inicialização do cliente Windows |
| [app/AutoClose.cs](../app/AutoClose.cs) | Verificação antes do encerramento forçado |
| [app/SharedHistory.cs](../app/SharedHistory.cs) | Gerenciamento das junções do histórico |

## Compilação e recursos

| Arquivo | Função |
| --- | --- |
| [app/build.ps1](../app/build.ps1) | Compilação e inclusão de recursos |
| [app/MakeIcon.cs](../app/MakeIcon.cs) | Geração de ícones em vários tamanhos |
| [app/QuotaDesk.png](../app/QuotaDesk.png) | Imagem original do ícone |
| [app/Icons.svg](../app/Icons.svg) | Ícones de ações e status |
| [app/Lake.png](../app/Lake.png) | Fundo do lago |
| [app/Balloon.png](../app/Balloon.png) | Ilustração do balão |

## Testes

| Arquivo | Função |
| --- | --- |
| [qa/check.ps1](../qa/check.ps1) | Compilação e execução de testes |
| [qa/test.cs](../qa/test.cs) | Cotas, cache e diagnóstico |
| [qa/uitests.cs](../qa/uitests.cs) | Interface, sincronização e temporizador |
| [qa/switchtests.cs](../qa/switchtests.cs) | Simulação de trocas e recuperação |
| [qa/closetests.cs](../qa/closetests.cs) | Testes de encerramento de processos |
| [qa/historytests.cs](../qa/historytests.cs) | Verificação de junções de diretórios |

## Guias e capturas

| Arquivo | Função |
| --- | --- |
| [docs/FILES.md](../docs/FILES.md) | Guia de arquivos · 简体中文 |
| [docs/FILES.en.md](../docs/FILES.en.md) | Guia de arquivos · English |
| [docs/FILES.ar.md](../docs/FILES.ar.md) | Guia de arquivos · العربية |
| [docs/FILES.ja.md](../docs/FILES.ja.md) | Guia de arquivos · 日本語 |
| [docs/FILES.es.md](../docs/FILES.es.md) | Guia de arquivos · Español |
| [docs/FILES.pt-BR.md](../docs/FILES.pt-BR.md) | Guia de arquivos · Português (Brasil) |
| [docs/overview.png](../docs/overview.png) | Exemplo da lista de contas |
| [docs/cards.png](../docs/cards.png) | Exemplo dos cartões |
| [docs/detail.png](../docs/detail.png) | Exemplo de detalhes da conta |
