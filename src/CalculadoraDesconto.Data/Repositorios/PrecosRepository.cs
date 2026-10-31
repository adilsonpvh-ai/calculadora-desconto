using System.Globalization;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;
using Microsoft.Data.Sqlite;

namespace CalculadoraDesconto.Data.Repositorios;

/// <summary>Leitura e edição dos preços (edição só de Internato e acomodações). SQL sempre parametrizado (CD-06); dinheiro em centavos (D-05).</summary>
public sealed class PrecosRepository : IPrecosRepository
{
    private readonly BancoLocal _banco;

    public PrecosRepository(BancoLocal banco) => _banco = banco;

    public IReadOnlyList<Serie> ObterSeries(int anoLetivo)
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT id, ano_letivo, nome, ordem, educ_internato_cent, pens_internato_cent, educ_externato_cent
            FROM serie WHERE ano_letivo = $ano ORDER BY ordem;
            """;
        cmd.Parameters.AddWithValue("$ano", anoLetivo);
        var lista = new List<Serie>();
        using var leitor = cmd.ExecuteReader();
        while (leitor.Read())
        {
            lista.Add(new Serie(
                leitor.GetInt64(0), leitor.GetInt32(1), leitor.GetString(2), leitor.GetInt32(3),
                Reais(leitor, 4), Reais(leitor, 5), Reais(leitor, 6)));
        }
        return lista;
    }

    public IReadOnlyList<Acomodacao> ObterAcomodacoes(int anoLetivo)
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "SELECT id, ano_letivo, nome, ordem, valor_cent FROM acomodacao WHERE ano_letivo = $ano ORDER BY ordem;";
        cmd.Parameters.AddWithValue("$ano", anoLetivo);
        var lista = new List<Acomodacao>();
        using var leitor = cmd.ExecuteReader();
        while (leitor.Read())
        {
            lista.Add(new Acomodacao(
                leitor.GetInt64(0), leitor.GetInt32(1), leitor.GetString(2), leitor.GetInt32(3),
                Conversao.DeCentavos(leitor.GetInt64(4))));
        }
        return lista;
    }

    public IReadOnlyList<Bolsa> ObterBolsas()
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "SELECT id, rotulo, percentual_bp FROM bolsa ORDER BY percentual_bp;";
        var lista = new List<Bolsa>();
        using var leitor = cmd.ExecuteReader();
        while (leitor.Read())
            lista.Add(new Bolsa(leitor.GetInt64(0), leitor.GetString(1), Conversao.BpParaFracao(leitor.GetInt64(2))));
        return lista;
    }

    public IReadOnlyList<int> ListarAnos()
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT ano_letivo FROM serie ORDER BY ano_letivo DESC;";
        var lista = new List<int>();
        using var leitor = cmd.ExecuteReader();
        while (leitor.Read()) lista.Add(leitor.GetInt32(0));
        return lista;
    }

    public void CriarAnoCopiando(int anoOrigem, int anoNovo)
    {
        if (anoNovo is < 1990 or > 2200)
            throw new ArgumentOutOfRangeException(nameof(anoNovo), "O ano letivo deve estar entre 1990 e 2200.");
        if (anoNovo == anoOrigem)
            throw new ArgumentException("O ano novo é igual ao ano de origem.", nameof(anoNovo));

        _banco.FazerBackup();

        using var conexao = _banco.Abrir();
        using var transacao = conexao.BeginTransaction();

        long existentes = Escalar(conexao, transacao, "SELECT COUNT(*) FROM serie WHERE ano_letivo = $ano;", anoNovo);
        if (existentes > 0)
            throw new InvalidOperationException($"O ano letivo {anoNovo} já existe.");

        long origem = Escalar(conexao, transacao, "SELECT COUNT(*) FROM serie WHERE ano_letivo = $ano;", anoOrigem);
        if (origem == 0)
            throw new InvalidOperationException($"Não há preços no ano {anoOrigem} para copiar.");

        Executar(conexao, transacao, """
            INSERT INTO serie (ano_letivo, nome, ordem, educ_internato_cent, pens_internato_cent, educ_externato_cent)
            SELECT $novo, nome, ordem, educ_internato_cent, pens_internato_cent, educ_externato_cent
            FROM serie WHERE ano_letivo = $origem;
            """, anoOrigem, anoNovo);
        Executar(conexao, transacao, """
            INSERT INTO acomodacao (ano_letivo, nome, ordem, valor_cent)
            SELECT $novo, nome, ordem, valor_cent
            FROM acomodacao WHERE ano_letivo = $origem;
            """, anoOrigem, anoNovo);

        transacao.Commit();
    }

    private static long Escalar(SqliteConnection conexao, SqliteTransaction transacao, string sql, int ano)
    {
        using var cmd = conexao.CreateCommand();
        cmd.Transaction = transacao;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$ano", ano);
        return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void Executar(SqliteConnection conexao, SqliteTransaction transacao, string sql, int anoOrigem, int anoNovo)
    {
        using var cmd = conexao.CreateCommand();
        cmd.Transaction = transacao;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$origem", anoOrigem);
        cmd.Parameters.AddWithValue("$novo", anoNovo);
        cmd.ExecuteNonQuery();
    }

    public void SalvarAlteracoes(IReadOnlyCollection<AlteracaoSerie> series, IReadOnlyCollection<AlteracaoAcomodacao> acomodacoes)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(acomodacoes);

        // Valida tudo antes de tocar no banco.
        foreach (var s in series)
        {
            string? erro = ValidadorPrecos.Validar(s, $"Série #{s.Id}");
            if (erro is not null) throw new ArgumentException(erro, nameof(series));
        }
        foreach (var a in acomodacoes)
        {
            string? erro = ValidadorPrecos.Validar(a, $"Acomodação #{a.Id}");
            if (erro is not null) throw new ArgumentException(erro, nameof(acomodacoes));
        }
        if (series.Count == 0 && acomodacoes.Count == 0) return;

        _banco.FazerBackup(); // RULES §1.5: backup antes de salvar

        using var conexao = _banco.Abrir();
        using var transacao = conexao.BeginTransaction();

        foreach (var s in series)
        {
            using var cmd = conexao.CreateCommand();
            cmd.Transaction = transacao;
            // Somente Internato: educ_externato_cent (dado de referência) nunca é alterado pelo sistema.
            cmd.CommandText = """
                UPDATE serie SET educ_internato_cent = $ei, pens_internato_cent = $pi
                WHERE id = $id AND educ_internato_cent IS NOT NULL;
                """;
            cmd.Parameters.AddWithValue("$ei", Conversao.ParaCentavos(s.EducInternato));
            cmd.Parameters.AddWithValue("$pi", Conversao.ParaCentavos(s.PensInternato));
            cmd.Parameters.AddWithValue("$id", s.Id);
            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException($"Série #{s.Id} não encontrada.");
        }

        foreach (var a in acomodacoes)
        {
            using var cmd = conexao.CreateCommand();
            cmd.Transaction = transacao;
            cmd.CommandText = "UPDATE acomodacao SET valor_cent = $v WHERE id = $id;";
            cmd.Parameters.AddWithValue("$v", Conversao.ParaCentavos(a.Valor));
            cmd.Parameters.AddWithValue("$id", a.Id);
            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException($"Acomodação #{a.Id} não encontrada.");
        }

        transacao.Commit();
    }

    private static decimal? Reais(SqliteDataReader leitor, int coluna) =>
        leitor.IsDBNull(coluna) ? null : Conversao.DeCentavos(leitor.GetInt64(coluna));

}
