# 01 – Arquitetura e Infraestrutura

## 1. Componentes do repositório

| Pasta | Projeto | Tecnologia | Papel |
|-------|---------|-----------|-------|
| `SONG/Source/SongServer` | `SONGServer.dpr` | Delphi VCL + DataSnap TCP/IP + FireDAC (Firebird) | Servidor de aplicação (regras, acesso a dados, backup, notificações por e-mail, licença, distribuição de atualizações) |
| `SONG/Source/SongClient` | `SongClient.dpr` | Delphi VCL + DevExpress (cxGrid, Scheduler, TileControl, Skins) + ReportBuilder/FastReport | Cliente desktop Windows (todas as telas de negócio) |
| `SONG/Source/SongMobile` | `SongMobile.dpr` | Delphi FireMonkey (Android) + SQLite + DataSnap client | App de campo para cadastro de matrizes e lotes de coleta com sincronização |
| `SONG/Source/Comuns` | – | Units compartilhadas | Tipos/enum (`uTypes`), controle de acesso (`uControleAcesso`), utilitários (`uUtils`), envio de e-mail (`uEnviarEmail`), gerador de SQL (`uSQLGenerator`), mensagens (`uMensagem`) |
| `Componentes` | `RafaelComponentes.dpk` | Pacote de componentes próprios | `TRFClientDataSet` (parâmetros de pesquisa, apply automático), `TRFQuery`, conexão/provider, gerador de proxy |
| `SONG/BancoDados` | – | Scripts SQL Firebird | Scripts de versão (`VersoesAnteriores/v1xxx.sql`), backup de views, banco SQLite de exemplo do mobile |

## 2. Comunicação Client ⇄ Server

* **Protocolo**: DataSnap sobre TCP/IP, porta padrão **3004** (configurável no servidor).
* **Padrão de acesso a dados**: cada tela do client usa `TClientDataSet` (`cds*`) ligados a `TDataSetProvider` (`dsp*`) criados automaticamente no servidor para cada `TFDQuery` (`q*`) de um *server module*. O client chama `Open`/`ApplyUpdates`; o servidor executa o SQL e grava (modo `upWhereKeyOnly`).
* **Pesquisa parametrizada**: o client envia parâmetros nomeados (ex.: `NOME`, `ID`, `ATIVO`, `DATA`, `PROJETO`…) e o servidor monta dinamicamente a cláusula `WHERE` substituindo as macros `&WHERE`/`&AND` do SQL (`TsmBasico.fpvOnDataRequest` → `fprMontarWhere`). Cada server module sobrescreve `fprMontarWhere` para filtros específicos (ver [12-api-servidor.md](12-api-servidor.md)).
  * Operadores podem acompanhar o valor usando o delimitador `TParametros.coDelimitador`; múltiplos IDs separados por `;`.
  * Pesquisas padrão em todas as telas: **Todos**, **ID**, **Nome** (quando houver), **Ativo/Inativo** (status) e **Data (De/Até)** quando aplicável.
* **Métodos remotos** (*server methods*): classes `TsmFuncoes*` expõem funções de validação, cálculos e operações transacionais (quitar parcela, calcular previsão de produção etc.). O client usa proxies gerados (`SongClient/uFuncoes.pas`).
* **IDs**: gerados por *generators* Firebird via `fpuGetId(tabela)` (`GEN_<TABELA>`; lotes de semente e muda compartilham `GEN_LOTE_SEMENTE_MUDA`).
* **Reconexão**: se a conexão cair, o client exibe a tela `fReconexao` com tentativas automáticas; ao reconectar, reexecuta o método que falhou (interceptação em `dmPrincipal`).
* **Conexão por sessão**: o servidor mantém uma `TFDConnection` por sessão DataSnap (`TdmPrincipal.GetConnection`), fechada no disconnect.

## 3. Autenticação e sessão

* O client envia **login** e **SHA‑1 da senha** como credenciais DataSnap (`DSAuthenticationManager`).
* O servidor valida em `PESSOA` (`LOGIN`, `SENHA`, `ATIVO = 0` ou nulo) e grava `TSessaoUsuario(Id da pessoa)` na sessão.
* Sem usuário autenticado, só são permitidos `TsmFuncoesGeral.fpuVerificarNovaVersao` e `fpuBaixarAtualizacao` (para o auto‑update funcionar antes do login).
* Após autenticar, o client busca `fpuInfoPessoa` (id/nome) e `fpuPermissoesUsuario` (permissões dos perfis) – ver [02-seguranca-e-permissoes.md](02-seguranca-e-permissoes.md).

