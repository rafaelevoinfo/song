# 14 – Catálogo de Regras de Negócio

Lista das regras de negócio encontradas no código-fonte (SongClient, SongServer, SongMobile e banco). Cada regra tem um **código** para ser usada em testes, histórias e na validação do backend web e das *tools* do agente de IA.

## Legenda

**Onde a regra é aplicada hoje**

| Sigla | Significado | Risco na migração |
|-------|-------------|-------------------|
| **UI** | Só na tela do client Delphi | **Alto**: uma chamada direta à API não passa por ela. Precisa ir para o backend. |
| **UI→SRV** | A tela chama uma função do servidor para validar antes de gravar | **Médio**: a regra existe no servidor, mas só roda se o client chamar. O salvamento em si não a verifica. |
| **SRV** | Aplicada pelo servidor no momento da operação (função ou evento de gravação) | Baixo: manter no backend. |
| **BD** | Banco de dados (procedure, view, constraint) | Baixo: manter ou reimplementar. |

**Tipo**: `VAL` validação (bloqueia) · `AVS` aviso/confirmação (o usuário pode seguir) · `CALC` cálculo/derivação · `AUTO` efeito automático · `ACE` controle de acesso.

As mensagens estão como no sistema atual (podem servir de mensagens de erro estruturadas para a IA).

---

## 1. Gerais (todas as telas de cadastro)

| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| GER-001 | Campos marcados como obrigatórios precisam estar preenchidos (lista por tabela na seção 12). | VAL | UI | "Os seguintes campos são obrigatórios e não foram preenchidos: …" |
| GER-002 | Para visualizar, incluir, alterar ou excluir é preciso ter a ação correspondente na permissão da tela (perfil). Perfil Administrador tem tudo. | ACE | UI | "Operação não permitida. O usuário logado não possui a ação de X para a permissão Y" |
| GER-003 | Exclusão pede confirmação. | AVS | UI | "Realmente deseja excluir?" |
| GER-004 | Registro filho só pode ser incluído com registro pai gravado/selecionado. | VAL | UI | "Não é possível incluir um registro filho sem um vínculo a um registro pai." |
| GER-005 | Exclusão bloqueada por chave estrangeira (registro em uso). | VAL | BD | "Houve uma violação de chave estrangeira. …" |
| GER-006 | Cadastros com Ativo/Inativo não são excluídos fisicamente; são inativados (pessoas, itens de patrimônio, agendas). | AUTO | UI | – |
| GER-007 | Toda gravação feita pelos datasets registra auditoria em `LOG` (usuário, tabela, id, operação, data/hora). | AUTO | SRV | – |
| GER-008 | IDs são gerados pelo servidor (generator por tabela). | AUTO | SRV | – |
| GER-009 | Pesquisa por texto exige valor; pesquisa por período exige data inicial e final. | VAL | UI | "Informe algo a ser pesquisado" / "Informe a data inicial." / "Informe a data final." |
| GER-010 | Validação de unicidade (`fprValidarCampoUnico`) é sem distinção de maiúsculas/minúsculas e ignora o próprio registro na alteração. | VAL | UI→SRV | (varia por cadastro) |

## 2. Segurança e acesso

| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| SEG-001 | Login e senha obrigatórios. | VAL | UI | "Informe o login." / "Informe a senha." |
| SEG-002 | Autenticação: login existente, pessoa ativa (`ATIVO` = 0 ou nulo) e hash SHA-1 da senha igual ao gravado. | VAL | SRV | "Login inválido." |
| SEG-003 | Usuário administrador = possui perfil do tipo Administrador; recebe todas as permissões. | ACE | UI | – |
| SEG-004 | "Meus Dados": qualquer usuário pode editar o próprio cadastro (só edição, só o seu registro). | ACE | UI | – |
| SEG-005 | Funções do servidor exigem sessão autenticada, exceto verificação/baixa de atualização do client. | ACE | SRV | "Usuário não logado." |
| SEG-006 | O servidor só inicia com licença válida (vinculada ao hardware). | VAL | SRV | "Não é possível inicial o servidor enquanto uma licença não for ativada." |
| SEG-007 | Agenda: acesso só a agendas em que a pessoa está em `AGENDA_PESSOA`; com "Apenas visualização" não altera. | ACE | UI | – |
| SEG-008 | Tela de Agendamentos exige permissão de visualizar `sisAgendamento`. | ACE | UI | "Operação não permitida…" |

## 3. Gestão / Administrativo

### Pessoas
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| ADM-001 | Nome obrigatório. | VAL | UI | "Informe o nome da pessoa." |
| ADM-002 | Se a pessoa tem login, a senha é obrigatória. | VAL | UI | "Informe a senha." |
| ADM-003 | E-mail, se informado, deve ter formato válido. | VAL | UI | "Formato de e-mail de inválido. Exemplo de formato válido email@oreades.org" |
| ADM-004 | Login único. | VAL | UI→SRV | "O login informado já foi cadastrado. Por favor, informe outro." |
| ADM-005 | Não pode haver duas pessoas com mesmo Nome + CPF (CPF vazio conta como igual). | VAL | UI→SRV | "Já existe uma pessoa cadastrada com esse nome e CPF." |
| ADM-006 | A Agenda Pessoal do usuário é criada automaticamente (se não existir) quando ele abre a tela de Agendamentos. | AUTO | UI→SRV | – |
| ADM-007 | A senha é gravada como hash SHA-1 (sem salt). | CALC | UI | – |

