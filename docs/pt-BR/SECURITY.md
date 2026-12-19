# Segurança e privacidade

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <a href="../en/SECURITY.md">English</a> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <a href="../es/SECURITY.md">Español</a> · <strong>Português (Brasil)</strong></p>

[QuotaDesk](./README.md) · [Guia de uso](./GUIDE.md) · [Guia de arquivos](./FILES.md)

A versão 1.9.5 confere IDs e arquivos das tarefas recentes. Corrige caminhos verificados e preenche prévias vazias no índice compartilhado, preservando conversas, contas de origem e projetos. A sincronização local pode recuperar eventos dos últimos 90 segundos.

A verificação de projetos vem ativada e a opção é salva em `%LOCALAPPDATA%\QuotaDesk\keep-projects.txt`. Com o Codex fechado, o programa completa a lista local, a ordem, o mapeamento de IDs e os vínculos no perfil de destino. Antes de gravar, o Windows protege os valores anteriores dos campos alterados para o usuário atual e os salva em `quotadesk-projects.bak` nesse perfil. Use apenas onde for permitido compartilhar nomes, caminhos e títulos. As permissões não mudam. Projetos remotos e na nuvem permanecem separados.

A fixação automática vem ativada. `%LOCALAPPDATA%\QuotaDesk\sidebar-pin.txt` guarda a preferência e, se houver uma tarefa fixada pelo programa, seu ID, horário e posição. A barra lateral local compartilhada pode mostrar o título. As mensagens, a autoria e os filtros por conta são preservados. Só use o recurso se puder compartilhar o histórico. Após desinstalar, você pode desafixar a tarefa no Codex.

## Autorização e armazenamento

A autorização ocorre no site oficial com a CLI do Codex e o repositório de credenciais do Windows. Nunca compartilhe senhas, códigos, segredos de autenticação de dois fatores ou chaves de recuperação. As cotas são consultadas pela CLI. Para obter as datas do Plus, o aplicativo usa um token em memória em solicitações HTTPS somente de leitura a `chatgpt.com`.

O e-mail, os identificadores e os resultados ficam criptografados para o usuário atual do Windows. Outros programas executados pelo mesmo usuário podem ter acesso. Ao copiar um e-mail oculto, o endereço completo pode ficar no histórico da área de transferência.

## Sincronização e histórico

A sincronização local começa ativada. Ela lê até os últimos 128 KiB de arquivos de sessão alterados. Esses dados podem incluir trechos de conversas. O recurso filtra eventos de uso em memória sem armazenar, registrar ou transmitir o texto. A correspondência entre janela, plano e horário de renovação não autentica a conta. A atualização periódica pela rede começa desativada. O aplicativo faz uma consulta após adicionar uma conta ou concluir a troca.

As junções de diretórios e o índice compartilhado podem dar acesso às conversas originais. Excluir ou arquivar uma conversa pode afetar o original. Continuar uma conversa pode enviar o contexto por outra conta. Evite compartilhar entre contas com limites de confidencialidade diferentes. Não envie nem exclua recursivamente as pastas abaixo. Use **断开本机历史目录联接** para desfazer as junções.

- `%LOCALAPPDATA%\QuotaDesk`
- `%USERPROFILE%\.codex`

Relate vulnerabilidades pelo canal privado do GitHub. Se ele não estiver disponível, peça um contato privado sem revelar detalhes sensíveis.
