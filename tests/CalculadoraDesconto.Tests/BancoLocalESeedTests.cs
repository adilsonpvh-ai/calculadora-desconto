using System.Globalization;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Modelos;
using CalculadoraDesconto.Data;
using CalculadoraDesconto.Data.Repositorios;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CalculadoraDesconto.Tests;

public class BancoLocalESeedTests : IDisposable
{
    private readonly BancoLocal _banco = BancoLocal.EmMemoria();

    public BancoLocalESeedTests() => _banco.Inicializar(2026);

    public void Dispose() => _banco.Dispose();

    [Fact]
    public void Migracao_001_cria_tabelas_view_e_versao()
    {
        using var c = _banco.Abrir();
        var objetos = Consultar<string>(c, "SELECT name FROM sqlite_master WHERE type IN ('table','view') AND name NOT LIKE 'sqlite_%';");
        foreach (string esperado in new[] { "schema_versao", "serie", "acomodacao", "bolsa", "parametro", "simulacao", "vw_serie_internato" })
            Assert.Contains(esperado, objetos);

        Assert.Equal(2L, Escalar(c, "SELECT MAX(versao) FROM schema_versao;"));
        Assert.Equal(1L, Escalar(c, "SELECT COUNT(*) FROM pragma_table_info('simulacao') WHERE name = 'modalidade';"));
        Assert.Equal(1L, Escalar(c, "PRAGMA foreign_keys;"));
    }

    [Fact]
    public void Seed_bolsas_0_50_100()
    {
        var bolsas = new PrecosRepository(_banco).ObterBolsas();
        Assert.Equal(new[] { 0m, 0.5m, 1m }, bolsas.Select(b => b.Percentual));
        Assert.Equal(new[] { "0%", "50%", "100%" }, bolsas.Select(b => b.Rotulo));
    }

    [Fact]
    public void Seed_acomodacoes_identicas_a_planilha()
    {
        var a = new PrecosRepository(_banco).ObterAcomodacoes(2026);
        Assert.Equal(new[] { ("Básico", 1726m), ("VIP 1", 1984m), ("VIP 2", 2242m) }, a.Select(x => (x.Nome, x.Valor)));
    }

    [Fact]
    public void Seed_series_identicas_a_planilha_dados_F5_K16_inclui_dados_de_referencia_nao_usados_no_calculo()
    {
        // (nome, educ internato, pens, educ externato) — aba Dados; null = sem internato.
        var esperado = new (string, decimal?, decimal?, decimal?)[]
        {
            ("1º", null, null, 450m), ("2º", null, null, 450m), ("3º", null, null, 450m), ("4º", null, null, 450m),
            ("5º", 480m, 1726m, 450m), ("6º", 480m, 1726m, 480m), ("7º", 480m, 1726m, 480m),
            ("8º", 480m, 1726m, 480m), ("9º", 480m, 1726m, 480m),
            ("1º E.M", 698m, 1726m, 698m), ("2º E.M", 698m, 1726m, 698m), ("3º E.M", 698m, 1726m, 698m),
        };

        var series = new PrecosRepository(_banco).ObterSeries(2026);

        Assert.Equal(esperado, series.Select(s => (s.Nome, s.EducInternato, s.PensInternato, s.EducExternato)));
        Assert.Equal(Enumerable.Range(1, 12), series.Select(s => s.Ordem));

        Assert.Equal(new[] { "5º", "6º", "7º", "8º", "9º", "1º E.M", "2º E.M", "3º E.M" },
            series.Where(s => s.PertenceA(Modalidade.Internato)).Select(s => s.Nome));
        Assert.Equal(12, series.Count(s => s.PertenceA(Modalidade.Escola)));
    }

    [Fact]
    public void Seed_totais_internato_conferem_2206_e_2424()
    {
        using var c = _banco.Abrir();
        Assert.Equal(220600L, Escalar(c, "SELECT total_internato_cent FROM vw_serie_internato WHERE nome = '5º';"));
        Assert.Equal(242400L, Escalar(c, "SELECT total_internato_cent FROM vw_serie_internato WHERE nome = '1º E.M';"));
        Assert.Equal(8L, Escalar(c, "SELECT COUNT(*) FROM vw_serie_internato;"));
    }

