# MEMORY — Memória do projeto

> Leia este arquivo primeiro se você é um agente de IA ou um novo dev. Ele resume contexto, decisões, glossário e armadilhas. Mantenha-o atualizado a cada decisão. Última atualização: 27/12/2026.

## 1. Contexto em 30 segundos

- **O que é:** um `.exe` Windows, offline, sem Excel, que substitui a planilha de cálculo de desconto escolar (aba "Calculadora VIP 2" + aba "Dados").
- **Quem pediu:** Adilson Barbosa Lacerda Lima.
- **Armazenamento:** só valores, local (SQLite proposto): tabelas de preços e, opcionalmente, histórico de simulações.
- **Estado em 27/12/2026:** versão 1.1.1 publicada em 03/11/2026, com os modos Internato e Escola; 100 testes verdes no CI. Pendem a conferência no Excel (T-014), a assinatura (T-038, sem certificado), o teste em Windows 10 e 11 limpos (T-041) e T-043 a T-049 (achados da auditoria de docs).

## 2. Fórmulas (fonte da verdade: planilha)

```text
Internato:
ValorTabela = Acomodação + Educ × (1 − Bolsa)             # G9
Desconto%   = −(ValorTabela − ValorAcordo) / Acomodação   # G11 (Q-07 confirmada)

Escola (D-22):
ValorTabela = Mensalidade × (1 − Bolsa)
Desconto%   = −(ValorTabela − ValorAcordo) / Mensalidade

Válido      = Desconto% <= 0   # Q-01: zero é válido ("Sem desconto aplicado"); > 0 é erro
```

Exemplo-âncora do Internato: 5º, bolsa 0%, Básico, acordo 2.179,02 → tabela 2206 → −1,56%.
Exemplo da Escola: mensalidade 450, bolsa 0%, acordo 400 → tabela 450 → −11,11%.

## 3. Glossário

| Termo | Significado na planilha |
|---|---|
| Série | Uma ficha por nome e ano letivo. Internato: seed 5º a 3º E.M. Escola: seed 1º a 3º E.M. A lista é editável nos dois modos (D-22) |
| Educacional (Educ.) | Internato: coluna "Educ." (480 ou 698). Escola: a mensalidade é a coluna Externato |
| Pensão (Pens.) / Acomodação | Hospedagem: Básico 1726, VIP 1 1984, VIP 2 2242 |
| Bolsa | Percentual (0, 50%, 100%) aplicado **somente** sobre o Educacional |
| Valor Acordo | Valor negociado digitado pelo atendente |
| Acomd. + Educacional | Valor de tabela já com bolsa aplicada (G9) |
| Desconto aplicado | Percentual negativo quando há desconto, medido sobre o preço da acomodação (G11) |
| Internato / Escola | Dois modos da calculadora. Internato usa acomodação no denominador. Escola usa a mensalidade (coluna Externato) e não tem acomodação (D-22; substitui o "fora do escopo" de Q-02) |
| ano letivo | Não existe na planilha; campo proposto para versionar preços |

## Armadilhas vigentes

| # | Armadilha | Consequência |
|---|---|---|
| 1 | O denominador do desconto é o preço da **acomodação**, não o total | Dividir por ValorTabela dá resultado errado (ex.: 26,98/2206 = 1,22% em vez de 1,56%) |
| 2 | A bolsa **não** reduz a acomodação | Bolsa 100% zera só o Educacional |
| 3 | Na planilha original, desconto = 0 caía na mensagem de erro | **Q-01 resolvida:** no sistema 0% é válido ("Sem desconto aplicado"); só > 0 é erro |
| 4 | Valor Acordo vazio vira 0 na planilha e mostra "Parabéns" | O sistema deve exigir valor > 0 (Decisão proposta) |
| 5 | Dropdown de Série da planilha tem opção vazia | Não replicar |
| 6 | Coluna Pens. de Dados repete 1726, igual a Básico | Não somar duas vezes; cálculo usa a tabela de acomodação |
| 7 | Resultado percentual é negativo quando há desconto | Não inverter o sinal na exibição |
| 8 | `double` produz erros de centavos | Usar `decimal` |

## 5. Decisões já tomadas (resumo)

Ver log completo na §7. Stack C# .NET 8 + WPF; SQLite em `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`; dinheiro em centavos no banco e `decimal` no código; calculador puro `DescontoCalculator`.

## 6. Perguntas

**Resolvidas (27/10/2026):** Q-01 (0% é válido), Q-02 (Externato e 1º–4º fora do escopo), Q-03 (preços por ano letivo; seed = ano corrente do PC), Q-04 (não guardar nome do aluno), Q-05 (só CSV), Q-06 (N29:S31 não vira função), Q-07 (denominador = acomodação), Q-08 (sem limite de desconto), Q-09 (Pens. e Básico separados), Q-10 (editar preços sem senha). Detalhes na §7.

**Em aberto:** nenhuma. Q-02 (Externato fora da calculadora) foi substituída por D-22 em 03/11/2026.

## 7. Log de decisões

