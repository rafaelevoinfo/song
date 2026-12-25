# 03 – Gestão / Administrativo / Recursos Humanos

## 1. Pessoas (`frmPessoa` – permissão `admPessoa`) – menu Recursos Humanos

Cadastro único de pessoas físicas da organização (funcionários, diretoria, voluntários, doadores, contatos de clientes etc.).

**Campos**
* Informações gerais: Nome, RG, CPF, Data de Nascimento, Observação, **Tipos de Vínculo** (múltipla escolha): Funcionário, Membro da Diretoria, Cliente, Fornecedor, Financiador, Parceiro, Estagiário, Voluntário, Outro.
* Contato: E‑mail, Telefone, Celular, Endereço, Bairro, CEP, Complemento, Cidade (lookup Cidade/UF).
* Login (somente usuários do sistema): Login, Senha.
* **Perfis da pessoa**: seleção de perfis disponíveis ⇄ selecionados (detail `PESSOA_PERFIL`).

**Pesquisa**: Todos, ID, Nome, Login, Tipo de vínculo, status Ativo/Inativo.

**Ações**: Incluir, Alterar, Ativar/Desativar (não exclui fisicamente), Exportar Excel.

**Regras**
* Nome obrigatório; senha obrigatória se houver login.
* E‑mail validado por regex.
* Login único.
* Não pode haver duas pessoas com o mesmo **Nome + CPF** (CPF vazio conta como igual).
* Ao alterar, o registro entra direto em edição (para facilitar troca de senha).
* Pessoas são criadas também “on the fly” por outras telas (F2) – ex.: doador, contato de financiador.

## 2. Perfis de Usuário (`frmPerfil` – `admPerfil`)

* Nome, Descrição, Tipo (Normal/Administrador).
* Árvore de permissões por módulo com checkboxes Visualizar/Incluir/Alterar/Excluir (ver [02](02-seguranca-e-permissoes.md)).

## 3. Organizações (`frmOrganizacao` – `admOrganizacao`)

Cadastro das organizações (a própria ONG e parceiras) que executam projetos e possuem contas (fundos).

**Campos**: Nome, CNPJ, Inscrição Estadual, Endereço, Bairro, Complemento, Cidade, Telefone, E‑mail, Site, **Logo principal** e **Logo secundário** (imagens usadas em relatórios/orçamentos – carregar/limpar).

**Details**
* **Contatos da Organização** (`ORGANIZACAO_PESSOA`): Pessoa, Função, Observação.
* **Contas** (`FUNDO`): Nome, Descrição, **Saldo**, **Requer autorização especial para uso** (se marcado, contas a pagar com esse fundo exigem 2 autorizações para quitação).
  * Ação **Ajustar Saldo**: recalcula o saldo da conta a partir da movimentação financeira real (view de movimentação) e grava em `FUNDO.SALDO`.

## 4. Áreas de Atuação (`frmAreaAtuacao` – `admAreaAtuacao`)

* Área de Atuação (nome único) com detail **Áreas de Execução** (subáreas).
* Usadas em Projetos (áreas do projeto), Atividades (área de atuação/execução) e vínculos de Contas a Pagar (relatório de gasto por área).

## 5. Projetos (`frmProjeto` – `admProjeto`)

**Campos**: Nome (único), Data de Início, Data de Término, **Status** (Em elaboração, Aguardando análise, Recusado, Em execução, Executado, Cancelado), Descrição, **Orçamento** (obrigatório), Conta corrente bancária (F2).

O status pode ser alterado diretamente na grade de pesquisa (grava ao mudar).

**Pesquisa**: Todos, ID, Nome, Status.

**Details (abas)**
| Aba | Conteúdo / Regras |
|-----|-------------------|
| **Organizações** | Organizações participantes (`PROJETO_ORGANIZACAO`). |
| **Pessoas Envolvidas** | Pessoa + Função (`PROJETO_PESSOA`). |
| **Áreas de Atuação** | Áreas do projeto (`PROJETO_AREA`); não pode repetir. |
| **Rubricas** | Rubrica + Orçamento (`PROJETO_RUBRICA`). Exibe Gasto, Gasto por transferência, Recebido, Recebido por transferência, Aprovisionado, **Saldo Real**, **Saldo Previsto** (via `VIEW_RUBRICA_PROJETO`). Regras: rubrica não repetida; orçamento obrigatório; **soma dos orçamentos das rubricas ≤ orçamento do projeto**. Destaque visual para rubricas estouradas. |
| **Financiadores** | Financiador (F2) + Valor Financiado + Observação (`PROJETO_FINANCIADOR`). Valor financiado ≤ valor do projeto. |
| **Pagamentos (do financiador)** | Para cada financiador: Organização destino, Forma de pagamento, Valor, Data, Percentual (calculado sobre o orçamento) (`PROJETO_FINANCIADOR_PAGTO`). Soma das parcelas ≤ valor a financiar. **Rateio por rubrica** (`PROJETO_FINAN_PAGTO_RUBRICA`): distribuir o valor do pagamento entre as rubricas do projeto (o total das rubricas deve fechar com o valor do pagamento). |
| **Documentos** | Upload de arquivos (`PROJETO_DOCUMENTO` – nome, nome original, data de upload, blob) e **Baixar**. |

## 6. Atividades (`frmAtividade` – `admAtividade`)

Gestão de tarefas/atividades, opcionalmente vinculadas a projetos.

**Campos**: Nome, Projeto Principal (F2), Solicitante, Responsável (F2), **Status** (Programada, Atrasada para iniciar, Em execução, Atrasada, Finalizada, Cancelada), Data de Início, Data de Término, Área de Atuação (F2), Área de Execução (F2), Descrição. Datas de cadastro/alteração/finalização automáticas.

**Details**
| Aba | Conteúdo |
|-----|----------|
| Pessoas envolvidas | Pessoa + Função (`ATIVIDADE_PESSOA`) |
| Projetos vinculados | Outros projetos relacionados + observação (`ATIVIDADE_PROJETO`) |
| Atividades vinculadas | Vínculo com outra atividade + **Tipo de vínculo** (Relacionado ou **Dependente**) + observação (`ATIVIDADE_VINCULO`) |
| Arquivos | Upload/baixar arquivos com descrição (`ATIVIDADE_ARQUIVO`) |
| Comentários | Comentários com pessoa e data/hora (`ATIVIDADE_COMENTARIO`) |

**Regras**
* Não é possível **finalizar** uma atividade que tenha atividades **dependentes** não finalizadas/canceladas (`ppuValidarFinalizarAtividade`).
* Ao mudar o status para Finalizada/Cancelada, o servidor grava `DATA_FINALIZACAO`; ao reabrir, limpa.
* Status pode ser alterado direto na grade.
* Destaque visual de atividades vencidas.
* Só aparecem projetos que não estão Recusados/Cancelados/Executados para vínculo.
* **Imprimir O.S.** (Ordem de Serviço) com dados da organização, projeto, solicitante, responsável, área, local de execução e data de entrega.
* Atividades de projetos aparecem também nas **Agendas** vinculadas ao projeto (ver [08](08-sistema-agenda-notificacoes.md)).
* Geram notificações: atividade cadastrada, alterada (sempre avisa responsáveis e envolvidos) e vencendo.

**Pesquisa**: Todos, ID, Nome, Data (período), Projeto, status.

## 7. Rubricas (`frmRubrica` – `admRubrica`) – menu Gestão

Ver detalhes em [04-financeiro.md](04-financeiro.md#3-rubricas). Estrutura hierárquica de categorias orçamentárias usadas nos projetos.