    [Fact]
    public void Seed_define_parametros_e_nao_tem_mais_desconto_zero_valido()
    {
        var p = new ParametroRepository(_banco);
        Assert.Equal("2026", p.Obter("ano_letivo_ativo"));
        Assert.Equal("sistema", p.Obter("tema"));
        Assert.Null(p.Obter("desconto_zero_valido")); // Q-01 resolvida: regra fixa (0% é válido)
    }

    [Fact]
    public void Inicializar_e_idempotente_nao_duplica_seed()
    {
        _banco.Inicializar(2030);
        var repo = new PrecosRepository(_banco);
        Assert.Equal(12, repo.ObterSeries(2026).Count);
        Assert.Empty(repo.ObterSeries(2030));
        Assert.Equal(3, repo.ObterBolsas().Count);
        using var c = _banco.Abrir();
        Assert.Equal(2L, Escalar(c, "SELECT COUNT(*) FROM schema_versao;"));
    }

    [Fact]
    public void Check_do_banco_rejeita_acomodacao_zero_e_acordo_zero()
    {
        using var c = _banco.Abrir();
        Assert.Throws<SqliteException>(() => Executar(c, "UPDATE acomodacao SET valor_cent = 0 WHERE nome = 'Básico';"));
        Assert.Throws<SqliteException>(() => Executar(c, "UPDATE serie SET educ_internato_cent = -1 WHERE nome = '5º';"));
        Assert.Throws<SqliteException>(() => Executar(c, "UPDATE serie SET pens_internato_cent = NULL WHERE nome = '5º';")); // internato e pens. juntos
    }

    // ---------- Edição de preços ----------

    [Fact]
    public void SalvarAlteracoes_persiste_e_recarrega()
    {
        var repo = new PrecosRepository(_banco);
        var serie5 = repo.ObterSeries(2026).Single(s => s.Nome == "5º");
        var vip2 = repo.ObterAcomodacoes(2026).Single(a => a.Nome == "VIP 2");

        repo.SalvarAlteracoes(
            new[] { new AlteracaoSerie(serie5.Id, "5º", 500m, 1800m) },
            new[] { new AlteracaoAcomodacao(vip2.Id, 2300.55m) });

        var s2 = repo.ObterSeries(2026).Single(s => s.Nome == "5º");
        Assert.Equal((500m, 1800m), (s2.EducInternato, s2.PensInternato));
        Assert.Equal(450m, s2.EducExternato); // dado de referência da aba Dados: nunca alterado pela edição
        Assert.Equal(2300.55m, repo.ObterAcomodacoes(2026).Single(a => a.Nome == "VIP 2").Valor);
    }

    [Fact]
    public void SalvarAlteracoes_invalido_nao_grava_nada()
    {
        var repo = new PrecosRepository(_banco);
        var serie5 = repo.ObterSeries(2026).Single(s => s.Nome == "5º");
        var basico = repo.ObterAcomodacoes(2026).Single(a => a.Nome == "Básico");

        Assert.Throws<ArgumentException>(() => repo.SalvarAlteracoes(
            new[] { new AlteracaoSerie(serie5.Id, "5º", 999m, 1726m) },
            new[] { new AlteracaoAcomodacao(basico.Id, 0m) }));

        Assert.Equal(480m, repo.ObterSeries(2026).Single(s => s.Nome == "5º").EducInternato);
        Assert.Equal(1726m, repo.ObterAcomodacoes(2026).Single(a => a.Nome == "Básico").Valor);
    }

    [Fact]
    public void SalvarAlteracoes_com_id_inexistente_reverte_a_transacao()
    {
        var repo = new PrecosRepository(_banco);
        var serie5 = repo.ObterSeries(2026).Single(s => s.Nome == "5º");

        Assert.Throws<InvalidOperationException>(() => repo.SalvarAlteracoes(
            new[] { new AlteracaoSerie(serie5.Id, "5º", 999m, 1726m) },
            new[] { new AlteracaoAcomodacao(9999, 1m) }));

        Assert.Equal(480m, repo.ObterSeries(2026).Single(s => s.Nome == "5º").EducInternato);
    }

