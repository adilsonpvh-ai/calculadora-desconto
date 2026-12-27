# ARCHITECTURE — Arquitetura do sistema

> Nomes dos projetos no código: `Core` (= Domínio), `Data` (= Dados), `App`, `Tests` (= Testes). Todas as escolhas abaixo são **Decisão proposta**; os fatos de negócio vêm da planilha. Ver [TRD](trd.md) para fórmulas e [DATABASE](banco-de-dados.md) para o esquema.

## 1. Visão geral

Aplicativo desktop de processo único, offline, em três camadas com dependências apontando para dentro (UI → Domínio ← Dados).

```mermaid
flowchart TB
    subgraph UI["Camada UI - WPF / MVVM"]
        V["Views XAML: MainWindow, EdicaoPrecosWindow, HistoricoWindow"]
        VM["ViewModels: MainViewModel, EdicaoPrecosViewModel, HistoricoViewModel"]
        V <--> VM
    end
    subgraph DOM["Camada Dominio - sem dependencias externas"]
        CALC["DescontoCalculator"]
        ENT["Entidades: Serie, Acomodacao, Bolsa, Modalidade, EntradaSimulacao, ResultadoSimulacao"]
        IFACE["Interfaces: IPrecosRepository, ISimulacaoRepository, IParametroRepository"]
        CALC --> ENT
    end
    subgraph DAD["Camada Dados - SQLite"]
        REPO["Repositorios SQLite"]
        MIG["Migracoes e Seed"]
        DB[("dados.db em LOCALAPPDATA")]
        REPO --> DB
        MIG --> DB
    end
    VM --> CALC
    VM --> IFACE
    REPO -. implementa .-> IFACE
```

## 2. Camadas e responsabilidades

| Camada | Projeto | Responsabilidade | Não pode |
|---|---|---|---|
| UI | `CalculadoraDesconto.App` (`net8.0-windows`, WPF) | Telas, bindings, temas, formatação pt-BR, comandos | Conter fórmulas ou SQL |
| Domínio | `CalculadoraDesconto.Core` (`net8.0`) | Regras RN-01…RN-16, `DescontoCalculator`, entidades, interfaces, parser/formatador pt-BR e gerador de CSV (puros) | Referenciar UI, SQLite ou `System.IO` |
| Dados | `CalculadoraDesconto.Data` (`net8.0`) | Repositórios, migrações, seed, backup | Conter regras de desconto |
| Testes | `CalculadoraDesconto.Tests` (xUnit) | Paridade com a planilha, repositórios em memória, ViewModels (`net8.0-windows`, referencia o App) | — |

## 3. Estrutura de pastas

```text
calculadora-desconto/
├── CalculadoraDesconto.sln
├── Directory.Build.props
├── docs/                      # documentação; mapa em docs/INDEX.md
├── tools/verifica_casos.py    # confere TC-01…TC-10 com decimal exato
├── .github/workflows/         # build.yml (compila, testa, publica) e release.yml (tag vX.Y.Z)
├── installer/                 # CalculadoraDesconto.iss (Inno Setup)
├── src/
│   ├── CalculadoraDesconto.Core/
│   │   ├── Calculo/           # DescontoCalculator, EntradaSimulacao, ResultadoSimulacao, StatusDesconto, Modalidade, Mensagens
│   │   ├── Modelos/           # Serie, Acomodacao, Bolsa, Simulacao, Alteracoes (+ ValidadorPrecos), Parametros
│   │   ├── Contratos/         # IPrecosRepository, IParametroRepository, ISimulacaoRepository
│   │   └── Formatacao/        # ParserMoeda, FormatadorPtBr, Conversao, ExportadorCsv
│   ├── CalculadoraDesconto.Data/
│   │   ├── Migracoes/         # 001_inicial.sql, 002_modalidade.sql (recursos embutidos)
│   │   ├── Seed/              # seed_planilha.sql (recurso embutido)
│   │   ├── Repositorios/      # PrecosRepository, ParametroRepository, SimulacaoRepository
│   │   └── BancoLocal.cs      # caminho, conexão, migração, seed, integridade, backup/restauração
│   └── CalculadoraDesconto.App/   # net8.0-windows, WPF
│       ├── Views/ ViewModels/ Conversores/ Infra/
│       ├── Temas/             # Claro.xaml, Escuro.xaml, Estilos.xaml
│       └── App.xaml(.cs)      # composição manual de dependências, cultura pt-BR
└── tests/CalculadoraDesconto.Tests/
```

## 4. Fluxo de uma simulação

1. A `MainViewModel` carrega as séries do modo atual, acomodações e bolsas via `IPrecosRepository` (cache em memória).
2. Cada mudança de campo resolve Série (e, no Internato, Acomodação) para valores, monta uma `EntradaSimulacao` com a `Modalidade` e chama `DescontoCalculator.Calcular(entrada)`.
3. O resultado (`ValorTabela`, `DescontoFracao`, `StatusDesconto`) alimenta o cartão de resultado e o banner.
4. Se o usuário clicar em "Salvar no histórico", o `ISimulacaoRepository` grava um snapshot.

## 5. Decisões de arquitetura

| Decisão | Motivo | Alternativa |
|---|---|---|
| MVVM sem framework pesado (comandos próprios ou `CommunityToolkit.Mvvm`) | App pequeno, testável | Code-behind (mais rápido, menos testável) |
| Composição manual de dependências em `App.xaml.cs` | Poucas classes, sem container | `Microsoft.Extensions.DependencyInjection` |
| Domínio sem I/O | Testes de paridade rápidos e determinísticos | — |
| Repositório lê a tabela inteira e cacheia | Tabelas têm poucas dezenas de linhas | Consulta por cálculo |
| Preços entram no calculador via `EntradaSimulacao` | Cálculo não conhece o banco | Calculador buscar preços sozinho |
| Sem log (nem em rede, nem em arquivo) | RNF-01 | — |

## 6. Empacotamento

| Item | Proposta |
|---|---|
| Comando | `dotnet publish src/CalculadoraDesconto.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` |
| Saída | `dist\CalculadoraDesconto.exe` (com `-o dist`) |
| Nome | `CalculadoraDesconto.exe`, definido por `<AssemblyName>` |
| Dados | Não vão dentro do `.exe`; criados em `%LOCALAPPDATA%\CalculadoraDesconto\` |
| Atualização | Substituir o `.exe`; migrações do banco rodam sozinhas |
| Instalador | Inno Setup (`installer/`); assinatura de código pendente (T-038) |

## Onde roda

| Componente | Onde roda | Ambientes | Dados e estado | Como chega lá | Logs, métricas e alertas |
|---|---|---|---|---|---|
| App WPF | Máquina do usuário (Windows 10/11 x64, `C:\calculadora`) | Só a instalação do usuário | `%LOCALAPPDATA%\CalculadoraDesconto\dados.db` e `backup\` | Tag `vX.Y.Z` → `release.yml` → GitHub Releases → instalador | `erros.log` local, só para erros inesperados; sem métricas nem alertas |

## 7. Qualidades arquiteturais

| Atributo | Como é atendido |
|---|---|
| Testabilidade | Domínio puro; UI fina |
| Manutenção | Preços no banco, regras em um único lugar (`DescontoCalculator`) |
| Segurança | Sem rede, SQL parametrizado, ver [SECURITY](../operations/security.md) |
| Portabilidade | Domínio e Dados em `net8.0` puro; só a UI é Windows |
