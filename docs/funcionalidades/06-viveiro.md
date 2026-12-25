# 06 – Viveiro (Sementes e Mudas)

Módulo de produção de mudas de espécies nativas: coleta de sementes em matrizes, armazenamento, semeadura, germinação, desenvolvimento e classificação de mudas, até a venda/plantio.

## 1. Cadastros auxiliares

| Tela | Permissão | Campos / Regras |
|------|-----------|-----------------|
| Câmara Fria (`frmCamaraFria`) | `vivCamaraFria` | Nome único. Local de armazenamento de lotes de sementes. |
| Canteiros (`frmCanteiro`) | `vivCanteiro` | Nome único, Descrição. Local onde as sementes são semeadas/mudas ficam. |
| Famílias Botânicas (`frmFamiliaBotanica`) | `vivFamiliaBotanica` | Nome. |
| Tipos de Espécie (`frmTipoEspecie`) | `vivTipoEspecie` | Nome único, Descrição, **Nativa do Cerrado** (sim/não). |

## 2. Espécies (`frmEspecie` – `vivEspecie`)
**Campos**: Nome popular, Nome científico, Família botânica (F2), Tipo de espécie, **Classificação**, **Biomas** (múltiplos – `ESPECIE_BIOMA`), **Categoria de armazenamento**, Qtde. de sementes por kg, **Peso médio da semente (g)** (recalcula sementes/kg), Qtde. de sementes por tubete, Dias para germinação, Dias para desenvolvimento da muda, Mês de início e fim da coleta, Valor unitário da muda, Valor do kg da semente, Observação.

**Saldos calculados** (somente leitura, mantidos por `sp_ajusta_saldo_especie`): Qtde. de sementes em estoque (kg), Mudas prontas, Mudas em desenvolvimento.

**Pesquisa**: Todos, ID, Nome popular, Nome científico, Família botânica, Classificação, Bioma.

## 3. Matrizes (`frmMatriz` – `vivMatriz`)
* Árvore-mãe fornecedora de sementes: Nome (único), Espécie, Endereço/Localização, Latitude, Longitude, Descrição, **Foto** (carregar/limpar).
* Também cadastradas pelo **app mobile** (com GPS e câmera) e sincronizadas.
* Pesquisa: Todos, ID, Nome, Espécie.

## 4. Lotes de Sementes (`frmLoteSemente` – `vivLoteSemente`)
**Cabeçalho**: Nome/Identificação, Espécie, Data (coleta/compra), **Quantidade (kg)**, Pessoa que coletou/comprou (F2), Câmara fria, Observação, **ID da coleta** (vem do mobile), vínculo a item de compra, lote de origem. Calculados: Qtde. armazenada, Qtde. semeada, **Taxa de germinação**, **Taxa de descarte**, Status do lote (Aberto/Fechado) e **Status da germinação** (Iniciada/Finalizada).

**Details**
| Aba | Conteúdo / Regras |
|-----|-------------------|
| **Matrizes** | Matrizes do lote (somente da mesma espécie; ao trocar a espécie as matrizes de outra espécie são removidas). |
| **Semeaduras** | Data, Pessoa que semeou (F2), Canteiro, **Qtde. de tubetes**, **Qtde. semeada (kg)** = peso médio × tubetes × sementes por tubete / 1000, Data prevista de germinação = data + dias de germinação da espécie, Observação. Regra: qtde. semeada ≤ qtde. armazenada (`ppuValidarSemeadura`); não incluir se o lote já foi totalmente semeado. |
| **Histórico de Germinação** | Data da verificação, Pessoa que verificou (F2), **Qtde. germinada (und)**. |

**Ações**
* **Finalizar germinação**: exige ao menos um registro de germinação. Fecha o lote e **gera automaticamente um Lote de Mudas** (espécie, quantidade inicial = última qtde. germinada, canteiros das semeaduras, tenta manter o mesmo número de lote). Se o lote não foi totalmente semeado, pergunta se deve **gerar um novo lote de sementes com o restante**.
* **Reiniciar germinação**: reabre a etapa (o lote de mudas vinculado é tratado).
* Pesquisa: Todos, ID, Nome/Identificação, ID da coleta, Data da coleta, Espécie, Status. Padrão: últimos 7 dias.

**Cálculos de saldo (procedure `sp_ajusta_saldo_especie`)**
* Qtde. armazenada = qtde. coletada − saídas − semeaduras.
* Taxa de germinação = última qtde. germinada / (qtde. coletada × sementes por kg) × 100; descarte = 100 − germinação.

## 5. Lotes de Mudas (`frmLoteMuda` – `vivLoteMuda`)
**Cabeçalho**: Nome/Identificação, Espécie, Data, **Quantidade inicial (und)**, **Status** (Em desenvolvimento, Pronta para plantio), Observação, lote de semente de origem, item de compra (lotes comprados), **Saldo** (calculado), **Taxa de classificação**.

**Details**
* **Canteiros** onde o lote está.
* **Classificações**: Data, Pessoa que classificou (F2), Quantidade de mudas atual / **quantidade perdida**, Observação. Regras (`ppuValidarClassificacao`): perda ≥ 1 e ≤ saldo do lote.

Saldo do lote = última quantidade classificada (ou inicial) − saídas. O servidor recalcula os saldos da espécie após cada alteração.

Pesquisa: Todos, ID, Nome, Data, Espécie, Id do lote de semente, Status.

## 6. Mix de Mudas (`frmMixMuda` – `vivMixMuda`)
Montagem de um "mix" de mudas de várias espécies para um cliente (plantio/restauração), distribuído em **rocamboles** e **carrinhos**.

* Cabeçalho: Cliente (F2), Responsável, Data, Descrição, **Qtde. de mudas**, **Qtde. por rocambole**.
* Espécies: seleção entre "espécies com mudas prontas disponíveis" ⇄ "selecionadas".
* Regras: ao menos 1 espécie; cada espécie deve ter pelo menos `qtde_mudas / 400` mudas prontas (400 = mudas por carrinho); o total de mudas prontas das espécies selecionadas deve cobrir a quantidade.
* Servidor `ppuCalcularQuantidadeMudasMix`: distribui a quantidade entre as espécies proporcionalmente ao estoque de mudas prontas (mínimo 1 por espécie) e aloca nos **lotes** prontos de cada espécie (`MIX_MUDA_ESPECIE_LOTE`).
* `fpuCalcularQtdeMudasRocambole`: distribui as mudas por rocambole (round‑robin entre espécies) → relatório **Distribuição de Mudas por Rocambole**.
* Cálculo de **carrinhos** e canteiros de origem (lista de lotes/canteiros para separação).
* Ações: **Imprimir**, **Gerar Venda**, **Gerar Saída do Estoque** (somente uma; indicador "Gerou Saída ou Venda").

## 7. Relatórios do viveiro
Ver [09-relatorios.md](09-relatorios.md#2-relatórios-do-viveiro): saldos por espécie, previsão de produção, matrizes mais produtivas, compra/venda de sementes e mudas, tubetes semeados.