    [Fact]
    public void Preco_editado_altera_o_calculo_sem_reiniciar()
    {
        var repo = new PrecosRepository(_banco);
        var basico = repo.ObterAcomodacoes(2026).Single(a => a.Nome == "Básico");
        repo.SalvarAlteracoes(Array.Empty<AlteracaoSerie>(), new[] { new AlteracaoAcomodacao(basico.Id, 1800m) });

        var s5 = repo.ObterSeries(2026).Single(s => s.Nome == "5º");
        var b = repo.ObterAcomodacoes(2026).Single(a => a.Nome == "Básico");
        var r = DescontoCalculator.Calcular(new EntradaSimulacao(Modalidade.Internato, s5.EducInternato!.Value, b.Valor, 0m, 2179.02m));

        Assert.Equal(2280m, r.ValorTabela);
    }

    [Fact]
    public void Parametro_definir_e_atualizar()
    {
        var p = new ParametroRepository(_banco);
        p.Definir("tema", "escuro");
        p.Definir("novo", "x");
        Assert.Equal("escuro", p.Obter("tema"));
        Assert.Equal("x", p.Obter("novo"));
        Assert.Null(p.Obter("inexistente"));
    }

    // ---------- Histórico ----------

    private static Simulacao Sim(DateTime dh, string serie = "5º", StatusDesconto st = StatusDesconto.Valido) =>
        new(0, dh, 2026, Modalidade.Internato, serie, 0.5m, "Básico", 480m, 1726m, 2206m, 2179.02m, -0.0156315m, st);

    [Fact]
    public void Historico_grava_snapshot_e_le_de_volta()
    {
        var repo = new SimulacaoRepository(_banco);
        long id = repo.Adicionar(Sim(new DateTime(2026, 10, 27, 9, 30, 15)));

        var lido = Assert.Single(repo.Listar(10, 0));
        Assert.Equal(id, lido.Id);
        Assert.Equal(new DateTime(2026, 10, 27, 9, 30, 15), lido.DataHora);
        Assert.Equal((2026, "5º", 0.5m, "Básico"), (lido.AnoLetivo, lido.Serie, lido.Bolsa, lido.Acomodacao));
        Assert.Equal((480m, 1726m, 2206m, 2179.02m), (lido.ValorEducacional, lido.ValorAcomodacao, lido.ValorTabela, lido.ValorAcordo));
        Assert.Equal(-0.0156m, lido.DescontoFracao); // armazenado em centésimos de ponto percentual (−156 bp)
        Assert.Equal(StatusDesconto.Valido, lido.Status);
        Assert.Equal(Modalidade.Internato, lido.Modalidade);
    }

    [Fact]
    public void Historico_nao_muda_quando_precos_mudam_RN13_RN15()
    {
        var precos = new PrecosRepository(_banco);
        var hist = new SimulacaoRepository(_banco);
        hist.Adicionar(Sim(DateTime.Now));
        var basico = precos.ObterAcomodacoes(2026).Single(a => a.Nome == "Básico");
        precos.SalvarAlteracoes(Array.Empty<AlteracaoSerie>(), new[] { new AlteracaoAcomodacao(basico.Id, 9999m) });

        Assert.Equal(1726m, hist.Listar(1, 0).Single().ValorAcomodacao);
    }

    [Fact]
    public void Historico_ordena_do_mais_novo_ao_mais_antigo_e_pagina()
    {
        var repo = new SimulacaoRepository(_banco);
        var t0 = new DateTime(2026, 10, 27, 8, 0, 0);
        for (int i = 0; i < 5; i++) repo.Adicionar(Sim(t0.AddMinutes(i), serie: $"S{i}"));

        Assert.Equal(5, repo.Contar());
        Assert.Equal(new[] { "S4", "S3" }, repo.Listar(2, 0).Select(s => s.Serie));
        Assert.Equal(new[] { "S2", "S1" }, repo.Listar(2, 2).Select(s => s.Serie));
        Assert.Equal(new[] { "S0" }, repo.Listar(2, 4).Select(s => s.Serie));
    }

