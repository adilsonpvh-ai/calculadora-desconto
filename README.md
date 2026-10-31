# Calculadora de Desconto Escolar

App de Windows, offline, que calcula o desconto escolar no lugar da planilha. Os dados ficam neste computador, em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`.

![Tela da calculadora com a série 5º, bolsa 0%, acomodação Básico e valor acordo 2.179,02](docs/imagens/calculadora.png)

## Baixar

A versão mais nova é o instalador `CalculadoraDesconto-Setup.exe`.

- [Baixar a versão mais recente](https://github.com/adilsonpvh-ai/calculadora-desconto/releases/latest/download/CalculadoraDesconto-Setup.exe)
- [Todas as versões](https://github.com/adilsonpvh-ai/calculadora-desconto/releases)

O Windows pode avisar na primeira abertura: o instalador ainda não tem assinatura digital.

O instalador não apaga o banco em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`.

## Regras (resumo — detalhes em `docs/03-RULES.md`)

Segue **exatamente a planilha** (aba "Calculadora VIP 2"), só Internato, séries 5º, 6º, 7º, 8º, 9º, 1º E.M, 2º E.M e 3º E.M:

- `Tabela = Acomodação + Educ × (1 − Bolsa)` (a bolsa incide só no Educacional).
- `Desconto% = −(Tabela − Acordo) / Acomodação`.
- **Válido se `Desconto% <= 0`**: 0% mostra "Sem desconto aplicado" (única exceção à planilha, decidida pelo usuário); só desconto positivo é erro.
- Externato e séries 1º–4º estão **fora do escopo** (Q-02). Os valores da aba Dados ficam no banco apenas como referência.

## Estrutura

| Projeto | Conteúdo |
|---|---|
| `src/CalculadoraDesconto.Core` | Domínio: `DescontoCalculator` (puro, `decimal`), modelos, interfaces de repositório, parser/formatador pt-BR, CSV |
| `src/CalculadoraDesconto.Data` | SQLite (`Microsoft.Data.Sqlite`): esquema, seed da planilha, repositórios, histórico, backup |
| `src/CalculadoraDesconto.App` | WPF/MVVM: calculadora, histórico, edição de preços, temas claro/escuro (`net8.0-windows`) |
| `tests/CalculadoraDesconto.Tests` | xUnit: paridade TC-01…TC-10, formatação, banco/seed/repositórios |
| `docs/` | PRD, TRD, RULES, DATABASE, DESIGN-SYSTEM etc. |
| `tools/verifica_casos.py` | Confere os casos de teste com aritmética `decimal` exata |

## Rodar e testar

```powershell
dotnet restore
dotnet test                                   # Core + Data (roda em Windows, Linux e macOS)
dotnet run --project src/CalculadoraDesconto.App   # somente Windows
```

No Linux/macOS o App WPF apenas **compila** (`EnableWindowsTargeting=true` em `Directory.Build.props`); não executa.

## Publicar o `.exe` único (Windows x64)

```powershell
dotnet publish src/CalculadoraDesconto.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

Saída: `dist\CalculadoraDesconto.exe` (não exige .NET instalado). O workflow `.github/workflows/build.yml` (windows-latest) compila, testa e publica o `.exe` como artefato. Uma tag `vX.Y.Z` publica o instalador na lista de versões (`.github/workflows/release.yml`).

## Atalhos

`Ctrl+L` limpar · `Ctrl+S` salvar no histórico · `Ctrl+H` histórico · `Ctrl+P` editar preços.

## Status

Core/Data/Tests: `dotnet test -c Release` verde (80 testes). O `.exe` 1.0.0 foi publicado em `dist\` e executado nesta máquina. Pendências: conferência no Excel, assinatura e teste em Windows limpo (`docs/11-TASKS.md`).
