# 12 – API do Servidor (DataSnap)

O SongServer expõe dois tipos de interface:

1. **Datasets remotos** (`TDataSetProvider` por consulta) – CRUD genérico via ClientDataSet, com filtros por parâmetros.
2. **Server methods** (`TsmFuncoes*`) – regras de negócio, validações e operações transacionais.

Na migração, cada dataset tende a virar um recurso REST (`GET` com filtros, `POST/PUT/DELETE`), e cada server method um *endpoint* de ação/comando. Estes mesmos endpoints são os candidatos naturais a **tools do agente de IA** (ver [13](13-consideracoes-migracao-web-ia.md)).

## 1. Server modules de dados e filtros suportados

Filtros genéricos para todos: `TODOS`, `ID` (aceita lista `1;2;3`), `NOME` (like), `ATIVO`.

| Módulo | Datasets (tabela principal) | Filtros específicos (`fprMontarWhere`) |
|--------|----------------------------|----------------------------------------|
| `smAdministrativo` | Pessoa, Perfil, Perfil_Permissao, Pessoa_Perfil, Organizacao, Organizacao_Pessoa, Fundo, Projeto (+ Organizacao, Financiador, Financiador_Pagto, Finan_Pagto_Rubrica, Documento, Pessoa, Rubrica, Area), Atividade (+ Pessoa, Projeto, Arquivo, Vinculo, Comentario), Area_Atuacao, Area_Execucao | PESSOA: `LOGIN`, `TIPO`; PROJETO: `STATUS`; ATIVIDADE: `DATA`, `PROJETO` |
| `smFinanceiro` | Banco, Banco_Conta_Corrente, Fin_For_Cli, Plano_Contas, Rubrica, Conta_Pagar (+ Parcela, Vinculo, Autorizacao), Conta_Receber (+ Parcela, Vinculo), Transferencia_Financeira, Doacao | FIN_FOR_CLI: `TIPO`, `NOME_FANTASIA`, `RAZAO_SOCIAL`, `CPF_CNPJ`; PLANO_CONTAS: `TIPO`, `IDENTIFICADOR`; RUBRICA: `IDENTIFICADOR`; CONTA_PAGAR/RECEBER: `DATA`, `DATA_VENCIMENTO`, `DESCRICAO`, `FORNECEDOR`, `CLIENTE_FINANCIADOR`, `PLANO_CONTA`, `STATUS`, `FUNDO`, `DATA_PAGAMENTO_RECEBIMENTO`; só pagar: `PROJETO`, `PROJETO_ALOCADO`, `RUBRICA_ORIGEM_RECURSO`, `RESPONSAVEL_DESPESA`, `DATA_COMPRA`; TRANSFERENCIA: `PROJETO`, `FUNDO`, `DATA`, `TIPO` |
| `smEstoque` | Item, Entrada (+ Item), Saida (+ Item), Solicitacao_Compra (+ Item), Compra (+ Item), Venda (+ Item), Local_Uso, Item_Patrimonio, Patrimonio, Modelo_Orcamento, Orcamento (+ Item, Customizado) | ITEM: `TIPO`; ENTRADA: `ITEM`, `COMPRA`, `TIPO_ITEM`, `DATA`; SOLICITACAO: `DATA`, `PESSOA_SOLICITANTE`, `PESSOA_ANALISOU`, `STATUS`, `ITEM`; COMPRA: `DATA`, `PESSOA_COMPROU`, `STATUS_ENTREGA`, `ITEM`, `CODIGO_RASTREIO`, `FORNECEDOR`, `ESPECIE`; VENDA: `ITEM`, `PESSOA_VENDEU`, `CLIENTE`, `ESPECIE`, `DATA`; SAIDA: `DATA`, `TIPO`, `VENDA`, `ITEM`, `ESPECIE`; PATRIMONIO: `ITEM`, `DATA`, `IDENTIFICACAO`, `STATUS`, `LOCALIZACAO`, `NOTA_FISCAL`; ORCAMENTO: `DATA`, `PESSOA_VENDEU`, `CLIENTE` |
| `smViveiro` | Especie (+ Bioma), Matriz, Lote_Semente (+ Matriz, Semeadura, Germinacao), Lote_Muda (+ Classificacao, Canteiro), Canteiro, Familia_Botanica, Camara_Fria, Tipo_Especie, Mix_Muda (+ Especie, Especie_Lote, Especie_Lote_Canteiro) | ESPECIE: `NOME`, `NOME_CIENTIFICO`, `FAMILIA_BOTANICA`, `CLASSIFICACAO`, `BIOMA`; MATRIZ: `ESPECIE`; LOTE_SEMENTE: `ESPECIE`, `STATUS`, `ID_COLETA`, `DATA`; LOTE_MUDA: `ESPECIE`, `LOTE_SEMENTE`, `STATUS`, `DATA` |
| `smSistema` | Notificacao (+ Pessoa), Agenda (+ Pessoa), Agenda_Registro, Aparelho_Externo | AGENDA: `TIPO`; AGENDA_REGISTRO: `DATA`, `TIPO`, `ID_PAI` |
| `smLookup` | ~40 lookups (pessoa, organização, financiador, fornecedor, cliente, banco/conta corrente, atividade, projeto, cidade, espécie, matriz, canteiro, plano de contas, rubrica, item, compra, fundo, lotes, local de uso, família, câmara fria, agenda, item patrimônio, maiores doadores, áreas, tipo de espécie, modelos de orçamento, canteiros semeados/plantados) | ATIVIDADE: `PROJETO`, `STATUS_DIFERENTE`; PROJETO: `STATUS_DIFERENTE`; PESSOA: `LOGIN`, `TIPO`; LOTES: `ESPECIE`, `STATUS`, `POSSUI_ESTOQUE`; RUBRICA/PROJETO_RUBRICA/PROJETO_AREA: `PROJETO`, `ATIVIDADE`; ESPECIE: `ESPECIE_NATIVA_CERRADO`; etc. |
| `smRelatorio` | Saldo_Rubrica, Saldo_Semente_Muda, Taxas_Especie, Patrimonio, Gasto_Area_Atuacao, Transferencia_Financeira, Gasto_Fornecedor, Gasto_Atividade, Matriz_Produtiva, Gasto_Plano_Contas (+ Detalhado), Lote_Semente/Muda_Comprado, Lote_Semente/Muda_Vendido, View_Movimentacao_Financeira, Saldo, Tubete_Semeado, Conta_Pagar | `DATA`, `PROJETO`, `FUNDO`, `ORGANIZACAO`, `FORNECEDOR`, `ATIVIDADE`, `ESPECIE`, `PLANO_CONTA`, `TIPO`, `PESSOA`, `ABERTO`, `CLASSIFICACAO`, `BIOMA`, `CATEGORIA`, `SALDO_POSITIVO` |

