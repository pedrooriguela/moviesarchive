# Perfil, personalização e privacidade por seção

Regras de visibilidade do perfil (Pública, Privada ou Particular, seção por seção) e o que mudou no login e no cadastro. As regras de seguir, pedidos e bloqueio estão em [social.md](social.md).

Para subir esta versão, aplique os scripts 10, 11 e 12 nessa ordem **antes de reiniciar a API**. O atualizador já inclui os três. No DBeaver, execute cada arquivo inteiro como script. Não use `schema.sql` para atualizar o banco compartilhado: ele descreve uma instalação nova.

Na conversão inicial, os controles antigos de visibilidade que estavam desativados passam a **Particular**. Os ativados recebem o novo padrão da seção; configurações novas também recebem o padrão. A conversão acontece apenas quando cada coluna nova é criada: reexecutar o script não redefine escolhas de privacidade já salvas. As flags antigas ficam no banco para compatibilidade, mas a API atual usa as colunas `*Visibility`.

| Seção | Padrão |
|---|---|
| Foto, capa e biografia | Pública |
| Gêneros favoritos, avaliações, listas, atividade | Privada |
| Seguidores, Seguindo e Membro desde | Privada, sob uma configuração compartilhada |
| Aniversário e watchlist | Particular |

**Pública** permite acesso a pessoas autenticadas. **Privada** permite acesso ao dono e aos seguidores aprovados; os demais veem a aba com a mensagem “Conteúdo Privado”. **Particular** permite acesso apenas ao dono; para visitantes, a aba apresenta o estado vazio normal e seu contador não aparece. Contadores de seções Públicas ou Privadas continuam visíveis, mesmo quando o visitante não pode abrir seu conteúdo. Restrições de idade ocultam o conteúdo de avaliações, preservando sua contagem.

Uma seção Privada torna o perfil geral Privado. Sem seções Privadas e com alguma Pública, ele fica Público; nesse modo, as opções individuais são apenas Público ou Particular. Se todas as seções forem Particulares, o perfil geral fica Particular: seguir é imediato, sem liberar conteúdo ou contadores. O seletor geral fica desabilitado, com uma observação explicando que é necessário alterar uma seção para Público ou Privado para sair desse estado. Ao alterar uma seção, as demais escolhas são preservadas. Ao trocar manualmente a privacidade geral, as seções não Particulares recebem o padrão do modo escolhido: todas Públicas no modo Público; os padrões da tabela no modo Privado. Seções Particulares permanecem Particulares nos dois casos.

O estado geral Particular é calculado pelas visibilidades já armazenadas; este ajuste não exige nova coluna nem nova migração no banco. `IsPrivate` continua indicando somente a necessidade de aprovação para seguir, enquanto `profileState` nas preferências distingue os três estados gerais.

Se a troca para Privado não produzir nenhuma seção Privada com os padrões disponíveis, a tela pede: “Escolha uma seção Pública para tornar Privada.” Só seções atualmente Públicas aparecem na escolha. Cancelar mantém o formulário como estava; confirmar altera o rascunho, que será gravado em **Salvar alterações**. Durante o salvamento da Personalização, seus controles ficam temporariamente desabilitados.

Listas e watchlist também precisam estar marcadas individualmente como públicas para serem vistas por terceiros; o controle da seção não torna uma lista privada pública. A watchlist pública entra no contador de listas públicas quando sua visibilidade permite exibir a contagem. “Exibir capas nas listas” e “Mostrar prévia da watchlist” são opções de aparência e não concedem acesso ao conteúdo.

Os atalhos laterais de tema e tamanho do texto salvam apenas a opção escolhida. Alterações de privacidade ainda não salvas permanecem no formulário até clicar em **Salvar alterações**; os atalhos não as gravam nem as descartam.

Contas antigas sem data de criação registrada continuam sem “Membro desde”; novos cadastros recebem a data automaticamente. Tema, tamanho do texto, cor do avatar e enquadramento da capa são preservados na atualização.

Depois de atualizar o banco, reinicie a API e o front-end e entre novamente. O login aceita e-mail ou nome de usuário. Login inválido usa mensagem genérica; a recuperação responde “Se o e-mail estiver cadastrado, enviamos um link”. O link de redefinição vale **30 minutos**.

No cadastro, o e-mail precisa ter o formato `nome@dominio.com`; o nome de usuário não pode ter esse formato. O login usa a mesma regra para identificar qual campo foi informado. Para conferir contas antigas, execute manualmente `database/2026-12-01_preconferencia_identificadores.sql`: ele faz somente uma consulta e retorna contagens de nomes antigos nesse formato e de colisões com e-mails de outras contas, sem listar dados pessoais. Se houver ocorrências, avalie a correção antes de alterar essas contas; nenhuma renomeação é feita automaticamente. Essa consulta não entra no atualizador do banco.
