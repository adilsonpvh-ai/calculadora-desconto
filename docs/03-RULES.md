# RULES — Regras de negócio e de código

> Parte 1: regras de negócio (RN). Cada regra indica a origem: **Planilha** (fato) ou **Decisão proposta**. Parte 2: convenções de código (CD). Ver [TRD](04-TRD.md) e [QUALITY](12-QUALITY.md).

# Parte 1 — Regras de negócio

## 1.1 Cálculo

| ID | Regra | Origem |
|---|---|---|
| RN-01 | `ValorTabela = Acomodação + Educ × (1 − Bolsa)` (célula G9, "Acomd. + Educacional") | Planilha |
| RN-02 | A bolsa incide **somente** na parte Educacional, nunca na acomodação | Planilha |
| RN-03 | `Educ` é o Educacional **Internato** da série (coluna "Educ." da aba Dados) | Planilha |
| RN-04 | `Desconto% = −(ValorTabela − ValorAcordo) / Acomodação`; o denominador é o preço da acomodação escolhida, **não** o total (G11). **Q-07 resolvida: confirmado, seguir a planilha** | Planilha (confirmada pelo usuário) |
| RN-05 | Desconto% negativo = desconto; positivo = acréscimo sobre a tabela. **Q-08 resolvida: sem limite** mínimo ou máximo; o percentual pode passar de −100% | Planilha + Decisão do usuário |
| RN-12 | Cálculo sem arredondamentos intermediários; exibição com 2 casas (`AwayFromZero`); moeda a 2 casas | Decisão proposta |

## 1.2 Validação

| ID | Regra | Origem |
|---|---|---|
| RN-06 | Se `Desconto% < 0`: banner verde "Parabéns, Desconto correto!" | Planilha (H11) |
| RN-07 | **Q-01 resolvida (27/10/2026):** o acordo é **válido se `Desconto% <= 0`**. Desconto exatamente 0% é válido e mostra o banner neutro "Sem desconto aplicado". Somente `Desconto% > 0` (acordo acima da tabela) é erro: banner vermelho "Desconto não pode ser Positivo, Favor Corrigir!". Não há mais parâmetro `desconto_zero_valido`. (A planilha original tratava 0 como erro; o usuário decidiu diferente.) | Decisão do usuário |
| RN-11 | Valor Acordo é obrigatório e deve ser > 0; vazio não pode resultar em "Parabéns" (na planilha, vazio vale 0) | Decisão proposta |

## 1.3 Dados de referência

| ID | Regra | Origem |
|---|---|---|
| RN-08 | Séries da calculadora: 5º, 6º, 7º, 8º, 9º, 1º E.M, 2º E.M, 3º E.M; sem opção vazia. **Q-02 resolvida: seguir a planilha** — Externato e séries 1º–4º ficam fora da calculadora | Planilha (lista) + Decisão proposta (sem vazio) + Q-02 |
| RN-09 | Bolsa permitida: 0%, 50%, 100% | Planilha |
| RN-10 | Acomodações: Básico 1726, VIP 1 1984, VIP 2 2242. O nome "VIP 2" da aba é historicamente confuso; o sistema chama a tela de "Calculadora" | Planilha |
| RN-13 | Preços pertencem a um ano letivo; histórico antigo não muda quando preços mudam. **Q-03 resolvida:** o seed inicial é o ano corrente do PC, sem pergunta; um ano novo copia série e acomodação e não copia simulações | Decisão do usuário |
| RN-14 | O cálculo solto N29:S31 **não** faz parte do sistema (Q-06 resolvida); é equivalente a RN-04 com bolsa 0 | Planilha + Decisão do usuário |
| RN-15 | A simulação salva guarda cópia (snapshot) de Série, Bolsa, Acomodação, Educ., Acomodação, Tabela, Acordo, Desconto e Status | Decisão proposta |

## 1.4 Tabela de referência (planilha, aba Dados)

A coluna "Externato" e as séries 1º–4º estão aqui só como **referência da aba Dados** (Q-02: fora do escopo da calculadora).

| Série | Educ. internato | Pens. | Total internato | Externato |
|---|---|---|---|---|
| 1º a 4º | — | — | — | 450 |
| 5º | 480 | 1726 | 2206 | 450 |
| 6º a 9º | 480 | 1726 | 2206 | 480 |
| 1º, 2º, 3º E.M | 698 | 1726 | 2424 | 698 |

## 1.5 Regras de edição de preços (Decisão proposta)

1. Valores ≥ 0; acomodação > 0 (é denominador).
2. Backup do banco antes de salvar alterações.
3. Alterar preço não altera simulações já salvas.
4. Séries 1º–4º permanecem sem internato (`NULL`) e **fora da calculadora** (Q-02). A coluna Externato é dado de referência da aba Dados: fica no banco, mas não é usada nem editável na tela de preços.
5. Não há senha (Q-10). Quem usa o computador pode abrir Editar preços.
6. Pens. internato e a acomodação Básico ficam em colunas/tabelas separadas (Q-09), mesmo quando o valor da planilha é o mesmo (1726).

# Parte 2 — Regras de código

## 2.1 Convenções

| ID | Regra |
|---|---|
| CD-01 | Valores monetários e percentuais usam `decimal`; `double`/`float` proibidos nesse contexto |
| CD-02 | Nomes de tipos em PascalCase; campos privados `_camelCase`; testes em `Metodo_condicao_resultado` |
| CD-03 | Nomes de domínio em português, iguais aos termos da planilha: `Serie`, `Bolsa`, `Acomodacao`, `ValorAcordo`, `ValorTabela`, `DescontoFracao` |
| CD-04 | Termos técnicos do .NET mantêm o nome original (`Repository`, `ViewModel`, `Converter`) |
| CD-05 | Domínio não referencia WPF, SQLite nem `System.IO` |
| CD-06 | SQL sempre parametrizado; proibido concatenar strings |
| CD-07 | Cultura pt-BR definida em um único ponto (`App.xaml.cs`); parse/format via conversores |
| CD-08 | Mensagens de negócio (banners) ficam em recursos únicos, idênticas à planilha |
| CD-09 | Cada regra RN tem pelo menos um teste citando o ID no nome ou comentário |
| CD-10 | Sem números mágicos de preço no código; preços vêm do banco/seed |

## 2.2 Commits e branches

| Item | Padrão |
|---|---|
| Branch | `feat/t-013-descontocalculator`, `fix/...`, `docs/...` |
| Commit | Conventional Commits em português: `feat(dominio): ...`, `fix(dados): ...`, `docs: ...`, `test: ...` |
| Referência | Incluir o ID da tarefa: `(T-013)` |
| Tamanho | Um assunto por commit |

## 2.3 Revisão de código

- [ ] A fórmula usa a acomodação como denominador?
- [ ] A bolsa é aplicada só ao Educ.?
- [ ] Há `double` perto de dinheiro?
- [ ] Teste de paridade cobre a mudança?
- [ ] Documentos afetados foram atualizados?
- [ ] Nenhum dado pessoal em logs?

## 2.4 Proibições

1. Não replicar a opção vazia do dropdown.
2. Não calcular na View/ViewModel; usar `DescontoCalculator`.
3. Não gravar nada fora de `%LOCALAPPDATA%\CalculadoraDesconto\` sem ação explícita do usuário (exportação).
4. Não adicionar telemetria, chamadas HTTP ou atualização automática pela internet.