### Gatilhos executados no servidor ao gravar (provider events)

| Dataset | Evento | Efeito |
|---------|--------|--------|
| todos | AfterUpdateRecord | Grava `LOG` (auditoria) |
| Atividade | AfterUpdateRecord | Define/limpa `DATA_FINALIZACAO` conforme status |
| Doação | BeforeUpdateRecord | Credita fundo na inclusão; debita na exclusão (exige saldo) |
| Transferência financeira | BeforeUpdateRecord | Debita origem / credita destino; estorno na exclusão (exige saldos) |
| Saída / Saída item | Before/AfterUpdateRecord | `sp_ajusta_saldo_especie` das espécies afetadas |
| Lote semente, Lote muda, Semeadura, Germinação, Classificação | AfterUpdateRecord | `sp_ajusta_saldo_especie` (sementes e/ou mudas) |

## 2. Server methods

### Comuns a todos os `TsmFuncoes*` (herdados de `TsmFuncoesBasico`)
| Método | Descrição |
|--------|-----------|
| `fpuGetId(tabela)` | Próximo ID do generator |
| `fpuDataHoraAtual` | Data/hora do servidor |
| `fpuTestarConexao` | Ping |
| `fpuVerificarAlteracao(tabela, ultimaSync)` | Há registros alterados no LOG desde a data? |
| `ppuEnviarEmail(assunto, msg, destinatário, nomeAnexo, anexo)` | Envio assíncrono de e‑mail |

### `TsmFuncoesGeral`
| Método | Descrição |
|--------|-----------|
| `fpuVerificarNovaVersao(versaoAtual)` | Retorna a próxima versão disponível do client (acesso anônimo) |
| `fpuBaixarAtualizacao(versao)` | Stream do pacote de atualização (acesso anônimo) |

### `TsmFuncoesAdministrativo`
| Método | Descrição |
|--------|-----------|
| `fpuInfoPessoa(login)` | Id e nome da pessoa do login |
| `fpuPermissoesUsuario(login)` | Permissões (perfil, permissão, flags, tipo) |
| `fpuValidarLogin(id, login)` | Login único |
| `fpuValidarNomeCpfPessoa(id, nome, cpf)` | Nome+CPF único |
| `fpuValidarFinanciadorFornecedorCliente(id, tipo, razaoSocial, cpfCnpj)` | Unicidade em `FIN_FOR_CLI` |
| `fpuValidarNomeProjeto(id, nome)` | Nome de projeto único |
| `fpuValidarAreaProjeto(idProjeto, idArea)` | Área não repetida no projeto |
| `fpuValidarNomeAreaAtuacao(id, nome)` | Nome único |
| `fpuSomaOrcamentoRubrica(idProjeto)` | Soma dos orçamentos das rubricas |
| `fpuSomaPagametosFinanciador(idProjetoFinanciador)` | Soma dos pagamentos do financiador |
| `ppuValidarFinalizarAtividade(idAtividade)` | Erro se houver dependentes não finalizadas |

