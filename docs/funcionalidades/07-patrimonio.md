# 07 – Patrimônio

## 1. Itens do Patrimônio (`frmItemPatrimonio` – `patItem`)
* Tipo de bem: Nome, **Taxa padrão de depreciação anual (%)**, Ativo/Inativo (Ativar/Inativar em vez de excluir).

## 2. Patrimônio (`frmPatrimonio` – `patPatrimonio`)
* Campos: Item (F2 – ao escolher, herda a taxa de depreciação padrão), **Número de identificação (nº da placa)**, Marca, Modelo, Data de aquisição, Valor inicial, Taxa de depreciação anual, Localização, Nota fiscal, Responsável pelo patrimônio (F2), Observação, **Status** (Em uso / Baixado).
* **Valor atual** calculado (`TUtils.fpuCalcularDepreciacao`): depreciação linear anual a partir da data de aquisição.
* Ações: **Dar Baixa** e **Reativar** (com confirmação). Itens baixados destacados na grade.
* Pesquisa: Todos, ID, Item, Data de aquisição, Número de identificação, Localização, Nota fiscal, Status.

## 3. Relatório de Patrimônio (`frmRelatorioPatrimonio` – `relPatrimonio`)
* Lista nº de identificação, item, localização, data de aquisição, valor inicial, depreciação anual, **valor atual**, filtrando por status (Em uso / Baixado), com cabeçalho da organização.
