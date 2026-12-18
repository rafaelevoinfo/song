using ModelContextProtocol;
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace SongMcp.Tools;

[McpServerToolType]
public sealed class ViveiroEstoqueTools(SongDatabase db)
{
    [McpServerTool(Name = "estoque_especies", ReadOnly = true, Idempotent = true)]
    [Description("Estoque por espécie: sementes em estoque (kg), mudas prontas, mudas em desenvolvimento e valores.")]
    public Task<string> EstoqueEspecies(
        [Description("Parte do nome popular ou científico da espécie.")] string? nome = null,
        [Description("Se verdadeiro, traz só espécies com alguma semente ou muda em estoque.")] bool apenasComEstoque = false,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        if (!string.IsNullOrWhiteSpace(nome))
            f.Add("(upper(Especie.Nome) like upper(@nome) or upper(Especie.Nome_Cientifico) like upper(@nome))",
                "nome", $"%{nome.Trim()}%");
        if (apenasComEstoque)
            f.Add("(coalesce(Especie.Qtde_Semente_Estoque, 0) > 0 or coalesce(Especie.Qtde_Muda_Pronta, 0) > 0 " +
                  "or coalesce(Especie.Qtde_Muda_Desenvolvimento, 0) > 0)");

        var sql = $"""
            select Especie.Id, Especie.Nome, Especie.Nome_Cientifico, Familia_Botanica.Nome as Familia_Botanica,
                   coalesce(Especie.Qtde_Semente_Estoque, 0) as Qtde_Semente_Estoque_Kg,
                   coalesce(Especie.Qtde_Muda_Pronta, 0) as Qtde_Muda_Pronta,
                   coalesce(Especie.Qtde_Muda_Desenvolvimento, 0) as Qtde_Muda_Desenvolvimento,
                   Especie.Valor_Muda, Especie.Valor_Kg_Semente, Especie.Tempo_Germinacao
            from Especie
            left join Familia_Botanica on (Familia_Botanica.Id = Especie.Id_Familia_Botanica)
            {f.Where}
            order by Especie.Nome
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    [McpServerTool(Name = "listar_lotes_muda", ReadOnly = true, Idempotent = true)]
    [Description("Lista lotes de mudas com espécie, data, quantidade inicial, saldo e situação.")]
    public Task<string> ListarLotesMuda(
        [Description("Parte do nome da espécie.")] string? especie = null,
        [Description("Se verdadeiro (padrão), traz só lotes com saldo maior que zero.")] bool apenasComSaldo = true,
        [Description("Situação: 'desenvolvimento' ou 'pronta'.")] string? situacao = null,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Contem("Especie.Nome", especie, "especie");
        if (apenasComSaldo) f.Add("coalesce(Lote_Muda.Saldo, 0) > 0");
        if (!string.IsNullOrWhiteSpace(situacao))
            f.Add("Lote_Muda.Status = @status", "status", situacao.Trim().ToLowerInvariant() switch
            {
                "desenvolvimento" => 0,
                "pronta" => 1,
                _ => throw new McpException($"Situação inválida: '{situacao}'. Use 'desenvolvimento' ou 'pronta'."),
            });

        var sql = $"""
            select Lote_Muda.Id, Lote_Muda.Nome as Lote, Especie.Nome as Especie, Lote_Muda.Data,
                   Lote_Muda.Qtde_Inicial, Lote_Muda.Saldo, Lote_Muda.Taxa_Classificacao,
                   case Lote_Muda.Status when 0 then 'Em desenvolvimento' when 1 then 'Pronta para plantio' end as Situacao,
                   (select list(Canteiro.Nome) from Lote_Muda_Canteiro
                      inner join Canteiro on (Canteiro.Id = Lote_Muda_Canteiro.Id_Canteiro)
                     where Lote_Muda_Canteiro.Id_Lote_Muda = Lote_Muda.Id) as Canteiros,
                   Lote_Muda.Observacao
            from Lote_Muda
            inner join Especie on (Especie.Id = Lote_Muda.Id_Especie)
            {f.Where}
            order by Lote_Muda.Data desc
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    [McpServerTool(Name = "listar_lotes_semente", ReadOnly = true, Idempotent = true)]
    [Description("Lista lotes de sementes com espécie, data de coleta, quantidades (coletada, armazenada, semeada), " +
                 "taxa de germinação e câmara fria.")]
    public Task<string> ListarLotesSemente(
        [Description("Parte do nome da espécie.")] string? especie = null,
        [Description("Se verdadeiro, traz só lotes com quantidade armazenada maior que zero.")] bool apenasComEstoque = false,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Contem("Especie.Nome", especie, "especie");
        if (apenasComEstoque) f.Add("coalesce(Lote_Semente.Qtde_Armazenada, 0) > 0");

        var sql = $"""
            select Lote_Semente.Id, Lote_Semente.Nome as Lote, Especie.Nome as Especie, Lote_Semente.Data,
                   Lote_Semente.Qtde, Lote_Semente.Qtde_Armazenada,
                   (select sum(Semeadura.Qtde_Semeada) from Semeadura
                     where Semeadura.Id_Lote_Semente = Lote_Semente.Id) as Qtde_Semeada,
                   Lote_Semente.Taxa_Germinacao, Lote_Semente.Taxa_Descarte,
                   Pessoa.Nome as Pessoa_Coletou, Camara_Fria.Nome as Camara_Fria
            from Lote_Semente
            inner join Especie on (Especie.Id = Lote_Semente.Id_Especie)
            left join Pessoa on (Pessoa.Id = Lote_Semente.Id_Pessoa_Coletou)
            left join Camara_Fria on (Camara_Fria.Id = Lote_Semente.Id_Camara_Fria)
            {f.Where}
            order by Lote_Semente.Data desc
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    [McpServerTool(Name = "estoque_itens", ReadOnly = true, Idempotent = true)]
    [Description("Saldo dos itens do estoque (materiais, sementes, mudas) com unidade de medida.")]
    public Task<string> EstoqueItens(
        [Description("Parte do nome do item.")] string? nome = null,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Contem("Item.Nome", nome, "nome");

        var sql = $"""
            select Item.Id, Item.Nome,
                   case Item.Tipo when 0 then 'Outro' when 1 then 'Semente' when 2 then 'Muda' end as Tipo,
                   Item.Unidade, Item.Saldo
            from Item
            {f.Where}
            order by Item.Nome
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }
}