### Organizações e Contas (Fundos)
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| ADM-010 | E-mail da organização com formato válido. | VAL | UI | "Formato de e-mail de inválido…" |
| ADM-011 | Logos devem ser imagens válidas. | VAL | UI | "Imagem inválida." |
| ADM-012 | Fundo pertence a uma organização; tem nome e saldo. | VAL | UI | GER-001 |
| ADM-013 | Fundo com "Requer autorização especial" exige 2 autorizações para quitar contas a pagar que o usam (ver FIN-030). | VAL | SRV | – |
| ADM-014 | O saldo do fundo é mantido pelo sistema (quitação, recebimento, doação, transferência). "Ajustar Saldo" recalcula a partir da movimentação real. | CALC | SRV | "Tem certeza que deseja ajustar o saldo agora? …" |

### Áreas de Atuação
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| ADM-020 | Nome da área de atuação único. | VAL | UI→SRV | "Já existe uma Área de Atuação com o novo informado." |

### Projetos
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| ADM-030 | Nome do projeto único. | VAL | UI→SRV | "Já existe um projeto com este nome. Por favor, informe outro nome." |
| ADM-031 | Orçamento obrigatório e ≥ 0; conta corrente e status obrigatórios. | VAL | UI | "Informe um orçamento para o projeto." |
| ADM-032 | Área de atuação não pode se repetir no projeto. | VAL | UI→SRV | "Á área informada já esta cadastrada para este projeto. Por favor escolha outra." |
| ADM-033 | Rubrica não pode se repetir no projeto. | VAL | UI→SRV | "A rubrica selecionada já foi cadastrada para este projeto." |
| ADM-034 | Orçamento da rubrica obrigatório e ≥ 0. | VAL | UI | "Informe um orçamento para a rubrica." |
| ADM-035 | Soma dos orçamentos das rubricas ≤ orçamento do projeto (na alteração, desconta o valor antigo). | VAL | UI→SRV | "A soma de todos os orçamentos das rubricas deste projeto não pode ser superior ao orçamento do projeto." |
| ADM-036 | Só é possível incluir financiadores quando a soma dos orçamentos das rubricas for **igual** ao orçamento do projeto. | VAL | UI→SRV | "Não é possível incluir financiadores enquanto a soma dos orçamentos das rubricas não for igual ao orçamento do projeto." |
| ADM-037 | Valor financiado obrigatório, ≥ 0 e ≤ orçamento do projeto. | VAL | UI | "Informe um valor a ser financiado." / "O valor financiado não pode ser superior ao valor do projeto." |
| ADM-038 | Soma dos pagamentos do financiador ≤ valor a financiar. | VAL | UI | "A soma de todas as parcelas não pode ser superior ao valor a financiar." |
| ADM-039 | Pagamento do financiador exige organização destino, forma de pagamento, valor e data. | VAL | UI | "Informe para qual organização o dinheiro será destinado." etc. |
| ADM-040 | Percentual do pagamento = valor do pagamento / orçamento do projeto. | CALC | UI | – |
| ADM-041 | Rateio do pagamento por rubrica: a soma das rubricas deve ser **exatamente** o valor do pagamento (tolerância 0,001). | VAL | UI | "O valor total das rubricas (R$ x) deve ser exatamente o valor pago pelo financiador (R$ y)." |
| ADM-042 | Saldo real da rubrica = recebido − gasto; saldo previsto = orçamento − (gasto + aprovisionado). | CALC | BD | (`VIEW_RUBRICA_PROJETO`) |
| ADM-043 | Rubricas estouradas (saldo negativo) recebem destaque visual. | CALC | UI | – |
| ADM-044 | Download de documento exige arquivo carregado. | VAL | UI | "Nenhum documento foi carregado para poder ser baixado." |

### Atividades
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| ADM-050 | Nome, solicitante, responsável e status obrigatórios. | VAL | UI | GER-001 |
| ADM-051 | Não é possível finalizar uma atividade com atividades **dependentes** não finalizadas. | VAL | UI→SRV | "Não é possível finalizar um atividade com dependências não finalizadas." |
| ADM-052 | Ao ir para Finalizada/Cancelada, grava `DATA_FINALIZACAO`; ao sair desses status, limpa. | AUTO | SRV | – |
| ADM-053 | A mesma atividade não pode ser vinculada duas vezes à atividade atual. | VAL | BD/UI | "A atividade selecionada já foi vinculada a atividade atual. Por favor, escolha outra atividade." |
| ADM-054 | Para vínculo, só aparecem projetos que não estejam Recusados, Cancelados ou Executados. | VAL | UI | – |
| ADM-055 | Área de execução depende da área de atuação selecionada. | VAL | UI | "Selecione a Área de Atuação" |
| ADM-056 | Atividade de projeto aparece como evento nas agendas vinculadas ao projeto. | AUTO | UI | – |
| ADM-057 | Destaque visual de atividades vencidas. | CALC | UI | – |

## 4. Financeiro

