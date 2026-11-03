using CalculadoraDesconto.Core.Calculo;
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
    /// Grava nome e preços em uma transação, depois de validar com <see cref="ValidadorPrecos"/>
    /// e fazer backup do banco (RULES §1.5). Lança <see cref="ArgumentException"/> se algum valor for inválido.
    /// Renomear uma série muda o nome nos dois modos, porque a ficha é a mesma.
    /// </summary>
    void SalvarAlteracoes(
        IReadOnlyCollection<AlteracaoSerie> series,
        IReadOnlyCollection<AlteracaoAcomodacao> acomodacoes,
        IReadOnlyCollection<AlteracaoSerieEscola>? seriesEscola = null);

    /// <summary>
    /// Inclui a série no Internato. Se o nome já existe só na Escola, preenche Educ. e Pens. da mesma ficha.
    /// </summary>
    long IncluirInternato(int anoLetivo, string nome, decimal educInternato, decimal pensInternato);

    /// <summary>
    /// Inclui a série na Escola. Se o nome já existe só no Internato, preenche a mensalidade da mesma ficha.
    /// </summary>
    long IncluirEscola(int anoLetivo, string nome, decimal mensalidade);

    /// <summary>
    /// Tira a série do modo pedido. A ficha some só quando Internato e Escola ficam sem preço.
    /// </summary>
    void ExcluirSerie(long id, Modalidade modalidade);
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
