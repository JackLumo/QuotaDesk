<p align="center" dir="ltr"><a href="../zh-CN/FILES.md">简体中文</a> · <a href="../en/FILES.md">English</a> · <a href="../ar/FILES.md">العربية</a> · <a href="../ja/FILES.md">日本語</a> · <a href="../es/FILES.md">Español</a> · <strong>Português (Brasil)</strong></p>

# Guia de arquivos · QuotaDesk

[Visão geral](./README.md) · [Guia de uso](./GUIDE.md) · [Segurança e privacidade](./SECURITY.md)

## Raiz

| Arquivo | Função |
| --- | --- |
| [LICENSE](../../LICENSE) | Licença MIT + Commons Clause 1.0 e direitos autorais |
| [.gitignore](../../.gitignore) | Exclusão de dados privados e arquivos gerados |

## Janela e controles

| Arquivo | Função |
| --- | --- |
| [app/Desk.xaml](../../app/Desk.xaml) | Layout e estilos da janela WPF |
| [app/Desk.cs](../../app/Desk.cs) | Inicialização, contas e consultas |
| [app/AppTray.cs](../../app/AppTray.cs) | Gerencia o ícone, a janela, os menus e a saída. |
| [app/Uninstall.cs](../../app/Uninstall.cs) | Verifica o EXE em execução e prepara a remoção. |
| [app/Uninstall.ps1](../../app/Uninstall.ps1) | Comando integrado que exclui apenas o EXE verificado após a saída. |
| [app/Views.cs](../../app/Views.cs) | Lista, cartões, filtros e detalhes |
| [app/Sky.cs](../../app/Sky.cs) | Recursos visuais e identificação da janela |

## Cotas e assinatura

| Arquivo | Função |
| --- | --- |
| [app/Bridge.cs](../../app/Bridge.cs) | Verificação da CLI e comunicação |
| [app/Quota.cs](../../app/Quota.cs) | Leitura de cotas e cache |
| [app/Diagnosis.cs](../../app/Diagnosis.cs) | Diagnóstico de erros e status |
| [app/Subscription.cs](../../app/Subscription.cs) | Datas do Plus e de cobrança |
| [app/Resets.cs](../../app/Resets.cs) | Créditos de redefinição e validade |
| [app/LiveUsage.cs](../../app/LiveUsage.cs) | Leitura e associação de eventos locais |
| [app/LivePanel.cs](../../app/LivePanel.cs) | Aplicação de eventos ao painel |
| [app/TokenReader.cs](../../app/TokenReader.cs) | Leitura de eventos de consumo sem duplicidade. |
| [app/TokenUsage.cs](../../app/TokenUsage.cs) | Totais e estimativa de custo da API. |
| [app/TokenPanel.cs](../../app/TokenPanel.cs) | Seleção de contas, datas e modelos. |
| [app/RefreshSettings.cs](../../app/RefreshSettings.cs) | Configura o intervalo e reinicia o temporizador após a troca. |

## Contas e histórico

| Arquivo | Função |
| --- | --- |
| [app/Desktop.cs](../../app/Desktop.cs) | Verificação do processo e da hora de início |
| [app/Switch.cs](../../app/Switch.cs) | Troca de conta e recuperação |
| [app/WindowsHost.cs](../../app/WindowsHost.cs) | Detecção e inicialização do cliente Windows |
| [app/AutoClose.cs](../../app/AutoClose.cs) | Solicita saída normal e confere o processo antes de forçar o encerramento. Permite cancelar. |
| [app/SharedHistory.cs](../../app/SharedHistory.cs) | Valida caminhos e desfaz junções antigas sem uso apenas a pedido do usuário. |
| [app/SessionIndex.cs](../../app/SessionIndex.cs) | Abre o índice em modo somente leitura e verifica caminhos e cabeçalhos. |
| [app/TaskHistory.cs](../../app/TaskHistory.cs) | Lista tarefas recentes e verifica arquivos e prévias ausentes. |
| [app/TaskPanel.cs](../../app/TaskPanel.cs) | Mostra tarefas locais sob demanda e gera um diagnóstico sem dados da conta ou da conversa. |
| [app/LocalLibrary.cs](../../app/LocalLibrary.cs) | Projetos locais e texto em cache. |
| [app/LibraryPanel.cs](../../app/LibraryPanel.cs) | Pesquisa de tarefas e leitura de texto local. |
| [app/CompressedHistory.cs](../../app/CompressedHistory.cs) | Leitura em memória de sessões compactadas. |
| [app/ProjectHistory.cs](../../app/ProjectHistory.cs) | Lê IDs, caminhos e vínculos de conversas. |
| [app/ProjectSettings.cs](../../app/ProjectSettings.cs) | Lê configurações de projetos em SQLite e JSON antigo. |
| [app/Sidebar.cs](../../app/Sidebar.cs) | Verifica o histórico e protege junções em uso. |

## Compilação e recursos