### Plano de contas e rubricas
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| FIN-001 | Identificador hierárquico gerado automaticamente (`1`, `1.1`, `1.1.2`…). | CALC | UI→SRV | – |
| FIN-002 | Plano de contas filho deve ter o mesmo tipo (Receita/Despesa) do pai. | VAL | UI | "O tipo da conta pai está diferente da conta atual. Ambas devem ser do tipo Receita ou Despesa" |
| FIN-003 | Excluir plano de contas ou rubrica exclui todos os filhos (com confirmação). | AUTO/AVS | UI | "Excluindo esse plano irá causar a exclusão de todos os planos filhos. Deseja continuar?" |

### Financiadores, fornecedores e clientes
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| FIN-010 | Financiador é sempre pessoa jurídica: CNPJ válido. | VAL | UI | "CNPJ inválido." |
| FIN-011 | Fornecedor/cliente pessoa física exige CPF válido; jurídica, CNPJ válido. | VAL | UI | "CPF inválido." / "CNPJ inválido." |
| FIN-012 | Não pode existir outro registro do mesmo tipo com mesma Razão Social/Nome + CPF/CNPJ. | VAL | UI→SRV | "Já existe um fornecedor cadastrado com esta razão social e este CNPJ" (idem cliente) |

### Contas a pagar
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| FIN-020 | Fornecedor, plano de contas, conta corrente, descrição, valor total e responsável obrigatórios. | VAL | UI | GER-001 |
| FIN-021 | Pelo menos um vínculo (origem do recurso). | VAL | UI | "É necessário incluir pelo menos um vínculo." |
| FIN-022 | Soma dos valores dos vínculos = valor total. | VAL | UI | "A soma dos valores de todos os vínculos deve ser igual ao valor total a se pagar da conta." |
| FIN-023 | Pelo menos uma parcela; soma das parcelas = valor total. | VAL | UI | "É necessário gerar pelo menos uma parcela." / "O valor total está diferente do valor parcelado." |
| FIN-024 | Vínculo de origem **Projeto** exige organização, projeto e rubrica (e atividade + área de atuação quando informado por atividade). Vínculo de origem **Conta** exige o fundo. Sempre exige valor. | VAL | UI | "Informe o projeto de origem do recurso." etc. |
| FIN-025 | Gerar parcelas exige valor total, quantidade e vencimento da 1ª. Parcelas mensais; centavos ajustados na última. | VAL/CALC | UI | "Informe o vencimento da primeira parcela." |
| FIN-026 | Se alguma parcela já foi quitada, vínculos e valor individual das parcelas ficam bloqueados. | VAL | UI | "Algumas parcelas já foram quitadas, portanto não será mais possível editar os vínculos…" |
| FIN-027 | Gerar novas parcelas quando já há quitadas reabre as quitadas (estorno) após confirmação. | AVS/AUTO | UI→SRV | "Ao gerar novas parcelas todas as parcelas quitadas …" |
| FIN-028 | Excluir conta a pagar reabre antes todas as parcelas quitadas (estorno nos fundos). | AUTO | UI→SRV | – |
| FIN-029 | Quitar ou reabrir uma parcela que já está no status pedido é recusado. | VAL | SRV | "A parcela atual já possuí o status desejado." |
| FIN-030 | Se algum fundo vinculado requer autorização, a quitação exige ≥ 2 autorizações. | VAL | SRV | "É necessário autorização de duas pessoas para que seja possível realizar a quitação desta parcela." |
| FIN-031 | Se vinculada a projeto, cada rubrica de origem precisa ter saldo real ≥ valor da parcela. | VAL | SRV | "Não é possível quitar essa parcela. As seguintes rubricas não possuem saldo suficiente: …" |
| FIN-032 | Quitar debita os fundos vinculados proporcionalmente (valor do vínculo × parcela/total, truncado a 2 casas; diferença vai para o último vínculo; na última parcela, o restante exato). Falha se o fundo não tiver saldo. | CALC/VAL | SRV | "A conta X não possui saldo suficiente para quitar essa parcela." |
| FIN-033 | Reabrir parcela devolve o valor aos fundos e limpa a data de pagamento. | AUTO | SRV | – |
| FIN-034 | Quitação/reabertura e movimentação de fundos acontecem numa única transação. | AUTO | SRV | – |
| FIN-035 | Data de pagamento obrigatória e válida. | VAL | SRV | "Data de Pagamento Inválida." |
| FIN-036 | Autorizar exige a permissão `finAutorizarUsoFundo` (ação Incluir). | ACE | UI | "Operação não permitida…" |
| FIN-037 | O mesmo usuário não autoriza duas vezes a mesma conta. | VAL | UI | "O usuário atual já realizou a autorização para esta conta." |
| FIN-038 | Não é possível incluir nem excluir autorizações depois de qualquer quitação. | VAL | UI | "Já existe uma quitação para esta conta. Não é possível incluir autorizações." |
| FIN-039 | Só quem autorizou (ou um administrador) pode excluir a autorização. | VAL | UI | "Somente a pessoa que autorizou pode excluir sua autorização." |
| FIN-040 | "Recurso alocado para" (projeto/atividade/rubrica/área/conta destino) existe no modelo, mas a interface foi desabilitada. | – | UI | – |

