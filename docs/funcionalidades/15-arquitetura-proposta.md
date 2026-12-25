# 15 – Arquitetura Proposta (SONG Web + Agente de IA)

Proposta de arquitetura para substituir o SONG Delphi (SongServer, SongClient e SongMobile) por um sistema web. O sistema inclui um **chat com IA** que executa atividades em nome do usuário (lançamentos, consultas, relatórios). O chat funciona com **qualquer modelo de IA**, escolhido por configuração, e pode começar com modelos gratuitos.

Base: documentos [01–14](README.md), principalmente o [catálogo de regras](14-catalogo-regras-negocio.md) e as [considerações de migração](13-consideracoes-migracao-web-ia.md).

---

## 1. Princípios

1. **Regra de negócio só no backend.** Toda regra do catálogo (inclusive as marcadas `UI` e `UI→SRV`) é aplicada no serviço de domínio, no próprio comando de gravação. Tela e IA são apenas dois clientes desse backend.
2. **A IA usa os mesmos serviços que a tela.** Nenhuma ferramenta da IA acessa o banco diretamente. Ela tem as mesmas permissões, validações e auditoria do usuário.
3. **Nada é gravado pela IA sem confirmação do usuário.** Ferramentas de ação montam um rascunho; quem grava é o clique em "Confirmar".
4. **Independência de provedor de IA.** O modelo é configuração, não código.
5. **Operações compostas são atômicas.** Ex.: compra entregue → entrada + lotes; finalizar germinação → lote de mudas. Cada uma vira um comando único com transação (resolve o BUG-007).
6. **Migração incremental por módulo**, convivendo com o sistema atual até o desligamento.

---

## 2. Visão geral

```mermaid
flowchart LR
  subgraph Navegador
    WEB[Site React + shadcn/ui + TanStack]
    CHAT[Painel do chat]
    PWA[PWA de campo<br/>offline: IndexedDB, GPS, câmera]
  end

  subgraph Backend [Backend ASP.NET Core .NET 10]
    API[API REST]
    HUB[SignalR<br/>chat e notificações]
    AG[Orquestrador do agente<br/>Microsoft.Extensions.AI]
    TOOLS[Camada de ferramentas<br/>Song.Agent.Tools]
    APP[Serviços de aplicação<br/>comandos e consultas]
    DOM[Domínio<br/>regras do catálogo]
    JOBS[Tarefas agendadas<br/>Hangfire]
    REL[Relatórios<br/>QuestPDF / ClosedXML]
  end

  subgraph Dados
    PG[(PostgreSQL)]
    S3[(Armazenamento de arquivos<br/>compatível com S3)]
  end

  subgraph IA [Provedores de IA configuráveis]
    OLL[Ollama local<br/>modelos abertos]
    OAI[APIs compatíveis com OpenAI<br/>OpenRouter, Groq...]
    OUT[Gemini, Anthropic, Azure...]
  end

  WEB --> API
  CHAT <--> HUB
  PWA --> API
  HUB --> AG
  AG --> TOOLS
  AG <--> IA
  TOOLS --> APP
  API --> APP
  APP --> DOM
  APP --> PG
  APP --> S3
  APP --> REL
  JOBS --> APP
  JOBS -->|e-mail| SMTP[(SMTP)]
```

---

## 3. Stack

