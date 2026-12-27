# SETUP — Ambiente, build e publicação

> Comandos e ferramentas são **Decisão proposta** (stack em [TRD](../architecture/trd.md)). Os valores de seed vêm da planilha ([DATABASE](../architecture/banco-de-dados.md) §5).

## 1. Pré-requisitos

| Item | Versão / observação |
|---|---|
| Windows | 10 ou 11, 64 bits (necessário para executar a UI WPF) |
| .NET SDK | 8.0 (LTS) — `dotnet --version` deve começar com `8.` |
| Editor | Visual Studio 2022 (carga de trabalho "Desenvolvimento para desktop com .NET") **ou** VS Code com extensão C# Dev Kit |
| Git | Qualquer versão recente |
| Excel | **Não** é necessário (apenas para conferir paridade na Fase 1) |

Verificação:

```powershell
dotnet --list-sdks
git --version
```

> **Atualização 27/10/2026:** a solução **já existe** em `calculadora-desconto/` (projetos `Core`, `Data`, `App`, `Tests`). Esta seção só serve para recriá-la do zero. Para compilar o App no Linux/macOS apenas para checagem, `Directory.Build.props` define `EnableWindowsTargeting=true` (o WPF só executa no Windows).

## 2. Criar a solução do zero

```powershell
mkdir CalculadoraDesconto; cd CalculadoraDesconto
git init
dotnet new sln -n CalculadoraDesconto

dotnet new classlib -n CalculadoraDesconto.Core -o src/CalculadoraDesconto.Core -f net8.0
dotnet new classlib -n CalculadoraDesconto.Data   -o src/CalculadoraDesconto.Data   -f net8.0
dotnet new wpf      -n CalculadoraDesconto.App     -o src/CalculadoraDesconto.App     -f net8.0
dotnet new xunit    -n CalculadoraDesconto.Tests  -o tests/CalculadoraDesconto.Tests -f net8.0

dotnet sln add (Get-ChildItem -Recurse -Filter *.csproj).FullName

dotnet add src/CalculadoraDesconto.Data reference src/CalculadoraDesconto.Core
dotnet add src/CalculadoraDesconto.App   reference src/CalculadoraDesconto.Core src/CalculadoraDesconto.Data
dotnet add tests/CalculadoraDesconto.Tests reference src/CalculadoraDesconto.Core src/CalculadoraDesconto.Data
# Os testes também referenciam o App: troque o TargetFramework deles para net8.0-windows e rode
dotnet add tests/CalculadoraDesconto.Tests reference src/CalculadoraDesconto.App

dotnet add src/CalculadoraDesconto.Data package Microsoft.Data.Sqlite
dotnet add src/CalculadoraDesconto.App   package CommunityToolkit.Mvvm   # opcional
```

Estrutura de pastas alvo: [ARCHITECTURE](../architecture/overview.md) §3. Copie a pasta `docs/`.

## 3. Restaurar, compilar, rodar e testar

```powershell
dotnet restore
dotnet build -c Debug
dotnet run --project src/CalculadoraDesconto.App
dotnet test
```

Teste com cobertura (opcional): `dotnet test --collect:"XPlat Code Coverage"`.

## 4. Publicar o `.exe`

```powershell
dotnet publish src/CalculadoraDesconto.App -c Release -r win-x64 --self-contained `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

| Item | Detalhe |
|---|---|
| Comando mínimo do projeto | `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true` |
| Flag extra recomendada | `IncludeNativeLibrariesForSelfExtract` (WPF e SQLite usam DLLs nativas); validar em máquina limpa (T-041) |
| Saída | `dist\CalculadoraDesconto.exe` (nome definido por `<AssemblyName>`) |
| Hash | `Get-FileHash dist\CalculadoraDesconto.exe -Algorithm SHA256` |
| Tamanho | Self-contained é grande (inclui o runtime); não há meta de tamanho definida |

Alternativas se o tamanho incomodar: publicação dependente de framework (`--self-contained false`) exige .NET 8 Desktop Runtime instalado.

O instalador, depois do publish:

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" installer\CalculadoraDesconto.iss
```

Se o Inno Setup estiver só no perfil do usuário, o compilador fica em `%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`. A saída é `dist\CalculadoraDesconto-Setup.exe`. Ele pede administrador, instala o programa em `C:\calculadora`, cria o atalho na área de trabalho e, na desinstalação, não mexe em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`.

## 5. Onde ficam os dados

| Conteúdo | Caminho |
|---|---|
| Banco | `%LOCALAPPDATA%\CalculadoraDesconto\dados.db` |
| Backups | `%LOCALAPPDATA%\CalculadoraDesconto\backup\` |
| Log | `%LOCALAPPDATA%\CalculadoraDesconto\erros.log`: só erros inesperados (tipo e pilha, sem mensagem) |
| Exportações CSV | Pasta escolhida pelo usuário |

Abrir a pasta: `explorer "$env:LOCALAPPDATA\CalculadoraDesconto"`. Para "zerar" o app, feche-o e apague `dados.db` (um novo será criado com o seed).

## 6. Migrar os valores da planilha (seed)

1. O DDL (`Migracoes/001_inicial.sql`) e o seed (`Seed/seed_planilha.sql`) ficam como recursos embutidos em `CalculadoraDesconto.Data/`.
2. Na 1ª execução, o app aplica o seed com `:ano_letivo` = ano corrente do computador, sem perguntar (Q-03).
3. Conferência rápida com a planilha (valores em reais):

| Item | Esperado |
|---|---|
| Educ. internato 5º–9º | 480 |
| Educ. internato 1º–3º E.M | 698 |
| Pens. (todas as séries com internato) | 1726 |
| Mensalidade da Escola, 1º a 5º (coluna Externato) | 450 |
| Mensalidade da Escola, 6º–9º | 480 |
| Mensalidade da Escola, E.M | 698 |
| Básico / VIP 1 / VIP 2 | 1726 / 1984 / 2242 |
| Bolsa | 0, 50, 100% |

4. Para atualizar preços depois, use a tela "Editar preços" (Fase 2); não edite o `.db` manualmente.
5. Inspeção opcional do banco: DB Browser for SQLite (somente leitura, com o app fechado).

## 7. Problemas comuns

| Sintoma | Causa | Solução |
|---|---|---|
| `dotnet new wpf` não existe | SDK sem workload desktop ou não está no Windows | Instalar .NET 8 SDK no Windows |
| `.exe` abre e fecha (máquina limpa) | DLL nativa não embutida | Usar `IncludeNativeLibrariesForSelfExtract` |
| `SQLite Error 14: unable to open database file` | Pasta de dados inexistente | Garantir `Directory.CreateDirectory` antes de abrir |
| Vírgula vira ponto | Cultura não fixada | Ver CD-07 em [RULES](../product/rules.md) |
