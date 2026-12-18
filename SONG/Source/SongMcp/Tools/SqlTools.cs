using ModelContextProtocol;
using System.ComponentModel;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;

namespace SongMcp.Tools;

/// <summary>
/// Ferramentas genéricas para o Claude explorar o banco quando nenhuma consulta pronta resolve.
/// </summary>
[McpServerToolType]
public sealed partial class SqlTools(SongDatabase db)
{
    [McpServerTool(Name = "listar_tabelas", ReadOnly = true, Idempotent = true)]
    [Description("Lista as tabelas e views do banco do SONG. Use antes de montar um SELECT próprio.")]
    public Task<string> ListarTabelas(
        [Description("Filtra por parte do nome.")] string? nome = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Add("coalesce(r.rdb$system_flag, 0) = 0");
        f.Contem("r.rdb$relation_name", nome, "nome");

        var sql = $"""
            select trim(r.rdb$relation_name) as Nome,
                   case when r.rdb$view_blr is null then 'Tabela' else 'View' end as Tipo
            from rdb$relations r
            {f.Where}
            order by 1
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, 1000, ct);
    }

    [McpServerTool(Name = "descrever_tabela", ReadOnly = true, Idempotent = true)]
    [Description("Mostra as colunas de uma tabela ou view (nome, tipo, tamanho, se aceita nulo) e as chaves estrangeiras.")]
    public async Task<string> DescreverTabela(
        [Description("Nome da tabela ou view, por exemplo CONTA_PAGAR.")] string tabela,
        CancellationToken ct = default)
    {
        var p = new Dictionary<string, object?> { ["tabela"] = tabela.Trim().ToUpperInvariant() };

        var colunas = await db.ConsultarAsync("""
            select trim(rf.rdb$field_name) as Coluna,
                   case f.rdb$field_type
                     when 7 then case f.rdb$field_sub_type when 1 then 'NUMERIC' when 2 then 'DECIMAL' else 'SMALLINT' end
                     when 8 then case f.rdb$field_sub_type when 1 then 'NUMERIC' when 2 then 'DECIMAL' else 'INTEGER' end
                     when 16 then case f.rdb$field_sub_type when 1 then 'NUMERIC' when 2 then 'DECIMAL' else 'BIGINT' end
                     when 10 then 'FLOAT' when 27 then 'DOUBLE PRECISION'
                     when 12 then 'DATE' when 13 then 'TIME' when 35 then 'TIMESTAMP'
                     when 14 then 'CHAR' when 37 then 'VARCHAR' when 23 then 'BOOLEAN'
                     when 261 then case f.rdb$field_sub_type when 1 then 'BLOB TEXT' else 'BLOB' end
                     else 'TIPO ' || f.rdb$field_type end as Tipo,
                   coalesce(f.rdb$character_length, f.rdb$field_precision) as Tamanho,
                   -f.rdb$field_scale as Casas_Decimais,
                   case when coalesce(rf.rdb$null_flag, f.rdb$null_flag, 0) = 1 then 'N' else 'S' end as Aceita_Nulo
            from rdb$relation_fields rf
            inner join rdb$fields f on (f.rdb$field_name = rf.rdb$field_source)
            where rf.rdb$relation_name = @tabela
            order by rf.rdb$field_position
            """, p, 1000, ct);

        if (colunas.Linhas == 0)
            throw new McpException($"Tabela ou view '{tabela}' não encontrada. Use listar_tabelas.");

        var fks = await db.ConsultarAsync("""
            select trim(s.rdb$field_name) as Coluna,
                   trim(refc_rel.rdb$relation_name) as Tabela_Referenciada,
                   trim(refs.rdb$field_name) as Coluna_Referenciada
            from rdb$relation_constraints rc
            inner join rdb$index_segments s on (s.rdb$index_name = rc.rdb$index_name)
            inner join rdb$ref_constraints rf on (rf.rdb$constraint_name = rc.rdb$constraint_name)
            inner join rdb$relation_constraints refc_rel on (refc_rel.rdb$constraint_name = rf.rdb$const_name_uq)
            inner join rdb$index_segments refs on (refs.rdb$index_name = refc_rel.rdb$index_name
                                                   and refs.rdb$field_position = s.rdb$field_position)
            where rc.rdb$relation_name = @tabela and rc.rdb$constraint_type = 'FOREIGN KEY'
            order by 1
            """, p, 1000, ct);

        return System.Text.Json.JsonSerializer.Serialize(new { Colunas = colunas.Dados, ChavesEstrangeiras = fks.Dados });
    }

    [McpServerTool(Name = "executar_select", ReadOnly = true, Idempotent = true)]
    [Description("Executa um SELECT livre (sintaxe Firebird) no banco do SONG e devolve as linhas em JSON. " +
                 "Só aceita um único comando SELECT (ou WITH ... SELECT). Roda numa transação somente leitura " +
                 "e o resultado é limitado. Prefira as consultas prontas quando alguma atender. " +
                 "Dica: use listar_tabelas e descrever_tabela para conhecer as colunas.")]
    public Task<string> ExecutarSelect(
        [Description("Comando SELECT em sintaxe Firebird. Para limitar use 'select first 10 ...'.")] string sql,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        ValidarSelect(sql);
        return db.ConsultarJsonAsync(sql.Trim().TrimEnd(';'), null, limite, ct);
    }

    /// <summary>
    /// Primeira barreira (a segunda é a transação READ ONLY do Firebird): aceita apenas um SELECT
    /// e bloqueia colunas sensíveis.
    /// </summary>
    internal static void ValidarSelect(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new McpException("Informe o comando SELECT.");

        // Remove comentários e literais para que palavras dentro deles não confundam a validação.
        var semComentarios = Comentarios().Replace(sql, " ");
        var semLiterais = Literais().Replace(semComentarios, "''").Trim().TrimEnd(';').Trim();

        if (!InicioSelect().IsMatch(semLiterais))
            throw new McpException("Apenas comandos SELECT (ou WITH ... SELECT) são permitidos.");

        if (semLiterais.Contains(';'))
            throw new McpException("Envie apenas um comando por vez.");

        if (PalavrasProibidas().Match(semLiterais) is { Success: true } m)
            throw new McpException($"Comando não permitido em consulta: '{m.Value.ToUpperInvariant()}'.");

        if (ColunasSensiveis().IsMatch(semLiterais))
            throw new McpException("Consultas a senhas não são permitidas.");
    }

    [GeneratedRegex(@"/\*.*?\*/|--[^\r\n]*", RegexOptions.Singleline)]
    private static partial Regex Comentarios();

    [GeneratedRegex(@"'(?:[^']|'')*'")]
    private static partial Regex Literais();

    [GeneratedRegex(@"^\(?\s*(select|with)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InicioSelect();

    [GeneratedRegex(@"\b(insert|update|delete|merge|upsert|drop|alter|create|recreate|grant|revoke|execute|commit|rollback|set|declare)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex PalavrasProibidas();

    [GeneratedRegex(@"\b(senha|password)\b|rdb\$users|sec\$users", RegexOptions.IgnoreCase)]
    private static partial Regex ColunasSensiveis();
}