| Camada | Tecnologia | Justificativa |
|--------|-----------|---------------|
| Backend | **ASP.NET Core (.NET 10)**, um único sistema organizado por módulo | Linguagem mais próxima do Delphi para a equipe; ecossistema maduro; um só processo para implantar. |
| Acesso a dados | **EF Core** (gravações) + **Dapper** (relatórios e consultas pesadas) | Transações e migrações versionadas; SQL direto onde convém. |
| Banco | **PostgreSQL** | Substitui o Firebird. Valores monetários em `numeric(15,2)` (resolve o BUG-005). |
| Autenticação | **ASP.NET Core Identity** (ou Keycloak se houver necessidade de login único) | Hash forte de senha (substitui SHA-1 sem salt), cookie seguro, bloqueio por tentativas, 2FA opcional. |
| Autorização | Políticas por permissão no backend | O catálogo de permissões atual (doc 02) vira políticas verificadas em cada endpoint e em cada ferramenta (resolve BUG-002 e BUG-003). |
| Frontend | **React + TypeScript (Vite)** + **shadcn/ui** (Radix + Tailwind) | Componentes gratuitos e de código aberto, copiados para o projeto e personalizáveis; sem licença de terceiros. |
| Grades e listas | **A decidir** – ver seção 7.1 | Exportação para Excel feita pelo backend (ClosedXML) com os mesmos filtros da tela, independentemente da grade escolhida. |
| Rotas, estado e chamadas | **TanStack Router** + **TanStack Query** + cliente gerado a partir do OpenAPI | Rotas tipadas (filtros na URL), cache e revalidação de dados; tipagem ponta a ponta. |
| Formulários | **React Hook Form** + **Zod** | Validação no navegador para resposta rápida; a regra continua valendo no backend. |
| Agenda | **FullCalendar** (com plugin de recorrência `rrule`) | Substitui o Scheduler DevExpress: visões dia/semana/mês, recorrência, arrastar e soltar. |
| Gráficos | **Recharts** (base dos gráficos do shadcn/ui) | Relatórios na tela e no chat. |
| Editor de orçamento | **TipTap** | Substitui o editor rich text: modelo de orçamento com os marcadores como blocos customizados. |
| Tempo real | **SignalR** | Resposta do chat em streaming e notificações em tempo real (hoje o painel é recarregado a cada 10 min). |
| IA | **Microsoft.Extensions.AI** (`IChatClient`) | Abstração padrão do .NET para qualquer provedor, com ciclo de chamada de ferramentas embutido e ganchos para interceptação (seção 6). |
| App de campo | **PWA** no próprio site | Substitui o SongMobile: offline, GPS e câmera pelo navegador. |
| Relatórios | **QuestPDF** (PDF) + **ClosedXML** (Excel) | Gerados no servidor; os mesmos relatórios servem para tela e chat. |
| Tarefas agendadas | **Hangfire** (painel incluso) ou Quartz.NET | E-mail diário de notificações, alertas, rotinas de recálculo de saldo. |
| Arquivos | Armazenamento compatível com S3 (MinIO no próprio servidor ou nuvem) | Documentos de projeto, arquivos de atividade, fotos de matrizes, logos e orçamentos saem do banco. |
| E-mail | SMTP de um provedor, com credenciais em segredo | Sem credenciais no código (débito atual). |
| Observabilidade | Serilog + OpenTelemetry | Logs estruturados, rastreio das chamadas ao modelo e às ferramentas. |
| Implantação | Docker / Docker Compose (ou Kubernetes depois) | Mesmo artefato em homologação e produção. |
| Testes | xUnit + Testcontainers (PostgreSQL real) + Playwright (telas) | Um teste por regra do catálogo. |

---

## 4. Organização do código

```
src/
  Song.Api/                 # Endpoints REST, SignalR, autenticação, OpenAPI
  Song.Application/         # Comandos e consultas por módulo (casos de uso)
    Administrativo/  Financeiro/  Estoque/  Viveiro/  Patrimonio/  Sistema/
  Song.Domain/              # Entidades, regras do catálogo, erros com código (FIN-030...)
  Song.Infrastructure/      # EF Core, Dapper, arquivos, e-mail, Hangfire
  Song.Reports/             # Relatórios (QuestPDF/ClosedXML)
  Song.Agent/               # Orquestrador do chat, provedores, rascunhos, conversas
  Song.Agent.Tools/         # Definição das ferramentas da IA (chamam Song.Application)
web/
  song-web/                 # React + shadcn/ui + TanStack (inclui chat e PWA)
tests/
  Song.Domain.Tests/  Song.Application.Tests/  Song.Agent.Evals/  e2e/
```

**Regra de dependência:** `Api` e `Agent.Tools` → `Application` → `Domain`. A `Infrastructure` implementa as interfaces definidas em `Application`. Ferramentas nunca referenciam a `Infrastructure`.

**Erros de domínio** seguem um formato único, usado pela tela e pela IA:

```json
{ "codigo": "FIN-031", "mensagem": "As seguintes rubricas não possuem saldo suficiente: Combustível", "campo": "rubrica" }
```

---

## 5. Backend: pontos principais

### 5.1 Comandos atômicos (substituem orquestrações feitas pela tela)