| Data | ID | Decisão | Tipo |
|---|---|---|---|
| 27/10/2026 | D-01 | Produto é app desktop `.exe`, offline, sem Excel | Requisito do usuário |
| 27/10/2026 | D-02 | Armazenamento local simples, sem servidor | Requisito do usuário |
| 27/10/2026 | D-03 | C# .NET 8 + WPF, publish single-file win-x64 (alternativas: Python + PySide6 + PyInstaller; Tauri) | Decisão proposta |
| 27/10/2026 | D-04 | SQLite via Microsoft.Data.Sqlite (alternativa: JSON) | Decisão proposta |
| 27/10/2026 | D-05 | Dinheiro em `decimal`; centavos inteiros no banco | Decisão proposta |
| 27/10/2026 | D-06 | ~~Manter regra original para desconto 0 até confirmação~~ — **substituída por D-10** | Decisão proposta (substituída) |
| 27/10/2026 | D-07 | Calculadora do MVP cobre só Internato e 5º–3º E.M, como a planilha (reafirmada por D-12) | Decisão proposta |
| 27/10/2026 | D-08 | Histórico guarda snapshot dos valores | Decisão proposta |
| 27/10/2026 | D-09 | Cálculo auxiliar N29:S31 não implementado até confirmação — **confirmado por D-18** | Decisão proposta (confirmada) |
| 27/10/2026 | D-10 | **Q-01:** desconto exatamente 0% é **válido**; regra `Desconto% <= 0`; mensagem neutra "Sem desconto aplicado"; parâmetro `desconto_zero_valido` removido | Decisão do usuário |
| 27/10/2026 | D-11 | **Q-07:** denominador do desconto = valor da acomodação (seguir a planilha) | Decisão do usuário |
| 27/10/2026 | D-12 | **Q-02:** "Só segue a planilha". Externato e séries 1º–4º **fora do escopo** (possível evolução futura). Uma versão anterior, que implementava o Externato como decisão proposta (RN-16/RN-17, status Indeterminado, campo Modalidade), foi **removida**. Os dados de Externato/1º–4º ficam no seed apenas como referência da aba Dados; a tela de preços edita só Internato e acomodações | Decisão do usuário |
| 27/10/2026 | D-13 | Projetos criados com nomes `CalculadoraDesconto.Core`, `.Data`, `.App`, `.Tests` (em vez de Dominio/Dados/Testes); sem biblioteca de MVVM (ObservableObject/RelayCommand próprios); ano letivo provisório = ano corrente do PC | Decisão proposta |
| 27/10/2026 | D-14 | Banner "zero" usa os tokens neutros/âmbar `cor-aviso` do DESIGN-SYSTEM (ícone ℹ + texto); histórico guarda `status` (DATABASE v1 ajustado antes de qualquer release) | Decisão proposta |
| 27/10/2026 | D-15 | **Q-03:** preços variam por ano letivo. O seed da 1ª execução usa o ano corrente do PC, sem perguntar. Um ano novo copia `serie` e `acomodacao` do ano de origem e não copia o histórico | Decisão do usuário |
| 27/10/2026 | D-16 | **Q-04:** não guardar nome do aluno. T-035 não se aplica; o histórico não tem dado pessoal | Decisão do usuário |
| 27/10/2026 | D-17 | **Q-05:** exportar só CSV. Sem PDF | Decisão do usuário |
| 27/10/2026 | D-18 | **Q-06:** o cálculo solto N29:S31 não vira função do sistema | Decisão do usuário |
| 27/10/2026 | D-19 | **Q-08:** sem limite mínimo ou máximo de desconto. O percentual pode passar de −100% | Decisão do usuário |
| 27/10/2026 | D-20 | **Q-09:** a coluna Pens. e a acomodação Básico permanecem separadas, mesmo com o mesmo valor 1726 na planilha | Decisão do usuário |
| 27/10/2026 | D-21 | **Q-10:** quem usa o computador pode editar preços. Não há senha | Decisão do usuário |
| 03/11/2026 | D-22 | **Escola entra na calculadora** e substitui o "fora do escopo" de Q-02/D-12. Fórmula: tabela = mensalidade × (1 − bolsa); desconto = −(tabela − acordo) / mensalidade. Bolsa continua 0/50/100. Nos dois modos dá para incluir, renomear e excluir séries. O nome é único no ano (renomear vale para os dois). Excluir tira só o modo atual. Internato segue editando Educ., Pens. e o valor das acomodações; Escola edita a mensalidade (> 0) | Decisão do usuário |

## 8. Como atualizar esta memória

1. Nova decisão → adicionar linha na §7 com data real (dd/MM/aaaa) e tipo.
2. Pergunta respondida → mover para §7 e remover da §6; atualizar RULES, TRD e TASKS.
3. Nova armadilha descoberta → adicionar em "Armadilhas vigentes".
4. Nunca registrar dados pessoais de alunos neste arquivo.

## Diário

- 2026-12-27 [docs] Auditoria contra o código da 1.1.1 e migração para o layout por área (ADR 0001). Pendências em T-043 a T-049.
