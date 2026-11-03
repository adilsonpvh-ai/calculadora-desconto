using System.Globalization;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;
using Microsoft.Data.Sqlite;

namespace CalculadoraDesconto.Data.Repositorios;

/// <summary>Leitura e edição dos preços de Internato e Escola. SQL sempre parametrizado (CD-06); dinheiro em centavos (D-05).</summary>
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

    public void SalvarAlteracoes(
        IReadOnlyCollection<AlteracaoSerie> series,
        IReadOnlyCollection<AlteracaoAcomodacao> acomodacoes,
        IReadOnlyCollection<AlteracaoSerieEscola>? seriesEscola = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(acomodacoes);
        seriesEscola ??= Array.Empty<AlteracaoSerieEscola>();

        foreach (var s in series)
        {
            string? erro = ValidadorPrecos.Validar(s, s.Nome.Trim());
            if (erro is not null) throw new ArgumentException(erro, nameof(series));
        }
        foreach (var s in seriesEscola)
        {
            string? erro = ValidadorPrecos.Validar(s, s.Nome.Trim());
            if (erro is not null) throw new ArgumentException(erro, nameof(seriesEscola));
        }
        foreach (var a in acomodacoes)
        {
            string? erro = ValidadorPrecos.Validar(a, $"Acomodação #{a.Id}");
            if (erro is not null) throw new ArgumentException(erro, nameof(acomodacoes));
        }

        var nomes = series.Select(s => s.Nome.Trim()).Concat(seriesEscola.Select(s => s.Nome.Trim())).ToList();
        if (nomes.Distinct(StringComparer.Ordinal).Count() != nomes.Count)
            throw new ArgumentException("Há séries com o mesmo nome.");

        if (series.Count == 0 && seriesEscola.Count == 0 && acomodacoes.Count == 0) return;

        _banco.FazerBackup(); // RULES §1.5: backup antes de salvar

        using var conexao = _banco.Abrir();
        using var transacao = conexao.BeginTransaction();
        try
        {
            // Nome temporário evita choque do UNIQUE quando duas séries trocam de nome.
            foreach (long id in series.Select(s => s.Id).Concat(seriesEscola.Select(s => s.Id)).Distinct())
                DefinirNome(conexao, transacao, id, "\u001f" + id.ToString(CultureInfo.InvariantCulture), exigirLinha: true);

            foreach (var s in series)
            {
                using var cmd = conexao.CreateCommand();
                cmd.Transaction = transacao;
                cmd.CommandText = """
                    UPDATE serie SET nome = $nome, educ_internato_cent = $ei, pens_internato_cent = $pi
                    WHERE id = $id AND educ_internato_cent IS NOT NULL;
                    """;
                cmd.Parameters.AddWithValue("$nome", s.Nome.Trim());
                cmd.Parameters.AddWithValue("$ei", Conversao.ParaCentavos(s.EducInternato));
                cmd.Parameters.AddWithValue("$pi", Conversao.ParaCentavos(s.PensInternato));
                cmd.Parameters.AddWithValue("$id", s.Id);
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException($"Série #{s.Id} não encontrada no Internato.");
            }

            foreach (var s in seriesEscola)
            {
                using var cmd = conexao.CreateCommand();
                cmd.Transaction = transacao;
                cmd.CommandText = """
                    UPDATE serie SET nome = $nome, educ_externato_cent = $me
                    WHERE id = $id AND educ_externato_cent IS NOT NULL;
                    """;
                cmd.Parameters.AddWithValue("$nome", s.Nome.Trim());
                cmd.Parameters.AddWithValue("$me", Conversao.ParaCentavos(s.Mensalidade));
                cmd.Parameters.AddWithValue("$id", s.Id);
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException($"Série #{s.Id} não encontrada na Escola.");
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
        catch (SqliteException ex) when ((((int)ex.SqliteErrorCode) & 0xFF) == 19)
        {
            throw new ArgumentException("Já existe uma série com esse nome neste ano letivo.", ex);
        }
    }

    public long IncluirInternato(int anoLetivo, string nome, decimal educInternato, decimal pensInternato)
    {
        var alteracao = new AlteracaoSerie(0, nome, educInternato, pensInternato);
        string? erro = ValidadorPrecos.Validar(alteracao, nome);
        if (erro is not null) throw new ArgumentException(erro, nameof(nome));
        return Incluir(anoLetivo, Modalidade.Internato, nome.Trim(), educInternato, pensInternato);
    }

    public long IncluirEscola(int anoLetivo, string nome, decimal mensalidade)
    {
        var alteracao = new AlteracaoSerieEscola(0, nome, mensalidade);
        string? erro = ValidadorPrecos.Validar(alteracao, nome);
        if (erro is not null) throw new ArgumentException(erro, nameof(nome));
        return Incluir(anoLetivo, Modalidade.Escola, nome.Trim(), mensalidade, 0m);
    }

    public void ExcluirSerie(long id, Modalidade modalidade)
    {
        _banco.FazerBackup();

        using var conexao = _banco.Abrir();
        using var transacao = conexao.BeginTransaction();

        using (var cmd = conexao.CreateCommand())
        {
            cmd.Transaction = transacao;
            cmd.Parameters.AddWithValue("$id", id);
            switch (modalidade)
            {
                case Modalidade.Internato:
                    cmd.CommandText = """
                        UPDATE serie SET educ_internato_cent = NULL, pens_internato_cent = NULL
                        WHERE id = $id AND educ_internato_cent IS NOT NULL;
                        """;
                    break;
                case Modalidade.Escola:
                    cmd.CommandText = """
                        UPDATE serie SET educ_externato_cent = NULL
                        WHERE id = $id AND educ_externato_cent IS NOT NULL;
                        """;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(modalidade), modalidade, RotulosModalidade.NaoTratada(modalidade));
            }
            if (cmd.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Série não encontrada neste modo.");
        }

        using (var apagar = conexao.CreateCommand())
        {
            apagar.Transaction = transacao;
            apagar.CommandText = """
                DELETE FROM serie
                WHERE id = $id
                  AND educ_internato_cent IS NULL
                  AND pens_internato_cent IS NULL
                  AND educ_externato_cent IS NULL;
                """;
            apagar.Parameters.AddWithValue("$id", id);
            apagar.ExecuteNonQuery();
        }

        transacao.Commit();
    }

    private long Incluir(int anoLetivo, Modalidade modalidade, string nome, decimal principal, decimal pens)
    {
        _banco.FazerBackup();

        using var conexao = _banco.Abrir();
        using var transacao = conexao.BeginTransaction();

        long? idExistente = null;
        bool temInternato = false;
        bool temEscola = false;
        using (var busca = conexao.CreateCommand())
        {
            busca.Transaction = transacao;
            busca.CommandText = """
                SELECT id, educ_internato_cent IS NOT NULL, educ_externato_cent IS NOT NULL
                FROM serie WHERE ano_letivo = $ano AND nome = $nome;
                """;
            busca.Parameters.AddWithValue("$ano", anoLetivo);
            busca.Parameters.AddWithValue("$nome", nome);
            using var leitor = busca.ExecuteReader();
            if (leitor.Read())
            {
                idExistente = leitor.GetInt64(0);
                temInternato = leitor.GetInt64(1) != 0;
                temEscola = leitor.GetInt64(2) != 0;
            }
        }

        if (idExistente is long id)
        {
            bool jaNoModo = modalidade switch
            {
                Modalidade.Internato => temInternato,
                Modalidade.Escola => temEscola,
                _ => throw new ArgumentOutOfRangeException(nameof(modalidade), modalidade, RotulosModalidade.NaoTratada(modalidade)),
            };
            if (jaNoModo)
                throw new ArgumentException($"Já existe a série {nome} no modo {RotulosModalidade.De(modalidade)}.");

            using var cmd = conexao.CreateCommand();
            cmd.Transaction = transacao;
            cmd.Parameters.AddWithValue("$id", id);
            if (modalidade == Modalidade.Internato)
            {
                cmd.CommandText = """
                    UPDATE serie SET educ_internato_cent = $ei, pens_internato_cent = $pi
                    WHERE id = $id AND educ_internato_cent IS NULL;
                    """;
                cmd.Parameters.AddWithValue("$ei", Conversao.ParaCentavos(principal));
                cmd.Parameters.AddWithValue("$pi", Conversao.ParaCentavos(pens));
            }
            else
            {
                cmd.CommandText = """
                    UPDATE serie SET educ_externato_cent = $me
                    WHERE id = $id AND educ_externato_cent IS NULL;
                    """;
                cmd.Parameters.AddWithValue("$me", Conversao.ParaCentavos(principal));
            }
            if (cmd.ExecuteNonQuery() != 1)
                throw new InvalidOperationException($"Não foi possível completar a série {nome}.");
            transacao.Commit();
            return id;
        }

        long ordem = Escalar(conexao, transacao, "SELECT COALESCE(MAX(ordem), 0) + 1 FROM serie WHERE ano_letivo = $ano;", anoLetivo);
        using (var inserir = conexao.CreateCommand())
        {
            inserir.Transaction = transacao;
            inserir.CommandText = """
                INSERT INTO serie (ano_letivo, nome, ordem, educ_internato_cent, pens_internato_cent, educ_externato_cent)
                VALUES ($ano, $nome, $ordem, $ei, $pi, $ee);
                SELECT last_insert_rowid();
                """;
            inserir.Parameters.AddWithValue("$ano", anoLetivo);
            inserir.Parameters.AddWithValue("$nome", nome);
            inserir.Parameters.AddWithValue("$ordem", ordem);
            if (modalidade == Modalidade.Internato)
            {
                inserir.Parameters.AddWithValue("$ei", Conversao.ParaCentavos(principal));
                inserir.Parameters.AddWithValue("$pi", Conversao.ParaCentavos(pens));
                inserir.Parameters.AddWithValue("$ee", DBNull.Value);
            }
            else if (modalidade == Modalidade.Escola)
            {
                inserir.Parameters.AddWithValue("$ei", DBNull.Value);
                inserir.Parameters.AddWithValue("$pi", DBNull.Value);
                inserir.Parameters.AddWithValue("$ee", Conversao.ParaCentavos(principal));
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(modalidade), modalidade, RotulosModalidade.NaoTratada(modalidade));
            }
            long novoId = Convert.ToInt64(inserir.ExecuteScalar(), CultureInfo.InvariantCulture);
            transacao.Commit();
            return novoId;
        }
    }

    private static void DefinirNome(SqliteConnection conexao, SqliteTransaction transacao, long id, string nome, bool exigirLinha)
    {
        using var cmd = conexao.CreateCommand();
        cmd.Transaction = transacao;
        cmd.CommandText = "UPDATE serie SET nome = $nome WHERE id = $id;";
        cmd.Parameters.AddWithValue("$nome", nome);
        cmd.Parameters.AddWithValue("$id", id);
        if (exigirLinha && cmd.ExecuteNonQuery() != 1)
            throw new InvalidOperationException($"Série #{id} não encontrada.");
    }

    private static decimal? Reais(SqliteDataReader leitor, int coluna) =>
        leitor.IsDBNull(coluna) ? null : Conversao.DeCentavos(leitor.GetInt64(coluna));

}
