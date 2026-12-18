# QuotaDesk 1.9.2 · Guia de uso

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <a href="../en/GUIDE.md">English</a> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <a href="../es/GUIDE.md">Español</a> · <strong>Português (Brasil)</strong></p>

[QuotaDesk](./README.md) · [Segurança e privacidade](./SECURITY.md) · [Guia de arquivos](./FILES.md)

A versão 1.9.2 verifica as sessões antes de reiniciar. Confere caminho, nome e ID antes de corrigir o caminho no índice compartilhado sem alterar a conversa. A sincronização local pode recuperar eventos dos últimos 90 segundos e corrigir a previsão de renovação quando a outra janela identifica uma única conta. Se ambos os períodos começarem juntos, são verificados o horário de abertura, a consulta e os conflitos entre contas.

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

## Trocar de conta

Salve o trabalho e selecione **切换并重启**. A CLI confere a identidade de destino. Se o Codex continuar aberto após três segundos, o QuotaDesk poderá encerrar o processo à força depois de verificar a identidade dele novamente. Se não puder confirmar o encerramento, a troca será cancelada. Confira o e-mail e o espaço de trabalho após a reinicialização. Para voltar ao perfil padrão, feche o Codex completamente e abra-o pelo menu Iniciar.

## Status e cobrança

**额度可查** indica que foi possível consultar a cota. **普通用量可用** confirma o uso normal. Em **用量受限**, confira o horário de renovação e os limites de gastos. Para **需登录** ou **续期冲突**, atualize a linha e autorize novamente se necessário. Um erro 401 ou 403 isolado não comprova suspensão. Para **账号已停用**, **已暂停** ou **已删除**, consulte os avisos oficiais. Se houver falha de rede, tente mais tarde.

**有重置卡** filtra as contas com créditos de redefinição. Zero indica saldo esgotado. Um traço indica dado indisponível. O QuotaDesk não usa esses créditos. O fim do período do Plus pode ser diferente da renovação ou da próxima cobrança. Confira os valores no canal de pagamento original.
