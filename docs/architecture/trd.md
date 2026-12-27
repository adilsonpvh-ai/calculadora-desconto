# TRD — Requisitos Técnicos

> Documento técnico. Fórmulas e valores vêm da planilha; stack, formatos e limites são **Decisão proposta**.
> Ver também: [ARCHITECTURE](overview.md) · [DATABASE](banco-de-dados.md) · [RULES](../product/rules.md) · [QUALITY](../operations/quality.md).

## 1. Requisitos técnicos

| ID | Requisito | Detalhe |
|---|---|---|
| RT-01 | Plataforma | Windows 10/11 x64 |
| RT-02 | Entrega | `.exe` único, self-contained, sem exigir .NET instalado |
| RT-03 | Rede | Nenhuma chamada de rede, sem telemetria |
| RT-04 | Persistência | SQLite local em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db` |
| RT-05 | Dinheiro | `System.Decimal`; proibido `double`/`float` em valores monetários e percentuais |
| RT-06 | Cultura | `CultureInfo("pt-BR")` fixada na inicialização |
| RT-07 | Cálculo | Classe pura `DescontoCalculator`, sem acesso a UI ou banco |
| RT-08 | Testes | xUnit, casos de paridade com a planilha (TC-01…TC-10) |

## 2. Stack — Decisão proposta

| Item | Escolha | Justificativa | Alternativa |
|---|---|---|---|
| Linguagem/runtime | C# com .NET 8 | LTS, `decimal` nativo, publicação self-contained | Python + PySide6 + PyInstaller; Tauri (Rust + web) |
| UI | WPF (MVVM) | Maduro, bom suporte a bindings e temas, roda em Win10/11 | WinUI 3 |
| Banco | SQLite via `Microsoft.Data.Sqlite` | Arquivo único, sem servidor | Arquivo JSON (mais simples, sem consultas) |
| Testes | xUnit | Padrão no ecossistema .NET | NUnit, MSTest |

## 3. Fórmulas formais

Notação: `E` = Educacional Internato da série (coluna "Educ." de Dados); `M` = mensalidade da Escola (coluna Externato); `P` = valor da Acomodação escolhida; `B` = Bolsa (0, 0,5 ou 1); `A` = Valor Acordo.

```text
Internato:
ValorTabela = P + E × (1 − B)            (planilha G9)
Desconto%   = −(ValorTabela − A) / P      (planilha G11; Q-07 confirmada)

Escola (D-22, RN-16):
ValorTabela = M × (1 − B)
Desconto%   = −(ValorTabela − A) / M

