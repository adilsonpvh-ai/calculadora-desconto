using System.IO;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Input;
using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.Core.Calculo;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;

namespace CalculadoraDesconto.App.ViewModels;

public sealed class LinhaHistorico
{
    public LinhaHistorico(Simulacao s)
    {
        Simulacao = s;
        DataHoraTexto = FormatadorPtBr.DataHora(s.DataHora);
        BolsaTexto = FormatadorPtBr.PercentualInteiro(s.Bolsa);
        TabelaTexto = FormatadorPtBr.Moeda(s.ValorTabela);
        AcordoTexto = FormatadorPtBr.Moeda(s.ValorAcordo);
        DescontoTexto = FormatadorPtBr.Percentual(s.DescontoFracao);
        string icone = s.Status switch
        {
            StatusDesconto.Valido => "✔",
            StatusDesconto.Zero => "ℹ",
            StatusDesconto.Positivo => "✖",
            _ => throw new InvalidOperationException($"Status não tratado: {s.Status}."),
        };
        StatusTexto = $"{icone} {ExportadorCsv.RotuloStatus(s.Status)}";
        ModalidadeTexto = RotulosModalidade.De(s.Modalidade);
    }

    public Simulacao Simulacao { get; }
    public long Id => Simulacao.Id;
    public string DataHoraTexto { get; }
    public string ModalidadeTexto { get; }
    public string Serie => Simulacao.Serie;
    public string BolsaTexto { get; }
    public string Acomodacao => Simulacao.Acomodacao;
    public string TabelaTexto { get; }
    public string AcordoTexto { get; }
    public string DescontoTexto { get; }
    public string StatusTexto { get; }
}

public sealed class HistoricoViewModel : ObservableObject
{
    public const int TamanhoPagina = 200;

    private readonly ISimulacaoRepository _repositorio;
    private readonly IDialogoService _dialogo;
    private int _pagina;
    private int _total;
    private DateTime? _dataDe;
    private DateTime? _dataAte;
    private string _serieFiltro = "";
    private string _acomodacaoFiltro = "";
    private bool _ajustandoFiltro;
    private IReadOnlyList<LinhaHistorico> _selecionadas = Array.Empty<LinhaHistorico>();

    public HistoricoViewModel(ISimulacaoRepository repositorio, IDialogoService dialogo)
    {
        _repositorio = repositorio;
        _dialogo = dialogo;

        AnteriorCommand = new RelayCommand(() => IrParaPagina(_pagina - 1), () => _pagina > 0);
        ProximaCommand = new RelayCommand(() => IrParaPagina(_pagina + 1), () => _pagina + 1 < TotalPaginas);
        ExcluirCommand = new RelayCommand(Excluir, () => _selecionadas.Count > 0);
        ExportarCommand = new RelayCommand(Exportar, () => _total > 0);
        OpcoesSerie.Add("");
        OpcoesAcomodacao.Add("");
        foreach (string serie in _repositorio.ListarSeriesDistintas()) OpcoesSerie.Add(serie);
        foreach (string acomodacao in _repositorio.ListarAcomodacoesDistintas()) OpcoesAcomodacao.Add(acomodacao);
        Carregar();
    }

    public ObservableCollection<LinhaHistorico> Itens { get; } = new();
    public ObservableCollection<string> OpcoesSerie { get; } = new();
    public ObservableCollection<string> OpcoesAcomodacao { get; } = new();

    public DateTime? DataDe
    {
        get => _dataDe;
        set { if (Set(ref _dataDe, value)) Reiniciar(); }
    }

    public DateTime? DataAte
    {
        get => _dataAte;
        set { if (Set(ref _dataAte, value)) Reiniciar(); }
    }

    public string SerieFiltro
    {
        get => _serieFiltro;
        set { if (Set(ref _serieFiltro, value ?? "")) Reiniciar(); }
    }

    public string AcomodacaoFiltro
    {
        get => _acomodacaoFiltro;
        set { if (Set(ref _acomodacaoFiltro, value ?? "")) Reiniciar(); }
    }

