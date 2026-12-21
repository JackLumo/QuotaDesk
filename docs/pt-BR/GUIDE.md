# QuotaDesk 1.10.0 · Guia de uso

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <a href="../en/GUIDE.md">English</a> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <a href="../es/GUIDE.md">Español</a> · <strong>Português (Brasil)</strong></p>

[QuotaDesk](./README.md) · [Segurança e privacidade](./SECURITY.md) · [Guia de arquivos](./FILES.md)

Salve o trabalho e aguarde o término das tarefas antes de trocar de conta. A versão 1.10.0 usa as sessões locais existentes e consulta o índice em modo somente leitura. Os arquivos, as prévias, os caminhos, os vínculos com projetos e as conversas fixadas são preservados.

## Projetos locais e conversas recentes após a troca

Cada perfil salva sua própria barra lateral. A opção **本机任务 → 切换时补齐已有本机项目的侧栏记录** vem ativada. Com o Codex fechado, o QuotaDesk consulta os projetos locais registrados no índice compartilhado e completa apenas os itens de exibição ausentes no perfil de destino. Os nomes e a ordem existentes têm prioridade.

Desative a opção para manter intactas as configurações da barra lateral. Os grupos e as fixações são preservados. Você pode remover no Codex as fixações de versões anteriores. A troca não abre conversas nem envia mensagens.

O Codex controla a exibição. Confira os grupos recolhidos e os filtros de conta. Projetos remotos, na nuvem, em exclusão, sem pasta ou com conflitos são ignorados. A troca não recupera arquivos ausentes nem tarefas não salvas.

## Atualização e remoção

Para atualizar, feche o QuotaDesk, substitua o EXE e mantenha `%LOCALAPPDATA%\QuotaDesk`. Não é preciso alterar o Registro.

Para remover os perfis, salve o trabalho, feche o Codex e selecione **••• → 退出并移除** em cada conta. Podem restar pastas `removed-…`. Feche o QuotaDesk e remova o programa. Só exclua os dados restantes depois de confirmar que não há arquivos de trabalho, junções de diretórios ou links simbólicos. Se houver erros, pare. Preserve `%USERPROFILE%\.codex`, as sessões vinculadas e as outras credenciais do Windows.

Use apenas contas autorizadas a compartilhar o histórico. As junções de diretório são preservadas na troca. Se ainda houver tarefas que dependam delas ao remover a conta, o programa marca o perfil como removido na pasta original. Mantenha a pasta para poder abrir as tarefas.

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
| 刷新筛选结果 / 刷新全部 | Consulta as contas filtradas ou todas as contas pela internet. Também é possível atualizar uma linha. Até seis consultas de cota podem ocorrer ao mesmo tempo. As datas do Plus são consultadas separadamente. |
| 自动刷新 | Desativado por padrão. Escolha 1, 5, 10, 20, 30 ou 60 minutos. Após o primeiro intervalo, consulta todas as contas, inclusive as ocultas. Pula o ciclo se houver detalhes abertos, troca ou consulta em andamento. |

Ao abrir o aplicativo, você vê os últimos resultados salvos. Adicionar uma conta ou concluir uma troca gera uma consulta à conta de destino. Uma troca concluída ou atualização geral reinicia o temporizador. Cancelar não interrompe solicitações já enviadas.

A sincronização local vem ativada. Quando o Codex registra o uso correspondente à conta atual, a lista, os cartões e os detalhes abertos exibem os saldos e horários de renovação de 5 horas e 7 dias. O saldo de 5 horas pode cair enquanto o semanal continua em 100%. As outras contas, assinaturas e créditos dependem da atualização online.

A sincronização local não envia solicitações de rede. Ela monitora alterações, verifica arquivos recentes a cada 12 segundos e sessões antigas ativas a cada minuto, aproximadamente. Ao iniciar, lê o cache criptografado e confere os eventos válidos das últimas 6 horas desde a abertura da janela atual. Sem uma correspondência única, mantém os valores anteriores.

## Trocar de conta

Salve o trabalho e clique em **切换并重启**. A CLI confere a conta. Depois de verificar o processo e a janela ativa, o QuotaDesk solicita o encerramento com Ctrl+Q. Se necessário, saia pela bandeja do sistema. Você pode cancelar a espera. Sem confirmação de saída após cerca de um minuto, a troca é interrompida. Confira o e-mail e o espaço de trabalho após reiniciar. Para voltar ao perfil padrão, feche o Codex completamente e abra-o pelo menu Iniciar.

## Status e cobrança

**额度可查** indica que foi possível consultar a cota. **普通用量可用** confirma o uso normal. Em **用量受限**, confira o horário de renovação e os limites de gastos. Para **需登录** ou **续期冲突**, atualize a linha e autorize novamente se necessário. Um erro 401 ou 403 isolado não comprova suspensão. Para **账号已停用**, **已暂停** ou **已删除**, consulte os avisos oficiais. Se houver falha de rede, tente mais tarde.

**有重置卡** filtra as contas com créditos de redefinição. Zero indica saldo esgotado. Um traço indica dado indisponível. O QuotaDesk não usa esses créditos. O fim do período do Plus pode ser diferente da renovação ou da próxima cobrança. Confira os valores no canal de pagamento original.
