using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using CalculadoraDesconto.App.Infra;
using CalculadoraDesconto.Core.Calculo;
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
            if (!Set(ref _texto, ParserMoeda.AjustarSeparador(value))) return;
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
    private readonly string _nomeOriginal;
    private string _nomeTexto;

    public LinhaSerieEdicao(Serie s, Modalidade modalidade)
    {
        Serie = s;
        _nomeOriginal = s.Nome;
        _nomeTexto = s.Nome;
        EhInternato = modalidade == Modalidade.Internato;
        EducInternato = new CampoPreco(s.EducInternato, obrigatorio: EhInternato, maiorQueZero: false);
        PensInternato = new CampoPreco(s.PensInternato, obrigatorio: EhInternato, maiorQueZero: false);
        Mensalidade = new CampoPreco(s.EducExternato, obrigatorio: !EhInternato, maiorQueZero: !EhInternato);

        foreach (var campo in new[] { EducInternato, PensInternato, Mensalidade })
            campo.PropertyChanged += (_, _) => { Notificar(nameof(Erro)); Notificar(nameof(TemErro)); Notificar(nameof(Alterado)); };
    }

    public Serie Serie { get; }
    public bool EhInternato { get; }
    public bool EhEscola => !EhInternato;
    public CampoPreco EducInternato { get; }
    public CampoPreco PensInternato { get; }
    public CampoPreco Mensalidade { get; }

    public string NomeTexto
    {
        get => _nomeTexto;
        set
        {
            if (!Set(ref _nomeTexto, value ?? "")) return;
            Notificar(nameof(Erro));
            Notificar(nameof(TemErro));
            Notificar(nameof(Alterado));
            Notificar(nameof(NomeEducInternato));
            Notificar(nameof(NomePensInternato));
            Notificar(nameof(NomeMensalidade));
        }
    }

    public string NomeEducInternato => $"Educ. internato {NomeTexto}";
    public string NomePensInternato => $"Pens. internato {NomeTexto}";
    public string NomeMensalidade => $"Mensalidade {NomeTexto}";

    public bool NomeAlterado => !string.Equals(NomeTexto.Trim(), _nomeOriginal, StringComparison.Ordinal);

    public bool Alterado => NomeAlterado
        || (EhInternato && (EducInternato.Alterado || PensInternato.Alterado))
        || (EhEscola && Mensalidade.Alterado);

    public string? Erro
    {
        get
        {
            if (string.IsNullOrWhiteSpace(NomeTexto)) return "Informe o nome";
            if (EhInternato) return EducInternato.Valido && PensInternato.Valido ? null : "Valor inválido";
            return Mensalidade.Valido ? null : "Valor inválido";
        }
    }

    public bool TemErro => Erro is not null;

    public AlteracaoSerie ParaInternato() =>
        new(Serie.Id, NomeTexto.Trim(), EducInternato.Valor ?? 0m, PensInternato.Valor ?? 0m);

    public AlteracaoSerieEscola ParaEscola() =>
        new(Serie.Id, NomeTexto.Trim(), Mensalidade.Valor ?? 0m);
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

/// <summary>Tela "Editar preços". Internato edita Educ., Pens. e acomodações. Escola edita a mensalidade. Os dois modos incluem, renomeiam e excluem séries.</summary>
public sealed class EdicaoPrecosViewModel : ObservableObject
{
    private readonly IPrecosRepository _precos;
    private readonly IParametroRepository _parametros;
    private readonly IDialogoService _dialogo;
    private string _mensagem = "";
    private string _novoAnoTexto = "";
    private string _novoNome = "";
    private string _novoPrecoPrincipalTexto = "";
    private string _novoPensTexto = "";
    private int _anoLetivo;
    private int _anoSelecionado;
    private Modalidade _modalidade;
    private bool _trocandoAno;
    private bool _trocandoModo;

    public EdicaoPrecosViewModel(
        IPrecosRepository precos,
        IParametroRepository parametros,
        IDialogoService dialogo,
        Modalidade modalidadeInicial = Modalidade.Internato)
    {
        _precos = precos;
        _parametros = parametros;
        _dialogo = dialogo;
        _modalidade = modalidadeInicial;

        _anoLetivo = int.TryParse(parametros.Obter(Parametros.AnoLetivoAtivo), NumberStyles.None, CultureInfo.InvariantCulture, out int ano)
            ? ano
            : DateTime.Now.Year;
        foreach (int existente in precos.ListarAnos()) Anos.Add(existente);
        if (!Anos.Contains(_anoLetivo)) Anos.Insert(0, _anoLetivo);
        _anoSelecionado = _anoLetivo;
        CarregarGrade();

        SalvarCommand = new RelayCommand(Salvar, PodeSalvar);
        CriarAnoCommand = new RelayCommand(CriarAno);
        IncluirCommand = new RelayCommand(Incluir);
        ExcluirSerieCommand = new RelayCommand(ExcluirSerie);
    }

