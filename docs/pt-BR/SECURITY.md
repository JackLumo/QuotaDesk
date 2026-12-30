# Segurança e privacidade

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <a href="../en/SECURITY.md">English</a> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <a href="../es/SECURITY.md">Español</a> · <strong>Português (Brasil)</strong></p>

[QuotaDesk](./README.md) · [Guia de uso](./GUIDE.md) · [Guia de arquivos](./FILES.md)

Salve seu trabalho e aguarde a conclusão das tarefas. O QuotaDesk solicita o encerramento normal do Codex. Após seis segundos, pode confirmar novamente a identidade do processo principal e forçar seu encerramento. Alterações não salvas podem ser perdidas. Você pode cancelar durante a espera.

As estatísticas leem sob demanda as sessões locais comuns e compactadas com Zstandard sem consultar a cobrança. O cache protegido pela DPAPI do Windows guarda até 160 ciclos de cota por conta para estimar o uso. A visualização somente leitura pode exibir mensagens e respostas privadas de outras contas do mesmo usuário do Windows.

A troca preserva projetos, conversas, prévias, itens fixados e configurações da barra lateral. As junções existentes são mantidas. Perfis sem junções continuam com histórico próprio. A opção antiga keep-projects.txt é ignorada.

**••• → 仅从列表移除** remove a linha e o cache de cota mesmo offline e preserva a autorização. **退出并移除** também solicita o logout pela CLI oficial após verificar a identidade. As duas opções preservam projetos e conversas.

Escolha **仅卸载此 EXE…** no menu da bandeja ou do logotipo e confira o caminho. Ao sair, só esse EXE será excluído. Outras cópias, downloads, atalhos, contas e conversas permanecem.

Nas versões anteriores, encerre o QuotaDesk e exclua somente o EXE antigo. Nunca exclua recursivamente %LOCALAPPDATA%\QuotaDesk ou %USERPROFILE%\.codex. As junções podem apontar para conversas originais. As credenciais do Windows são mantidas.

## Autorização e armazenamento

A autorização ocorre no site oficial com a CLI do Codex e o repositório de credenciais do Windows. Nunca compartilhe senhas, códigos, segredos de autenticação de dois fatores ou chaves de recuperação. As cotas são consultadas pela CLI. Para obter as datas do Plus, o aplicativo usa um token em memória em solicitações HTTPS somente de leitura a `chatgpt.com`.

O e-mail, os identificadores e os resultados ficam criptografados para o usuário atual do Windows. Outros programas executados pelo mesmo usuário podem ter acesso. Ao copiar um e-mail oculto, o endereço completo pode ficar no histórico da área de transferência.

## Sincronização e histórico

Os eventos locais não identificam a conta com segurança. O programa verifica a janela, o plano e os horários de renovação e ignora correspondências ambíguas. Cada leitura usa até 1 MiB do fim de cada arquivo alterado. Pode haver texto de conversas nesse trecho. A filtragem ocorre na memória, sem salvar, registrar ou transmitir as mensagens. Os saldos alterados e o horário local ficam no cache criptografado do usuário do Windows.

As junções de diretórios e o índice compartilhado podem dar acesso às conversas originais. Excluir ou arquivar uma conversa pode afetar o original. Continuar uma conversa pode enviar o contexto por outra conta. Evite compartilhar entre contas com limites de confidencialidade diferentes. Não envie nem exclua recursivamente as pastas abaixo. Use **断开本机历史目录联接** para desfazer as junções.

- `%LOCALAPPDATA%\QuotaDesk`
- `%USERPROFILE%\.codex`

Relate vulnerabilidades pelo canal privado do GitHub. Se ele não estiver disponível, peça um contato privado sem revelar detalhes sensíveis.