## 4. Inicialização do Client (Splash)

1. Lê o host do servidor do arquivo `song.sys`.
2. Se não conectar, abre o painel "Sem Conexão" para escolher: **Dentro da Oréades** (IP interno fixo), **Fora da Oréades** (DNS dinâmico externo) ou **host personalizado**; o host escolhido é gravado em `song.sys`.
3. Verifica se há **nova versão** (`fpuVerificarNovaVersao` comparando `major.minor.release.build`). Havendo, baixa o `.zip` (`fpuBaixarAtualizacao`), descompacta e substitui o executável via script batch, reiniciando o sistema.
4. Abre a tela de **Login**; após login, carrega o painel de notificações e liga o timer de atualização (a cada ~10 min).

## 5. Servidor (tela de administração)

Tela VCL `fPrincipal` do servidor com:

| Função | Descrição |
|--------|-----------|
| **Ligar/Desligar** servidor | Valida conexão com o banco e inicia o DataSnap na porta configurada. Exibe status e relógio. |
| **Configuração do banco** | Servidor Firebird, caminho do `.fdb`, usuário e senha. Persistido em `configuracoes.ini`. |
| **Licença** | Licença atrelada ao número de série da placa‑mãe/processador (SMBIOS) gravada em `licenca.rfc` (SHA‑1). Ativação exige senha de ativação. Sem licença válida o servidor não inicia. |
| **Backup automático** | Thread diária no horário configurado: `gbak` (FireDAC IBBackup) gera `song_<dia-do-mês>.fbk` (rotação mensal), copia para pasta de rede e envia por **FTP** (opcional). Botão de **backup manual**. Registra data/hora do último backup. |
| **Atualizações do client** | Cadastro de versões (`versão` → caminho do .zip) persistido em ClientDataSet local; inclusão e exclusão de versões. |
| **Log de erros** | Grade com data/hora e mensagem de exceções do servidor (backup, montagem de SQL, etc.). |
| **E-mail diário de notificações** | Ao virar o dia, o servidor executa `fpuVerificarNotificacoes(..., email=true)` enviando e-mails a quem configurou notificação por e-mail. |

## 6. Envio de e-mail

* `TsmFuncoesBasico.ppuEnviarEmail(assunto, mensagem, destinatário, nomeAnexo, anexo)` – thread assíncrona via Indy SMTP (porta 587, TLS), remetente fixo da organização (credenciais hoje *hard‑coded* no fonte, com placeholder).
* Usos: notificações diárias e envio de **orçamento em PDF** ao cliente.

## 7. Auditoria (LOG)

* Todo `ApplyUpdates` que passa pelos providers grava em `LOG` (`ID_TABELA`, `TABELA`, `OPERACAO` = insert/modify/delete, `USUARIO`, `DATA_HORA`). Também usado pela sincronização mobile para saber o que mudou (`fpuVerificarAlteracao`) e para exibir "Data de Cadastro" de contas a pagar.

## 8. Padrões de tela do Client (framework interno)

Todas as telas de cadastro herdam de `TfrmBasicoCrud` ou `TfrmBasicoCrudMasterDetail`, garantindo comportamento uniforme:

* **Aba Pesquisa**: combo "Pesquisar por", campo de valor, filtro de status (Ativo/Inativo quando existe), intervalo de datas, **filtros múltiplos** ("Adicionar filtro de pesquisa" – exibidos como *chips* removíveis), grade de resultados, **Exportar para Excel**.
* **Ações**: Incluir, Alterar, Excluir (ou Ativar/Inativar quando o registro tem `ATIVO`), Salvar, Salvar/Incluir, Cancelar, **Utilizar Selecionado** (quando a tela é aberta como seletor de outra tela).
* **Master/Detail**: mesmas ações para os registros filhos (Incluir/Alterar/Excluir/Salvar Detail, Exportar Excel do detail).
* **Validação de campos obrigatórios** (labels marcadas) e validações específicas (`pprValidarDados`).
* **Validação de permissão** por ação antes de executar (`pprValidarPermissao`).
* **Modos de execução**: normal, pesquisa, pesquisa já realizada (abre direto num ID, usado pelas notificações), **somente cadastro** (outra tela pré‑preenche um modelo, ex.: Compra → Conta a Pagar) e **somente edição** (ex.: Meus Dados).
* **Atalho F2** em campos de lookup abre a tela de cadastro correspondente para incluir/pesquisar e retorna o registro selecionado (ex.: "Fornecedor (F2)").
* Telas abrem em **abas** dentro da janela principal.
