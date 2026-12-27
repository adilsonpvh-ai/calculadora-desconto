# QUALITY — Estratégia de qualidade

> Critérios e metas são **Decisão proposta**; os casos numéricos foram calculados com as fórmulas da planilha e conferidos por script Python (`decimal`). Ver [RULES](../product/rules.md) · [TRD](../architecture/trd.md) · [TASKS](../work/tasks.md).

## 1. Estratégia de testes

| Nível | Ferramenta | Escopo | Meta |
|---|---|---|---|
| Unitário | xUnit | `DescontoCalculator`, validação, formatação pt-BR | 100% das regras RN-01 a RN-16 cobertas |
| Paridade com a planilha | xUnit + tabela de casos | TC-01 a TC-10 comparados ao Excel | 0 divergências |
| Integração | xUnit + SQLite em memória | Repositórios, migração 001, seed | Seed igual à planilha |
| UI manual | Checklist | Telas, teclado, temas, DPI | Checklist de release 100% |
| Segurança | `dotnet list package --vulnerable` | Dependências | Sem vulnerabilidades altas |

## 2. Casos de paridade (valores conferidos)

Casos do Internato; os da Escola estão em `DescontoCalculatorTests` (fórmula em RN-16). Fórmulas: `ValorTabela = Acomodação + Educ × (1 − Bolsa)`; `Desconto% = −(ValorTabela − Acordo)/Acomodação`. **Válido se `Desconto% <= 0`** (Q-01, única exceção à planilha). Percentual arredondado a 2 casas (`AwayFromZero`) apenas na exibição. Todos os valores abaixo foram recalculados por `tools/verifica_casos.py` (aritmética `decimal` exata) e são os esperados de `DescontoCalculatorTests`.

| ID | Série | Bolsa | Acomodação | Acordo (R$) | Tabela (R$) | Desconto | Status | Observação |
|---|---|---|---|---|---|---|---|---|
| TC-01 | 5º | 0% | Básico | 2.179,02 | 2.206,00 | -1,56% | Válido | Exemplo da planilha |
| TC-02 | 1º E.M | 50% | VIP 2 | 2.500,00 | 2.591,00 | -4,06% | Válido |  |
| TC-03 | 6º | 50% | VIP 1 | 2.100,00 | 2.224,00 | -6,25% | Válido |  |
| TC-04 | 7º | 100% | VIP 2 | 2.000,00 | 2.242,00 | -10,79% | Válido |  |
| TC-05 | 1º E.M | 0% | VIP 2 | 2.500,00 | 2.940,00 | -19,63% | Válido | Reproduz N29:S31 |
| TC-06 | 8º | 100% | Básico | 1.500,00 | 1.726,00 | -13,09% | Válido |  |
| TC-07 | 3º E.M | 100% | Básico | 1.726,00 | 1.726,00 | 0,00% | **Válido (zero)** | **Q-01 resolvida:** 0% é válido, banner neutro "Sem desconto aplicado" (a planilha original mostrava erro) |
| TC-08 | 9º | 0% | VIP 1 | 2.464,00 | 2.464,00 | 0,00% | **Válido (zero)** | Idem |
| TC-09 | 5º | 0% | Básico | 2.300,00 | 2.206,00 | 5,45% | Positivo (inválido) | Acréscimo: erro |
| TC-10 | 2º E.M | 50% | Básico | 2.000,00 | 2.075,00 | -4,35% | Válido |  |

Contas-chave: TC-01 = 1726 + 480 = 2206; −(2206 − 2179,02)/1726 = −0,0156315…; TC-02 = 2242 + 698 × 0,5 = 2591; TC-10 (2º E.M, Educ. 698) = 1726 + 698 × 0,5 = 2075; −(2075 − 2000)/1726 = −0,043453….

> **Pendência de paridade real:** os resultados esperados acima são calculados a partir das fórmulas. Antes da Fase 1 terminar, o usuário deve abrir a planilha com cada entrada e confirmar que o Excel mostra o mesmo valor (T-014). Exceção conhecida: TC-07 e TC-08 dão "Zero", que a planilha original trata como erro e o sistema trata como válido (Q-01).

## 3. Exemplo de teste (xUnit)