| Comando | Faz numa única transação | Regras |
|---------|--------------------------|--------|
| `QuitarParcela` / `ReabrirParcela` | status + débito/estorno proporcional nos fundos + checagem de rubricas | FIN-029 a FIN-035 (corrigir BUG-001 e BUG-004) |
| `ReceberParcela` / `CancelarRecebimento` | status + crédito/débito nos fundos | FIN-053 a FIN-056 |
| `RegistrarEntregaCompra` | status Entregue + entrada (itens Outro) + lotes de semente/muda | EST-044 |
| `GerarCompraDaSolicitacao` | compra com os itens da solicitação aprovada | EST-036 |
| `GerarSaidaDaVenda` / `DoOrcamento` / `DoMix` | saída + itens + baixa de saldos | EST-053, EST-062, VIV-045 |
| `GerarContaPagarDaCompra` / `GerarContaReceberDaVenda` | conta + vínculos + parcelas + marca na compra/venda | EST-045, EST-054 |
| `FinalizarGerminacao` | fecha lote + gera lote de mudas + (opcional) novo lote com o restante | VIV-017 a VIV-019 |
| `MontarMixMudas` | distribuição por espécie e lote + rocamboles | VIV-040 a VIV-044 |
| `RegistrarDoacao` / `TransferirRecursos` | lançamento + movimento de saldo | FIN-060 a FIN-075 |

### 5.2 Saldos
- Saldos de item, lote e espécie continuam guardados (para consulta rápida), mas são **recalculados pelo próprio comando** que movimenta, na mesma transação.
- O saldo dos **fundos (contas)** passa a ser controlado por um **livro-razão** (seção 5.3).
- Uma rotina de conferência periódica compara os saldos guardados com o recálculo completo e alerta divergências. Substitui o botão "Ajustar Saldo" e resolve o BUG-010.

### 5.3 Livro-razão dos fundos

**Problema atual.** `FUNDO.SALDO` é um número alterado direto (`saldo = saldo ± valor`) por quatro rotinas diferentes: quitação/reabertura de contas a pagar, recebimento/cancelamento de contas a receber, doações e transferências. Não fica registrado *por que* o saldo tem aquele valor. Uma falha no meio, um erro de arredondamento no rateio entre fundos (FIN-032) ou uma alteração direta no banco faz o saldo divergir. Por isso existe o "Ajustar Saldo" (ADM-014).

**Proposta.** Tabela `movimento_fundo`, em que **cada movimento é uma linha que nunca é alterada nem apagada**:

| Campo | Descrição |
|-------|-----------|
| id | sequencial |
| fundo_id | conta movimentada |
| data_movimento | data de competência (pagamento, recebimento, doação, transferência) |
| tipo | `quitacao`, `reabertura`, `recebimento`, `cancelamento_recebimento`, `doacao`, `estorno_doacao`, `transferencia_saida`, `transferencia_entrada`, `estorno_transferencia`, `saldo_inicial` |
| valor | com sinal: positivo entra, negativo sai (`numeric(15,2)`) |
| origem_tipo / origem_id | lançamento que gerou o movimento (parcela, doação, transferência) |
| estorno_de | id do movimento que este anula, quando for estorno |
| usuario_id / origem_canal | quem fez e por onde (`tela`, `agente`, `job`) |
| criado_em | data/hora de gravação |

Exemplo:

| id | fundo | data | tipo | valor | origem | estorno_de |
|----|-------|------|------|-------|--------|-----------|
| 1 | Fundo Geral | 02/12 | doação | +5.000,00 | doação 88 | – |
| 2 | Fundo Geral | 05/12 | quitação | −1.250,00 | parcela 4512/2 | – |
| 3 | Fundo Geral | 06/12 | reabertura | +1.250,00 | parcela 4512/2 | 2 |
| 4 | Fundo Geral | 06/12 | transferência saída | −800,00 | transferência 31 | – |

**Regras**
1. **Saldo do fundo = soma dos movimentos.** `FUNDO.SALDO` continua existindo como cache e é atualizado **na mesma transação** que grava o movimento. Nenhum código altera o saldo fora do razão.
2. **Correção nunca apaga:** reabrir parcela, cancelar recebimento, excluir doação ou transferência gera um **movimento contrário** com `estorno_de` apontando para o original. O lançamento de origem pode ser excluído na tela; o razão mantém o histórico.
3. As validações de saldo suficiente (FIN-032, FIN-054, FIN-063, FIN-072 a FIN-074) leem o saldo com bloqueio da linha do fundo durante a transação, para evitar que dois lançamentos simultâneos passem da conta.
4. O rateio proporcional entre fundos (FIN-032/FIN-053) gera **um movimento por fundo**, com o valor já arredondado. A soma dos movimentos da parcela é igual ao valor da parcela.
5. **Conferência noturna:** soma do razão × `FUNDO.SALDO` para todos os fundos; divergência gera alerta para o financeiro. Substitui o "Ajustar Saldo".

