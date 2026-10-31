using CalculadoraDesconto.Core.Modelos;

namespace CalculadoraDesconto.Core.Contratos;

public interface IPrecosRepository
{
    IReadOnlyList<Serie> ObterSeries(int anoLetivo);
    IReadOnlyList<Acomodacao> ObterAcomodacoes(int anoLetivo);
    IReadOnlyList<Bolsa> ObterBolsas();
    IReadOnlyList<int> ListarAnos();

    /// <summary>
    /// Cria <paramref name="anoNovo"/> copiando série e acomodação de <paramref name="anoOrigem"/>.
    /// Não copia simulações (RN-13).
    /// </summary>
    void CriarAnoCopiando(int anoOrigem, int anoNovo);

    /// <summary>
    /// Grava as alterações de preços em uma transação, depois de validar com <see cref="ValidadorPrecos"/>
    /// e fazer backup do banco (RULES §1.5). Lança <see cref="ArgumentException"/> se algum valor for inválido.
    /// </summary>
    void SalvarAlteracoes(IReadOnlyCollection<AlteracaoSerie> series, IReadOnlyCollection<AlteracaoAcomodacao> acomodacoes);
}

public interface IParametroRepository
{
    string? Obter(string chave);
    void Definir(string chave, string valor);
}

public interface ISimulacaoRepository
{
    long Adicionar(Simulacao simulacao);
    IReadOnlyList<Simulacao> Listar(int limite, int deslocamento, FiltroSimulacao? filtro = null);
    int Contar(FiltroSimulacao? filtro = null);
    IReadOnlyList<string> ListarSeriesDistintas();
    IReadOnlyList<string> ListarAcomodacoesDistintas();
    int Excluir(IEnumerable<long> ids);
}
