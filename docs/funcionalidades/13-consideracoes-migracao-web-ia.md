# 13 – Considerações para a Migração Web e para o Agente de IA

## 1. Regras de negócio críticas a preservar (invariantes)

Resumo das principais. A lista completa, com códigos e onde cada regra é aplicada hoje, está no [catálogo de regras de negócio](14-catalogo-regras-negocio.md).

Estas regras hoje estão espalhadas entre client e servidor; na nova arquitetura **devem ficar no backend** (a IA e a UI Web chamarão a mesma camada de domínio):

**Financeiro**
1. Conta a pagar/receber: Σ vínculos = valor total; Σ parcelas = valor total; ≥ 1 vínculo e ≥ 1 parcela.
2. Quitação de parcela: exige 2 autorizações distintas se algum fundo vinculado `REQUER_AUTORIZACAO`; exige saldo real suficiente nas rubricas de origem; debita fundos proporcionalmente (arredondamento ajustado na última parcela); tudo atômico.
3. Reabrir/cancelar recebimento estorna fundos; excluir conta reabre/cancela antes.
4. Após quitação parcial, vínculos e valores individuais ficam bloqueados.
5. Doações e transferências: movimentam saldo de fundo; não podem ser alteradas, apenas excluídas (com estorno e checagem de saldo).
6. Projeto: Σ orçamentos das rubricas ≤ orçamento do projeto; valor financiado ≤ orçamento; Σ pagamentos ≤ valor a financiar; rateio por rubrica deve fechar.
7. Plano de contas/rubricas: identificador hierárquico automático; filho com mesmo tipo do pai; exclusão em cascata.

**Estoque / Viveiro**
8. Saldo de item, lote e espécie nunca negativo; saída de muda exige lote pronto para plantio; saída de Plantio só aceita muda.
9. Semeadura ≤ estoque do lote; classificação (perda) entre 1 e o saldo.
10. Finalizar germinação gera lote de mudas (e opcionalmente novo lote de sementes com o restante).
11. Saldos de espécie recalculados após qualquer movimentação (hoje `sp_ajusta_saldo_especie`).
12. Mix de mudas: mínimo de `qtde/400` mudas prontas por espécie e cobertura total.

**Compras / Vendas**
13. Solicitação aprovada é imutável; aprovar/negar exige permissão específica e itens; negar exige motivo.
14. Uma venda/saída por orçamento ou mix; uma saída por venda; avisos ao gerar segunda conta a pagar/receber para a mesma compra/venda.
15. Itens Semente/Muda são itens de sistema (não editáveis).

**Gestão**
16. Atividade com dependentes não finalizados não pode ser finalizada; `DATA_FINALIZACAO` automática.
17. Unicidades: login; nome+CPF de pessoa; razão social+CPF/CNPJ por tipo; nomes de projeto, item, local de uso, canteiro, matriz, câmara fria, tipo de espécie, área de atuação; tipo de notificação.

## 2. Débitos técnicos / riscos identificados no sistema atual

| Tema | Situação atual | Recomendação |
|------|----------------|--------------|
| Senhas | SHA‑1 sem salt, comparado diretamente no banco; senha guardada em texto no SQLite do mobile | Argon2/bcrypt; OAuth/OIDC; tokens no mobile |
| Autorização | Permissões verificadas apenas no client; servidor só exige login | RBAC no backend em cada endpoint/tool |
| Credenciais | SMTP e senha do banco no código/INI; licença com hash fixo no fonte | Secrets manager / variáveis de ambiente |
| SQL dinâmico | Alguns filtros/validações concatenam valores (`fprValidarCamposUnicos`, filtros por macro) | Queries parametrizadas/ORM |
| Lógica no client | Geração de parcelas, geração de lotes ao finalizar germinação, entradas ao receber compra, geração de saída/venda a partir de orçamento/mix são orquestradas pela UI | Mover para serviços de domínio transacionais (essencial para a IA) |
| Saldos denormalizados | `FUNDO.SALDO`, `ITEM.SALDO`, saldos de espécie/lote mantidos por código/procedure; existe ação "Ajustar Saldo" | Manter recálculo idempotente e/ou derivar de ledger de movimentações |
| Arquivos em BLOB | Documentos de projeto, arquivos de atividade, fotos de matrizes, logos e orçamentos no banco | Object storage (S3/GCS) com metadados no banco |
| Auto‑update / licença por hardware | Específico de desktop | Desnecessário na Web |
| Backup | gbak + rede + FTP agendado no servidor | Backup gerenciado do banco |
| Relatórios | ReportBuilder/FastReport | Geração server‑side (PDF/Excel) + dashboards |

