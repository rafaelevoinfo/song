# SONG – Levantamento Funcional do Sistema Atual

> **SONG** = *Sistema de Gestão de Organização Não Governamental*.
> Documentação gerada a partir da leitura do código-fonte da branch `master` (Delphi), com o objetivo de servir de base para a **migração para Web** e para a **criação de um agente de IA que opere o sistema em nome dos usuários**.

O sistema foi desenvolvido para a ONG **Oréades Núcleo de Geoprocessamento** e cobre a gestão administrativa (projetos, atividades, pessoas), financeira (contas a pagar/receber, fundos, rubricas, doações, transferências), compras/vendas/estoque, viveiro de mudas e sementes nativas (espécies, matrizes, lotes, semeadura, germinação, classificação, mix de mudas), patrimônio, agenda e notificações, além de um aplicativo móvel de coleta em campo.

## Índice

| # | Documento | Conteúdo |
|---|-----------|----------|
| 01 | [Arquitetura e infraestrutura](01-arquitetura-e-infraestrutura.md) | Componentes (Server, Client, Mobile), comunicação, sessão, auto-atualização, backup, licença, log, e-mail |
| 02 | [Segurança, usuários e permissões](02-seguranca-e-permissoes.md) | Login, perfis, matriz de permissões, auditoria |
| 03 | [Gestão / Administrativo](03-gestao-administrativo.md) | Pessoas, Perfis, Organizações e Contas (Fundos), Projetos, Atividades, Áreas de Atuação |
| 04 | [Financeiro](04-financeiro.md) | Bancos, Plano de Contas, Rubricas, Contas a Pagar/Receber, Doações, Transferências, Financiadores |
| 05 | [Compras, Vendas e Estoque](05-compras-vendas-estoque.md) | Itens, Entradas, Saídas, Locais de Uso, Solicitação de Compra, Compras, Vendas, Clientes, Fornecedores, Orçamentos |
| 06 | [Viveiro](06-viveiro.md) | Espécies, Matrizes, Lotes de Sementes, Semeadura, Germinação, Lotes de Mudas, Classificação, Mix de Mudas |
| 07 | [Patrimônio](07-patrimonio.md) | Itens de patrimônio, bens, depreciação, baixa |
| 08 | [Sistema: Agenda, Notificações e Aparelhos](08-sistema-agenda-notificacoes.md) | Agendas, Agendamentos, Notificações (sistema/e-mail), Aparelhos externos, Meus Dados |
| 09 | [Relatórios](09-relatorios.md) | Relatórios financeiros, do viveiro e do patrimônio |
| 10 | [Aplicativo Mobile](10-mobile.md) | App Android de coleta (matrizes, lotes) e sincronização |
| 11 | [Modelo de dados](11-modelo-de-dados.md) | Tabelas, views, procedures, enumerações |
| 12 | [API do servidor (DataSnap)](12-api-servidor.md) | Server modules, métodos remotos e filtros de pesquisa |
| 13 | [Considerações para migração Web + IA](13-consideracoes-migracao-web-ia.md) | Regras críticas, débitos técnicos, sugestões de *tools* para o agente de IA |
| 14 | [Catálogo de regras de negócio](14-catalogo-regras-negocio.md) | Todas as regras com código, onde são aplicadas hoje (tela/servidor/banco), mensagem atual e falhas encontradas |
| 15 | [Arquitetura proposta](15-arquitetura-proposta.md) | Stack web, backend, agente de IA com modelo configurável, fluxo de confirmação, PWA, migração de dados e fases |

## Visão geral em uma página

```
┌────────────────────┐      DataSnap/TCP (porta 3004)      ┌───────────────────────┐     FireDAC     ┌──────────────┐
│ SongClient (VCL)   │ ──────────────────────────────────▶ │ SongServer (VCL +     │ ──────────────▶ │ Firebird     │
│ Desktop Windows    │   ClientDataSet ⇄ DataSetProvider   │ DataSnap TCP Server)  │                 │ SONG.fdb     │
└────────────────────┘   + métodos remotos (server methods)│ Backup/E-mail/Licença │                 └──────────────┘
┌────────────────────┐                                     └───────────────────────┘
│ SongMobile (FMX)   │ ── DataSnap (sincronização) ───────▶          ▲
│ Android + SQLite   │                                               │ SMTP (notificações / orçamentos)
└────────────────────┘                                               ▼
```

### Módulos de negócio (menu principal do client)

| Menu | Funcionalidades |
|------|-----------------|
| **Compras/Vendas e Serviços** | Solicitação de Compra, Compras, Vendas, Clientes, Fornecedores, Modelos de Orçamento, Orçamento |
| **Estoque** | Entradas, Saídas, Itens, Locais de Uso |
| **Financeiro** | Bancos, Contas a Pagar, Contas a Receber, Doações, Transferência de Recursos, Financiadores, Plano de Contas, Relatórios |
| **Gestão** | Cadastro de Agendas, Agendamentos, Áreas de Atuação, Atividades, Organizações, Projetos, Rubricas |
| **Patrimônio** | Itens do Patrimônio, Patrimônio, Relatório |
| **Recursos Humanos** | Pessoas, Perfis de Usuários |
| **Viveiro** | Câmara Fria, Canteiros, Famílias Botânicas, Tipos de Espécies, Espécies, Matrizes, Lotes de Mudas, Lotes de Sementes, Mix de Mudas, Relatórios |
| **Sistema** | Aparelhos Registrados, Configuração de Notificações, Meus Dados, Sair |
| *(Tela inicial)* | Painel de **Notificações** (tiles) e aniversariantes do dia |

### Fluxos de negócio ponta‑a‑ponta mais importantes

1. **Compra**: Solicitação de Compra → Aprovação/Negação → Gerar Compra → Produto entregue (gera Entrada de estoque, Lote de Semente ou Lote de Muda conforme o tipo do item) → Gerar Conta a Pagar → Autorizações (se fundo exigir) → Quitação de parcelas (debita fundo / consome saldo da rubrica).
2. **Venda**: Orçamento (modelo com marcadores, envio por e-mail em PDF) → Gerar Venda ou Saída → Sair do Estoque (Saída) → Gerar Conta a Receber → Baixa de parcelas (credita fundo).
3. **Produção de mudas**: Coleta (mobile ou desktop) → Lote de Sementes (vínculo a matrizes, câmara fria) → Semeaduras em canteiros → Registros de germinação → Finalizar germinação (gera Lote de Mudas automaticamente) → Classificações (perdas) → Muda pronta para plantio → Venda/Saída/Mix de Mudas.
4. **Projeto**: Cadastro do projeto → Organizações executoras, Financiadores e pagamentos (rateados por rubrica), Rubricas com orçamento, Pessoas, Áreas de atuação, Documentos → Atividades vinculadas → Despesas (Contas a Pagar com vínculo projeto/rubrica) → Acompanhamento de saldo de rubricas e notificações.

## Convenções usadas nestes documentos

* Nomes entre `CRASES_MAIUSCULAS` são tabelas/colunas do banco Firebird.
* Nomes iniciados por `sm`/`Tsm` são *server modules* do DataSnap; `fpu`/`ppu` são métodos remotos públicos (função/procedimento).
* "Conta" no sistema geralmente significa **Fundo** (tabela `FUNDO`) – uma conta/caixa interna de uma organização – e não conta bancária.