### Contas a receber
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| FIN-050 | Cliente/financiador, plano de contas, descrição e valor total obrigatórios. | VAL | UI | GER-001 |
| FIN-051 | Pelo menos um vínculo (fundo destino + valor); soma dos vínculos = valor total. | VAL | UI | "A soma dos valores de todos os vínculos deve ser igual ao valor total a se receber da conta." |
| FIN-052 | Pelo menos uma parcela; soma das parcelas = valor total. | VAL | UI | idem FIN-023 |
| FIN-053 | Receber parcela: data de recebimento = data/hora do servidor; credita os fundos proporcionalmente (mesma regra de FIN-032). | AUTO/CALC | SRV | – |
| FIN-054 | Cancelar recebimento debita os fundos; falha se o fundo não tiver saldo. | VAL | SRV | "Não é possível reabrir esta parcela pois a conta X não possui saldo suficiente." |
| FIN-055 | Gerar novas parcelas com parcelas recebidas cancela os recebimentos (confirmação). Excluir a conta cancela antes todos os recebimentos. | AVS/AUTO | UI→SRV | "Ao gerar novas parcelas todas as parcelas baixadas …" |
| FIN-056 | Recebimento e movimentação de fundos numa única transação. | AUTO | SRV | – |

### Doações
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| FIN-060 | Doador, quem recebeu, fundo, valor e data obrigatórios; valor > 0. | VAL | UI | "Informe um valor superior a zero." |
| FIN-061 | Incluir doação credita o fundo. | AUTO | SRV | – |
| FIN-062 | Doação não pode ser alterada, só excluída. | VAL | UI | – |
| FIN-063 | Excluir doação debita o fundo; só se houver saldo. | VAL | SRV | "A doação não pode ser excluida pois a conta não possui saldo suficiente para realizar a devolução." |

### Transferências financeiras
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| FIN-070 | Tipo **Conta**: exige conta de origem e de destino, diferentes entre si. | VAL | UI | "A conta de origem não pode ser a mesma de destino." |
| FIN-071 | Tipo **Rubrica**: exige projeto/rubrica de origem e de destino, diferentes entre si. | VAL | UI | "O projeto e a rubrica de origem não podem ser os mesmos de destino." |
| FIN-072 | A origem precisa ter saldo suficiente (fundo, ou saldo real da rubrica). | VAL | UI (+SRV para fundo) | "A conta selecionada não possui saldo suficiente para realizar esta transferência." / "A rubrica selecionada …" |
| FIN-073 | Incluir: debita fundo de origem e credita destino. | AUTO | SRV | "Não é possível fazer a inclusão pois a conta de origem não possui saldo suficiente." |
| FIN-074 | Excluir: estorna; o destino precisa ter saldo para devolver. | VAL | SRV | "Não é possível fazer a exclusão pois a conta de destino não possui saldo suficiente para realizar a devolução." |
| FIN-075 | Transferência não pode ser alterada, só excluída. | VAL | UI | – |

## 5. Estoque, Compras e Vendas

### Itens e locais
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-001 | Nome do item único. | VAL | UI→SRV | "Já existe um item cadastrado com esse nome." |
| EST-002 | Itens do tipo Semente e Muda são itens de sistema: não podem ser editados nem excluídos. | VAL | UI | "Não é possível editar um item do tipo Semente ou Muda" |
| EST-003 | Deve existir um item do tipo Muda cadastrado. | VAL | SRV | "Não existe nenhum item do tipo Muda cadastrado. Procure o administrador do sistema." |
| EST-004 | Nome do local de uso único. | VAL | UI→SRV | "Já existe um local de uso com o nome informado." |
| EST-005 | Saldo de itens "Outro" = soma das entradas − soma das saídas. Existem `ppuAtualizarSaldoItem` e `SP_AJUSTA_SALDO_ITEM` para isso, mas nenhum código do repositório os chama (ver BUG-010). | CALC | BD (não acionado) | – |

### Entradas
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-010 | Data e pessoa obrigatórias; cada item exige item e quantidade. | VAL | UI | GER-001 |
| EST-011 | Incluir/alterar/excluir item de entrada deveria ajustar o saldo do item (ver EST-005 e BUG-010). | AUTO | – | – |
| EST-012 | Se todos os itens forem excluídos, pergunta se exclui a entrada. | AVS | UI | "Todos os itens desta entrada foram excluídos. Deseja excluir a entrada também?" |

### Saídas
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-020 | Data e tipo de saída obrigatórios. | VAL | UI | GER-001 |
| EST-021 | Saída do tipo Plantio só aceita o item Muda. | VAL | UI | "Somente o item muda pode ser cadastrado para uma saída do tipo Plantio" |
| EST-022 | Semente/Muda exigem espécie e lote. | VAL | UI | "Informe a espécie." / "Informe de qual lote de … será feito a saída." |
| EST-023 | Quantidade ≤ saldo do lote de sementes (qtde. armazenada). | VAL | UI | "O lote informado não possui saldo suficiente de sementes." |
| EST-024 | Quantidade ≤ saldo do lote de mudas; em Plantio o lote deve estar Pronto para plantio. | VAL | UI | "O lote de mudas informado não esta pronto para plantio ainda." |
| EST-025 | Item "Outro": quantidade ≤ saldo do item. | VAL | UI | "O Item informado não possui saldo suficiente." |
| EST-026 | Depois de gravar ou excluir, recalcula saldos das espécies afetadas. | AUTO | SRV/BD | – |
| EST-027 | Se todos os itens forem excluídos, pergunta se exclui a saída. | AVS | UI | "Todos os itens desta saída foram excluídos…" |

