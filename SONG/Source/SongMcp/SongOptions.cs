namespace SongMcp;

public sealed class SongOptions
{
    public const string Secao = "Song";

    /// <summary>
    /// String de conexão do Firebird. Recomenda-se um usuário com permissão apenas de leitura.
    /// Também pode ser informada pela variável de ambiente Song__ConnectionString.
    /// </summary>
    public string ConnectionString { get; set; } = "";

    /// <summary>Quantidade máxima de linhas devolvidas por consulta.</summary>
    public int MaxLinhas { get; set; } = 200;

    /// <summary>Tempo máximo de execução de cada consulta, em segundos.</summary>
    public int TimeoutSegundos { get; set; } = 30;
}
