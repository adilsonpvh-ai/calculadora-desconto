# Calculadora de Desconto Escolar

App de Windows, offline, que calcula o desconto escolar no lugar da planilha. Os dados ficam neste computador, em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`.

![Tela da calculadora com a série 5º, bolsa 0%, acomodação Básico e valor acordo 2.179,02](docs/imagens/calculadora.png)

## Baixar

A versão mais nova é o instalador `CalculadoraDesconto-Setup.exe`.

- [Baixar a versão mais recente](https://github.com/adilsonpvh-ai/calculadora-desconto/releases/latest/download/CalculadoraDesconto-Setup.exe)
- [Todas as versões](https://github.com/adilsonpvh-ai/calculadora-desconto/releases)

O Windows pode avisar na primeira abertura: o instalador ainda não tem assinatura digital.

O instalador não apaga o banco em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`.

## Regras (resumo — detalhes em `docs/product/rules.md`)

Dois modos, escolhidos na tela:

- **Internato** (aba "Calculadora VIP 2"): `Tabela = Acomodação + Educ × (1 − Bolsa)` e `Desconto% = −(Tabela − Acordo) / Acomodação`. A bolsa incide só no Educacional. O seed traz 5º a 3º E.M.
- **Escola** (mensalidade da coluna Externato): `Tabela = Mensalidade × (1 − Bolsa)` e `Desconto% = −(Tabela − Acordo) / Mensalidade`. O seed traz 1º a 3º E.M. Não há acomodação.
- **Válido se `Desconto% <= 0`**: 0% mostra "Sem desconto aplicado"; só desconto positivo é erro.
- Em Editar preços dá para incluir, renomear e excluir séries nos dois modos. O nome é único no ano: renomear vale para os dois. Excluir tira a série só do modo atual.

## Estrutura

| Projeto | Conteúdo |
|---|---|
| `src/CalculadoraDesconto.Core` | Domínio: `DescontoCalculator` (puro, `decimal`), modelos, interfaces de repositório, parser/formatador pt-BR, CSV |
| `src/CalculadoraDesconto.Data` | SQLite (`Microsoft.Data.Sqlite`): esquema, seed da planilha, repositórios, histórico, backup |
| `src/CalculadoraDesconto.App` | WPF/MVVM: calculadora, histórico, edição de preços, temas claro/escuro (`net8.0-windows`) |
| `tests/CalculadoraDesconto.Tests` | xUnit: paridade TC-01…TC-10, formatação, banco/seed/repositórios |
| `docs/` | Documentação do projeto; comece pelo [INDEX](docs/INDEX.md) |
| `tools/verifica_casos.py` | Confere os casos de teste com aritmética `decimal` exata |

Documentação: [docs/INDEX.md](docs/INDEX.md).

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

Versão 1.1.1 (instalador em [releases](https://github.com/adilsonpvh-ai/calculadora-desconto/releases)). 100 testes verdes no CI em 03/11/2026. Pendências: conferência no Excel, assinatura, teste em Windows limpo e T-043 a T-049 (`docs/work/tasks.md`).
