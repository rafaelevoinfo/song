using ModelContextProtocol;
using System.Data;
using System.Text.Json;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Options;

namespace SongMcp;

/// <summary>
/// Acesso somente leitura ao banco Firebird do SONG.
/// Toda consulta roda numa transação READ ONLY: o próprio Firebird recusa
/// qualquer INSERT/UPDATE/DELETE, mesmo que algum SQL escape da validação.
/// </summary>
public sealed class SongDatabase(IOptions<SongOptions> options)
{
    private readonly SongOptions _opt = options.Value;

    // O banco do SONG usa WIN1252; no .NET (Core) esse code page precisa ser registrado.
    static SongDatabase() => System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public int MaxLinhas => _opt.MaxLinhas;

    public async Task<string> ConsultarJsonAsync(string sql, IDictionary<string, object?>? parametros = null,
        int? limite = null, CancellationToken ct = default)
    {
        var resultado = await ConsultarAsync(sql, parametros, limite, ct);
        return JsonSerializer.Serialize(resultado, JsonOpts);
    }

    public async Task<ResultadoConsulta> ConsultarAsync(string sql, IDictionary<string, object?>? parametros = null,
        int? limite = null, CancellationToken ct = default)
    {
        try
        {
            return await ExecutarAsync(sql, parametros, limite, ct);
        }
        catch (FbException ex)
        {
            // Repassa o erro do Firebird (coluna inexistente, sintaxe etc.) para o Claude poder corrigir a consulta.
            var detalhes = string.Join(" | ", ex.Errors.Select(e => e.Message).Where(m => !string.IsNullOrWhiteSpace(m)).Select(m => m.Replace("\r", "").Replace("\n", " / ")).Distinct());
            throw new McpException($"Erro do Firebird: {(detalhes.Length > 0 ? detalhes : ex.Message)}", ex);
        }
    }

    private async Task<ResultadoConsulta> ExecutarAsync(string sql, IDictionary<string, object?>? parametros,
        int? limite, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_opt.ConnectionString))
            throw new McpException(
                "Connection string não configurada. Defina Song:ConnectionString no appsettings.json " +
                "ou a variável de ambiente Song__ConnectionString.");

        var max = Math.Clamp(limite ?? _opt.MaxLinhas, 1, _opt.MaxLinhas);

        await using var conn = new FbConnection(_opt.ConnectionString);
        await conn.OpenAsync(ct);

        await using var tx = await conn.BeginTransactionAsync(new FbTransactionOptions
        {
            TransactionBehavior = FbTransactionBehavior.Read
                                  | FbTransactionBehavior.ReadCommitted
                                  | FbTransactionBehavior.RecVersion
                                  | FbTransactionBehavior.NoWait,
        }, ct);

        await using var cmd = new FbCommand(sql, conn, tx) { CommandTimeout = _opt.TimeoutSegundos };
        if (parametros != null)
            foreach (var (nome, valor) in parametros)
                cmd.Parameters.AddWithValue(nome, valor ?? DBNull.Value);

        var linhas = new List<Dictionary<string, object?>>();
        var truncado = false;

        await using (var reader = await cmd.ExecuteReaderAsync(CommandBehavior.Default, ct))
        {
            while (await reader.ReadAsync(ct))
            {
                if (linhas.Count >= max)
                {
                    truncado = true;
                    break;
                }

                var linha = new Dictionary<string, object?>(reader.FieldCount, StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < reader.FieldCount; i++)
                    linha[reader.GetName(i)] = Converter(reader.IsDBNull(i) ? null : reader.GetValue(i));
                linhas.Add(linha);
            }
        }

        await tx.RollbackAsync(ct); // nada a gravar
        return new ResultadoConsulta(linhas.Count, truncado, linhas);
    }

    private static object? Converter(object? valor) => valor switch
    {
        null => null,
        string s => s.TrimEnd(), // campos CHAR vêm com espaços à direita
        DateTime d when d.TimeOfDay == TimeSpan.Zero => d.ToString("yyyy-MM-dd"),
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss"),
        byte[] => "(binário omitido)",
        _ => valor,
    };
}

public sealed record ResultadoConsulta(int Linhas, bool Truncado, List<Dictionary<string, object?>> Dados);