### `TsmFuncoesFinanceiro`
| Método | Descrição |
|--------|-----------|
| `fpuGerarIdentificadorPlanoContas(idPai)` / `fpuGerarIdentificadorRubrica(idPai)` | Próximo identificador hierárquico |
| `fpuVerificarDependenciasPlanoConta(identificador)` / `fpuVerificarDependenciasRubrica(identificador)` | Possui filhos? |
| `ppuQuitarParcela(idParcela, dataPagamento)` | Quita parcela de conta a pagar (autorizações, saldo de rubrica, débito de fundos, transação) |
| `ppuReabrirParcela(idParcela)` | Reabre e estorna fundos |
| `ppuReabrirTodasParcelasContaPagar(idConta)` | Reabre todas as quitadas |
| `ppuReceberParcela(idParcela)` | Baixa parcela de conta a receber (credita fundos) |
| `ppuCancelarRecebimentoParcela(idParcela)` | Cancela recebimento (debita fundos) |
| `ppuCancelarTodosRecebimentosContaReceber(idConta)` | Cancela todos |
| `fpuSaldoRealRubrica(idProjeto, idRubrica)` | Saldo real da rubrica |
| `fpuValidarCadastroRubricaProjeto(idIgnorar, idProjeto, idRubrica)` | Rubrica não repetida no projeto |

### `TsmFuncoesEstoque`
| Método | Descrição |
|--------|-----------|
| `fpuValidarNomeItem` / `fpuValidarNomeLocalUso` | Unicidade |
| `fpuVerificarComprasJaGerada(idSolicitacao)` | Já há compra para a solicitação? |
| `fpuVerificarContaPagarJaGerada(idCompra)` / `fpuVerificarContaReceberJaGerada(idVenda)` | Já gerou conta? |
| `fpuBuscarItensEntrada(idCompra)` / `fpuBuscarItemEntrada(idCompraItem)` | Itens de entrada vinculados à compra |
| `fpuBuscarItensSaida(idVenda)` / `fpuBuscarItemSaida(idVendaItem)` | Itens de saída vinculados à venda |
| `ppuAtualizarSaldoItem(idItem, qtdeSubtrair, qtdeSomar)` | Ajusta saldo do item |
| `ppuValidarClassificacao(idLoteMuda, qtde)` | Perda entre 1 e o saldo do lote |

### `TsmFuncoesViveiro`
| Método | Descrição |
|--------|-----------|
| `fpuValidarNomeMatriz/Canteiro/CamaraFria/TipoEspecie` | Unicidade |
| `ppuValidarSemeadura(idLote, idSemeadura, qtde)` | Qtde. semeada ≤ estoque do lote |
| `fpuBuscarLotesMudas/LotesSementes(idCompra)`, `fpuBuscarLoteMuda/LoteSemente(idCompraItem)` | Lotes gerados por compra |
| `fpuVerificarLoteMudaExiste(id)` | Existe lote de muda com esse id |
| `fpuBuscarIdItemMuda` | Id do item do tipo Muda |
| `ppuAjustarSaldoEspecie(idEspecie)` | Executa `sp_ajusta_saldo_especie` |
| `fpuCalcularPrevisaoProducaoMuda(especies, data)` | Previsão de mudas prontas/em desenvolvimento |
| `ppuCalcularQuantidadeMudasMix(idMix)` | Distribui mudas do mix entre espécies e lotes |
| `fpuCalcularQtdeMudasRocambole(idMix)` | Distribuição por rocambole |
| `fpuSincronizarEspecies(dataUltimaSync)` | (mobile) espécies alteradas em JSON |
| `fpuSincronizarMatrizes(dataUltimaSync, matrizes)` | (mobile) sincronização bidirecional de matrizes |
| `ppuSincronizarLotes(dataUltimaSync, lotes)` | (mobile) cria lotes de sementes coletados (idempotente por `ID_COLETA`) |

### `TsmFuncoesSistema`
| Método | Descrição |
|--------|-----------|
| `fpuVerificarNotificacoes(id, idPessoa, tipo, email, sistema)` | Calcula notificações (para exibir e/ou enviar e‑mail) |
| `fpuValidarTipoNotificacao(id, tipo)` | Tipo de notificação único |
| `ppuCriarAgendaPessoal(idPessoa)` | Cria agenda pessoal se não existir |
| `fpuRegistrarAparelhoExterno(nome, imei)` | Registra dispositivo móvel e devolve id |
