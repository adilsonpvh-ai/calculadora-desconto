using System.Globalization;
using System.Windows.Input;
using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;

namespace CalculadoraDesconto.App.ViewModels;

public enum EstadoBanner
{
    Oculto = 0,
    Sucesso = 1,
    Neutro = 2,
    Erro = 3,
}

/// <summary>
/// Tela principal. Não calcula nada: resolve os valores selecionados e delega a
/// <see cref="DescontoCalculator"/> (RULES §2.4). Internato e Escola usam fórmulas diferentes.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    private const string Traco = "—";

    private readonly IPrecosRepository _precos;
    private readonly ISimulacaoRepository _historico;
    private readonly IParametroRepository _parametros;
    private readonly IDialogoService _dialogo;
    private readonly INavegacao _navegacao;
    private readonly TemaService _tema;

    private int _anoLetivo;
    private bool _atualizando;
    private bool _acordoTocado;
    private Modalidade _modalidade = Modalidade.Internato;

    private IReadOnlyList<Serie> _series = Array.Empty<Serie>();
    private IReadOnlyList<Bolsa> _bolsas = Array.Empty<Bolsa>();
    private IReadOnlyList<Acomodacao> _acomodacoes = Array.Empty<Acomodacao>();
    private Serie? _serieSelecionada;
    private Bolsa? _bolsaSelecionada;
    private Acomodacao? _acomodacaoSelecionada;
    private string _valorAcordoTexto = "";
    private string? _erroValorAcordo;
    private string _valorTabelaTexto = Traco;
    private string _descontoTexto = Traco;
    private EstadoBanner _bannerEstado = EstadoBanner.Oculto;
    private string _bannerIcone = "";
    private string _bannerTexto = "";
    private string _mensagemStatus = "";
    private string _temaSelecionado = TemaService.Sistema;

    private EntradaSimulacao? _ultimaEntrada;
    private ResultadoSimulacao? _ultimoResultado;

    public MainViewModel(
        IPrecosRepository precos,
        ISimulacaoRepository historico,
        IParametroRepository parametros,
        IDialogoService dialogo,
        INavegacao navegacao,
        TemaService tema)
    {
        _precos = precos;
        _historico = historico;
        _parametros = parametros;
        _dialogo = dialogo;
        _navegacao = navegacao;
        _tema = tema;

        LimparCommand = new RelayCommand(Limpar);
        SalvarHistoricoCommand = new RelayCommand(SalvarNoHistorico, () => _ultimoResultado is not null);
        AbrirHistoricoCommand = new RelayCommand(() => _navegacao.AbrirHistorico());
        EditarPrecosCommand = new RelayCommand(EditarPrecos);

        _temaSelecionado = TemaService.Normalizar(_parametros.Obter(Parametros.Tema));
        RecarregarPrecos();
    }

    // ---------- Listas e seleções ----------

    public IReadOnlyList<string> Temas => TemaService.Opcoes;

    public IReadOnlyList<Modalidade> Modalidades { get; } = new[] { Modalidade.Internato, Modalidade.Escola };

    public Modalidade ModalidadeSelecionada
    {
        get => _modalidade;
        set
        {
            if (!Set(ref _modalidade, value)) return;
            Notificar(nameof(MostrarAcomodacao));
            Notificar(nameof(RotuloTabela));
            if (!_atualizando) RecarregarPrecos();
        }
    }

    public bool MostrarAcomodacao => _modalidade == Modalidade.Internato;

    public string RotuloTabela => _modalidade == Modalidade.Escola ? "Mensalidade com bolsa" : "Acomd. + Educacional";

    public IReadOnlyList<Serie> Series { get => _series; private set => Set(ref _series, value); }

    public IReadOnlyList<Bolsa> Bolsas { get => _bolsas; private set => Set(ref _bolsas, value); }

    public IReadOnlyList<Acomodacao> Acomodacoes { get => _acomodacoes; private set => Set(ref _acomodacoes, value); }

    public Serie? SerieSelecionada
    {
        get => _serieSelecionada;
        set { if (Set(ref _serieSelecionada, value) && !_atualizando) Recalcular(); }
    }

    public Bolsa? BolsaSelecionada
    {
        get => _bolsaSelecionada;
        set { if (Set(ref _bolsaSelecionada, value) && !_atualizando) Recalcular(); }
    }

    public Acomodacao? AcomodacaoSelecionada
    {
        get => _acomodacaoSelecionada;
        set { if (Set(ref _acomodacaoSelecionada, value) && !_atualizando) Recalcular(); }
    }

    public string ValorAcordoTexto
    {
        get => _valorAcordoTexto;
        set
        {
            if (!Set(ref _valorAcordoTexto, ParserMoeda.AjustarSeparador(value))) return;
            _acordoTocado = true;
            Recalcular();
        }
    }

    public string? ErroValorAcordo
    {
        get => _erroValorAcordo;
        private set
        {
            if (Set(ref _erroValorAcordo, value)) Notificar(nameof(TemErroValorAcordo));
        }
    }

    public bool TemErroValorAcordo => !string.IsNullOrEmpty(_erroValorAcordo);

    // ---------- Resultado ----------

    public string ValorTabelaTexto { get => _valorTabelaTexto; private set => Set(ref _valorTabelaTexto, value); }

    public string DescontoTexto { get => _descontoTexto; private set => Set(ref _descontoTexto, value); }

    public EstadoBanner BannerEstado
    {
        get => _bannerEstado;
        private set { if (Set(ref _bannerEstado, value)) Notificar(nameof(BannerVisivel)); }
    }

    public bool BannerVisivel => _bannerEstado != EstadoBanner.Oculto;

    public string BannerIcone { get => _bannerIcone; private set => Set(ref _bannerIcone, value); }

    public string BannerTexto { get => _bannerTexto; private set => Set(ref _bannerTexto, value); }

    public string MensagemStatus { get => _mensagemStatus; private set => Set(ref _mensagemStatus, value); }

    // ---------- Tema ----------

    public string TemaSelecionado
    {
        get => _temaSelecionado;
        set
        {
            string novo = TemaService.Normalizar(value);
            if (!Set(ref _temaSelecionado, novo)) return;
            _tema.Aplicar(novo);
            try { _parametros.Definir(Parametros.Tema, novo); }
            catch (Exception) { /* preferência de tema não é crítica */ }
        }
    }

    // ---------- Comandos ----------

    public ICommand LimparCommand { get; }
    public ICommand SalvarHistoricoCommand { get; }
    public ICommand AbrirHistoricoCommand { get; }
    public ICommand EditarPrecosCommand { get; }

    // ---------- Operações ----------

    /// <summary>Lê as séries do modo atual, acomodações e bolsas. Chamado ao abrir, ao trocar o modo e após editar preços.</summary>
    public void RecarregarPrecos()
    {
        _anoLetivo = int.TryParse(_parametros.Obter(Parametros.AnoLetivoAtivo), NumberStyles.None, CultureInfo.InvariantCulture, out int ano)
            ? ano
            : DateTime.Now.Year;

        string? serie = _serieSelecionada?.Nome;
        string? bolsa = _bolsaSelecionada?.Rotulo;
        string? acomodacao = _acomodacaoSelecionada?.Nome;

        _atualizando = true;
        try
        {
            Series = _precos.ObterSeries(_anoLetivo).Where(s => s.PertenceA(_modalidade)).ToList();
            Bolsas = _precos.ObterBolsas();
            Acomodacoes = _precos.ObterAcomodacoes(_anoLetivo);

            SerieSelecionada = Series.FirstOrDefault(s => s.Nome == serie);
            BolsaSelecionada = Bolsas.FirstOrDefault(b => b.Rotulo == bolsa) ?? Bolsas.FirstOrDefault(b => b.Percentual == 0m);
            AcomodacaoSelecionada = Acomodacoes.FirstOrDefault(a => a.Nome == acomodacao);
        }
        finally
        {
            _atualizando = false;
        }
        Recalcular();
    }

    /// <summary>Formata o valor digitado como 2.179,02 ao sair do campo (se for válido).</summary>
    public void FormatarValorAcordo()
    {
        if (ParserMoeda.TentarConverter(_valorAcordoTexto, out decimal v) && v > 0m)
        {
            string formatado = FormatadorPtBr.Decimal2(v);
            if (formatado != _valorAcordoTexto) ValorAcordoTexto = formatado;
        }
    }

    private void Recalcular()
    {
        if (_atualizando) return;

        MensagemStatus = "";
        _ultimaEntrada = null;
        _ultimoResultado = null;
        ValorTabelaTexto = Traco;
        DescontoTexto = Traco;
        DefinirBanner(EstadoBanner.Oculto, "", "");

        // Valor Acordo: obrigatório e > 0 (RN-11). O erro só aparece depois que o usuário mexeu no campo.
        bool acordoOk = ParserMoeda.TentarConverter(_valorAcordoTexto, out decimal acordo) && acordo > 0m;
        if (acordoOk)
        {
            ErroValorAcordo = null;
        }
        else if (!_acordoTocado)
        {
            ErroValorAcordo = null;
        }
        else if (string.IsNullOrWhiteSpace(_valorAcordoTexto) || ParserMoeda.TentarConverter(_valorAcordoTexto, out _))
        {
            ErroValorAcordo = Mensagens.InformeValorAcordo;
        }
        else
        {
            ErroValorAcordo = "Valor inválido. Use vírgula decimal, por exemplo 2179,02 ou 2.179,02.";
        }

        if (Series.Count == 0)
            MensagemStatus = "Nenhuma série cadastrada neste modo. Inclua uma em Editar preços.";

        bool acomodacaoOk = _modalidade == Modalidade.Escola || _acomodacaoSelecionada is not null;
        bool selecaoCompleta = _serieSelecionada is not null && _bolsaSelecionada is not null && acomodacaoOk;
        if (!selecaoCompleta || !acordoOk)
        {
            RelayCommand.Reavaliar();
            return;
        }

        decimal educacional = _modalidade switch
        {
            Modalidade.Internato => _serieSelecionada!.EducInternato ?? 0m,
            Modalidade.Escola => _serieSelecionada!.EducExternato ?? 0m,
            _ => throw new InvalidOperationException(RotulosModalidade.NaoTratada(_modalidade)),
        };
        decimal acomodacao = _modalidade == Modalidade.Internato ? _acomodacaoSelecionada!.Valor : 0m;
        var entrada = new EntradaSimulacao(_modalidade, educacional, acomodacao, _bolsaSelecionada!.Percentual, acordo);

        ResultadoSimulacao resultado;
        try
        {
            resultado = DescontoCalculator.Calcular(entrada);
        }
        catch (ArgumentOutOfRangeException)
        {
            // Preços inválidos no banco: mostra erro genérico e não calcula (TRD §6).
            DefinirBanner(EstadoBanner.Erro, "✖", "Não foi possível calcular. Verifique os preços em \"Editar preços\".");
            RelayCommand.Reavaliar();
            return;
        }

        _ultimaEntrada = entrada;
        _ultimoResultado = resultado;
        ValorTabelaTexto = FormatadorPtBr.Moeda(resultado.ValorTabela);
        DescontoTexto = FormatadorPtBr.Percentual(resultado.DescontoFracao);

        (EstadoBanner estado, string icone) = resultado.Status switch
        {
            StatusDesconto.Valido => (EstadoBanner.Sucesso, "✔"),
            StatusDesconto.Zero => (EstadoBanner.Neutro, "ℹ"),
            StatusDesconto.Positivo => (EstadoBanner.Erro, "✖"),
            _ => throw new InvalidOperationException($"Status não tratado: {resultado.Status}."),
        };
        DefinirBanner(estado, icone, Mensagens.Para(resultado.Status));
        RelayCommand.Reavaliar();
    }

    private void DefinirBanner(EstadoBanner estado, string icone, string texto)
    {
        BannerIcone = icone;
        BannerTexto = texto;
        BannerEstado = estado;
    }

    private void Limpar()
    {
        _atualizando = true;
        try
        {
            SerieSelecionada = null;
            AcomodacaoSelecionada = null;
            BolsaSelecionada = Bolsas.FirstOrDefault(b => b.Percentual == 0m);
            _acordoTocado = false;
            ValorAcordoTexto = "";
            _acordoTocado = false;
        }
        finally
        {
            _atualizando = false;
        }
        Recalcular();
    }

    private void SalvarNoHistorico()
    {
        if (_ultimaEntrada is null || _ultimoResultado is null
            || _serieSelecionada is null || _bolsaSelecionada is null)
            return;
        if (_modalidade == Modalidade.Internato && _acomodacaoSelecionada is null)
            return;

        var agora = DateTime.Now;
        var snapshot = new Simulacao(
            Id: 0,
            DataHora: agora,
            AnoLetivo: _anoLetivo,
            Modalidade: _modalidade,
            Serie: _serieSelecionada.Nome,
            Bolsa: _bolsaSelecionada.Percentual,
            Acomodacao: _modalidade == Modalidade.Escola ? Simulacao.AcomodacaoAusente : _acomodacaoSelecionada!.Nome,
            ValorEducacional: _ultimaEntrada.Educacional,
            ValorAcomodacao: _modalidade == Modalidade.Escola ? 0m : _ultimaEntrada.ValorAcomodacao,
            ValorTabela: _ultimoResultado.ValorTabela,
            ValorAcordo: _ultimaEntrada.ValorAcordo,
            DescontoFracao: _ultimoResultado.DescontoFracao,
            Status: _ultimoResultado.Status);

        try
        {
            _historico.Adicionar(snapshot);
            MensagemStatus = $"Simulação salva no histórico ({FormatadorPtBr.DataHora(agora)}).";
        }
        catch (Exception)
        {
            // Falha ao gravar não bloqueia o cálculo (TRD §6).
            MensagemStatus = "Não foi possível salvar no histórico. O cálculo continua disponível.";
        }
    }

    private void EditarPrecos()
    {
        if (_navegacao.AbrirEdicaoPrecos(_modalidade))
            RecarregarPrecos();
    }
}
