# 02 – Segurança, Usuários e Permissões

## 1. Usuários

* Usuário = registro em `PESSOA` com `LOGIN` e `SENHA` preenchidos (seção "Informações de Login – somente para usuários do sistema" na tela de Pessoas).
* Senha armazenada como **SHA‑1 sem salt** (hash calculado no client).
* Usuário inativo (`ATIVO = 1`) não consegue logar.
* `LOGIN` é único (`fpuValidarLogin`).

## 2. Perfis (`PERFIL`, `PERFIL_PERMISSAO`, `PESSOA_PERFIL`)

* Perfil possui **Nome**, **Descrição** e **Tipo**: `Normal` ou `Administrador`.
* **Administrador** tem acesso irrestrito (todas as ações liberadas).
* Perfil Normal recebe, por permissão, as flags: **Visualizar**, **Incluir**, **Alterar**, **Excluir** (Excluir também rege Ativar/Inativar).
* Uma pessoa pode ter **vários perfis**; as permissões são a união.
* Tela de perfis exibe as permissões em árvore agrupada por módulo.

## 3. Catálogo de permissões

| Módulo (agrupamento na tela) | Código | Descrição |
|---|---|---|
| Administrativo | `admAtividade` | Atividades |
| | `admPessoa` | Gerenciamento de Pessoas |
| | `admPerfil` | Gerenciamento de Perfis |
| | `admOrganizacao` | Organizações |
| | `admProjeto` | Projetos |
| | `admRubrica` | Rubricas |
| | `admAreaAtuacao` | Áreas de Atuação |
| | `sisAgenda` | Cadastro de Agendas |
| | `sisAgendamento` | Agendamentos |
| Financeiro | `finBanco` | Bancos |
| | `finContaPagar` | Contas a Pagar |
| | `finContaReceber` | Contas a Receber |
| | `finFinanciador` | Financiadores |
| | `finPlanoConta` | Plano de Contas |
| | `finTransferencia` | Transferência Financeira |
| | `finAutorizarUsoFundo` | Autorizar uso de Conta (fundos que exigem autorização) |
| | `finDoacao` | Doação |
| Compras e Vendas | `finCliente` | Clientes |
| | `finFornecedor` | Fornecedores |
| | `estSolicitacaoCompra` | Solicitação de Compras |
| | `estAnalizarSolicitacaoCompra` | Solicitação de Compras – Aprovar/Negar |
| | `estCompra` | Compras |
| | `estVenda` | Vendas |
| | `estModeloOrcamento` | Modelos de Orçamento |
| | `estOrcamento` | Orçamentos |
| Viveiro | `vivCanteiro` | Canteiros |
| | `vivFamiliaBotanica` | Famílias Botânicas |
| | `vivEspecie` | Espécies |
| | `vivLoteSemente` | Lote de Sementes |
| | `vivLoteMuda` | Lote de Mudas |
| | `vivMatriz` | Matrizes |
| | `vivCamaraFria` | Câmara Fria |
| | `vivTipoEspecie` | Tipo de Espécie |
| | `vivMixMuda` | Mix de Mudas |
| Sistema | `sisNotificacao` | Notificações |
| | `sisAparelhoExterno` | Aparelhos Externos |
| Estoque | `estItem` | Itens |
| | `estEntrada` | Entradas |
| | `estSaida` | Saída |
| | `estLocalUso` | Locais de Uso |
| Patrimônio | `patItem` | Itens do Patrimônio |
| | `patPatrimonio` | Patrimônio |
| Relatórios | `relFinanceiro` | Relatórios Financeiros |
| | `relAdministrativo` | Relatórios Administrativos |
| | `relViveiro` | Relatórios do Viveiro |
| | `relPatrimonio` | Relatórios do Patrimônio |

> Observação: o controle de permissão é feito **no client** (`TUsuario.fpuValidarPermissao`). O servidor apenas exige usuário autenticado; não revalida a permissão por operação. Na versão Web isso deve ser movido para o backend.

## 4. Regras especiais de acesso

* **Meus Dados**: qualquer usuário pode editar o próprio cadastro (permissão temporária de `admPessoa` só para o seu registro, em modo somente edição).
* **Agendas**: acesso por pessoa (`AGENDA_PESSOA`), podendo ser **Apenas Visualização**. Cada pessoa tem uma **Agenda Pessoal** criada automaticamente.
* **Contas a pagar com fundo que "requer autorização especial"**: a quitação exige **duas autorizações** de pessoas distintas (permissão `finAutorizarUsoFundo`). Atenção: a contagem no servidor tem um erro que a torna ineficaz (ver [14, BUG-001](14-catalogo-regras-negocio.md#13-falhas-e-divergências-encontradas-no-código-atual)).
* **Solicitação de compra**: a permissão `estAnalizarSolicitacaoCompra` (Aprovar/Negar) existe, mas **não é verificada** em nenhuma tela; hoje quem pode alterar solicitações pode aprová-las (ver [14, BUG-002](14-catalogo-regras-negocio.md#13-falhas-e-divergências-encontradas-no-código-atual)).

## 5. Auditoria

Todas as gravações via provider registram em `LOG` o usuário, a tabela, o id, a operação e a data/hora (ver [01](01-arquitetura-e-infraestrutura.md#7-auditoria-log)).