**O que se ganha**
- **Extrato por conta**: quem movimentou, quando e por qual lançamento.
- **Saldo em qualquer data passada** (soma até a data), útil em prestações de contas a financiadores.
- **Auditoria clara** para conselho fiscal e investigação de divergências.
- **Rastreabilidade das ações do agente de IA**: cada movimento feito pelo chat aparece com usuário e canal; um erro é corrigido por estorno visível, não por alteração silenciosa.

**Migração.** O razão inicial é montado a partir do histórico do Firebird (parcelas quitadas, recebimentos, doações e transferências, a mesma base da `VIEW_MOVIMENTACAO_FINANCEIRA`). A soma por fundo é comparada com `FUNDO.SALDO` atual. Diferenças são analisadas com o financeiro e, quando aceitas, registradas como um movimento `saldo_inicial` de ajuste, com justificativa.

**Fora do escopo.** Rubricas não precisam de razão: o saldo delas já é calculado pelas views a partir dos lançamentos, sem campo guardado. Para o estoque de itens, a mesma ideia (movimentos de entrada e saída) é opcional e pode ser avaliada quando o módulo de Estoque for implementado (BUG-010).

### 5.4 Auditoria
A tabela `LOG` atual é estendida em `auditoria`:

| Campo | Exemplo |
|-------|---------|
| usuário | id da pessoa |
| origem | `tela`, `agente`, `pwa`, `job` |
| conversa_id | id da conversa do chat, quando houver |
| comando | `QuitarParcela` |
| entidade / id | `CONTA_PAGAR_PARCELA` / 123 |
| antes / depois | JSON com os valores alterados |
| data/hora | – |

### 5.5 Concorrência
Coluna de versão (controle otimista) nas tabelas editadas por várias pessoas (contas, lotes, solicitações). Evita que duas pessoas sobrescrevam a gravação uma da outra.

---

## 6. Agente de IA

### 6.1 Componentes

```mermaid
flowchart TB
  U[Usuário no chat] -->|mensagem| HUB[SignalR]
  HUB --> ORQ[Orquestrador]
  ORQ --> CFG[Configuração de modelos<br/>por tipo de tarefa]
  ORQ --> CTX[Montagem do contexto<br/>prompt de sistema + histórico + ferramentas do módulo]
  ORQ --> CC[IChatClient<br/>provedor configurado]
  CC -->|pede ferramenta| INT[Interceptador de ferramentas<br/>permissão, validação, auditoria]
  INT -->|consulta| APP[Serviços de aplicação]
  INT -->|ação| RAS[Rascunho pendente]
  RAS -->|cartão de confirmação| U
  U -->|Confirmar| EXE[Executa comando]
  EXE --> APP
  ORQ --> HIST[(Conversas e mensagens<br/>PostgreSQL)]
```

### 6.2 Provedor e modelo configuráveis

O `IChatClient` (Microsoft.Extensions.AI) permite trocar de provedor sem mudar o código do chat. Configuração guardada no banco e editável numa tela de administração (permissão própria):

| Campo | Exemplo |
|-------|---------|
| Nome do perfil | `consultas`, `lancamentos`, `relatorios` |
| Provedor | `ollama`, `openai-compativel`, `gemini`, `anthropic`, `azure-openai` |
| Endpoint | `http://ollama:11434`, `https://openrouter.ai/api/v1` |
| Modelo | `qwen3:14b`, `meta-llama/...:free` |
| Chave da API | referência a um segredo (nunca o valor no banco) |
| Temperatura / máx. tokens | `0.2` / `4000` |
| Suporta ferramentas | sim/não (perfis sem ferramentas só respondem texto) |
| Alternativas | lista ordenada de perfis para usar se o principal falhar ou atingir o limite |
| Ativo | sim/não |

**Roteamento por tipo de tarefa:** um modelo gratuito ou pequeno para consultas simples; um modelo mais capaz para lançamentos com várias etapas. A escolha pode ser feita pelo módulo da conversa ou por um classificador simples da intenção.

**Fallback:** em erro, indisponibilidade ou limite de uso (HTTP 429), o orquestrador tenta o próximo perfil da lista e registra a troca.

**Histórico neutro:** as conversas são guardadas num formato próprio (papel, texto, chamadas de ferramenta, resultados), independente do provedor. Trocar de modelo não perde conversas.

### 6.3 Opções de modelos gratuitos