    public string TextoVazio => FiltroAtual.TemRestricao
        ? "Nenhuma simulação com esse filtro"
        : "Nenhuma simulação salva";

    private FiltroSimulacao FiltroAtual => new(_dataDe, _dataAte, SerieOuNulo(_serieFiltro), SerieOuNulo(_acomodacaoFiltro));

    private static string? SerieOuNulo(string valor) => string.IsNullOrWhiteSpace(valor) ? null : valor;

    public ICommand AnteriorCommand { get; }
    public ICommand ProximaCommand { get; }
    public ICommand ExcluirCommand { get; }
    public ICommand ExportarCommand { get; }

    public bool Vazio => Itens.Count == 0;

    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(_total / (double)TamanhoPagina));

    public string ResumoPagina =>
        _total == 0 ? TextoVazio : $"Página {_pagina + 1} de {TotalPaginas} · {_total} simulações";

    public void DefinirSelecionadas(IEnumerable<LinhaHistorico> linhas)
    {
        _selecionadas = linhas.ToList();
        RelayCommand.Reavaliar();
    }

    public void Carregar()
    {
        _total = _repositorio.Contar(FiltroAtual);
        if (_pagina >= TotalPaginas) _pagina = TotalPaginas - 1;
        if (_pagina < 0) _pagina = 0;

        Itens.Clear();
        foreach (var s in _repositorio.Listar(TamanhoPagina, _pagina * TamanhoPagina, FiltroAtual))
            Itens.Add(new LinhaHistorico(s));

        _selecionadas = Array.Empty<LinhaHistorico>();
        Notificar(nameof(Vazio));
        Notificar(nameof(TextoVazio));
        Notificar(nameof(TotalPaginas));
        Notificar(nameof(ResumoPagina));
        RelayCommand.Reavaliar();
    }

    private void Reiniciar()
    {
        if (_ajustandoFiltro) return;
        if (_dataDe is DateTime de && _dataAte is DateTime ate && de.Date > ate.Date)
        {
            _ajustandoFiltro = true;
            Set(ref _dataAte, de);
            _ajustandoFiltro = false;
        }
        _pagina = 0;
        Carregar();
    }

    private void IrParaPagina(int pagina)
    {
        _pagina = pagina;
        Carregar();
    }

    private void Excluir()
    {
        int n = _selecionadas.Count;
        if (n == 0) return;
        string texto = n == 1 ? "Excluir a simulação selecionada?" : $"Excluir as {n} simulações selecionadas?";
        if (!_dialogo.Confirmar("Excluir simulações", texto + " Esta ação não pode ser desfeita.")) return;

        try
        {
            _repositorio.Excluir(_selecionadas.Select(l => l.Id));
        }
        catch (Exception)
        {
            _dialogo.Erro("Excluir simulações", "Não foi possível excluir as simulações selecionadas.");
        }
        Carregar();
    }

    private void Exportar()
    {
        string? caminho = _dialogo.EscolherArquivoParaSalvar(
            $"simulacoes-{DateTime.Now:yyyyMMdd-HHmm}.csv", "Arquivo CSV (*.csv)|*.csv");
        if (caminho is null) return;

        try
        {
            var filtro = FiltroAtual;
            var todas = new List<Simulacao>();
            for (int deslocamento = 0; deslocamento < _total; deslocamento += TamanhoPagina)
                todas.AddRange(_repositorio.Listar(TamanhoPagina, deslocamento, filtro));

            // UTF-8 com BOM para o Excel abrir acentos corretamente (FLOW §5).
            File.WriteAllText(caminho, ExportadorCsv.Gerar(todas), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            _dialogo.Informar("Exportar CSV", $"{todas.Count} simulações exportadas.");
        }
        catch (Exception)
        {
            _dialogo.Erro("Exportar CSV", "Não foi possível gravar o arquivo no local escolhido.");
        }
    }
}
