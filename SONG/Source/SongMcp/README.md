# SongMcp: servidor MCP (somente consulta) do SONG

Servidor [MCP](https://modelcontextprotocol.io) em C# (.NET 10) que deixa o **Claude Desktop** consultar o banco
Firebird do SONG. **Ele não grava nada.** Serve para testar a ideia com perguntas como:

- "Quais contas a pagar vencem até sexta? Alguma atrasada?"
- "Qual o saldo das rubricas do projeto Recuperação do Cerrado?"
- "Quantas mudas de ipê temos prontas para plantio e em quais canteiros?"
- "Qual o saldo de cada conta da organização?"

## Ferramentas

| Ferramenta | O que faz |
|---|---|
| `listar_parcelas_contas_pagar` | Parcelas a pagar (abertas, pagas ou todas), com filtros de vencimento, fornecedor e descrição; indica atraso |
| `listar_parcelas_contas_receber` | O mesmo para contas a receber |
| `saldo_contas` | Saldo dos fundos (contas) por organização |
| `saldo_rubricas_projeto` | Orçamento, gasto, recebido, aprovisionado e saldos por rubrica (usa `VIEW_RUBRICA_PROJETO`) |
| `listar_projetos` | Projetos com situação, datas e orçamento |
| `listar_pessoas` | Pessoas e contatos (sem login nem senha) |
| `estoque_especies` | Sementes (kg), mudas prontas e em desenvolvimento por espécie |
| `listar_lotes_muda` | Lotes de muda com saldo, situação e canteiros |
| `listar_lotes_semente` | Lotes de semente com quantidades, germinação e câmara fria |
| `estoque_itens` | Saldo dos itens de estoque |
| `listar_tabelas` / `descrever_tabela` | Permitem ao Claude conhecer o schema |
| `executar_select` | SELECT livre, para perguntas que as ferramentas prontas não cobrem |

As consultas prontas usam as mesmas tabelas e joins das queries do SongServer (`smu*.dfm`).

## Segurança (três barreiras)

1. **Validação do SQL livre:** `executar_select` aceita um único `SELECT`/`WITH` e recusa palavras como
   `INSERT`, `UPDATE`, `DELETE`, `EXECUTE` e `ALTER`, além de qualquer referência a `SENHA`.
2. **Transação READ ONLY:** toda consulta roda numa transação somente leitura. O próprio Firebird
   recusa gravações (`attempted update during read-only transaction`), mesmo que algo passe pela validação.
3. **Usuário só com SELECT (recomendado):** rode `criar_usuario_leitura.sql` para criar o usuário
   `MCP_LEITURA` e use-o na connection string.

Além disso, o resultado é limitado a `MaxLinhas` (padrão 200) e cada consulta tem timeout.

## Como usar

### 1. Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) na máquina que roda o Claude Desktop
- Acesso de rede ao Firebird do SONG (porta 3050). O servidor MCP **não** usa o SongServer/DataSnap; ele lê o banco direto.

### 2. Criar o usuário de leitura (recomendado)
Edite a senha em `criar_usuario_leitura.sql` e rode:
```
isql -user SYSDBA -password <senha> localhost:C:\caminho\SONG.FDB -i criar_usuario_leitura.sql
```

### 3. Compilar
```
cd SONG\Source\SongMcp
dotnet publish -c Release -o C:\SongMcp
```

### 4. Configurar a conexão
Edite `C:\SongMcp\appsettings.json` (`Song:ConnectionString`). Também é possível passar a connection string
pela variável de ambiente `Song__ConnectionString`, como no exemplo abaixo, sem deixar a senha no arquivo.

### 5. Registrar no Claude Desktop
Abra *Configurações → Desenvolvedor → Editar configuração* (arquivo `claude_desktop_config.json`) e adicione:
```json
{
  "mcpServers": {
    "song": {
      "command": "C:\\SongMcp\\SongMcp.exe",
      "env": {
        "Song__ConnectionString": "DataSource=servidor;Port=3050;Database=C:\\SONG\\SONG.FDB;User=MCP_LEITURA;Password=...;Charset=WIN1252"
      }
    }
  }
}
```
Reinicie o Claude Desktop. As ferramentas aparecem no ícone de ferramentas da conversa.

### Testar sem o Claude Desktop
```
npx @modelcontextprotocol/inspector C:\SongMcp\SongMcp.exe
```

## Estrutura

```
Program.cs                  host MCP (transporte stdio; logs vão para o stderr)
SongDatabase.cs             conexão Firebird, transação read-only, limite de linhas, JSON
SongOptions.cs              configurações (connection string, limite, timeout)
Tools/FinanceiroTools.cs    contas a pagar/receber, saldos, rubricas
Tools/AdministrativoTools.cs projetos, pessoas
Tools/ViveiroEstoqueTools.cs espécies, lotes, itens
Tools/SqlTools.cs           schema e SELECT livre (com validação)
Tools/Filtros.cs            montagem de WHERE parametrizado
criar_usuario_leitura.sql   usuário Firebird só com SELECT
```

Para adicionar uma consulta, crie um método com `[McpServerTool]` e `[Description]` numa classe
`[McpServerToolType]`. Ele é registrado automaticamente.
