using System.Globalization;
using CalculadoraDesconto.Core.Calculo;
using Microsoft.Data.Sqlite;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;

namespace CalculadoraDesconto.Data.Repositorios;

/// <summary>Histórico de simulações (snapshot, sem chaves estrangeiras: RN-15).</summary>
public sealed class SimulacaoRepository : ISimulacaoRepository
{
    private const string FormatoData = "yyyy-MM-dd'T'HH:mm:ss";
    private readonly BancoLocal _banco;

    public SimulacaoRepository(BancoLocal banco) => _banco = banco;

    public long Adicionar(Simulacao s)
    {
        ArgumentNullException.ThrowIfNull(s);
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            INSERT INTO simulacao (data_hora, ano_letivo, modalidade, serie, bolsa_bp, acomodacao,
                                   valor_educ_cent, valor_acomodacao_cent, valor_tabela_cent, valor_acordo_cent,
                                   desconto_pct_bp, status, valido)
            VALUES ($dh, $ano, $mod, $serie, $bolsa, $acomod, $educ, $vac, $tab, $acordo, $desc, $status, $valido);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$dh", s.DataHora.ToString(FormatoData, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$ano", s.AnoLetivo);
        cmd.Parameters.AddWithValue("$mod", s.Modalidade.ToString());
        cmd.Parameters.AddWithValue("$serie", s.Serie);
        cmd.Parameters.AddWithValue("$bolsa", Conversao.FracaoParaBp(s.Bolsa));
        cmd.Parameters.AddWithValue("$acomod", s.Acomodacao);
        cmd.Parameters.AddWithValue("$educ", Conversao.ParaCentavos(s.ValorEducacional));
        cmd.Parameters.AddWithValue("$vac", Conversao.ParaCentavos(s.ValorAcomodacao));
        cmd.Parameters.AddWithValue("$tab", Conversao.ParaCentavos(s.ValorTabela));
        cmd.Parameters.AddWithValue("$acordo", Conversao.ParaCentavos(s.ValorAcordo));
        cmd.Parameters.AddWithValue("$desc", Conversao.FracaoParaBp(s.DescontoFracao));
        cmd.Parameters.AddWithValue("$status", s.Status.ToString());
        cmd.Parameters.AddWithValue("$valido", s.EhValido ? 1 : 0);
        return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public IReadOnlyList<Simulacao> Listar(int limite, int deslocamento, FiltroSimulacao? filtro = null)
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = $"""
            SELECT id, data_hora, ano_letivo, modalidade, serie, bolsa_bp, acomodacao, valor_educ_cent,
                   valor_acomodacao_cent, valor_tabela_cent, valor_acordo_cent, desconto_pct_bp, status
            FROM simulacao{ClausulaWhere(cmd, filtro)}
            ORDER BY data_hora DESC, id DESC LIMIT $limite OFFSET $deslocamento;
            """;
        cmd.Parameters.AddWithValue("$limite", limite);
        cmd.Parameters.AddWithValue("$deslocamento", deslocamento);

        var lista = new List<Simulacao>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            lista.Add(new Simulacao(
                Id: r.GetInt64(0),
                DataHora: DateTime.ParseExact(r.GetString(1), FormatoData, CultureInfo.InvariantCulture),
                AnoLetivo: r.GetInt32(2),
                Modalidade: Enum.Parse<Modalidade>(r.GetString(3)),
                Serie: r.GetString(4),
                Bolsa: Conversao.BpParaFracao(r.GetInt64(5)),
                Acomodacao: r.GetString(6),
                ValorEducacional: Conversao.DeCentavos(r.GetInt64(7)),
                ValorAcomodacao: Conversao.DeCentavos(r.GetInt64(8)),
                ValorTabela: Conversao.DeCentavos(r.GetInt64(9)),
                ValorAcordo: Conversao.DeCentavos(r.GetInt64(10)),
                DescontoFracao: Conversao.BpParaFracao(r.GetInt64(11)),
                Status: Enum.Parse<StatusDesconto>(r.GetString(12))));
        }
        return lista;
    }

    public int Contar(FiltroSimulacao? filtro = null)
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM simulacao" + ClausulaWhere(cmd, filtro) + ";";
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public IReadOnlyList<string> ListarSeriesDistintas() => ListarDistintos("serie");

    public IReadOnlyList<string> ListarAcomodacoesDistintas() =>
        ListarDistintos("acomodacao").Where(a => a != Simulacao.AcomodacaoAusente).ToList();

    private IReadOnlyList<string> ListarDistintos(string coluna)
    {
        if (coluna is not ("serie" or "acomodacao"))
            throw new ArgumentOutOfRangeException(nameof(coluna));

        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = $"SELECT DISTINCT {coluna} FROM simulacao ORDER BY {coluna};";
        var lista = new List<string>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) lista.Add(r.GetString(0));
        return lista;
    }

    /// <summary>Acrescenta WHERE parametrizado. Os nomes de coluna são fixos no código (CD-06).</summary>
    private static string ClausulaWhere(SqliteCommand cmd, FiltroSimulacao? filtro)
    {
        if (filtro is null || !filtro.TemRestricao) return "";

        var partes = new List<string>();
        if (filtro.De is DateTime de)
        {
            partes.Add("data_hora >= $de");
            cmd.Parameters.AddWithValue("$de", de.Date.ToString(FormatoData, CultureInfo.InvariantCulture));
        }
        if (filtro.Ate is DateTime ate)
        {
            partes.Add("data_hora <= $ate");
            cmd.Parameters.AddWithValue("$ate", ate.Date.AddHours(23).AddMinutes(59).AddSeconds(59).ToString(FormatoData, CultureInfo.InvariantCulture));
        }
        if (!string.IsNullOrWhiteSpace(filtro.Serie))
        {
            partes.Add("serie = $serie");
            cmd.Parameters.AddWithValue("$serie", filtro.Serie);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Acomodacao))
        {
            partes.Add("acomodacao = $acomod");
            cmd.Parameters.AddWithValue("$acomod", filtro.Acomodacao);
        }
        return partes.Count == 0 ? "" : " WHERE " + string.Join(" AND ", partes);
    }

    public int Excluir(IEnumerable<long> ids)
    {
        var lista = ids.Distinct().ToList();
        if (lista.Count == 0) return 0;

        using var conexao = _banco.Abrir();
        using var transacao = conexao.BeginTransaction();
        int total = 0;
        foreach (long id in lista)
        {
            using var cmd = conexao.CreateCommand();
            cmd.Transaction = transacao;
            cmd.CommandText = "DELETE FROM simulacao WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            total += cmd.ExecuteNonQuery();
        }
        transacao.Commit();
        return total;
    }
}
