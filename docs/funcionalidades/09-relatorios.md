# 09 – Relatórios

Todos os relatórios são gerados no client (ReportBuilder/FastReport + grids DevExpress) a partir de consultas do server module `smRelatorio` e trazem cabeçalho com logo/dados da organização. Grades podem ser exportadas.

## 1. Relatórios Financeiros (`frmRelatorioFinanceiro` – `relFinanceiro`)

| Relatório (aba) | Filtros | Conteúdo |
|-----------------|---------|----------|
| **Saldo de Rubricas** | Projeto(s) / todos | Por projeto e rubrica: orçamento, gasto, gasto por transferência, recebido, recebido por transferência, aprovisionado, saldo real, restante |
| **Saldos** | Organização, Projetos (todos), Contas/Fundos (todos), período, "somente totais" | Saldo por origem de recurso (projeto ou fundo) a partir da `VIEW_MOVIMENTACAO_FINANCEIRA` |
| **Movimentação Financeira** | Organização, projeto, fundo, período, tipo (receita/despesa), **somente em aberto** | Receitas e despesas (descrição, data, data pgto/receb., forma de pagamento, valor total/parcial/pago) com totais |
| **Gasto por Plano de Contas** | Projeto(s), fundo(s), plano(s) de conta, período, **detalhado** ou resumido | Gastos agrupados por plano de contas / projeto / fundo / rubrica |
| **Gasto por Atividade** | Projeto (obrigatório), atividades | Valor pago por atividade (percentual pago por parcelas) |
| **Gasto por Fornecedor** | Período, fornecedor(es) | Valor pago por fornecedor (CNPJ/CPF, data de pagamento) |
| **Gasto por Área de Atuação** | Projeto, período | Gasto proporcional por área de atuação |
| **Transferência de Recursos** | Período, tipo, responsável | Transferências (origem, destino, tipo, valor, responsável) |
| **Relatório Contábil** | Período (obrigatório), projeto(s) | Contas pagas: fornecedor, CNPJ/CPF, nº do documento, data de pagamento, valor, valor pago (`VIEW_CONTA_PAGAR`) |

## 2. Relatórios do Viveiro (`frmRelatorioViveiro` – `relViveiro`)

| Relatório | Filtros | Conteúdo |
|-----------|---------|----------|
| **Saldos por Espécie** (sementes e mudas) | Espécie(s), classificação, biomas, categoria de armazenamento, tipo de espécie, apenas com saldo | Sementes (kg), mudas prontas, mudas em desenvolvimento, totais de espécies/famílias |
| **Taxas por espécie** | Espécie | Tempo de germinação/desenvolvimento, sementes por kg, taxas |
| **Previsão de Produção** | Espécies selecionadas, biomas, **data da previsão** | Quantidade prevista de mudas **prontas** e **em desenvolvimento** na data, considerando: sementes em estoque a serem semeadas, semeaduras ainda em germinação e lotes de mudas em desenvolvimento, aplicando taxas de germinação/classificação e tempos de germinação/desenvolvimento da espécie (`fpuCalcularPrevisaoProducaoMuda`) |
| **Matrizes mais Produtivas** | Espécie, período | Taxa média ((germinação + classificação)/2) por matriz |
| **Compra/Venda de Sementes** | Período, espécie | Lotes comprados (fornecedor, data, qtde, valor) e vendidos (cliente, data, qtde, valor unitário, total) |
| **Compra/Venda de Mudas** | Período, espécie | Idem para mudas |
| **Tubetes Semeados** | Espécie(s) | Quantidade de tubetes semeados por espécie |

## 3. Relatório do Patrimônio (`frmRelatorioPatrimonio` – `relPatrimonio`)
Ver [07-patrimonio.md](07-patrimonio.md#3-relatório-de-patrimônio).

## 4. Impressões operacionais (fora do menu Relatórios)
| Documento | Origem |
|-----------|--------|
| Ordem de Serviço | Atividades |
| Autorização / Requisição de Compra | Solicitação de Compra |
| Recibo de venda | Vendas |
| Orçamento (impressão e PDF por e‑mail) | Orçamentos |
| Distribuição de mudas por rocambole / lista de separação | Mix de Mudas |
| Exportação para Excel | Toda grade de pesquisa (master e detail) |
