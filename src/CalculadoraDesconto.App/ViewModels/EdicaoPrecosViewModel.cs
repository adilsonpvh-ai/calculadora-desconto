using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.Core.Contratos;
using CalculadoraDesconto.Core.Formatacao;
using CalculadoraDesconto.Core.Modelos;

namespace CalculadoraDesconto.App.ViewModels;

/// <summary>Campo de preço editável como texto pt-BR.</summary>
public sealed class CampoPreco : ObservableObject
{
    private readonly decimal? _originalValor;
    private string _texto;
    private readonly bool _obrigatorio;
    private readonly bool _maiorQueZero;

    public CampoPreco(decimal? valor, bool obrigatorio, bool maiorQueZero)
    {
        _texto = valor.HasValue ? FormatadorPtBr.Decimal2(valor.Value) : "";
        _originalValor = valor;
        _obrigatorio = obrigatorio;
        _maiorQueZero = maiorQueZero;
    }

    public string Texto
    {
        get => _texto;
        set
        {
            if (!Set(ref _texto, value ?? "")) return;
            Notificar(nameof(Erro));
            Notificar(nameof(Valido));
            Notificar(nameof(Alterado));
        }
    }

    /// <summary>Diferente do valor carregado (comparação numérica: "480" e "480,00" são iguais).</summary>
    public bool Alterado => Preenchido ? Valor != _originalValor : _originalValor.HasValue;

    public bool Preenchido => !string.IsNullOrWhiteSpace(_texto);

    /// <summary>Valor numérico, ou null se vazio/inválido.</summary>
    public decimal? Valor =>
        ParserMoeda.TentarConverter(_texto, out decimal v) ? v : null;

    public string? Erro
    {
        get
        {
            if (!Preenchido) return _obrigatorio ? "Obrigatório" : null;
            if (Valor is not decimal v) return "Valor inválido";
            if (_maiorQueZero && v <= 0m) return "Deve ser maior que zero";
            return null;
        }
    }

    public bool Valido => Erro is null;
}

public sealed class LinhaSerieEdicao : ObservableObject
{
    public LinhaSerieEdicao(Serie s)
    {
        Serie = s;
        EducInternato = new CampoPreco(s.EducInternato, obrigatorio: true, maiorQueZero: false);
        PensInternato = new CampoPreco(s.PensInternato, obrigatorio: true, maiorQueZero: false);

        foreach (var campo in new[] { EducInternato, PensInternato })
            campo.PropertyChanged += (_, _) => { Notificar(nameof(Erro)); Notificar(nameof(TemErro)); };
    }

    public Serie Serie { get; }
    public string Nome => Serie.Nome;
    public CampoPreco EducInternato { get; }
    public CampoPreco PensInternato { get; }

    public string NomeEducInternato => $"Educ. internato {Nome}";
    public string NomePensInternato => $"Pens. internato {Nome}";

    public bool Alterado => EducInternato.Alterado || PensInternato.Alterado;

    /// <summary>Mensagem de erro da linha, ou null.</summary>
    public string? Erro => EducInternato.Valido && PensInternato.Valido ? null : "Valor inválido";

    public bool TemErro => Erro is not null;

    public AlteracaoSerie ParaAlteracao() =>
        new(Serie.Id, EducInternato.Valor ?? 0m, PensInternato.Valor ?? 0m);
}

public sealed class LinhaAcomodacaoEdicao
{
    public LinhaAcomodacaoEdicao(Acomodacao a)
    {
        Acomodacao = a;
        Valor = new CampoPreco(a.Valor, obrigatorio: true, maiorQueZero: true);
    }

    public Acomodacao Acomodacao { get; }
    public string Nome => Acomodacao.Nome;
    public CampoPreco Valor { get; }
    public string NomeCampo => $"Valor da acomodação {Nome}";

    public AlteracaoAcomodacao ParaAlteracao() => new(Acomodacao.Id, Valor.Valor ?? 0m);
}

/// <summary>Tela "Editar preços" (FLOW §3, RULES §1.5). Só edita valores do Internato e das acomodações; nenhuma fórmula é editável.</summary>
public sealed class EdicaoPrecosViewModel : ObservableObject
{
    private readonly IPrecosRepository _precos;
    private readonly IParametroRepository _parametros;
    private readonly IDialogoService _dialogo;
    private string _mensagem = "";
    private string _novoAnoTexto = "";
    private int _anoLetivo;
    private int _anoSelecionado;
    private bool _trocandoAno;

    public EdicaoPrecosViewModel(IPrecosRepository precos, IParametroRepository parametros, IDialogoService dialogo)
    {
        _precos = precos;
        _parametros = parametros;
        _dialogo = dialogo;

        _anoLetivo = int.TryParse(parametros.Obter(Parametros.AnoLetivoAtivo), NumberStyles.None, CultureInfo.InvariantCulture, out int ano)
            ? ano
            : DateTime.Now.Year;
        foreach (int existente in precos.ListarAnos()) Anos.Add(existente);
        if (!Anos.Contains(_anoLetivo)) Anos.Insert(0, _anoLetivo);
        _anoSelecionado = _anoLetivo;
        CarregarGrade();

        SalvarCommand = new RelayCommand(Salvar, PodeSalvar);
        CriarAnoCommand = new RelayCommand(CriarAno);
    }

    public int AnoLetivo => _anoLetivo;
    public string TituloAno => $"Preços do ano letivo {_anoLetivo}";