    [Fact]
    public void Historico_guarda_status_valido_zero_e_positivo_e_exclui()
    {
        var repo = new SimulacaoRepository(_banco);
        long a = repo.Adicionar(Sim(DateTime.Now, "5º", StatusDesconto.Positivo));
        long b = repo.Adicionar(Sim(DateTime.Now.AddSeconds(1), "6º", StatusDesconto.Zero));

        var lista = repo.Listar(10, 0);
        Assert.Equal(StatusDesconto.Positivo, lista.Single(s => s.Id == a).Status);
        Assert.False(lista.Single(s => s.Id == a).EhValido);
        Assert.True(lista.Single(s => s.Id == b).EhValido); // zero é válido (Q-01)

        using (var c = _banco.Abrir())
        {
            Assert.Equal(0L, Escalar(c, $"SELECT valido FROM simulacao WHERE id = {a};"));
            Assert.Equal(1L, Escalar(c, $"SELECT valido FROM simulacao WHERE id = {b};"));
        }

        Assert.Equal(1, repo.Excluir(new[] { a, a, 12345 }));
        Assert.Equal(1, repo.Contar());
        Assert.Equal(0, repo.Excluir(Array.Empty<long>()));
    }

    [Fact]
    public void CriarAno_copia_precos_e_nao_copia_historico_RN13()
    {
        var precos = new PrecosRepository(_banco);
        var hist = new SimulacaoRepository(_banco);
        hist.Adicionar(Sim(new DateTime(2026, 10, 27, 9, 0, 0)));
        var basico = precos.ObterAcomodacoes(2026).Single(a => a.Nome == "Básico");
        precos.SalvarAlteracoes(Array.Empty<AlteracaoSerie>(), new[] { new AlteracaoAcomodacao(basico.Id, 1800m) });

        precos.CriarAnoCopiando(2026, 2027);

        Assert.Equal(new[] { 2027, 2026 }, precos.ListarAnos());
        Assert.Equal(1800m, precos.ObterAcomodacoes(2027).Single(a => a.Nome == "Básico").Valor);
        Assert.Equal(480m, precos.ObterSeries(2027).Single(s => s.Nome == "5º").EducInternato);
        Assert.Equal(12, precos.ObterSeries(2027).Count);
        Assert.Equal(1, hist.Contar());
        Assert.Equal(2026, hist.Listar(10, 0).Single().AnoLetivo);
        Assert.Throws<InvalidOperationException>(() => precos.CriarAnoCopiando(2026, 2027));
        Assert.Throws<ArgumentOutOfRangeException>(() => precos.CriarAnoCopiando(2026, 1800));
    }

    [Fact]
    public void Historico_filtra_por_data_serie_e_acomodacao()
    {
        var repo = new SimulacaoRepository(_banco);
        repo.Adicionar(Sim(new DateTime(2026, 1, 10, 8, 0, 0), "5º"));
        repo.Adicionar(new Simulacao(0, new DateTime(2026, 6, 1, 12, 0, 0), 2026, Modalidade.Internato, "6º", 0m, "VIP 1",
            480m, 1984m, 2464m, 2000m, -0.2m, StatusDesconto.Valido));
        repo.Adicionar(Sim(new DateTime(2027, 1, 2, 8, 0, 0), "5º"));

        Assert.Equal(2, repo.Contar(new FiltroSimulacao(null, null, "5º", null)));
        Assert.Equal(new[] { "5º" }, repo.Listar(10, 0, new FiltroSimulacao(null, null, null, "Básico")).Select(s => s.Serie).Distinct());
        var junho = repo.Listar(10, 0, new FiltroSimulacao(new DateTime(2026, 5, 1), new DateTime(2026, 12, 31), null, null));
        Assert.Equal("6º", Assert.Single(junho).Serie);
        Assert.Equal(new[] { "5º", "6º" }, repo.ListarSeriesDistintas());
        Assert.Contains("VIP 1", repo.ListarAcomodacoesDistintas());
        Assert.Equal(0, repo.Contar(new FiltroSimulacao(null, null, "9º", "VIP 2")));
    }