```csharp
// InlineData não aceita decimal; os valores entram como texto e são convertidos com cultura invariável
[Theory]
[InlineData("480", "1726", "0",   "2179.02", "2206.00", "-0.015632", StatusDesconto.Valido)]  // TC-01
[InlineData("698", "2242", "0.5", "2500.00", "2591.00", "-0.040589", StatusDesconto.Valido)]  // TC-02
[InlineData("698", "1726", "1",   "1726.00", "1726.00", "0.000000",  StatusDesconto.Zero)]    // TC-07 (Q-01: válido)
public void Internato_calcula_tabela_desconto_e_status(string educ, string acomod, string bolsa,
    string acordo, string esperadoTabela, string esperadoDesconto, StatusDesconto esperadoStatus)
{
    static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);
    var r = DescontoCalculator.Calcular(
        new EntradaSimulacao(Modalidade.Internato, D(educ), D(acomod), D(bolsa), D(acordo)));
    Assert.Equal(D(esperadoTabela), r.ValorTabela);
    Assert.Equal(D(esperadoDesconto), Math.Round(r.DescontoFracao, 6, MidpointRounding.AwayFromZero));
    Assert.Equal(esperadoStatus, r.Status);
}
```

## 4. Critérios de aceite do MVP

| ID | Critério |
|---|---|
| CA-01 | TC-01 a TC-10 passam com os status esperados (TC-07 e TC-08: zero é válido) |
| CA-02 | Bolsa 100% com Básico não reduz a acomodação (TC-07 e TC-06 mostram tabela 1726) |
| CA-03 | Valor Acordo vazio ou ≤ 0 não gera cálculo nem "Parabéns" |
| CA-04 | Textos dos banners idênticos aos da planilha |
| CA-05 | `.exe` executa em Windows 10 e 11 sem .NET e sem Excel |
| CA-06 | Nenhuma conexão de rede aberta (verificar com monitor de rede) |
| CA-07 | Tema claro e escuro com contraste AA |
| CA-08 | Operação completa usando só o teclado |

## 5. Definição de pronto (DoD)

- [ ] Código revisado por outra pessoa (ou autorrevisão registrada)
- [ ] Testes novos e antigos verdes (`dotnet test`)
- [ ] Sem `double` em valores monetários (busca no código)
- [ ] Regras alteradas refletidas em RULES, TRD e MEMORY
- [ ] Sem avisos de compilador novos
- [ ] Tarefa marcada em tasks.md

## 6. Checklist de release

| Item | OK |
|---|---|
| Versão atualizada e `CHANGELOG` escrito | ☑ 1.1.1 |
| `dotnet test` verde em Release | ☑ 100 testes (CI, 03/11/2026) |
| Publish single-file gerado com o comando do SETUP | ☑ `dist\CalculadoraDesconto.exe` |
| Executado em Windows 10 limpo | ☐ |
| Executado em Windows 11 limpo | ☐ |
| 1ª execução cria banco e seed correto (comparar com banco-de-dados.md §5) | ☑ nesta máquina: 12 séries, ano 2026 |
| Editar preço, fechar, abrir: valor persiste | ☐ coberto por teste de integração; não repetido na tela |
| Restaurar backup funciona | ☐ coberto por teste de integração; não repetido na tela |
| `dotnet list package --vulnerable --include-transitive` sem altas | ☑ |
| SHA-256 do `.exe` registrado | ☑ `dist\CalculadoraDesconto.exe.sha256` |
| Assinatura de código verificada (Fase 4) | ☐ sem certificado |

## 7. Métricas

| Métrica | Meta |
|---|---|
| Casos de paridade passando | 10/10 (100 testes automatizados no total em `dotnet test`) |
| Cobertura de linhas do domínio | ≥ 90% (Decisão proposta) |
| Bugs de cálculo em produção | 0 |
| Tempo de inicialização do `.exe` | Aceitável ao usuário; medir em máquina limpa e registrar (sem meta numérica inventada) |
| Vulnerabilidades altas em dependências | 0 |

## 8. Testes de borda recomendados

| Entrada | Esperado |
|---|---|
| Acordo `0` | Erro de campo, sem cálculo |
| Acordo `2179,02` e `2.179,02` | Mesmo valor |
| Acordo `2179.02` ou `1200'` | Aceito: vira `2179,02` e `1200,` (1.1.1) |
| Acordo `2.179` | Ponto de milhar: vale 2179 |
| Acordo muito abaixo do Educacional | Calcula; desconto pode passar de −100% (Q-08: sem limite). Ex.: Básico, bolsa 0%, 5º, acordo 1 → −2205/1726 = −127,75% |
| Acordo = Valor de tabela exato | Válido, "Sem desconto aplicado" (Q-01) |
| Acordo 1 centavo acima da tabela | Inválido (positivo) |
| Trocar série mantendo acordo | Recalcula na hora |
| Preço editado para 0 | Rejeitado em acomodação (denominador); permitido em Educ. |
