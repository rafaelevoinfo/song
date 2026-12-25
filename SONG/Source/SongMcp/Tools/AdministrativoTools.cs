using ModelContextProtocol;
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace SongMcp.Tools;

[McpServerToolType]
public sealed class AdministrativoTools(SongDatabase db)
{
    [McpServerTool(Name = "listar_projetos", ReadOnly = true, Idempotent = true)]
    [Description("Lista os projetos do SONG com datas, situação e orçamento.")]
    public Task<string> ListarProjetos(
        [Description("Parte do nome do projeto.")] string? nome = null,
        [Description("Situação: 'elaboracao', 'aguardando_analise', 'recusado', 'em_execucao', 'executado' ou 'cancelado'.")]
        string? situacao = null,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Contem("Projeto.Nome", nome, "nome");
        if (!string.IsNullOrWhiteSpace(situacao))
        {
            int status = situacao.Trim().ToLowerInvariant() switch
            {
                "elaboracao" => 0,
                "aguardando_analise" => 1,
                "recusado" => 2,
                "em_execucao" => 3,
                "executado" => 4,
                "cancelado" => 5,
                _ => throw new McpException($"Situação de projeto inválida: '{situacao}'."),
            };
            f.Add("Projeto.Status = @status", "status", status);
        }

        var sql = $"""
            select Projeto.Id, Projeto.Nome, Projeto.Data_Inicio, Projeto.Data_Termino,
                   case Projeto.Status when 0 then 'Em elaboração' when 1 then 'Aguardando análise'
                        when 2 then 'Recusado' when 3 then 'Em execução' when 4 then 'Executado'
                        when 5 then 'Cancelado' end as Situacao,
                   Projeto.Orcamento, Projeto.Descricao
            from Projeto
            {f.Where}
            order by Projeto.Data_Inicio desc, Projeto.Nome
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    [McpServerTool(Name = "listar_pessoas", ReadOnly = true, Idempotent = true)]
    [Description("Lista pessoas cadastradas (funcionários, voluntários, parceiros etc.) com contatos. " +
                 "Não devolve login nem senha.")]
    public Task<string> ListarPessoas(
        [Description("Parte do nome da pessoa.")] string? nome = null,
        [Description("Se verdadeiro (padrão), traz apenas pessoas ativas.")] bool apenasAtivas = true,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Contem("Pessoa.Nome", nome, "nome");
        if (apenasAtivas) f.Add("coalesce(Pessoa.Ativo, 1) = 1");

        var sql = $"""
            select Pessoa.Id, Pessoa.Nome, Pessoa.Email, Pessoa.Celular, Pessoa.Telefone,
                   Cidade.Nome as Cidade, Pessoa.Data_Nascimento,
                   case coalesce(Pessoa.Ativo, 1) when 1 then 'S' else 'N' end as Ativo
            from Pessoa
            left join Cidade on (Cidade.Id = Pessoa.Id_Cidade)
            {f.Where}
            order by Pessoa.Nome
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }
}