    [Fact]
    public void Historico_escola_aceita_acomodacao_zero_e_nao_entra_no_filtro()
    {
        var repo = new SimulacaoRepository(_banco);
        repo.Adicionar(new Simulacao(0, new DateTime(2026, 3, 1, 8, 0, 0), 2026, Modalidade.Escola, "1º", 0m,
            Simulacao.AcomodacaoAusente, 450m, 0m, 450m, 450m, 0m, StatusDesconto.Zero));

        var lido = Assert.Single(repo.Listar(10, 0));
        Assert.Equal(Modalidade.Escola, lido.Modalidade);
        Assert.Equal(0m, lido.ValorAcomodacao);
        Assert.Equal(Simulacao.AcomodacaoAusente, lido.Acomodacao);
        Assert.DoesNotContain(Simulacao.AcomodacaoAusente, repo.ListarAcomodacoesDistintas());
    }

    [Fact]
    public void Series_incluir_renomear_e_excluir_por_modo()
    {
        var repo = new PrecosRepository(_banco);

        long id = repo.IncluirEscola(2026, "Infantil", 300m);
        var infantil = repo.ObterSeries(2026).Single(s => s.Nome == "Infantil");
        Assert.Equal(id, infantil.Id);
        Assert.False(infantil.PertenceA(Modalidade.Internato));
        Assert.Equal(300m, infantil.EducExternato);
        Assert.Equal(13, infantil.Ordem);

        long id1 = repo.IncluirInternato(2026, "1º", 100m, 0m);
        var primeiro = repo.ObterSeries(2026).Single(s => s.Nome == "1º");
        Assert.Equal(id1, primeiro.Id);
        Assert.Equal((100m, 0m, 450m), (primeiro.EducInternato, primeiro.PensInternato, primeiro.EducExternato));

        Assert.Throws<ArgumentException>(() => repo.IncluirEscola(2026, "1º", 400m));
        Assert.Throws<ArgumentException>(() => repo.IncluirEscola(2026, "Extra", 0m));

        repo.SalvarAlteracoes(
            Array.Empty<AlteracaoSerie>(),
            Array.Empty<AlteracaoAcomodacao>(),
            new[] { new AlteracaoSerieEscola(infantil.Id, "Maternal", 320m) });
        var maternal = repo.ObterSeries(2026).Single(s => s.Id == infantil.Id);
        Assert.Equal(("Maternal", 320m), (maternal.Nome, maternal.EducExternato));
        Assert.False(maternal.PertenceA(Modalidade.Internato));

        var s5 = repo.ObterSeries(2026).Single(s => s.Nome == "5º");
        repo.ExcluirSerie(s5.Id, Modalidade.Escola);
        var s5b = repo.ObterSeries(2026).Single(s => s.Id == s5.Id);
        Assert.False(s5b.PertenceA(Modalidade.Escola));
        Assert.Equal(480m, s5b.EducInternato);

        repo.ExcluirSerie(s5.Id, Modalidade.Internato);
        Assert.DoesNotContain(repo.ObterSeries(2026), s => s.Id == s5.Id);

        var s6 = repo.ObterSeries(2026).Single(s => s.Nome == "6º");
        var s7 = repo.ObterSeries(2026).Single(s => s.Nome == "7º");
        var s8 = repo.ObterSeries(2026).Single(s => s.Nome == "8º");
        repo.SalvarAlteracoes(
            new[]
            {
                new AlteracaoSerie(s6.Id, "Sexto", s6.EducInternato!.Value, s6.PensInternato!.Value),
                new AlteracaoSerie(s7.Id, "8º", s7.EducInternato!.Value, s7.PensInternato!.Value),
                new AlteracaoSerie(s8.Id, "7º", s8.EducInternato!.Value, s8.PensInternato!.Value),
            },
            Array.Empty<AlteracaoAcomodacao>());

        Assert.Equal("Sexto", repo.ObterSeries(2026).Single(s => s.Id == s6.Id).Nome);
        Assert.Equal(480m, repo.ObterSeries(2026).Single(s => s.Id == s6.Id).EducExternato);
        Assert.Equal("8º", repo.ObterSeries(2026).Single(s => s.Id == s7.Id).Nome);
        Assert.Equal("7º", repo.ObterSeries(2026).Single(s => s.Id == s8.Id).Nome);
    }

    // ---------- Arquivo, backup e integridade ----------

