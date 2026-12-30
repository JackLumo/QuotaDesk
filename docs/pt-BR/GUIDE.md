# QuotaDesk 1.11.1 · Guia de uso

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <a href="../en/GUIDE.md">English</a> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <a href="../es/GUIDE.md">Español</a> · <strong>Português (Brasil)</strong></p>

[QuotaDesk](./README.md) · [Segurança e privacidade](./SECURITY.md) · [Guia de arquivos](./FILES.md)

Salve o trabalho. A troca reinicia o Codex com o perfil local escolhido sem esperar pelas tarefas ou consultas de cota. Após dois segundos, o QuotaDesk pode verificar de novo o processo principal e forçar o encerramento. Alterações não salvas podem ser perdidas.

## Projetos locais e conversas recentes após a troca

A troca preserva projetos, conversas, prévias, itens fixados e configurações da barra lateral. As junções existentes são mantidas. Perfis sem junções continuam com histórico próprio. A opção antiga keep-projects.txt é ignorada.

Em um perfil independente, abra **本机任务** ou **Token 统计** para consultar o histórico atual ou o padrão (**默认历史**). Só a exibição muda. O Codex pode filtrar a barra lateral por conta ou espaço de trabalho.

O **X** oculta o QuotaDesk na bandeja. Clique no ícone ou execute o EXE de novo para restaurar a janela. Para sair, clique com o botão direito no ícone ou use o logotipo no canto superior esquerdo e escolha **退出额度管家**.

**••• → 仅从列表移除** remove a linha e o cache de cota mesmo offline e preserva a autorização. **退出并移除** também solicita o logout pela CLI oficial após verificar a identidade. As duas opções preservam projetos e conversas.

## Atualização e remoção

Para atualizar, feche o QuotaDesk, substitua o EXE e mantenha `%LOCALAPPDATA%\QuotaDesk`. Não é preciso alterar o Registro.

Escolha **仅卸载此 EXE…** no menu da bandeja ou do logotipo e confira o caminho. Ao sair, só esse EXE será excluído. Outras cópias, downloads, atalhos, contas e conversas permanecem.

Nas versões anteriores, encerre o QuotaDesk e exclua somente o EXE antigo. Nunca exclua recursivamente %LOCALAPPDATA%\QuotaDesk ou %USERPROFILE%\.codex. As junções podem apontar para conversas originais. As credenciais do Windows são mantidas.

Confira a conta de destino e, após reiniciar o Codex, verifique o e-mail e o espaço de trabalho.

## Histórico local e consumo de tokens

Em **本机任务**, pesquise por título ou projeto. Marque **含归档** para incluir conversas arquivadas. O filtro de conta do Codex pode ocultar conversas na barra lateral. **只读查看** mostra o texto em cache, que pode estar incompleto. **在 Codex 打开** envia o identificador original ao Codex, que decide se a conversa pode continuar. **复制排查结果** copia apenas a versão, o estado e as contagens.

Em **Token 统计**, selecione **清空选择** e marque as contas. **本机全部** inclui o uso sem identificação e **全选账号** o exclui. **分模型查看** mostra o consumo por modelo no período escolhido. A atribuição por ciclo de cota é aproximada. Agrupar pelo criador atribui toda a conversa à conta original. A estimativa em USD usa os [preços padrão de texto](https://developers.openai.com/api/docs/pricing) de entrada, cache e saída. O valor da fatura pode variar.

## Primeiros passos

Feche a versão anterior e abra o programa extraído. Ele dispensa privilégios de administrador e normalmente mantém os perfis e resultados anteriores. **添加账号** abre a página oficial de autorização. **连续授权** permite autorizar uma conta por vez. Para entrar novamente, selecione **重新授权** no menu da linha.

## Como ler o painel

- Clique no avatar, no e-mail, no nome ou em **账号详情** para ver os detalhes. Clique em uma barra ou horário para destacar a janela de 5 horas ou 7 dias. Os horários seguem o fuso do Windows. Os detalhes incluem o ano. Pressione Esc para fechar.
- O monitor verde **当前窗口** indica que a janela local corresponde ao perfil. Confira a identidade no Codex. **低额度** exibe contas disponíveis com 20% ou menos em uma das janelas.
- Use Ctrl + K para buscar por e-mail, número, plano ou espaço de trabalho. **全部账号** limpa os filtros. Ao lado da busca, alterne entre lista e cartões. Clique no cabeçalho para ordenar.

## Atualizações

| Controle | Funcionamento |
| --- | --- |
| 本地同步 | Ativado por padrão. Lê eventos locais sem tráfego adicional e atualiza apenas as cotas e horários da janela identificada. Passe o mouse sobre 等待 para saber o motivo da espera. |
| 刷新筛选结果 / 刷新全部 | Consulta as contas filtradas ou todas as contas pela internet. Também é possível atualizar uma linha. Até três consultas de cota podem ocorrer ao mesmo tempo. As datas do Plus são consultadas separadamente. |
| 自动刷新 | Desativado por padrão. Escolha 1, 5, 10, 20, 30 ou 60 minutos. Após o primeiro intervalo, consulta todas as contas, inclusive as ocultas. Pula o ciclo se houver detalhes abertos, troca ou consulta em andamento. |

A conta é consultada uma vez ao ser adicionada. A troca cancela a atualização em andamento e não inicia outra. A troca bem-sucedida e a atualização manual completa reiniciam o temporizador.

Se o tempo se esgotar, as atualizações manuais e programadas fazem mais uma tentativa. Quando disponível, o último resultado da mesma conta aparece com o horário. Atualize uma linha por vez para ver as datas de validade dos cartões de redefinição.

A sincronização local vem ativada. Quando o Codex registra o uso correspondente à conta atual, a lista, os cartões e os detalhes abertos exibem os saldos e horários de renovação de 5 horas e 7 dias. O saldo de 5 horas pode cair enquanto o semanal continua em 100%. As outras contas, assinaturas e créditos dependem da atualização online.

A sincronização local não envia solicitações de rede. Ela monitora alterações, verifica arquivos recentes a cada 12 segundos e sessões antigas ativas a cada minuto, aproximadamente. Ao iniciar, lê o cache criptografado e confere os eventos válidos das últimas 6 horas desde a abertura da janela atual. Sem uma correspondência única, mantém os valores anteriores.

## Trocar de conta

**切换并重启**　Salve o trabalho. A troca reinicia o Codex com o perfil local escolhido sem esperar pelas tarefas ou consultas de cota. Após dois segundos, o QuotaDesk pode verificar de novo o processo principal e forçar o encerramento. Alterações não salvas podem ser perdidas.

## Status e cobrança

**额度可查** indica que foi possível consultar a cota. **普通用量可用** confirma o uso normal. Em **用量受限**, confira o horário de renovação e os limites de gastos. Para **需登录** ou **续期冲突**, atualize a linha e autorize novamente se necessário. Um erro 401 ou 403 isolado não comprova suspensão. Para **账号已停用**, **已暂停** ou **已删除**, consulte os avisos oficiais. Se houver falha de rede, tente mais tarde.

**有重置卡** filtra as contas com créditos de redefinição. Zero indica saldo esgotado. Um traço indica dado indisponível. O QuotaDesk não usa esses créditos. O fim do período do Plus pode ser diferente da renovação ou da próxima cobrança. Confira os valores no canal de pagamento original.