| Arquivo | Função |
| --- | --- |
| [app/build.ps1](../../app/build.ps1) | Compilação e inclusão de recursos |
| [app/dependencies.ps1](../../app/dependencies.ps1) | Verificação e inclusão das dependências. |
| [app/THIRD-PARTY-NOTICES.txt](../../app/THIRD-PARTY-NOTICES.txt) | Licenças e avisos de terceiros. |
| [app/MakeIcon.cs](../../app/MakeIcon.cs) | Geração de ícones em vários tamanhos |
| [app/QuotaDesk.png](../../app/QuotaDesk.png) | Imagem original do ícone |
| [app/Icons.svg](../../app/Icons.svg) | Ícones de ações e status |
| [app/Lake.png](../../app/Lake.png) | Fundo do lago |
| [app/Balloon.png](../../app/Balloon.png) | Ilustração do balão |

## Testes

| Arquivo | Função |
| --- | --- |
| [qa/check.ps1](../../qa/check.ps1) | Compilação e execução de testes |
| [qa/test.cs](../../qa/test.cs) | Cotas, cache e diagnóstico |
| [qa/tokentests.cs](../../qa/tokentests.cs) | Testes de totais, atribuição, compactação e preços. |
| [qa/uitests.cs](../../qa/uitests.cs) | Interface, sincronização e temporizador |
| [qa/switchtests.cs](../../qa/switchtests.cs) | Testa a troca local, o cancelamento e a recuperação. |
| [qa/offlinetests.cs](../../qa/offlinetests.cs) | Testa o tempo limite, a nova tentativa e a troca durante uma consulta travada. |
| [qa/removaltests.cs](../../qa/removaltests.cs) | Testa remoção offline, identidade e preservação de dados. |
| [qa/traytests.cs](../../qa/traytests.cs) | Testa a bandeja e a remoção de um EXE temporário. |
| [qa/closetests.cs](../../qa/closetests.cs) | Testes de encerramento de processos |
| [qa/historytests.cs](../../qa/historytests.cs) | Verificação de junções de diretórios |
| [qa/sidebartests.cs](../../qa/sidebartests.cs) | Compara o índice, os vínculos de projeto e as fixações manuais. |
| [qa/projecttests.cs](../../qa/projecttests.cs) | Testa pastas compartilhadas, trocas repetidas, proteção de configurações e a lista nativa. |

## Guias e capturas

| Arquivo | Função |
| --- | --- |
| [docs/overview.png](../overview.png) | Exemplo da lista de contas |
| [docs/cards.png](../cards.png) | Exemplo dos cartões |
| [docs/detail.png](../detail.png) | Exemplo de detalhes da conta |
| [docs/token-usage.png](../token-usage.png) | Uso de tokens com contas fictícias. |

## Documentação por idioma

| Arquivo | Função |
| --- | --- |
| [README.md](../../README.md) | Visão geral · 简体中文 |
| [SECURITY.md](../../SECURITY.md) | Segurança e privacidade · 简体中文 |
| [docs/ar/FILES.md](../ar/FILES.md) | Guia de arquivos · العربية |
| [docs/ar/GUIDE.md](../ar/GUIDE.md) | Guia de uso · العربية |
| [docs/ar/README.md](../ar/README.md) | Visão geral · العربية |
| [docs/ar/SECURITY.md](../ar/SECURITY.md) | Segurança e privacidade · العربية |
| [docs/en/FILES.md](../en/FILES.md) | Guia de arquivos · English |
| [docs/en/GUIDE.md](../en/GUIDE.md) | Guia de uso · English |
| [docs/en/README.md](../en/README.md) | Visão geral · English |
| [docs/en/SECURITY.md](../en/SECURITY.md) | Segurança e privacidade · English |
| [docs/es/FILES.md](../es/FILES.md) | Guia de arquivos · Español |
| [docs/es/GUIDE.md](../es/GUIDE.md) | Guia de uso · Español |
| [docs/es/README.md](../es/README.md) | Visão geral · Español |
| [docs/es/SECURITY.md](../es/SECURITY.md) | Segurança e privacidade · Español |
| [docs/ja/FILES.md](../ja/FILES.md) | Guia de arquivos · 日本語 |
| [docs/ja/GUIDE.md](../ja/GUIDE.md) | Guia de uso · 日本語 |
| [docs/ja/README.md](../ja/README.md) | Visão geral · 日本語 |
| [docs/ja/SECURITY.md](../ja/SECURITY.md) | Segurança e privacidade · 日本語 |
| [docs/pt-BR/FILES.md](./FILES.md) | Guia de arquivos · Português (Brasil) |
| [docs/pt-BR/GUIDE.md](./GUIDE.md) | Guia de uso · Português (Brasil) |
| [docs/pt-BR/README.md](./README.md) | Visão geral · Português (Brasil) |
| [docs/pt-BR/SECURITY.md](./SECURITY.md) | Segurança e privacidade · Português (Brasil) |
| [docs/zh-CN/FILES.md](../zh-CN/FILES.md) | Guia de arquivos · 简体中文 |
| [docs/zh-CN/GUIDE.md](../zh-CN/GUIDE.md) | Guia de uso · 简体中文 |
