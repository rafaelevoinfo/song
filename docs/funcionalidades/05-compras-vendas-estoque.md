# 05 – Compras, Vendas, Orçamentos e Estoque

## 1. Itens (`frmItem` – `estItem`) – menu Estoque
* Nome (único), **Tipo** (Outro, Semente, Muda), Unidade de armazenamento, **Saldo** (mantido pelo sistema).
* Itens do tipo **Semente** e **Muda** são itens de sistema: não podem ser editados nem excluídos (o estoque deles é controlado pelos lotes do viveiro, por espécie).

## 2. Locais de Uso (`frmLocalUso` – `estLocalUso`)
* Nome único. Usado como destino de saídas de consumo.

## 3. Entradas (`frmEntrada` – `estEntrada`)
* Cabeçalho: Data da entrada, Pessoa responsável.
* Itens: Item, Quantidade (com unidade), vínculo opcional a item de compra.
* O saldo do item deveria ser atualizado (`ppuAtualizarSaldoItem` / `SP_AJUSTA_SALDO_ITEM`), mas nenhum código do repositório chama essas rotinas (ver [14, BUG-010](14-catalogo-regras-negocio.md#13-falhas-e-divergências-encontradas-no-código-atual)).
* Se todos os itens forem excluídos, pergunta se exclui a entrada.
* Pesquisa: Todos, ID, Data, Item, Id da Compra, Tipo do item.

## 4. Saídas (`frmSaida` – `estSaida`)
* Cabeçalho: Data, **Tipo de saída** (Venda, Consumo, Perda, Plantio, Outro), Local de uso.
* Itens: Item, Espécie, Lote de semente **ou** Lote de muda, Quantidade, vínculo opcional a item de venda.
* Regras:
  * Saída do tipo **Plantio** só aceita o item **Muda**.
  * Semente/Muda exigem espécie e lote; o lote deve ter **saldo suficiente**; lote de muda precisa estar **pronto para plantio**.
  * Itens "Outro" exigem saldo suficiente no item.
  * Seleção automática de lote (o sistema sugere lotes com saldo da espécie).
  * Após gravar/excluir, o servidor recalcula os saldos da espécie (`sp_ajusta_saldo_especie`).
* Pesquisa: Todos, ID, Data, Tipo de saída, Item, Espécie, Id da Venda.

## 5. Solicitação de Compra (`frmSolicitacaoCompra` – `estSolicitacaoCompra`)
* Cabeçalho: Solicitante, Data, Observação, **Status** (Solicitada, Aprovada, Negada), Responsável pela análise, Data da análise, Motivo da negação.
* Itens: Item (F2), Espécie (quando semente/muda), Quantidade.
* Ações:
  * **Aprovar** / **Negar** (a permissão `estAnalizarSolicitacaoCompra` existe no cadastro de perfis, mas **não é verificada** pelo código – ver [14, BUG-002](14-catalogo-regras-negocio.md#13-falhas-e-divergências-encontradas-no-código-atual); negar exige motivo). Não é possível aprovar/negar sem itens. Após aprovada, não pode mais ser alterada (itens bloqueados).
  * **Gerar Compra**: cria uma Compra pré‑preenchida com os itens (avisa se já existe compra gerada).
  * **Imprimir Autorização de Compra** (somente aprovadas) – formulário "Requisição para compras, serviços e abastecimentos" (projeto, rubrica, fornecedor, veículo/placa/KM, itens, valores, autorizado por).
* Gera notificação "Solicitação de Compra" (nova, aprovada ou negada).
* Pesquisa: Todos, ID, Data, Solicitante, Responsável pela análise, Status, Item.

## 6. Compras (`frmCompra` – `estCompra`)
* Cabeçalho: Fornecedor (F2), Comprador, Data, Descrição, **Status da entrega** (A caminho, Entregue), Código de rastreio, Valor do frete, vínculo à solicitação; **Valor total** = itens + frete.
* Itens: Item (F2), Espécie (semente/muda), Quantidade, Valor unitário.
* Ações:
  * **Entrar no Estoque / Produto entregue**: marca como Entregue e gera automaticamente:
    * **Entrada** de estoque para itens "Outro";
    * **Lote de Sementes** ("Lote (Comprado)") para itens Semente, por espécie;
    * **Lote de Mudas** ("Lote (Comprado)", status Pronta para plantio) para itens Muda.
  * **Gerar Conta a Pagar**: abre Conta a Pagar pré‑preenchida (fornecedor, valor, compra, responsável); indica na grade se já gerou.
* Exclusão: pergunta se exclui também lotes de semente/muda e itens de entrada vinculados.
* Pesquisa: Todos, ID, Data, Comprador, Status da entrega, Item, Espécie, Fornecedor, Código de rastreio.

## 7. Vendas (`frmVenda` – `estVenda`)
* Cabeçalho: Cliente (F2), Vendedor, Data, Descrição; Valor total (com valor por extenso).
* Itens: Item, Espécie, **Lote de semente** ou **Lote de muda** (ou **Canteiro** para filtrar lotes), Quantidade, Valor unitário (preço padrão da espécie: valor da muda ou do kg de semente).
* Regras: lote obrigatório e com saldo suficiente para semente/muda.
* Ações:
  * **Sair do Estoque**: gera uma **Saída** (tipo Venda) com os itens (bloqueia se já houver saída).
  * **Gerar Conta a Receber** pré‑preenchida (indica na grade se já gerou).
  * **Recibo** (impressão: "Recebi de … a importância de … referente a venda dos itens…").
* Exclusão: pergunta se exclui itens de saída vinculados.
* Pesquisa: Todos, ID, Data, Vendedor, Cliente, Item, Espécie.

## 8. Clientes e Fornecedores
Ver [04-financeiro.md](04-financeiro.md#4-financiadores--fornecedores--clientes).

## 9. Modelos de Orçamento (`frmModeloOrcamento` – `estModeloOrcamento`)
* Nome, Descrição e **Modelo** (documento rich text editável).
* **Marcadores** inseridos no texto e substituídos na geração: Tabela de Espécies, Data do Orçamento, Data por extenso, Cliente, Responsável, Valor Total, Valor Total por extenso, Total de Itens, **Customizado** (marcador livre com nome).

## 10. Orçamentos (`frmOrcamento` – `estOrcamento`)
* Cabeçalho: Modelo, Cliente (F2), Responsável/Vendedor, Data.
* Itens: Item, Espécie, Quantidade, Valor unitário, **Tamanho (cm)** (exibe nome científico e família botânica na tabela).
* **Campos customizados**: valores para os marcadores customizados do modelo.
* **Pré‑visualização** e **Editar Orçamento** (o documento final é armazenado em `ORCAMENTO.ORCAMENTO`).
* Ações:
  * **Imprimir**.
  * **Enviar por E‑mail**: escolhe e‑mail do cliente/contato ou digita outro + mensagem; gera **PDF** e envia via servidor.
  * **Gerar Venda** ou **Gerar Saída do Estoque** (apenas uma; bloqueia se já houver).
* Regras: avisa (permitindo continuar) se o saldo de mudas prontas/sementes da espécie for menor que a quantidade orçada.
* Pesquisa: Todos, ID, Data, Responsável, Cliente.
