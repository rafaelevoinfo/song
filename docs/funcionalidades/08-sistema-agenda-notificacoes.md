# 08 – Sistema: Agenda, Notificações, Aparelhos e Meus Dados

## 1. Cadastro de Agendas (`frmAgenda` – `sisAgenda`)
* Agenda: Nome, Tipo (**Pessoal** ou **Outra**), Projeto vinculado (opcional), Ativo/Inativo.
* Detail **Pessoas com acesso**: pessoa + **Apenas visualização**.
* Cada usuário recebe automaticamente uma **Agenda Pessoal** (`ppuCriarAgendaPessoal`), criada na primeira vez que abre a tela de Agendamentos.

## 2. Agendamentos (`frmAgendamento` – `sisAgendamento`)
* Calendário (DevExpress Scheduler) da agenda selecionada (somente agendas às quais o usuário tem acesso).
* Eventos (`AGENDA_REGISTRO`): Título, Descrição, Local, Início, Fim, Dia todo, **recorrência**, cor/rótulo, lembretes.
* Se a agenda estiver vinculada a um **projeto**, as **atividades do projeto** também aparecem como eventos (id negativo). Alterar/excluir esse evento abre/exclui a **Atividade** correspondente (com confirmação).
* Usuários com "Apenas visualização" ficam em modo somente leitura.
* Ações: Incluir, Alterar, Excluir, navegar por período.

## 3. Notificações

### Configuração (`frmNotificacao` – `sisNotificacao`)
Cada **tipo** de notificação é configurado uma única vez, com parâmetros e a lista de pessoas que a recebem, escolhendo por pessoa **Notificação no sistema** e/ou **Notificação por e‑mail**.

| Tipo | Parâmetro | Regra de disparo |
|------|-----------|------------------|
| Conta a Pagar Vencendo/Vencida | Tempo (dias) de antecedência | Parcelas não quitadas com vencimento ≤ hoje + N dias |
| Conta a Receber Vencida | Dias após o vencimento | Parcelas não recebidas vencidas |
| Rubrica atingindo limite | Percentual (%) | Gasto > recebido, ou gasto/recebido ≥ percentual |
| Fundo (conta) atingindo limite | Valor (R$) | Saldo do fundo < valor |
| Atividade cadastrada | Dias | Cadastradas nos últimos N dias |
| Atividade alterada | Dias | Alteradas nos últimos N dias – **sempre** avisa responsável e envolvidos |
| Atividade vencendo prazo | Dias de antecedência | Atividades não finalizadas com data final próxima |
| Solicitação de Compra | Dias | Solicitações novas, aprovadas ou negadas nos últimos N dias |
| Aniversários | – | Funcionários, diretoria e estagiários que fazem aniversário hoje |
| Eventos de Agendas | Antecedência | Eventos próximos das agendas da pessoa (e‑mail: só agendas públicas e a pessoal) |

### Exibição
* **Painel inicial do client** (tiles agrupados por tipo) atualizado no login e a cada ~10 min, com alerta *pop‑up* "Novas notificações". Aniversariantes em painel separado.
* Clicar num tile abre a tela correspondente já posicionada no registro (Conta a Pagar, Conta a Receber, Projeto, Organização/Fundo, Atividade, Solicitação, Pessoa, Agendamento).
* **E‑mail diário**: o servidor envia uma vez por dia (na virada do dia) o resumo aos destinatários com e‑mail habilitado.

## 4. Aparelhos Registrados (`frmAparelhoRegistrado` – `sisAparelhoExterno`)
* Lista os dispositivos móveis registrados (Nome, Serial/IMEI). O registro é feito pelo app (`fpuRegistrarAparelhoExterno`) e é pré‑requisito para sincronizar lotes.

## 5. Meus Dados
* Abre o cadastro do próprio usuário em modo somente edição (alterar dados pessoais, e-mail, senha), independentemente das permissões.

## 6. Sair
* Confirmação e encerramento do client.
