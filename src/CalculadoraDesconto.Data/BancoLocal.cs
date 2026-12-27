using System.Globalization;
using System.Reflection;
using Microsoft.Data.Sqlite;

namespace CalculadoraDesconto.Data;

/// <summary>
/// Acesso ao SQLite local: caminho em %LOCALAPPDATA%, conexões, migrações, seed, backup e verificação de integridade.
/// Sem regras de desconto (ARCHITECTURE §2).
/// </summary>
public sealed class BancoLocal : IDisposable
{
    public const string NomePasta = "CalculadoraDesconto";
    public const string NomeArquivo = "dados.db";
    public const int BackupsMantidos = 60;

    private readonly string _connectionString;
    private SqliteConnection? _sentinela; // mantém um banco em memória vivo

    /// <summary>Caminho do arquivo; nulo para bancos em memória.</summary>
    public string? CaminhoArquivo { get; }

    /// <summary>%LOCALAPPDATA%\CalculadoraDesconto</summary>
    public static string PastaPadrao =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), NomePasta);

    public static BancoLocal Padrao() => new(Path.Combine(PastaPadrao, NomeArquivo));

    public BancoLocal(string caminhoArquivo)
    {
        CaminhoArquivo = Path.GetFullPath(caminhoArquivo);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = CaminhoArquivo,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString();
    }

    private BancoLocal(string nomeMemoria, bool _)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = nomeMemoria,
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            Pooling = false,
        }.ToString();
        _sentinela = new SqliteConnection(_connectionString);
        _sentinela.Open();
    }

    /// <summary>Banco em memória compartilhado entre conexões (testes de integração).</summary>
    public static BancoLocal EmMemoria() => new("calc_" + Guid.NewGuid().ToString("N"), true);

    public string PastaBackup => Path.Combine(Path.GetDirectoryName(CaminhoArquivo ?? PastaPadrao)!, "backup");

    /// <summary>Abre uma conexão com <c>PRAGMA foreign_keys = ON</c> (DATABASE §7).</summary>
    public SqliteConnection Abrir()
    {
        var conexao = new SqliteConnection(_connectionString);
        conexao.Open();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON;";
        cmd.ExecuteNonQuery();
        return conexao;
    }

    /// <summary>
    /// Fluxo da 1ª execução / abertura (FLOW §4): cria a pasta, faz backup, verifica integridade, aplica migrações
    /// pendentes e, em banco novo, aplica o seed da planilha para o ano letivo informado (padrão: ano atual).
    /// </summary>
    /// <exception cref="BancoCorrompidoException">Falha no <c>integrity_check</c>.</exception>
    public void Inicializar(int? anoLetivo = null)
    {
        if (CaminhoArquivo is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CaminhoArquivo)!);
            if (File.Exists(CaminhoArquivo) && new FileInfo(CaminhoArquivo).Length > 0)
            {
                VerificarIntegridade();
                if (MudouDesdeUltimoBackup()) FazerBackup();
            }
        }

        AplicarMigracoes();
        AplicarSeedSeVazio(anoLetivo ?? DateTime.Now.Year);
    }

    private void VerificarIntegridade()
    {
        try
        {
            using var conexao = Abrir();
            using var cmd = conexao.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            string resultado = Convert.ToString(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) ?? "";
            if (!string.Equals(resultado, "ok", StringComparison.OrdinalIgnoreCase))
                throw new BancoCorrompidoException(CaminhoArquivo!, resultado);
        }
        // Só CORRUPT (11) e NOTADB (26): arquivo travado ou sem permissão não é corrupção.
        catch (SqliteException ex) when (ex.SqliteErrorCode is 11 or 26)
        {
            throw new BancoCorrompidoException(CaminhoArquivo!, ex.Message, ex);
        }
    }

    /// <summary>Copia o banco para backup\dados-AAAAMMDD-HHmmss.db e mantém os últimos <see cref="BackupsMantidos"/>. Retorna o caminho ou null (memória/inexistente).</summary>
    public string? FazerBackup()
    {
        if (CaminhoArquivo is null || !File.Exists(CaminhoArquivo)) return null;

        Directory.CreateDirectory(PastaBackup);
        string destino = Path.Combine(PastaBackup,
            $"dados-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.db");
        int n = 1;
        while (File.Exists(destino))
            destino = Path.Combine(PastaBackup,
                $"dados-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{n++}.db");

        using (var origem = Abrir())
        using (var copia = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = destino, Pooling = false }.ToString()))
        {
            copia.Open();
            origem.BackupDatabase(copia);
        }

        foreach (var antigo in ListarBackups().Skip(BackupsMantidos))
            File.Delete(antigo);
        return destino;
    }

    /// <summary>Sem isto, cada abertura gastaria uma vaga com cópia igual e empurraria as antigas para fora.</summary>
    private bool MudouDesdeUltimoBackup() =>
        ListarBackups().FirstOrDefault() is not string ultimo
        || File.GetLastWriteTimeUtc(CaminhoArquivo!) >= File.GetLastWriteTimeUtc(ultimo);

    /// <summary>Backups existentes, do mais novo para o mais antigo.</summary>
    public IReadOnlyList<string> ListarBackups() =>
        Directory.Exists(PastaBackup)
            ? Directory.GetFiles(PastaBackup, "dados-*.db").OrderByDescending(f => f, StringComparer.Ordinal).ToList()
            : new List<string>();

    /// <summary>Preserva o arquivo atual como *.corrompido-... e restaura o backup mais recente. False se não há backup.</summary>
    public bool RestaurarUltimoBackup()
    {
        if (CaminhoArquivo is null) return false;
        string? backup = ListarBackups().FirstOrDefault();
        if (backup is null) return false;
        ArquivarArquivoAtual();
        File.Copy(backup, CaminhoArquivo, overwrite: false);
        return true;
    }

    /// <summary>Preserva o arquivo atual como *.corrompido-... (nunca apaga) para que um novo banco seja criado com o seed.</summary>
    public void ArquivarArquivoAtual()
    {
        if (CaminhoArquivo is null || !File.Exists(CaminhoArquivo)) return;
        SqliteConnection.ClearAllPools();
        string destino = CaminhoArquivo + ".corrompido-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        File.Move(CaminhoArquivo, destino);
    }

    private void AplicarMigracoes()
    {
        using var conexao = Abrir();
        long atual = VersaoAtual(conexao);

        foreach (var (versao, nome) in ListarMigracoes().Where(m => m.Versao > atual).OrderBy(m => m.Versao))
        {
            using var transacao = conexao.BeginTransaction();
            using var cmd = conexao.CreateCommand();
            cmd.Transaction = transacao;
            cmd.CommandText = LerRecurso(nome);
            cmd.ExecuteNonQuery();
            transacao.Commit();
        }
    }

    private static long VersaoAtual(SqliteConnection conexao)
    {
        using var existe = conexao.CreateCommand();
        existe.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'schema_versao';";
        if (Convert.ToInt64(existe.ExecuteScalar(), CultureInfo.InvariantCulture) == 0) return 0;

        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX(versao), 0) FROM schema_versao;";
        return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private void AplicarSeedSeVazio(int anoLetivo)
    {
        using var conexao = Abrir();
        using (var cont = conexao.CreateCommand())
        {
            cont.CommandText = "SELECT (SELECT COUNT(*) FROM bolsa) + (SELECT COUNT(*) FROM serie) + (SELECT COUNT(*) FROM acomodacao);";
            if (Convert.ToInt64(cont.ExecuteScalar(), CultureInfo.InvariantCulture) > 0) return;
        }

        using var transacao = conexao.BeginTransaction();
        using var cmd = conexao.CreateCommand();
        cmd.Transaction = transacao;
        cmd.CommandText = LerRecurso(".Seed.seed_planilha.sql");
        cmd.Parameters.AddWithValue(":ano_letivo", anoLetivo);
        cmd.ExecuteNonQuery();
        transacao.Commit();
    }

    private static IEnumerable<(int Versao, string Nome)> ListarMigracoes()
    {
        foreach (string nome in Assembly.GetExecutingAssembly().GetManifestResourceNames())
        {
            int i = nome.IndexOf(".Migracoes.", StringComparison.Ordinal);
            if (i < 0 || !nome.EndsWith(".sql", StringComparison.Ordinal)) continue;
            string arquivo = nome[(i + ".Migracoes.".Length)..];
            string prefixo = arquivo.Split('_')[0];
            if (int.TryParse(prefixo, NumberStyles.None, CultureInfo.InvariantCulture, out int versao))
                yield return (versao, nome);
        }
    }

    private static string LerRecurso(string nomeOuSufixo)
    {
        var asm = Assembly.GetExecutingAssembly();
        string nome = asm.GetManifestResourceNames().Single(n => n.EndsWith(nomeOuSufixo, StringComparison.Ordinal));
        using var stream = asm.GetManifestResourceStream(nome)!;
        using var leitor = new StreamReader(stream);
        return leitor.ReadToEnd();
    }

    public void Dispose()
    {
        _sentinela?.Dispose();
        _sentinela = null;
        SqliteConnection.ClearAllPools();
    }
}
