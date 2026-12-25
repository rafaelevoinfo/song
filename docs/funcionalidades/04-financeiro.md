# 04 – Financeiro

## Conceitos-chave

* **Conta (Fundo)** – `FUNDO`: caixa interno de uma organização com **saldo** mantido pelo sistema. Pode exigir autorização especial para uso.
* **Projeto/Rubrica** – recursos de projetos são controlados por **rubrica** (`PROJETO_RUBRICA`), com orçamento e saldo calculado em `VIEW_RUBRICA_PROJETO`.
* **Origem do recurso** de uma despesa: **Projeto** (projeto + rubrica [+ atividade/área]) ou **Conta/Fundo**.
* **Plano de Contas** – classificação contábil hierárquica de Receitas/Despesas.
* **Fin/For/Cli** – tabela única `FIN_FOR_CLI` para **Financiadores (1)**, **Fornecedores (2)** e **Clientes (3)**.

## 1. Bancos (`frmBanco` – `finBanco`)
* Nome do banco + detail **Contas correntes** (Agência, Conta). Contas correntes são vinculadas a projetos e contas a pagar/receber.

## 2. Plano de Contas (`frmPlanoContas` – `finPlanoConta`)
* Árvore: Nome, Tipo (**Despesa** ou **Receita**), Conta Pai; **Identificador** hierárquico gerado automaticamente (ex.: `1`, `1.1`, `1.1.2`) por `fpuGerarIdentificadorPlanoContas`.
* Ação **Incluir Item** (filho).
* Regra: o tipo deve ser igual ao da conta pai.
* Excluir um plano exclui todos os filhos (confirmação).
* Pesquisa: Todos, ID, Nome, Identificador, Tipo.

## 3. Rubricas (`frmRubrica` – `admRubrica`)
* Árvore: Nome, Rubrica Pai, Identificador hierárquico automático (`fpuGerarIdentificadorRubrica`).
* Excluir rubrica exclui as filhas (confirmação).

## 4. Financiadores / Fornecedores / Clientes

| Tela | Permissão | Particularidades |
|------|-----------|-----------------|
| Financiadores (`frmFinanciador`) | `finFinanciador` | Pessoa jurídica (CNPJ obrigatório/validado). Contato (pessoa, F2) e cargo do contato. |
| Fornecedores (`frmFornecedor`) | `finFornecedor` | Pessoa Física ou Jurídica (valida CPF ou CNPJ). |
| Clientes (`frmCliente`) | `finCliente` | Pessoa Física ou Jurídica (valida CPF ou CNPJ). |

Campos comuns: Razão Social/Nome, Nome Fantasia, CPF/CNPJ, Inscrição Estadual/Municipal, Ramo de atividade, Endereço completo, Cidade, Telefone, Celular, E‑mail, Site, Observação.
Regra: não pode existir outro registro do mesmo tipo com mesma **Razão Social + CPF/CNPJ**.
Pesquisa: Todos, ID, Razão Social, Nome Fantasia, CPF/CNPJ.

## 5. Contas a Pagar (`frmContaPagar` – `finContaPagar`)

**Cabeçalho**: Descrição, Fornecedor (F2), Plano de Contas (F2), Conta Corrente, Forma de Pagamento (Transferência bancária, Débito em conta, Cartão de crédito, Cartão de débito, Cheque, Dinheiro, Boleto, Outro), Nº do documento, Valor Total, Responsável pela despesa, Observação, vínculo opcional com **Compra**.

**Vínculos** (`CONTA_PAGAR_VINCULO`) – de onde sai o dinheiro (pode haver vários):
* Tipo da origem do recurso: **Projeto** → Organização, Projeto, Rubrica (e opcionalmente Atividade e Área de Atuação) **ou** **Conta (Fundo)**.
* "Recurso alocado para" (projeto/atividade/rubrica/área/conta destino) – existe no modelo, mas a interface foi desabilitada a pedido.
* Opção "Sem vínculo com projeto".
* Valor de cada vínculo.

**Parcelas** (`CONTA_PAGAR_PARCELA`): ação **Gerar Parcelas** (Qtde. parcelas + vencimento da 1ª; parcelas mensais, centavos ajustados na última); edição do valor individual; status **Aberto/Quitada**; data de pagamento.

**Autorizações** (`CONTA_PAGAR_AUTORIZACAO`): botão **Autorizar** (registra o usuário logado) e exclusão da própria autorização.

**Ações de parcela**: **Quitar Parcela** (informa data de pagamento) e **Reabrir**.