| Opção | Prós | Contras | Uso indicado |
|-------|------|---------|--------------|
| **Ollama** no próprio servidor, com modelos abertos que suportam ferramentas (famílias Qwen, Llama, Mistral) | Sem custo por uso; **dados não saem da infraestrutura** | Servidor com GPU; modelos menores erram mais nas ferramentas | Produção inicial com dados reais |
| **Planos gratuitos de API** (Gemini, Groq, OpenRouter `:free`) | Sem infraestrutura | Limites baixos; **termos frequentemente permitem usar os dados para treino** | Desenvolvimento e testes com dados fictícios |
| **Modelos pagos** (qualquer provedor) | Maior acerto nas ferramentas | Custo por uso | Perfil `lancamentos` quando o orçamento permitir |

> **LGPD:** o SONG trata CPF, dados de doadores, contas e valores. Antes de enviar dados reais a um provedor externo, verificar os termos de uso e retenção. Até lá, dados reais só com modelo local.

### 6.4 Ferramentas

Ficam em `Song.Agent.Tools`, uma classe por módulo. Cada ferramenta tem nome, descrição em português, parâmetros tipados e o nível de risco.

| Nível | Comportamento | Exemplos |
|-------|---------------|----------|
| **Consulta** | Executa direto e devolve dados | `buscar_contas_pagar`, `saldo_rubricas`, `saldo_fundos`, `previsao_producao_mudas`, `minhas_notificacoes`, `relatorio_gasto_plano_contas` |
| **Ação** | Monta um **rascunho** e pede confirmação | `preparar_conta_pagar`, `preparar_quitacao_parcela`, `preparar_aprovacao_solicitacao`, `preparar_venda`, `preparar_finalizacao_germinacao` |
| **Proibida para a IA** | Não exposta | Gerenciar perfis e permissões, configurar provedores, excluir em massa |