    public ObservableCollection<int> Anos { get; } = new();
    public ObservableCollection<LinhaSerieEdicao> Series { get; } = new();
    public ObservableCollection<LinhaAcomodacaoEdicao> Acomodacoes { get; } = new();

    public int AnoSelecionado
    {
        get => _anoSelecionado;
        set => TrocarAno(value);
    }

    public string NovoAnoTexto
    {
        get => _novoAnoTexto;
        set => Set(ref _novoAnoTexto, value ?? "");
    }

    public ICommand SalvarCommand { get; }
    public ICommand CriarAnoCommand { get; }

    /// <summary>O ano ativo no banco mudou nesta tela (troca ou criação).</summary>
    public bool AnoAtivoMudou { get; private set; }

    /// <summary>True depois de gravar com sucesso.</summary>
    public bool Salvou { get; private set; }

    /// <summary>Disparado quando a janela deve fechar (após salvar).</summary>
    public event EventHandler? SolicitouFechar;

    public string Mensagem { get => _mensagem; private set => Set(ref _mensagem, value); }

    private bool TudoValido =>
        Series.All(s => s.Erro is null) && Acomodacoes.All(a => a.Valor.Valido);

    private bool TemAlteracao =>
        Series.Any(s => s.Alterado) || Acomodacoes.Any(a => a.Valor.Alterado);

    private bool PodeSalvar() => TudoValido && TemAlteracao;

    private void Atualizar()
    {
        Mensagem = TudoValido
            ? (TemAlteracao ? "Há alterações não salvas." : "")
            : "Corrija os campos marcados para poder salvar.";
        RelayCommand.Reavaliar();
    }

    private void Salvar()
    {
        if (!PodeSalvar()) return;
        try
        {
            _precos.SalvarAlteracoes(
                Series.Where(s => s.Alterado).Select(s => s.ParaAlteracao()).ToList(),
                Acomodacoes.Where(a => a.Valor.Alterado).Select(a => a.ParaAlteracao()).ToList());
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            // Transação revertida; valores na tela são mantidos para o usuário corrigir (FLOW §3).
            _dialogo.Erro("Editar preços", "Não foi possível salvar os preços. Nenhuma alteração foi gravada.\n\n" + ex.Message);
            return;
        }

        Salvou = true;
        SolicitouFechar?.Invoke(this, EventArgs.Empty);
    }

    private void TrocarAno(int ano)
    {
        if (_trocandoAno || ano == _anoSelecionado) return;
        if (!Anos.Contains(ano)) return;
        if (TemAlteracao && !_dialogo.Confirmar(
                "Trocar ano letivo",
                "Há alterações não salvas. Descartá-las e carregar o outro ano?"))
        {
            int atual = _anoSelecionado;
            _anoSelecionado = ano;
            Set(ref _anoSelecionado, atual);
            return;
        }

        _trocandoAno = true;
        try
        {
            Set(ref _anoSelecionado, ano);
            DefinirAnoAtivo(ano);
            CarregarGrade();
        }
        finally
        {
            _trocandoAno = false;
        }
    }

    private void CriarAno()
    {
        if (!int.TryParse(NovoAnoTexto.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int ano))
        {
            _dialogo.Erro("Novo ano letivo", "Informe o ano com 4 dígitos, por exemplo 2027.");
            return;
        }

        if (TemAlteracao && !_dialogo.Confirmar(
                "Novo ano letivo",
                "As alterações ainda não salvas não entram na cópia. Criar o ano com os preços já gravados?"))
            return;

        int origem = _anoLetivo;
        try
        {
            _precos.CriarAnoCopiando(origem, ano);
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException or InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            _dialogo.Erro("Novo ano letivo", ex.Message);
            return;
        }

        if (!Anos.Contains(ano))
        {
            int indice = 0;
            while (indice < Anos.Count && Anos[indice] > ano) indice++;
            Anos.Insert(indice, ano);
        }

        NovoAnoTexto = "";
        _trocandoAno = true;
        try
        {
            Set(ref _anoSelecionado, ano);
            DefinirAnoAtivo(ano);
            CarregarGrade();
        }
        finally
        {
            _trocandoAno = false;
        }

        _dialogo.Informar("Novo ano letivo", $"Ano {ano} criado com uma cópia dos preços de {origem}.");
    }

    private void DefinirAnoAtivo(int ano)
    {
        _parametros.Definir(Parametros.AnoLetivoAtivo, ano.ToString(CultureInfo.InvariantCulture));
        AnoAtivoMudou = true;
    }

    private void CarregarGrade()
    {
        _anoLetivo = _anoSelecionado;
        Series.Clear();
        Acomodacoes.Clear();

        foreach (var s in _precos.ObterSeries(_anoLetivo).Where(x => x.UsadaNaCalculadora))
        {
            var linha = new LinhaSerieEdicao(s);
            foreach (var campo in new[] { linha.EducInternato, linha.PensInternato })
                campo.PropertyChanged += (_, _) => Atualizar();
            Series.Add(linha);
        }

        foreach (var a in _precos.ObterAcomodacoes(_anoLetivo))
        {
            var linha = new LinhaAcomodacaoEdicao(a);
            linha.Valor.PropertyChanged += (_, _) => Atualizar();
            Acomodacoes.Add(linha);
        }

        Notificar(nameof(AnoLetivo));
        Notificar(nameof(TituloAno));
        Atualizar();
    }
}
