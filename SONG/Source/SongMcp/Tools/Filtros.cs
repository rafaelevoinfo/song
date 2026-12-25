using ModelContextProtocol;
using System.Globalization;

namespace SongMcp.Tools;

/// <summary>Ajuda a montar cláusulas WHERE parametrizadas (nunca concatena valores no SQL).</summary>
internal sealed class Filtros
{
    private readonly List<string> _condicoes = [];
    public Dictionary<string, object?> Parametros { get; } = new();

    public void Add(string condicao) => _condicoes.Add(condicao);

    public void Add(string condicao, string nomeParam, object? valor)
    {
        _condicoes.Add(condicao);
        Parametros[nomeParam] = valor;
    }

    /// <summary>Filtro "contém", sem diferenciar maiúsculas/minúsculas.</summary>
    public void Contem(string coluna, string? texto, string nomeParam)
    {
        if (string.IsNullOrWhiteSpace(texto)) return;
        Add($"upper({coluna}) like upper(@{nomeParam})", nomeParam, $"%{texto.Trim()}%");
    }

    public void Data(string condicao, string? data, string nomeParam)
    {
        if (string.IsNullOrWhiteSpace(data)) return;
        Add(condicao, nomeParam, ParseData(data, nomeParam));
    }

    public string Where => _condicoes.Count == 0 ? "" : " where " + string.Join(" and ", _condicoes);

    public static DateTime ParseData(string valor, string campo)
    {
        string[] formatos = ["yyyy-MM-dd", "dd/MM/yyyy"];
        if (DateTime.TryParseExact(valor.Trim(), formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        throw new McpException($"Data inválida em '{campo}': '{valor}'. Use o formato AAAA-MM-DD.");
    }
}