### Solicitação de compra
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-030 | Solicitante, data e status obrigatórios; item exige quantidade. | VAL | UI | GER-001 |
| EST-031 | Não é possível aprovar ou negar sem itens. | VAL | UI | "Não é possível aprovar ou negar uma solicitação que não contenha nenhum item." |
| EST-032 | Aprovar pede confirmação; depois de aprovada, a solicitação e seus itens não podem mais ser alterados. | AVS/VAL | UI | "Não é possível editar um item de uma solicitação já aprovada." |
| EST-033 | Negar exige motivo. | VAL | UI | "Informe o motivo pelo qual a solicitação foi negada." |
| EST-034 | Ao aprovar/negar grava responsável e data da análise. | AUTO | UI | – |
| EST-035 | Aprovar/negar deveria exigir `estAnalizarSolicitacaoCompra` — **hoje não é verificado** (ver seção 13). | ACE | – | – |
| EST-036 | Gerar compra só para solicitação aprovada; avisa se já existe compra gerada. | VAL/AVS | UI→SRV | "Um registro no compras já foi gerado para essa solicitação. Tem certeza que deseja gerar outro?" |
| EST-037 | Imprimir autorização de compra só para aprovadas. | VAL | UI | "So é possivel imprimir a autorização de compra para solicitações aprovadas." |

### Compras
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-040 | Fornecedor, comprador, data e status da entrega obrigatórios; item exige quantidade e valor unitário. | VAL | UI | GER-001 |
| EST-041 | Nova compra começa com status "A caminho" e data de hoje. | AUTO | UI | – |
| EST-042 | Valor total = soma (qtde × valor unitário) + frete. | CALC | UI | – |
| EST-043 | Itens "Outro" não têm espécie; Semente/Muda exigem espécie. | VAL | UI | – |
| EST-044 | Ao mudar para "Entregue", pergunta se dá entrada; se sim, gera: entrada de estoque (itens Outro), lote de sementes (Semente) e lote de mudas "Pronta para plantio" (Muda). | AVS/AUTO | UI | "Deseja realizar a entrada do produtos comprados?" |
| EST-045 | Gerar conta a pagar avisa se já existe uma para a compra; ao gerar, marca `GEROU_CONTA_PAGAR`. | AVS/AUTO | UI→SRV | "Já existe uma conta a pagar para esta compra. Tem certeza que deseja gerar outra?" |
| EST-046 | Excluir compra (ou item) pergunta se exclui também lotes de muda/semente e itens de entrada gerados. | AVS | UI→SRV | "Existem lotes de mudas vinculados a esta compra. Deseja excluí-los também?" |

### Vendas
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-050 | Cliente, vendedor e data obrigatórios; item exige quantidade e valor unitário. | VAL | UI | GER-001 |
| EST-051 | Semente/Muda exigem espécie e lote; quantidade ≤ saldo do lote. | VAL | UI | "O lote informado não possui saldo suficiente." |
| EST-052 | Valor unitário sugerido = preço da espécie (muda ou kg de semente). | CALC | UI | – |
| EST-053 | "Sair do estoque" gera uma saída do tipo Venda com os itens; bloqueado se já houver itens de saída vinculados. | VAL/AUTO | UI→SRV | "Já existe itens de saídas vinculados a esta venda." |
| EST-054 | Gerar conta a receber avisa se já existe; marca `GEROU_CONTA_RECEBER`. | AVS/AUTO | UI→SRV | – |
| EST-055 | Excluir venda pergunta se exclui itens de saída vinculados. | AVS | UI→SRV | "Existem itens de uma saida vinculados a esta venda. Deseja excluí-los também?" |

### Orçamentos
| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| EST-060 | Modelo, responsável, cliente e data obrigatórios; item exige espécie, quantidade e valor. | VAL | UI | GER-001 |
| EST-061 | Avisa (pode continuar) se a quantidade orçada for maior que o saldo de mudas prontas/sementes da espécie. | AVS | UI | "O saldo atual de mudas prontas desta espécie é inferior a quantidade informada. …" |
| EST-062 | Só uma venda **ou** uma saída por orçamento. | VAL | UI | "Já existe uma venda ou saída vinculada a este orçamento." |
| EST-063 | Envio por e-mail exige e-mail válido; gera PDF e envia pelo servidor. | VAL | UI | "E-mail não informado ou inválido." |
| EST-064 | Modelo de orçamento: marcador customizado exige nome. | VAL | UI | "Informe o nome do marcador." |

## 6. Viveiro

| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| VIV-001 | Nomes únicos: matriz, canteiro, câmara fria, tipo de espécie. | VAL | UI→SRV | "Já existe uma matriz com este nome. Por favor, informe outro nome." etc. |
| VIV-002 | Espécie: nome popular e sementes por kg obrigatórios. Peso médio da semente recalcula sementes/kg. | VAL/CALC | UI | – |
| VIV-003 | Saldos da espécie (sementes em estoque, mudas prontas, em desenvolvimento) são calculados, nunca digitados. | CALC | BD | – |
| VIV-010 | Lote de sementes: espécie, coletor, nome, data e quantidade obrigatórios. | VAL | UI | GER-001 |
| VIV-011 | Matrizes do lote devem ser da mesma espécie (trocar a espécie remove as outras). | VAL | UI | – |
| VIV-012 | Qtde. armazenada = coletada − saídas − semeaduras. | CALC | BD | – |
| VIV-013 | Não incluir semeadura em lote totalmente semeado. | VAL | UI | "Este lote já foi totalmente semeado." |
| VIV-014 | Qtde. semeada ≤ estoque do lote (na alteração, soma de volta o valor antigo). | VAL | UI→SRV | "Quantidade semeada não pode ser superior a quantidade em estoque para este lote." |
| VIV-015 | Qtde. semeada (kg) = peso médio × tubetes × sementes por tubete / 1000; data prevista de germinação = data + dias de germinação. | CALC | UI | – |
| VIV-016 | Taxa de germinação = última qtde. germinada / (qtde. coletada × sementes/kg) × 100; descarte = 100 − germinação. | CALC | BD | – |
| VIV-017 | Finalizar germinação exige pelo menos um registro de germinação. | VAL | UI | "Nenhum registro de germinação foi incluido. …" |
| VIV-018 | Finalizar germinação fecha o lote e gera um lote de mudas (qtde. inicial = última germinação, canteiros das semeaduras, mesmo número do lote quando possível). | AUTO | UI | "Não foi possível manter o mesmo número de lote para o lote de mudas gerado. …" |
| VIV-019 | Se o lote não foi totalmente semeado, pergunta se gera novo lote de sementes com o restante (o lote atual tem a quantidade reduzida). | AVS/AUTO | UI | "O lote atual não foi totalmente semeado. Deseja gerar um novo lote de semente com o valor restante?" |
| VIV-020 | Reiniciar germinação reabre o lote. | AUTO | UI | "Confirma a reinicialização do estado de germinação do lote?" |
| VIV-030 | Lote de mudas: espécie, nome, qtde. inicial, data e status obrigatórios. | VAL | UI | GER-001 |
| VIV-031 | Classificação: perda ≥ 1 e ≤ saldo do lote. | VAL | UI→SRV | "A quantidade perdida não pode ser superior ao saldo do lote." / "A quantidade perdida deve ser superior a uma unidade." |
| VIV-032 | Saldo do lote de mudas = última quantidade classificada (ou inicial) − saídas; status e saldos recalculados após cada movimentação. | CALC | BD | – |
| VIV-040 | Mix: pelo menos uma espécie. | VAL | UI | "É necessário selecionar pelo menos uma espécie." |
| VIV-041 | Mix: cada espécie precisa de ≥ (qtde. de mudas ÷ 400) mudas prontas (400 = mudas por carrinho). | VAL | UI | "A espécie X deve possuir pelo menos N mudas prontas para plantio para poder fazer parte do mix." |
| VIV-042 | Mix: soma das mudas prontas das espécies ≥ quantidade do mix. | VAL | UI + SRV | "As espécies selecionadas não possuem mudas suficientes para a quantidade informada." |
| VIV-043 | Distribuição: proporcional ao estoque de mudas prontas de cada espécie (mínimo 1; a última espécie recebe o restante); alocada nos lotes prontos com saldo, em ordem. | CALC | SRV | "A espécie X não possui nenhum lote de muda pronto para plantio." |
| VIV-044 | Rocamboles: nº = arredondar para cima (qtde ÷ qtde por rocambole); mudas distribuídas uma a uma entre as espécies. | CALC | SRV | – |
| VIV-045 | Só uma venda **ou** uma saída por mix. | VAL | UI | "Já existe uma venda ou saída vinculada a este mix." |
| VIV-050 | Previsão de produção: (a) sementes em estoque × sementes/kg × taxa de germinação viram mudas germinadas em hoje + dias de germinação, e prontas (× taxa de classificação) após dias de desenvolvimento; (b) lotes semeados ainda sem lote de mudas usam a qtde. germinada real, se houver; (c) lotes de mudas em desenvolvimento contam como prontos se data + desenvolvimento ≤ data da previsão. | CALC | SRV | "Data inválida." |

## 7. Patrimônio

| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| PAT-001 | Item do patrimônio: nome obrigatório. | VAL | UI | GER-001 |
| PAT-002 | Patrimônio: item e data de aquisição obrigatórios; ao escolher o item, herda a taxa de depreciação padrão. | VAL/AUTO | UI | – |
| PAT-003 | Valor atual = depreciação linear anual a partir da data de aquisição. | CALC | UI | – |
| PAT-004 | Dar baixa / reativar com confirmação (muda o status). | AVS | UI | "Tem certeza que deseja realizar a baixa deste patrimônio?" |

## 8. Sistema: agenda, notificações e aparelhos

| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| SIS-001 | Cada tipo de notificação só pode ser cadastrado uma vez. | VAL | UI→SRV | "Este tipo de notificação já foi cadastrada." |
| SIS-002 | Regras de disparo das 10 notificações (ver [08 §3](08-sistema-agenda-notificacoes.md#3-notificações)). | CALC | SRV | – |
| SIS-003 | "Atividade alterada" sempre avisa responsável e envolvidos, mesmo que não estejam na configuração. | AUTO | SRV | – |
| SIS-004 | E-mail de notificações enviado uma vez por dia. | AUTO | SRV | – |
| SIS-005 | Evento de agenda que é atividade de projeto: alterar/excluir abre/exclui a atividade (com confirmação). | AVS | UI | "O evento selecionado é uma atividade do projeto vinculado a esta agenda. Deseja alterar a atividade?" |
| SIS-006 | Agenda: nome, tipo e ativo obrigatórios; evento exige início e fim. | VAL | UI | GER-001 |
| SIS-007 | O usuário precisa ter uma agenda. | VAL | UI | "Nenhuma agenda foi encontrada para o usuário atual." |

## 9. Mobile e sincronização

| Código | Regra | Tipo | Onde | Mensagem atual |
|--------|-------|------|------|----------------|
| MOB-001 | Para sincronizar lotes, o aparelho precisa estar registrado (nome + IMEI). | VAL | Mobile | – |
| MOB-002 | Lotes enviados pelo mobile são criados uma única vez por `ID_COLETA` (reenvio não duplica). | VAL | SRV | – |
| MOB-003 | Coletor do lote sincronizado = usuário logado no app. | AUTO | SRV | – |
| MOB-004 | Matriz nova do mobile: o servidor verifica duplicidade (mesma espécie/nome/coordenadas) caso a conexão tenha caído antes da resposta. | VAL | SRV | – |
| MOB-005 | Fotos não voltam do servidor para o mobile (economia de tráfego). | AUTO | SRV | – |
| MOB-006 | Sincronização de lotes é transacional: erro em um lote desfaz o envio. | AUTO | SRV | "Houve um erro ao sincronizar o lote X" |
| MOB-007 | Matrizes do lote precisam ser da mesma espécie. | VAL | Mobile | – |
| MOB-008 | Data da última sincronização obrigatória e válida. | VAL | SRV | "Data inválida." |

## 10. Relatórios

| Código | Regra | Tipo | Onde |
|--------|-------|------|------|
| REL-001 | Cada grupo de relatórios exige a permissão de visualizar (`relFinanceiro`, `relAdministrativo`, `relViveiro`, `relPatrimonio`). | ACE | UI |
| REL-002 | Os filtros obrigatórios de cada relatório (período, projeto, organização…) estão em [09](09-relatorios.md). | VAL | UI |

## 11. Infraestrutura

| Código | Regra | Tipo | Onde |
|--------|-------|------|------|
| INF-001 | O client verifica nova versão no splash e só segue atualizado. | AUTO | UI/SRV |
| INF-002 | Backup diário do banco, cópia em rede e FTP. | AUTO | SRV |

## 12. Campos obrigatórios por tabela (GER-001)

Tirados da propriedade `Required` dos campos no client (IDs e chaves estrangeiras de detalhe omitidos quando são automáticos).

| Tabela | Campos obrigatórios |
|--------|---------------------|
| PERFIL | Nome |
| PESSOA | Nome |
| ORGANIZACAO | Nome |
| FUNDO | Organização, Nome, Saldo |
| PROJETO | Nome, Orçamento, Conta corrente, Status |
| PROJETO_PESSOA | Pessoa, Função |
| PROJETO_FINANCIADOR | Financiador, Valor a financiar |
| PROJETO_FINANCIADOR_PAGTO | Valor, Data, Percentual, Organização, Forma de pagamento |
| PROJETO_DOCUMENTO | Nome, Data de upload, Documento |
| PROJETO_RUBRICA | Rubrica, Orçamento |
| PROJETO_AREA | Área de atuação |
| PROJETO_FINAN_PAGTO_RUBRICA | Rubrica, Valor |
| ATIVIDADE | Nome, Solicitante, Responsável, Status |
| ATIVIDADE_PESSOA | Pessoa, Função |
| ATIVIDADE_ARQUIVO | Arquivo, Nome, Nome original, Data de upload |
| ATIVIDADE_VINCULO | Tipo de vínculo, Atividade de origem, Atividade vinculada |
| ATIVIDADE_COMENTARIO | Pessoa, Data/hora, Comentário |
| AREA_ATUACAO / AREA_EXECUCAO | Nome (execução: + área de atuação) |
| BANCO / BANCO_CONTA_CORRENTE | Nome / Banco, Agência, Conta |
| FIN_FOR_CLI | Razão social, Tipo, CPF/CNPJ |
| PLANO_CONTAS | Nome, Identificador, Tipo |
| RUBRICA | Nome, Identificador |
| CONTA_PAGAR | Fornecedor, Plano de contas, Conta corrente, Descrição, Valor total, Responsável |
| CONTA_PAGAR_PARCELA / CONTA_RECEBER_PARCELA | Vencimento, Valor, Nº da parcela |
| CONTA_PAGAR_VINCULO | Valor, Organização de origem |
| CONTA_PAGAR_AUTORIZACAO | Pessoa |
| CONTA_RECEBER | Cliente/financiador, Plano de contas, Descrição, Valor total |
| CONTA_RECEBER_VINCULO | Fundo, Valor |
| TRANSFERENCIA_FINANCEIRA | Valor, Responsável, Data/hora, Tipo |
| DOACAO | Doador, Pessoa que recebeu, Fundo, Valor, Data |
| ITEM | Nome, Tipo, Unidade |
| ENTRADA / ENTRADA_ITEM | Data, Pessoa / Item, Quantidade |
| SAIDA / SAIDA_ITEM | Data, Tipo / Item, Quantidade |
| SOLICITACAO_COMPRA / _ITEM | Solicitante, Data, Status / Item, Quantidade |
| COMPRA / COMPRA_ITEM | Fornecedor, Comprador, Data, Status da entrega / Item, Quantidade, Valor unitário |
| VENDA / VENDA_ITEM | Cliente, Vendedor, Data / Item, Quantidade, Valor unitário |
| LOCAL_USO | Nome |
| ITEM_PATRIMONIO | Nome, Ativo |
| PATRIMONIO | Item, Data de aquisição |
| MODELO_ORCAMENTO | Nome, Modelo |
| ORCAMENTO / ORCAMENTO_ITEM | Modelo, Responsável, Cliente, Data / Item, Espécie, Quantidade, Valor unitário |
| ESPECIE | Nome popular, Sementes por kg |
| MATRIZ | Espécie, Nome |
| LOTE_SEMENTE | Espécie, Coletor, Nome, Data, Quantidade (kg) |
| SEMEADURA | Pessoa, Qtde. semeada, Data, Canteiro, Qtde. de tubetes |
| GERMINACAO | Pessoa, Qtde. germinada, Data |
| LOTE_MUDA | Espécie, Nome, Qtde. inicial, Data, Status |
| CLASSIFICACAO | Pessoa, Data, Qtde. perdida |
| CANTEIRO / CAMARA_FRIA / FAMILIA_BOTANICA / TIPO_ESPECIE | Nome |
| MIX_MUDA | Cliente, Responsável, Data, Qtde. de mudas, Qtde. por rocambole |
| NOTIFICACAO / NOTIFICACAO_PESSOA | Tipo / Pessoa, Notificar no sistema, Notificar por e-mail |
| AGENDA / AGENDA_PESSOA / AGENDA_REGISTRO | Nome, Tipo, Ativo / Pessoa, Apenas visualização / Início, Fim |
| APARELHO_EXTERNO | Nome, Serial |

## 13. Falhas e divergências encontradas no código atual

Achados durante o levantamento. **Não** devem ser copiados para a versão web; decidir com a equipe qual é o comportamento correto.

| Código | Achado | Onde | Impacto |
|--------|--------|------|---------|
| BUG-001 | A contagem de autorizações da quitação (FIN-030) compara `Conta_Pagar_Autorizacao.Id_Conta_Pagar` com ele mesmo, então conta **todas** as autorizações do banco, não só as da conta. Na prática, depois de existirem 2 autorizações em qualquer conta, a regra das 2 autorizações deixa de bloquear. | `smuFuncoesFinanceiro.ppvVerificarStatusParcela` | Alto: controle financeiro não funciona. |
| BUG-002 | A permissão `estAnalizarSolicitacaoCompra` (Aprovar/Negar) existe no cadastro de perfis, mas não é verificada em lugar nenhum. Quem pode alterar solicitações pode aprová-las. | `fSolicitacaoCompra` | Alto: segregação de funções. |
| BUG-003 | Nenhuma permissão é revalidada no servidor; e o servidor não verifica se quem autorizou tem `finAutorizarUsoFundo`. | servidor | Alto. |
| BUG-004 | A verificação de saldo das rubricas (FIN-031) compara o saldo de **cada** rubrica com o valor **total** da parcela (não com a parte daquele vínculo) e roda antes de abrir a transação. | `ppvVerificarSaldoSuficienteRubricas` | Médio: pode bloquear quitações válidas; condição de corrida. |
| BUG-005 | Regras de soma de vínculos usam comparação exata de ponto flutuante (`<>`), o que pode recusar valores corretos por arredondamento. | `fConta_Pagar`, `fConta_Receber` | Baixo. Usar decimal/centavos. |
| BUG-006 | Saídas e vendas validam o saldo na tela sem descontar a quantidade antiga quando se altera um item existente. | `fSaida`, `fVenda` | Baixo. |
| BUG-007 | Geração de lote de mudas, entradas da compra, saída da venda/orçamento/mix são feitas pela tela em vários passos, sem transação única; uma falha no meio deixa dados parciais ("Será necessário inclui-los manualmente"). | client | Médio: precisa virar comando atômico no backend. |
| BUG-008 | Regra fixa de IDs: lotes de semente com ID < 276 são tratados de forma especial (antes da unificação dos generators). | `fLote_Semente` | Baixo: tratar na migração de dados. |
| BUG-010 | `ITEM.SALDO` (itens "Outro") não é atualizado por nenhum código do repositório: `ppuAtualizarSaldoItem` e `SP_AJUSTA_SALDO_ITEM` existem, mas ninguém os chama, e os scripts não têm triggers. A validação de saldo da saída (EST-025) usa esse campo. Confirmar no banco de produção se há trigger. | `smuFuncoesEstoque`, banco | Médio: saldo de estoque pode estar errado. |
| BUG-009 | A previsão de produção monta o filtro de espécies concatenando IDs no SQL. | `fpuCalcularPrevisaoProducaoMuda` | Baixo (IDs numéricos), mas usar parâmetros. |

## 14. Como usar este catálogo

* **Backend web**: toda regra marcada `UI` ou `UI→SRV` precisa ser aplicada no serviço de domínio, no próprio comando de gravação.
* **Testes**: cada código vira pelo menos um teste automatizado (caso permitido e caso bloqueado).
* **Agente de IA**: as *tools* de escrita devem devolver o código da regra violada e a mensagem, para que a IA explique ao usuário e corrija a entrada. Regras `AVS` viram pedidos de confirmação ao usuário, nunca decisões da IA.