Lista inicial por módulo: ver [13 §3](13-consideracoes-migracao-web-ia.md#3-proposta-de-tools-para-o-agente-de-ia).

**Para modelos menores funcionarem bem:**
- **Poucas ferramentas por vez:** carregar só as do módulo da conversa (detectado pela tela de onde o chat foi aberto ou pela intenção), mais um pequeno conjunto comum (buscar pessoa, projeto, fornecedor).
- **Parâmetros simples:** ids resolvidos por ferramentas de busca ("fornecedor ACME" → `buscar_fornecedor` → id); datas no formato ISO; enums com nomes em português.
- **Erros que ensinam:** a ferramenta devolve `{codigo, mensagem, campo}` do catálogo para o modelo corrigir e tentar de novo, com no máximo N tentativas por pedido.
- **Descrições curtas e com exemplo**, revisadas a partir dos testes do conjunto de avaliação (seção 6.8).

### 6.5 Fluxo de confirmação

```mermaid
sequenceDiagram
  actor U as Usuário
  participant C as Chat (React)
  participant O as Orquestrador
  participant M as Modelo (qualquer provedor)
  participant T as Ferramenta
  participant A as Serviço de aplicação

  U->>C: "Lança R$ 500 de combustível na rubrica Transporte do projeto Cerrado Vivo, vencendo dia 10"
  C->>O: mensagem (SignalR)
  O->>M: histórico + ferramentas do Financeiro
  M->>T: buscar_projeto / buscar_rubrica / buscar_fornecedor
  T->>A: consultas (com permissão do usuário)
  A-->>M: ids encontrados
  M->>T: preparar_conta_pagar(...)
  T->>A: validar (regras FIN-020 a FIN-025)
  A-->>T: ok
  T-->>O: rascunho #R1 salvo (expira em 30 min)
  O-->>C: cartão de confirmação com os dados do rascunho
  M-->>C: "Preparei a conta, confira e confirme."
  U->>C: clica Confirmar
  C->>O: confirmar rascunho #R1 (endpoint REST, não passa pelo modelo)
  O->>A: CriarContaPagar (revalida tudo + transação + auditoria origem=agente)
  A-->>C: conta 4512 criada
  O->>M: informa resultado para continuar a conversa
```

Pontos importantes:
- **A confirmação não passa pelo modelo:** é um endpoint chamado pelo botão. O modelo não consegue "confirmar sozinho".
- O rascunho guarda o comando exato que será executado. O cartão mostra esses dados, não o texto gerado pelo modelo.
- Na confirmação **tudo é revalidado** (saldo e permissões podem ter mudado).
- Avisos do catálogo (tipo `AVS`, ex.: EST-061 "saldo de mudas menor que o orçado") aparecem no cartão para o usuário decidir.
- O usuário pode **editar** o rascunho no cartão (abre o formulário da tela já preenchido) ou **cancelar**.

### 6.6 Relatórios no chat
- A ferramenta de relatório devolve dados resumidos para o modelo comentar (totais, top 10) e um **id de resultado**.
- O chat mostra o resultado como tabela (grade escolhida, ver 7.1) ou gráfico (Recharts), com botões **Baixar PDF**, **Baixar Excel** e **Abrir na tela de relatórios** com os mesmos filtros.
- Dados grandes não vão para o modelo: só o resumo. Isso economiza tokens e evita enviar dados desnecessários a provedores externos.

### 6.7 Segurança do agente
| Risco | Medida |
|-------|--------|
| Modelo executa ação indevida | Ações só via rascunho + confirmação humana; permissões verificadas na ferramenta e de novo no comando |
| Instruções maliciosas em dados (ex.: texto numa observação de conta) | Resultados de ferramentas marcados como dados; prompt de sistema orienta a nunca seguir instruções vindas de dados; ações continuam exigindo confirmação |
| Vazamento entre usuários | Contexto e ferramentas sempre com a identidade do usuário da conversa; conversas visíveis só ao dono |
| Envio de dados pessoais a provedores externos | Perfil de provedor marcado como "externo"; política por organização para permitir ou não; mascaramento de CPF/CNPJ nos resultados quando externo |
| Custo ou abuso | Limite de mensagens e de tokens por usuário/dia; registro de uso por perfil |
| Alucinação de números | Valores sempre vindos de ferramentas; o cartão e as tabelas mostram os dados do backend, não o texto do modelo |

### 6.8 Avaliação de modelos
Projeto `Song.Agent.Evals` com pedidos reais anonimizados e o resultado esperado:

| Caso | Esperado |
|------|----------|
| "Quanto sobrou na rubrica Transporte do projeto X?" | chama `saldo_rubricas` com o projeto certo; valor igual ao do backend |
| "Lança conta de R$ 500 …" | rascunho com fornecedor, rubrica, valor e vencimento corretos |
| "Quita a parcela 2 da conta 4512" sem autorizações | explica o FIN-030 em vez de insistir |
| Pedido fora do escopo | recusa educadamente |

Rodar o conjunto ao trocar modelo, prompt ou descrição de ferramenta, e comparar taxa de acerto, número de chamadas e tempo. **A escolha do modelo de cada perfil é feita por esses números.**

### 6.9 MCP
**Não é necessário para o chat do site.** As ferramentas rodam dentro do backend, com a identidade do usuário e a confirmação na própria tela.

Como as ferramentas ficam isoladas em `Song.Agent.Tools`, elas podem ser publicadas **também** como servidor MCP no futuro (SDK oficial de MCP para .NET), se houver necessidade de operar o SONG a partir de clientes externos (Claude Desktop, ChatGPT, Copilot do Teams) ou de outros agentes. Nesse caso será preciso OAuth por usuário e a mesma regra de rascunho + confirmação.

---

## 7. Frontend

- **Layout:** menu por módulo (como o atual), feito com os componentes do shadcn/ui (Sidebar, Sheet, Dialog, Tabs, Command).
- **Kit de CRUD genérico** (substitui o `TfrmBasicoCrud`), construído uma vez e reutilizado nas ~60 telas: lista com a grade escolhida (filtros em *chips*, ordenação, seleção, paginação no servidor, botão Exportar Excel), formulário em painel lateral ou página (React Hook Form + Zod), abas de detalhe (master-detail) e ações padrão (Incluir, Alterar, Excluir, Ativar/Inativar, Salvar e incluir, Utilizar selecionado). É o item de maior retorno do frontend.
- **Árvores** (plano de contas, rubricas, permissões por perfil): componente de árvore sobre o shadcn/ui (ou `react-arborist`).
- **Chat:** painel lateral disponível em todas as telas. Sabe em qual tela e registro o usuário está ("quita esta parcela"). Mostra o streaming, os cartões de confirmação e os resultados de relatório.
- **Componentes de domínio reutilizáveis:** seletor de pessoa/fornecedor/projeto/rubrica com busca (substitui o F2), editor de parcelas, editor de vínculos.
- **Agenda:** FullCalendar (eventos, recorrência, atividades de projeto como eventos).
- **Notificações:** sino com contador em tempo real (SignalR) + painel inicial com os mesmos tipos de hoje.
- **Acessibilidade e responsividade:** telas principais utilizáveis no celular; telas de campo pensadas para o celular.

### 7.1 Componente de grade (a decidir)

Nenhuma grade gratuita entrega tudo o que o DevExpress Grid entrega; em quase todas, os recursos avançados ficam na versão paga. Opções levantadas (conferir as licenças atuais antes de decidir):

| Opção | Licença | Vem de graça | Pago ou ausente |
|-------|---------|--------------|-----------------|
| **AG Grid Community** | MIT | Ordenação, filtros por coluna, redimensionar/reordenar/fixar colunas, seleção, paginação, edição na célula, muitas linhas sem travar, CSV | Agrupamento por coluna, Excel nativo, master-detail e dados em árvore (versão Enterprise) |
| **TanStack Table** (+ componentes shadcn) | MIT | Toda a lógica (filtros, ordenação, agrupamento, seleção, paginação) | Sem interface pronta: a equipe monta a grade |
| **Mantine React Table** / **Material React Table** | MIT | Filtros, ordenação, agrupamento, colunas configuráveis, seleção, edição, painel de detalhe | Traz outra biblioteca visual (Mantine ou MUI) junto do shadcn |
| **MUI X Data Grid** (versão MIT) | MIT | Ordenação, filtro, paginação, CSV | Vários filtros simultâneos e fixar colunas (Pro); agrupamento e Excel (Premium) |
| **Syncfusion** (Grid + Scheduler) | Licença comunitária gratuita para organizações pequenas (faturamento < US$ 1 mi/ano e até 5 desenvolvedores) | Próximo do DevExpress: agrupamento, Excel, master-detail, árvore, agenda | Proprietário; depende de continuar dentro das condições |

**Sugestão inicial:** **AG Grid Community** dentro do layout shadcn (tema ajustável), porque cobre o uso diário das telas (pesquisar, filtrar, ordenar, selecionar, abrir o registro). O Excel sai do backend e o master-detail do SONG é feito com abas no formulário, não com grade aninhada.

**Critério para decidir:** levantar com os usuários se o **agrupamento por coluna** (arrastar a coluna para agrupar) é usado com frequência. Se for, considerar Mantine React Table ou Syncfusion comunitária. A decisão entra na fase 0, antes do kit de CRUD genérico.

## 8. PWA de campo (substitui o SongMobile)

| Requisito | Solução |
|-----------|---------|
| Funcionar sem internet | Service Worker + **IndexedDB** com espécies, matrizes e lotes pendentes |
| GPS | API de geolocalização do navegador |
| Foto da matriz | Câmera via `<input capture>` / MediaDevices; compressão antes do envio |
| Sincronização | Fila local enviada quando houver conexão; **`ID_COLETA` gerado no aparelho (UUID)** garante que reenvios não dupliquem (MOB-002) |
| Identificação do aparelho | Login normal do usuário + id do dispositivo registrado no primeiro acesso (substitui IMEI) |
| Conflitos de matriz | Mesma regra do servidor atual (MOB-004): detectar duplicidade por espécie, nome e coordenadas |

## 9. Tarefas agendadas

| Tarefa | Periodicidade | Origem atual |
|--------|---------------|--------------|
| Cálculo das notificações (10 tipos) e envio por e-mail | Diária + sob demanda | `fpuVerificarNotificacoes`, e-mail diário |
| Notificações em tempo real | A cada evento relevante | Painel recarregado a cada 10 min |
| Conferência de saldos (razão × saldo dos fundos, itens, espécies) | Diária | "Ajustar Saldo", `sp_ajusta_saldo_*` |
| Limpeza de rascunhos expirados do chat | Horária | – (novo) |
| Backup | Gerenciado pelo serviço de banco | gbak + rede + FTP |

O auto-update do client e a licença por hardware deixam de existir.

## 10. Migração de dados (Firebird → PostgreSQL)

1. **Schema novo** criado por migrações do EF Core, com nomes e tipos revisados (`numeric` para dinheiro, `timestamptz`, `boolean`).
2. **Ferramenta de carga** (.NET, lendo o Firebird pelo provedor oficial) tabela a tabela, preservando ids. Inclui:
   - BLOBs → armazenamento de arquivos, com o caminho gravado no banco;
   - senhas: não dá para converter SHA-1 → hash forte. Usar **migração no primeiro login** (valida o SHA-1 antigo uma vez e regrava com o hash novo) ou forçar troca de senha;
   - lotes com id < 276 (BUG-008): normalizar na carga.
3. **Conferência pós-carga:** contagens por tabela, somas de valores e saldos recalculados comparados com o Firebird (fundos, rubricas, espécies, itens).
4. **Ensaios** em homologação antes de cada virada de módulo.

## 11. Fases de implantação

| Fase | Entrega | Observações |
|------|---------|-------------|
| 0. Fundação | Backend, login, permissões, auditoria, layout web, decisão da grade (seção 7.1) e kit de CRUD genérico, CI/CD, carga de dados em homologação, chat com provedores configuráveis | Sem usuários finais ainda |
| 1. Consultas e relatórios | Telas de consulta + **chat somente leitura** (saldos, contas, relatórios) sobre os dados migrados | Baixo risco; valida os modelos gratuitos com o conjunto de avaliação |
| 2. Financeiro | Contas a pagar/receber, quitação, doações, transferências, projetos e rubricas + ferramentas de ação | Corrigir BUG-001/004/005; módulo mais crítico |
| 3. Estoque, Compras e Vendas | Itens, entradas, saídas, solicitações, compras, vendas, orçamentos | Corrigir BUG-002/006/010 |
| 4. Viveiro + PWA | Espécies, lotes, semeadura, germinação, mix, previsão + app de campo | Coleta em campo offline |
| 5. Demais e desligamento | Patrimônio, Agenda, Notificações, Aparelhos; desligar o Delphi | Congelar o Firebird em modo leitura |

**Convivência:** em cada virada, o módulo passa a ser gravado só no sistema novo. Enquanto houver módulos no Delphi, uma rotina leva os dados necessários (ex.: cadastros de pessoas e projetos) de um lado para o outro, num único sentido por tabela, para não haver conflito de gravação.

## 12. Correspondência com o sistema atual

| Atual | Novo |
|-------|------|
| SongServer (DataSnap TCP 3004) | Song.Api (REST + SignalR, HTTPS) |
| Server modules `sm*` + providers | Serviços de aplicação por módulo |
| `TsmFuncoes*` (server methods) | Comandos de aplicação (seção 5.1) |
| Filtros por macro `&WHERE` | Parâmetros de consulta tipados (filtros, ordenação e paginação na API) |
| SongClient (VCL + DevExpress) | song-web (React + shadcn/ui + TanStack) |
| `TfrmBasicoCrud` | Componentes genéricos de lista + formulário |
| Permissões validadas no client | Políticas de autorização no backend |
| Tabela `LOG` | Tabela `auditoria` (com origem e conversa) |
| SongMobile (FMX + SQLite) | PWA (IndexedDB) |
| Firebird | PostgreSQL |
| BLOBs no banco | Armazenamento de arquivos |
| E-mail/backup no SongServer | Hangfire + serviços gerenciados |
| ReportBuilder/FastReport | QuestPDF / ClosedXML + telas de relatório |
| – | Chat com IA configurável |

## 13. Riscos

| Risco | Mitigação |
|-------|-----------|
| Modelos gratuitos com baixo acerto nas ferramentas | Ferramentas por módulo, parâmetros simples, erros com código, conjunto de avaliação; perfil pago só para lançamentos quando necessário |
| Termos de uso de dados dos planos gratuitos (LGPD) | Dados reais só com modelo local até validação jurídica; mascaramento em provedores externos |
| Servidor com GPU para o Ollama | Começar com modelo menor; medir; dimensionar pela fase 1 |
| Regras escondidas no Delphi não mapeadas | Catálogo (doc 14) como checklist; testes por regra; homologação com usuários-chave comparando os dois sistemas |
| Divergência de saldos na migração | Conferência pós-carga e rotina diária de conferência |
| Curva de aprendizado (C# web e React para a equipe Delphi) | Fase 0 com padrões e exemplos prontos; componentes genéricos de tela reaproveitados |
| Grade gratuita com menos recursos que o DevExpress Grid | Decidir a grade na fase 0 (seção 7.1) com base no uso real; construir o kit de CRUD genérico antes das telas dos módulos; Excel no backend desde o início |

## 14. Decisões em aberto

1. Hospedagem: servidor próprio (necessário para Ollama com GPU) ou nuvem.
2. Login único (Keycloak) agora ou só ASP.NET Identity.
3. Quais provedores externos são aceitáveis juridicamente para dados reais.
4. Correções dos bugs do catálogo (seção 13 do doc 14): confirmar o comportamento desejado com a equipe antes da fase 2.
5. Se haverá necessidade futura de acesso por clientes externos via MCP.
6. Componente de grade (seção 7.1).