    public int AnoLetivo => _anoLetivo;
    public string TituloAno => $"Preços do ano letivo {_anoLetivo}";

    public IReadOnlyList<Modalidade> Modalidades { get; } = new[] { Modalidade.Internato, Modalidade.Escola };

    public ObservableCollection<int> Anos { get; } = new();
    public ObservableCollection<LinhaSerieEdicao> Series { get; } = new();
    public ObservableCollection<LinhaAcomodacaoEdicao> Acomodacoes { get; } = new();

    public Modalidade ModalidadeSelecionada
    {
        get => _modalidade;
        set => TrocarModalidade(value);
    }

    public bool EhInternato => _modalidade == Modalidade.Internato;
    public bool EhEscola => _modalidade == Modalidade.Escola;
    public string RotuloPrecoPrincipal => EhInternato ? "Educ. Internato" : "Mensalidade";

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

    public string NovoNome
    {
        get => _novoNome;
        set => Set(ref _novoNome, value ?? "");
    }

    public string NovoPrecoPrincipalTexto
    {
        get => _novoPrecoPrincipalTexto;
        set => Set(ref _novoPrecoPrincipalTexto, ParserMoeda.AjustarSeparador(value));
    }

    public string NovoPensTexto
    {
        get => _novoPensTexto;
        set => Set(ref _novoPensTexto, ParserMoeda.AjustarSeparador(value));
    }

    public ICommand SalvarCommand { get; }
    public ICommand CriarAnoCommand { get; }
    public ICommand IncluirCommand { get; }
    public ICommand ExcluirSerieCommand { get; }

    /// <summary>O ano ativo no banco mudou nesta tela (troca ou criação).</summary>
    public bool AnoAtivoMudou { get; private set; }

    /// <summary>True depois de gravar com sucesso.</summary>
    public bool Salvou { get; private set; }

    /// <summary>Disparado quando a janela deve fechar (após salvar).</summary>
    public event EventHandler? SolicitouFechar;

    public string Mensagem { get => _mensagem; private set => Set(ref _mensagem, value); }

    private bool NomesUnicos
    {
        get
        {
            var nomes = Series.Select(s => s.NomeTexto.Trim()).Where(n => n.Length > 0).ToList();
            return nomes.Distinct(StringComparer.Ordinal).Count() == nomes.Count;
        }
    }

    private bool TudoValido => Series.All(s => s.Erro is null) && NomesUnicos
        && (!EhInternato || Acomodacoes.All(a => a.Valor.Valido));

    private bool TemAlteracao =>
        Series.Any(s => s.Alterado) || (EhInternato && Acomodacoes.Any(a => a.Valor.Alterado));

    private bool PodeSalvar() => TudoValido && TemAlteracao;

    /// <summary>Chamado ao fechar a janela: pede confirmação se há edição não salva.</summary>
    public bool PodeFechar() => !TemAlteracao || _dialogo.Confirmar(
        "Editar preços", "Há alterações não salvas. Descartá-las e fechar?");

    private void Atualizar()
    {
        Mensagem = !Series.All(s => s.Erro is null) || (EhInternato && Acomodacoes.Any(a => !a.Valor.Valido))
            ? "Corrija os campos marcados para poder salvar."
            : !NomesUnicos
                ? "Há nomes de série repetidos."
                : TemAlteracao ? "Há alterações não salvas." : "";
        RelayCommand.Reavaliar();
    }