    [Fact]
    public void Arquivo_cria_pasta_faz_backup_e_persiste_entre_aberturas()
    {
        string pasta = Path.Combine(Path.GetTempPath(), "calc-desc-" + Guid.NewGuid().ToString("N"), "sub");
        string caminho = Path.Combine(pasta, "dados.db");
        try
        {
            using (var b1 = new BancoLocal(caminho))
            {
                b1.Inicializar(2026);
                Assert.True(File.Exists(caminho));
                new ParametroRepository(b1).Definir("tema", "escuro");
            }

            using (var b2 = new BancoLocal(caminho))
            {
                b2.Inicializar(2099); // não reaplica seed
                Assert.Equal("escuro", new ParametroRepository(b2).Obter("tema"));
                Assert.Equal("2026", new ParametroRepository(b2).Obter("ano_letivo_ativo"));
                Assert.Single(b2.ListarBackups()); // backup ao abrir banco existente
                Assert.Equal(12, new PrecosRepository(b2).ObterSeries(2026).Count);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(Path.GetDirectoryName(pasta)!, recursive: true);
        }
    }

    [Fact]
    public void Arquivo_sem_acesso_nao_e_tratado_como_corrompido()
    {
        string pasta = Path.Combine(Path.GetTempPath(), "calc-desc-" + Guid.NewGuid().ToString("N"));
        string caminho = Path.Combine(pasta, "dados.db");
        try
        {
            using var b = new BancoLocal(caminho);
            b.Inicializar(2026);
            SqliteConnection.ClearAllPools();
            using (new FileStream(caminho, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Throws<SqliteException>(() => b.Inicializar(2026));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(pasta, recursive: true);
        }
    }

    [Fact]
    public void Abrir_sem_mudanca_no_arquivo_nao_gasta_um_backup()
    {
        string pasta = Path.Combine(Path.GetTempPath(), "calc-desc-" + Guid.NewGuid().ToString("N"));
        string caminho = Path.Combine(pasta, "dados.db");
        try
        {
            using var b = new BancoLocal(caminho);
            b.Inicializar(2026);
            b.Inicializar(2026);
            string primeiro = Assert.Single(b.ListarBackups());

            File.SetLastWriteTimeUtc(caminho, File.GetLastWriteTimeUtc(primeiro).AddMinutes(-1));
            b.Inicializar(2026);
            Assert.Single(b.ListarBackups());

            File.SetLastWriteTimeUtc(caminho, File.GetLastWriteTimeUtc(primeiro).AddMinutes(1));
            b.Inicializar(2026);
            Assert.Equal(2, b.ListarBackups().Count);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(pasta, recursive: true);
        }
    }

    [Fact]
    public void Backup_mantem_apenas_os_ultimos()
    {
        string pasta = Path.Combine(Path.GetTempPath(), "calc-desc-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var b = new BancoLocal(Path.Combine(pasta, "dados.db"));
            b.Inicializar(2026);
            for (int i = 0; i < BancoLocal.BackupsMantidos + 4; i++) b.FazerBackup();
            Assert.Equal(BancoLocal.BackupsMantidos, b.ListarBackups().Count);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(pasta, recursive: true);
        }
    }

    [Fact]
    public void Arquivo_corrompido_lanca_BancoCorrompidoException_e_restaura_backup()
    {
        string pasta = Path.Combine(Path.GetTempPath(), "calc-desc-" + Guid.NewGuid().ToString("N"));
        string caminho = Path.Combine(pasta, "dados.db");
        try
        {
            using (var b = new BancoLocal(caminho))
            {
                b.Inicializar(2026);
                b.FazerBackup();
            }
            SqliteConnection.ClearAllPools();
            File.WriteAllText(caminho, "isto não é um banco sqlite, é lixo suficiente para falhar a verificação de integridade.......");

            using var b2 = new BancoLocal(caminho);
            Assert.Throws<BancoCorrompidoException>(() => b2.Inicializar(2026));

            Assert.True(b2.RestaurarUltimoBackup());
            b2.Inicializar(2026);
            Assert.Equal(12, new PrecosRepository(b2).ObterSeries(2026).Count);
            Assert.Single(Directory.GetFiles(pasta, "dados.db.corrompido-*")); // nunca apaga: preserva o arquivo ruim
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(pasta, recursive: true);
        }
    }

    // ---------- helpers ----------
    private static void Executar(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static long Escalar(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static List<T> Consultar<T>(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        var lista = new List<T>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) lista.Add((T)r.GetValue(0));
        return lista;
    }
}