## 3. Proposta de *tools* para o agente de IA

O agente deve operar **com a identidade e as permissões do usuário**, usando as mesmas APIs da UI Web. Sugestão de catálogo inicial (nomes ilustrativos):

### Consultas (somente leitura – baixo risco)
| Tool | Base atual |
|------|-----------|
| `buscar_pessoas`, `buscar_projetos`, `buscar_atividades`, `buscar_especies`, `buscar_lotes_semente`, `buscar_lotes_muda`, `buscar_compras`, `buscar_vendas`, `buscar_contas_pagar`, `buscar_contas_receber`, `buscar_patrimonio` | Datasets + filtros do [12](12-api-servidor.md) |
| `saldo_rubricas(projeto)`, `saldo_fundos(organizacao)` | `VIEW_RUBRICA_PROJETO`, `qSaldo` |
| `movimentacao_financeira(filtros)` | `VIEW_MOVIMENTACAO_FINANCEIRA` |
| `saldo_especies(filtros)` | `qSaldo_Semente_Muda` |
| `previsao_producao_mudas(especies, data)` | `fpuCalcularPrevisaoProducaoMuda` |
| `minhas_notificacoes()` | `fpuVerificarNotificacoes` |
| `agenda(periodo)` | `AGENDA_REGISTRO` + atividades do projeto |
| `relatorio_*` (gasto por plano de contas/fornecedor/atividade/área, contábil, matrizes produtivas…) | `smRelatorio` |

### Ações (escrita – exigir confirmação explícita do usuário)
| Tool | Regras a aplicar |
|------|------------------|
| `criar_atividade`, `alterar_status_atividade`, `comentar_atividade` | Regras 16, notificações |
| `criar_solicitacao_compra`, `aprovar_solicitacao`, `negar_solicitacao(motivo)`, `gerar_compra_da_solicitacao` | Regra 13 + permissão `estAnalizarSolicitacaoCompra` |
| `registrar_entrega_compra` (gera entrada/lotes) | Fluxo de [05 §6](05-compras-vendas-estoque.md#6-compras-frmcompra--estcompra) |
| `criar_conta_pagar` (vínculos + parcelas), `autorizar_conta_pagar`, `quitar_parcela(data)`, `reabrir_parcela` | Regras 1–4 |
| `criar_conta_receber`, `receber_parcela`, `cancelar_recebimento` | Regras 1, 3 |
| `registrar_doacao`, `transferir_recursos` | Regra 5 |
| `criar_orcamento`, `enviar_orcamento_email`, `gerar_venda_do_orcamento`, `gerar_saida_do_orcamento` | Regra 14 |
| `criar_venda`, `gerar_saida_da_venda`, `gerar_conta_receber_da_venda` | Regras 8, 14 |
| `registrar_semeadura`, `registrar_germinacao`, `finalizar_germinacao`, `registrar_classificacao` | Regras 9–11 |
| `montar_mix_mudas` | Regra 12 |
| `criar_evento_agenda` | Permissão de escrita na agenda |
| `dar_baixa_patrimonio` | Confirmação |

### Diretrizes
* **Human‑in‑the‑loop** para qualquer operação que movimente dinheiro, estoque ou altere status irreversíveis (aprovação de compra, quitação, baixa de patrimônio, finalizar germinação).
* Respeitar a matriz de permissões ([02](02-seguranca-e-permissoes.md)) e o modo "somente visualização" de agendas.
* Registrar na auditoria que a ação foi executada **pelo agente em nome do usuário** (estender a tabela `LOG` com origem/canal e justificativa).
* Usar as mensagens de validação atuais (ver docs 03–08) como respostas de erro estruturadas para que a IA consiga explicar e corrigir.
* Operações compostas (ex.: compra → entrada → conta a pagar) devem ser expostas como comandos atômicos no backend, não como sequência de chamadas da IA.
* As notificações (doc 08) são bons gatilhos para o agente agir proativamente (ex.: lembrar contas vencendo, rubricas estourando, atividades atrasadas).