    private void Salvar()
    {
        if (!PodeSalvar()) return;
        try
        {
            if (EhInternato)
            {
                _precos.SalvarAlteracoes(
                    Series.Where(s => s.Alterado).Select(s => s.ParaInternato()).ToList(),
                    Acomodacoes.Where(a => a.Valor.Alterado).Select(a => a.ParaAlteracao()).ToList());
            }
            else
            {
                _precos.SalvarAlteracoes(
                    Array.Empty<AlteracaoSerie>(),
                    Array.Empty<AlteracaoAcomodacao>(),
                    Series.Where(s => s.Alterado).Select(s => s.ParaEscola()).ToList());
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            _dialogo.Erro("Editar preços", "Não foi possível salvar os preços. Nenhuma alteração foi gravada.\n\n" + ex.Message);
            return;
        }

        Salvou = true;
        CarregarGrade(); // zera o "alterado": fechar depois de salvar não pergunta nada
        SolicitouFechar?.Invoke(this, EventArgs.Empty);
    }

    private void Incluir()
    {
        if (TemAlteracao && !_dialogo.Confirmar(
                "Incluir série",
                "Há alterações não salvas. Descartá-las e incluir a série nova?"))
            return;

        string nome = NovoNome.Trim();
        if (ValidadorPrecos.ValidarNome(nome) is string erroNome)
        {
            _dialogo.Erro("Incluir série", erroNome);
            return;
        }
        if (!ParserMoeda.TentarConverter(NovoPrecoPrincipalTexto, out decimal principal))
        {
            _dialogo.Erro("Incluir série", EhInternato
                ? "Informe o Educ. internato, por exemplo 480,00."
                : "Informe a mensalidade, por exemplo 450,00.");
            return;
        }

        try
        {
            if (EhInternato)
            {
                if (!ParserMoeda.TentarConverter(NovoPensTexto, out decimal pens))
                {
                    _dialogo.Erro("Incluir série", "Informe o Pens. internato, por exemplo 1.726,00.");
                    return;
                }
                var proposta = new AlteracaoSerie(0, nome, principal, pens);
                if (ValidadorPrecos.Validar(proposta, nome) is string erro)
                {
                    _dialogo.Erro("Incluir série", erro);
                    return;
                }
                _precos.IncluirInternato(_anoLetivo, nome, principal, pens);
            }
            else
            {
                var proposta = new AlteracaoSerieEscola(0, nome, principal);
                if (ValidadorPrecos.Validar(proposta, nome) is string erro)
                {
                    _dialogo.Erro("Incluir série", erro);
                    return;
                }
                _precos.IncluirEscola(_anoLetivo, nome, principal);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            _dialogo.Erro("Incluir série", ex.Message);
            return;
        }

        NovoNome = "";
        NovoPrecoPrincipalTexto = "";
        NovoPensTexto = "";
        Salvou = true;
        CarregarGrade();
    }

    private void ExcluirSerie(object? parametro)
    {
        if (parametro is not LinhaSerieEdicao linha) return;
        bool outras = Series.Any(s => !ReferenceEquals(s, linha) && s.Alterado)
            || (EhInternato && Acomodacoes.Any(a => a.Valor.Alterado));
        string extra = outras ? " As outras alterações não salvas serão descartadas." : "";
        string modo = RotulosModalidade.De(_modalidade);
        if (!_dialogo.Confirmar(
                "Excluir série",
                $"Excluir a série {linha.NomeTexto.Trim()} do modo {modo}? Se ela também existir no outro modo, só sai deste.{extra}"))
            return;

        try
        {
            _precos.ExcluirSerie(linha.Serie.Id, _modalidade);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            _dialogo.Erro("Excluir série", ex.Message);
            return;
        }

        Salvou = true;
        CarregarGrade();
    }

    private void TrocarModalidade(Modalidade modalidade)
    {
        if (_trocandoModo || modalidade == _modalidade) return;
        if (TemAlteracao && !_dialogo.Confirmar(
                "Trocar modo",
                "Há alterações não salvas. Descartá-las e carregar o outro modo?"))
        {
            Modalidade atual = _modalidade;
            _modalidade = modalidade;
            Set(ref _modalidade, atual);
            return;
        }

        _trocandoModo = true;
        try
        {
            Set(ref _modalidade, modalidade);
            NovoNome = "";
            NovoPrecoPrincipalTexto = "";
            NovoPensTexto = "";
            CarregarGrade();
            Notificar(nameof(EhInternato));
            Notificar(nameof(EhEscola));
            Notificar(nameof(RotuloPrecoPrincipal));
        }
        finally
        {
            _trocandoModo = false;
        }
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

        foreach (var s in _precos.ObterSeries(_anoLetivo).Where(x => x.PertenceA(_modalidade)))
        {
            var linha = new LinhaSerieEdicao(s, _modalidade);
            linha.PropertyChanged += (_, _) => Atualizar();
            Series.Add(linha);
        }

        if (EhInternato)
        {
            foreach (var a in _precos.ObterAcomodacoes(_anoLetivo))
            {
                var linha = new LinhaAcomodacaoEdicao(a);
                linha.Valor.PropertyChanged += (_, _) => Atualizar();
                Acomodacoes.Add(linha);
            }
        }

        Notificar(nameof(AnoLetivo));
        Notificar(nameof(TituloAno));
        Atualizar();
    }
}