Válido      = Desconto% <= 0              (planilha H11 usa < 0; Q-01: o usuário decidiu que 0% é válido)
```

Pontos críticos:
- A bolsa incide **somente** em `E` (Internato) ou em `M` (Escola), nunca em `P`.
- O denominador de `Desconto%` é `P` (acomodação) no Internato e `M` (mensalidade cheia) na Escola, **não** `ValorTabela`.
- `Desconto% < 0` significa desconto; `= 0` sem desconto (válido, "Sem desconto aplicado"); `> 0` acréscimo (inválido).
- Escopo (D-22): Internato (seed 5º a 3º E.M.) e Escola (seed 1º a 3º E.M., sem acomodação). As séries são editáveis nos dois modos.
- A planilha mostra o resultado como fração formatada em percentual; o sistema guarda a fração em `decimal` e exibe com 2 casas.

### 3.1 Exemplos conferidos

| Série | Bolsa | Acomodação | Acordo | ValorTabela | Desconto% |
|---|---|---|---|---|---|
| 5º | 0% | Básico | 2.179,02 | 1726 + 480 = 2206 | −(2206 − 2179,02)/1726 = −1,56% |
| 1º E.M | 50% | VIP 2 | 2.500,00 | 2242 + 698 × 0,5 = 2591 | −(2591 − 2500)/2242 = −4,06% |
| 1º E.M | 0% | VIP 2 | 2.500,00 | 2242 + 698 = 2940 | −(2940 − 2500)/2242 = −19,63% |

O terceiro exemplo reproduz o cálculo solto N29:S31 da planilha (ver §3.2).

### 3.2 Cálculo auxiliar N29:S31 (Q-06 resolvida: não vira função)

Valores soltos: 2940, 2500, 698, 698; `2940 − 698 = 2242`; `2500 − 698 = 1802`; `1802/2242 − 100% = −19,63%`. Algebricamente `(A − E)/P − 1 = (A − E − P)/P = −(ValorTabela − A)/P` quando `B = 0`, ou seja, é o mesmo desconto sobre a acomodação. Não está ligado à calculadora e **não é** uma função separada do sistema.

## 4. Modelo de dados resumido

| Entidade | Campos principais |
|---|---|
| `Serie` | nome, ordem, educ_internato, pens_internato, educ_externato (mensalidade da Escola), ano_letivo; cada par de colunas é nulo quando a série não existe no modo |
| `Acomodacao` | nome, valor, ordem, ano_letivo |
| `Bolsa` | rotulo, percentual (0, 50, 100) |
| `Parametro` | chave, valor (ex.: `ano_letivo_ativo`, `tema`) |
| `Simulacao` | data_hora, ano_letivo, modalidade, serie, bolsa, acomodacao, valor_educ, valor_acomodacao, valor_tabela, valor_acordo, desconto_pct, status, valido |

Valores monetários ficam em **centavos inteiros** no SQLite (`INTEGER`) e viram `decimal` no repositório. DDL completa em [banco-de-dados.md](banco-de-dados.md).

## 5. Tipos do domínio (resumo)

```csharp
// Entrada numérica: a UI resolve Série/Acomodação para valores antes de chamar o calculador
public enum Modalidade { Internato, Escola }
// Educacional: Educ. da série (Internato) ou mensalidade (Escola). ValorAcomodacao fica 0 na Escola.
public sealed record EntradaSimulacao(Modalidade Modalidade, decimal Educacional, decimal ValorAcomodacao, decimal Bolsa, decimal ValorAcordo);
public enum StatusDesconto { Valido, Zero, Positivo }   // Zero é VÁLIDO (Q-01)
public sealed record ResultadoSimulacao(decimal ValorTabela, decimal DescontoFracao, StatusDesconto Status);  // EhValido = Valido ou Zero
```

## 6. Tratamento de erros

| Situação | Comportamento |
|---|---|
| Valor Acordo vazio, ≤ 0 ou não numérico | Campo marcado com erro, resultado limpo, mensagem "Informe o Valor Acordo" (Decisão proposta; a planilha trataria vazio como 0 e mostraria "Parabéns") |
| Série ou Bolsa não selecionada (Internato: também Acomodação) | Resultado limpo, nenhum cálculo |
| Bolsa fora de 0–1, acordo ≤ 0, acomodação ≤ 0 ou educ < 0 (Internato), mensalidade ≤ 0 (Escola) | `ArgumentOutOfRangeException` no domínio; UI mostra erro genérico |
| Banco ausente | Cria e aplica seed na 1ª execução |
| Banco corrompido | Oferece restaurar último backup ou recriar com seed (nunca apaga sem confirmar) |
| Banco travado ou sem permissão | Avisa que não foi possível iniciar e não mexe no arquivo |
| Erro inesperado na tela | Mensagem genérica; tipo e pilha vão para `erros.log` na pasta de dados (sem a mensagem do erro) |
| Falha ao gravar histórico | Cálculo continua funcionando; aviso não bloqueante |

## 7. Performance

Cálculo é aritmética de 3 operações; sem requisito além de recalcular a cada tecla sem travar. Leitura das tabelas de preços uma vez ao abrir e a cada edição salva (cache em memória). Histórico paginado em 200 linhas por página.

## 8. Localização pt-BR

| Item | Formato |
|---|---|
| Moeda | `R$ 2.179,02` (`N2` / `C2` com pt-BR) |
| Percentual | `-1,56%` (2 casas, sinal negativo preservado) |
| Entrada | Aceita `2179,02`, `2.179,02` e `R$ 2.179,02`; apóstrofo e ponto com 1 ou 2 casas viram vírgula (`1200'`, `2179.02`); `2.179` é milhar; rejeita sinal, notação científica e valores acima de 9.999.999,99 |
| Data/hora | `dd/MM/aaaa HH:mm`; armazenado em ISO 8601 |
| Arredondamento | `MidpointRounding.AwayFromZero` na exibição (igual ao Excel) |

## 9. Build e empacotamento

```powershell
dotnet publish src/CalculadoraDesconto.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

`IncludeNativeLibrariesForSelfExtract` é recomendado porque WPF e SQLite usam bibliotecas nativas; validar o resultado em Windows limpo (T-041). Detalhes em [SETUP](../00-getting-started/setup.md).

## 10. Testes

- Unitários do `DescontoCalculator`: casos TC-01 a TC-10 de [QUALITY](../operations/quality.md) (Internato) e casos da Escola.
- Integração dos repositórios com SQLite em memória (`Data Source=:memory:`).
- Teste manual de UI com checklist de release.