**Regras de negócio (cliente + servidor)**
* É obrigatório pelo menos um vínculo; **soma dos vínculos = valor total**.
* **Soma das parcelas = valor total**; pelo menos uma parcela.
* Se alguma parcela já foi quitada: não é mais possível editar vínculos nem valor individual das parcelas; gerar novas parcelas reabre as quitadas (confirmação).
* **Quitação** (`ppuQuitarParcela`):
  * a parcela não pode já estar no status desejado;
  * se algum fundo vinculado **requer autorização**, são necessárias **≥ 2 autorizações**;
  * se vinculada a projeto, verifica **saldo real suficiente em cada rubrica** de origem;
  * debita o(s) **fundo(s)** proporcionalmente ao valor da parcela/valor total (com ajuste de arredondamento na última parcela); falha se o fundo não tiver saldo.
  * tudo em transação.
* **Reabrir** (`ppuReabrirParcela`) devolve o valor ao fundo.
* **Excluir** a conta reabre antes todas as parcelas quitadas (estorno).
* Autorizações não podem ser incluídas/excluídas após quitação; só quem autorizou pode remover a própria autorização; o mesmo usuário não autoriza duas vezes.

**Pesquisa**: Todos, ID, Descrição, Fornecedor, Plano de Contas, Data de vencimento, Data de pagamento, Data de cadastro, Data da compra, Projeto de origem, Rubrica de origem, Conta (fundo) de origem, Responsável pela despesa, Status da parcela (Aberto/Quitada/Ambos).

## 6. Contas a Receber (`frmContaReceber` – `finContaReceber`)

**Cabeçalho**: Descrição, Cliente/Financiador (F2), Plano de Contas, Conta Corrente, Forma de pagamento, Nº documento, Valor Total, Observação, vínculo opcional com **Venda**.

**Vínculos** (`CONTA_RECEBER_VINCULO`): para qual **Conta (Fundo)** o dinheiro vai + valor.

**Parcelas**: Gerar parcelas, **Baixar Parcela** (recebimento – data = agora) e **Cancelar recebimento**.

**Regras**: soma dos vínculos = valor total; soma das parcelas = valor total; **receber** credita os fundos proporcionalmente; **cancelar** debita (falha se o fundo não tiver saldo); excluir a conta cancela antes todos os recebimentos.

**Pesquisa**: Todos, ID, Descrição, Cliente/Financiador, Plano de Contas, Data, Data de vencimento, Conta (fundo), Data de recebimento, Status.

## 7. Doações (`frmDoacao` – `finDoacao`)
* Doador (pessoa, F2 – sugere os 10 maiores doadores), Pessoa que recebeu (funcionário), **Conta de destino** (fundo), Valor (> 0), Data, Forma de pagamento, Observação.
* Ao incluir, **credita** o fundo; ao excluir, **debita** (bloqueia se o fundo não tiver saldo). Doações **não podem ser alteradas** (somente incluir/excluir).

## 8. Transferência de Recursos (`frmTransferenciaFinanceira` – `finTransferencia`)
* Tipos: **Conta→Conta**, **Conta→Projeto**, **Projeto→Conta**, **Projeto→Projeto** (origem/destino podem ser fundo ou projeto+rubrica).
* Classificação (`TIPO`): **Overhead, Empréstimo, Devolução de Empréstimo, Remanejamento, Doação**.
* Campos: Responsável, Data, Origem, Destino, Valor.
* Regras: origem ≠ destino; saldo suficiente na conta ou rubrica de origem; ao incluir debita fundo de origem/credita fundo de destino; ao excluir estorna (exige saldo no destino). Transferências entre rubricas afetam `VALOR_GASTO_TRANSFERIDO`/`VALOR_RECEBIDO_TRANSFERIDO` da rubrica. **Não podem ser alteradas**.
* Pesquisa: Todos, ID, Data, Projeto, Conta, Tipo.

## 9. Cálculo de saldo de rubricas (`VIEW_RUBRICA_PROJETO`)
* **Valor gasto** = soma das parcelas pagas de contas a pagar com origem no projeto/rubrica.
* **Valor aprovisionado** = valor comprometido (contas lançadas) − valor pago.
* **Saldo real** = (recebido + recebido por transferência) − (gasto + gasto transferido).
* **Saldo previsto** = (orçamento + recebido por transferência) − (gasto + gasto transferido + aprovisionado).

## 10. Relatórios financeiros
Ver [09-relatorios.md](09-relatorios.md#1-relatórios-financeiros).
