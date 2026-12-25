using ModelContextProtocol;
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace SongMcp.Tools;

[McpServerToolType]
public sealed class FinanceiroTools(SongDatabase db)
{
    private const string FormaPagto =
        "case {0} when 1 then 'Transferência Bancária' when 2 then 'Débito em Conta' when 3 then 'Cartão de Crédito' " +
        "when 4 then 'Cartão de Débito' when 5 then 'Cheque' when 6 then 'Dinheiro' when 7 then 'Boleto' " +
        "when 8 then 'Outro' end";

    [McpServerTool(Name = "listar_parcelas_contas_pagar", ReadOnly = true, Idempotent = true)]
    [Description("Lista parcelas de contas a pagar do SONG, com fornecedor, vencimento, valor e situação. " +
                 "Útil para perguntas como 'o que vence esta semana?' ou 'o que está atrasado?'.")]
    public Task<string> ListarParcelasContasPagar(
        [Description("Situação da parcela: 'abertas' (padrão), 'pagas' ou 'todas'.")] string situacao = "abertas",
        [Description("Vencimento a partir desta data (AAAA-MM-DD).")] string? vencimentoDe = null,
        [Description("Vencimento até esta data (AAAA-MM-DD).")] string? vencimentoAte = null,
        [Description("Parte do nome/razão social do fornecedor.")] string? fornecedor = null,
        [Description("Parte da descrição da conta.")] string? descricao = null,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        AplicarSituacao(f, "Conta_Pagar_Parcela.Status", situacao);
        f.Data("Conta_Pagar_Parcela.Vencimento >= @vencDe", vencimentoDe, "vencDe");
        f.Data("Conta_Pagar_Parcela.Vencimento <= @vencAte", vencimentoAte, "vencAte");
        f.Contem("coalesce(Fin_For_Cli.Razao_Social, Fin_For_Cli.Nome_Fantasia)", fornecedor, "fornecedor");
        f.Contem("Conta_Pagar.Descricao", descricao, "descricao");

        var sql = $"""
            select Conta_Pagar.Id as Id_Conta, Conta_Pagar_Parcela.Id as Id_Parcela,
                   Conta_Pagar.Descricao, Conta_Pagar.Numero_Documento,
                   coalesce(Fin_For_Cli.Razao_Social, Fin_For_Cli.Nome_Fantasia) as Fornecedor,
                   Plano_Contas.Nome as Plano_Contas,
                   Conta_Pagar_Parcela.Parcela, Conta_Pagar_Parcela.Vencimento, Conta_Pagar_Parcela.Valor,
                   Conta_Pagar.Valor_Total as Valor_Total_Conta,
                   case coalesce(Conta_Pagar_Parcela.Status, 0) when 1 then 'Paga' else 'Aberta' end as Situacao,
                   case when coalesce(Conta_Pagar_Parcela.Status, 0) = 0 and Conta_Pagar_Parcela.Vencimento < current_date
                        then 'S' else 'N' end as Atrasada,
                   Conta_Pagar_Parcela.Data_Pagamento,
                   {string.Format(FormaPagto, "Conta_Pagar.Forma_Pagto")} as Forma_Pagamento
            from Conta_Pagar_Parcela
            inner join Conta_Pagar on (Conta_Pagar.Id = Conta_Pagar_Parcela.Id_Conta_Pagar)
            left join Fin_For_Cli on (Fin_For_Cli.Id = Conta_Pagar.Id_Fornecedor)
            left join Plano_Contas on (Plano_Contas.Id = Conta_Pagar.Id_Plano_Contas)
            {f.Where}
            order by Conta_Pagar_Parcela.Vencimento, Conta_Pagar.Id, Conta_Pagar_Parcela.Parcela
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    [McpServerTool(Name = "listar_parcelas_contas_receber", ReadOnly = true, Idempotent = true)]
    [Description("Lista parcelas de contas a receber do SONG, com cliente/financiador, vencimento, valor e situação.")]
    public Task<string> ListarParcelasContasReceber(
        [Description("Situação da parcela: 'abertas' (padrão), 'recebidas' ou 'todas'.")] string situacao = "abertas",
        [Description("Vencimento a partir desta data (AAAA-MM-DD).")] string? vencimentoDe = null,
        [Description("Vencimento até esta data (AAAA-MM-DD).")] string? vencimentoAte = null,
        [Description("Parte do nome do cliente ou financiador.")] string? cliente = null,
        [Description("Parte da descrição da conta.")] string? descricao = null,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        AplicarSituacao(f, "Conta_Receber_Parcela.Status", situacao);
        f.Data("Conta_Receber_Parcela.Vencimento >= @vencDe", vencimentoDe, "vencDe");
        f.Data("Conta_Receber_Parcela.Vencimento <= @vencAte", vencimentoAte, "vencAte");
        f.Contem("coalesce(Fin_For_Cli.Nome_Fantasia, Fin_For_Cli.Razao_Social)", cliente, "cliente");
        f.Contem("Conta_Receber.Descricao", descricao, "descricao");

        var sql = $"""
            select Conta_Receber.Id as Id_Conta, Conta_Receber_Parcela.Id as Id_Parcela,
                   Conta_Receber.Descricao, Conta_Receber.Numero_Documento,
                   coalesce(Fin_For_Cli.Nome_Fantasia, Fin_For_Cli.Razao_Social) as Cliente_Financiador,
                   case Fin_For_Cli.Tipo when 1 then 'Financiador' when 2 then 'Fornecedor' when 3 then 'Cliente' end as Tipo,
                   Plano_Contas.Nome as Plano_Contas,
                   Conta_Receber_Parcela.Parcela, Conta_Receber_Parcela.Vencimento, Conta_Receber_Parcela.Valor,
                   Conta_Receber.Valor_Total as Valor_Total_Conta,
                   case coalesce(Conta_Receber_Parcela.Status, 0) when 1 then 'Recebida' else 'Aberta' end as Situacao,
                   case when coalesce(Conta_Receber_Parcela.Status, 0) = 0 and Conta_Receber_Parcela.Vencimento < current_date
                        then 'S' else 'N' end as Atrasada,
                   Conta_Receber_Parcela.Data_Recebimento,
                   {string.Format(FormaPagto, "Conta_Receber.Forma_Pagto")} as Forma_Pagamento
            from Conta_Receber_Parcela
            inner join Conta_Receber on (Conta_Receber.Id = Conta_Receber_Parcela.Id_Conta_Receber)
            left join Fin_For_Cli on (Fin_For_Cli.Id = Conta_Receber.Id_Cliente_Financiador)
            left join Plano_Contas on (Plano_Contas.Id = Conta_Receber.Id_Plano_Contas)
            {f.Where}
            order by Conta_Receber_Parcela.Vencimento, Conta_Receber.Id, Conta_Receber_Parcela.Parcela
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    [McpServerTool(Name = "saldo_contas", ReadOnly = true, Idempotent = true)]
    [Description("Mostra o saldo atual das contas (fundos) de cada organização.")]
    public Task<string> SaldoContas(
        [Description("Parte do nome da conta ou da organização.")] string? nome = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        if (!string.IsNullOrWhiteSpace(nome))
            f.Add("(upper(Fundo.Nome) like upper(@nome) or upper(Organizacao.Nome) like upper(@nome))",
                "nome", $"%{nome.Trim()}%");

        var sql = $"""
            select Fundo.Id, Fundo.Nome as Conta, Organizacao.Nome as Organizacao, Fundo.Saldo, Fundo.Descricao,
                   case coalesce(Fundo.Requer_Autorizacao, 0) when 1 then 'S' else 'N' end as Requer_Autorizacao
            from Fundo
            inner join Organizacao on (Organizacao.Id = Fundo.Id_Organizacao)
            {f.Where}
            order by Organizacao.Nome, Fundo.Nome
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, null, ct);
    }

    [McpServerTool(Name = "saldo_rubricas_projeto", ReadOnly = true, Idempotent = true)]
    [Description("Orçamento, valores gastos, recebidos, aprovisionados e saldos (real e previsto) das rubricas " +
                 "de cada projeto. Usa a view VIEW_RUBRICA_PROJETO, a mesma do sistema.")]
    public Task<string> SaldoRubricasProjeto(
        [Description("Parte do nome do projeto.")] string? projeto = null,
        [Description("Parte do nome da rubrica.")] string? rubrica = null,
        [Description("Máximo de linhas.")] int? limite = null,
        CancellationToken ct = default)
    {
        var f = new Filtros();
        f.Contem("Nome_Projeto", projeto, "projeto");
        f.Contem("Nome_Rubrica", rubrica, "rubrica");

        var sql = $"""
            select Id_Projeto, Nome_Projeto, Id_Rubrica, Nome_Rubrica, Orcamento,
                   Valor_Gasto, Valor_Gasto_Transferido, Valor_Recebido, Valor_Recebido_Transferido,
                   Valor_Aprovisionado, Saldo_Real, Saldo_Previsto
            from View_Rubrica_Projeto
            {f.Where}
            order by Nome_Projeto, Nome_Rubrica
            """;
        return db.ConsultarJsonAsync(sql, f.Parametros, limite, ct);
    }

    private static void AplicarSituacao(Filtros f, string colunaStatus, string situacao)
    {
        switch (situacao.Trim().ToLowerInvariant())
        {
            case "abertas" or "aberta" or "":
                f.Add($"coalesce({colunaStatus}, 0) = 0");
                break;
            case "pagas" or "paga" or "recebidas" or "recebida" or "quitadas":
                f.Add($"{colunaStatus} = 1");
                break;
            case "todas":
                break;
            default:
                throw new McpException($"Situação inválida: '{situacao}'. Use 'abertas', 'pagas'/'recebidas' ou 'todas'.");
        }
    }
}
