# PRD — Calculadora de Desconto Escolar (Desktop Windows)

> Documento de requisitos do produto. Fatos extraídos da planilha original são tratados como verdade; tudo o que é escolha de projeto está marcado como **Decisão proposta**.
> Última atualização: 27/12/2026 (D-22: Escola no produto). Documentos relacionados: [TRD](../architecture/trd.md) · [RULES](rules.md) · [TASKS](../work/tasks.md) · [MEMORY](../work/memory.md).

## 1. Problema

Hoje o cálculo do desconto escolar é feito em uma planilha Excel de 2 abas (**Dados** e **Calculadora VIP 2**). Isso exige abrir o Excel, depende de fórmulas `VLOOKUP`/`IFS` (Excel 2019+), não guarda histórico, não registra nome do aluno nem ano letivo, e qualquer edição acidental de célula quebra a fórmula.

**Objetivo do produto:** um executável (`.exe`) para Windows, que funciona **offline e sem o Excel**, reproduz exatamente os cálculos da planilha e guarda localmente apenas valores (tabelas de preços e, opcionalmente, histórico de simulações).

## 2. Usuários

| Perfil | Descrição | Necessidade principal |
|---|---|---|
| Atendimento / Secretaria (principal) | Negocia o valor do acordo com a família | Informar série, bolsa, acomodação e valor do acordo e ver na hora o desconto e se está correto |
| Responsável pelos preços | Atualiza valores quando a tabela muda | Editar mensalidades e acomodações sem mexer em fórmulas |
| Dev / mantenedor | Mantém o sistema | Regras claras, testes de paridade com a planilha |

## 3. Objetivos e não objetivos

**Objetivos**
- Reproduzir 100% dos resultados da aba "Calculadora VIP 2" (valor de tabela, % desconto, mensagem de validação) no modo Internato.
- Calcular também o desconto da Escola, sobre a mensalidade (D-22, RN-16).
- Rodar com duplo clique, sem instalar Excel e sem internet.
- Permitir atualizar preços sem recompilar.
- (Opcional) guardar histórico das simulações e exportar em CSV.

**Não objetivos (versão atual)**
- Servidor, nuvem, contas de usuário, sincronização entre computadores.
- Emissão de boletos, contratos ou integração com sistema financeiro.
- Cálculo auxiliar N29:S31 como função separada (Q-06 resolvida: não).
- Nome do aluno no histórico (Q-04 resolvida: não).
- Exportação em PDF (Q-05 resolvida: só CSV).
- Senha para editar preços (Q-10 resolvida: não).

## 4. Requisitos funcionais

| ID | Requisito | Origem | Fase |
|---|---|---|---|
| RF-01 | Selecionar Série do modo atual, sem opção vazia. Seed: Internato 5º a 3º E.M; Escola 1º a 3º E.M | Planilha (lista G6) + D-22 | MVP |
| RF-02 | Selecionar Bolsa entre 0%, 50% e 100% | Planilha (lista G7) | MVP |
| RF-03 | No Internato, selecionar Acomodação entre Básico, VIP 1 e VIP 2 (a Escola não tem acomodação) | Planilha (lista G8) | MVP |
| RF-04 | Digitar Valor Acordo (formato pt-BR, ex.: 2.179,02) | Planilha (G10) | MVP |
| RF-05 | Calcular e exibir o valor de tabela. Internato ("Acomd. + Educacional") = Acomodação + Educ × (1 − Bolsa); Escola ("Mensalidade com bolsa") = Mensalidade × (1 − Bolsa) | Planilha (G9) + D-22 | MVP |
| RF-06 | Calcular e exibir "%Desconto Aplicado" = −(ValorTabela − ValorAcordo) / Acomodação no Internato (Q-07 confirmada) ou / Mensalidade na Escola | Planilha (G11) + D-22 | MVP |
| RF-07 | Exibir banner de validação: verde "Parabéns, Desconto correto!" (desconto < 0), neutro "Sem desconto aplicado" (desconto = 0, válido — Q-01, única exceção à planilha) e vermelho "Desconto não pode ser Positivo, Favor Corrigir!" (desconto > 0) | Planilha (H11) + Q-01 | MVP |
| RF-08 | Recalcular automaticamente a cada alteração de campo (sem botão obrigatório) | Decisão proposta | MVP |
| RF-09 | Tela para editar preços (Internato: Educ., Pens. e acomodações; Escola: mensalidade) | Decisão proposta + D-22 | Fase 2 |
| RF-10 | Seed inicial com os valores exatos da planilha | Decisão proposta | Fase 2 |
| RF-11 | Salvar simulação no histórico e consultar/filtrar | Decisão proposta (opcional) | Fase 3 |
| RF-12 | Exportar histórico para CSV | Decisão proposta (opcional) | Fase 3 |
| RF-13 | Alternar tema claro/escuro | Decisão proposta | MVP |
| RF-14 | Backup e restauração do arquivo `.db` | Decisão proposta | Fase 2 |
| RF-15 | Escolher o modo Internato ou Escola | D-22 | 1.1.0 |
| RF-16 | Incluir, renomear e excluir séries nos dois modos; o nome é único no ano | D-22 | 1.1.0 |

## 5. Requisitos não funcionais

| ID | Requisito | Meta |
|---|---|---|
| RNF-01 | Funcionamento offline, sem rede e sem telemetria | 100% das funções sem internet |
| RNF-02 | Executável único `win-x64`, self-contained | 1 arquivo `.exe` (mais o `.db` criado na 1ª execução) |
| RNF-03 | Precisão monetária | `decimal`, nunca `double`; 2 casas na exibição |
| RNF-04 | Tempo de resposta do cálculo | Percebido como instantâneo (< 100 ms) |
| RNF-05 | Localização | pt-BR (vírgula decimal, R$, datas dd/MM/aaaa) |
| RNF-06 | Acessibilidade | Contraste WCAG AA, uso completo por teclado |
| RNF-07 | Compatibilidade | Windows 10 e 11, 64 bits |
| RNF-08 | Paridade com a planilha | 0 divergências nos casos de teste de [QUALITY](../operations/quality.md) |

## 6. User stories

1. Como atendente, quero escolher série, bolsa e acomodação e digitar o valor do acordo para saber na hora o desconto aplicado.
2. Como atendente, quero ver um aviso vermelho quando o desconto for positivo (acordo acima da tabela) e um aviso neutro "Sem desconto aplicado" quando for exatamente 0%, para saber se posso fechar.
3. Como responsável pelos preços, quero editar a mensalidade educacional de uma série sem alterar fórmulas.
4. Como responsável, quero trocar os preços quando mudar o ano letivo, mantendo o histórico antigo intacto.
5. Como atendente, quero consultar simulações anteriores e exportá-las em CSV (opcional).

## 7. Métricas de sucesso

| Métrica | Meta |
|---|---|
| Paridade com a planilha nos casos de teste | 100% (TC-01…TC-10 do quality.md; TC-07 e TC-08 seguem a decisão Q-01) |
| Tempo para fazer uma simulação | Menor do que na planilha (abrir Excel + preencher) — medir informalmente com o usuário |
| Dependência do Excel | Zero |
| Erros de fórmula por edição acidental | Zero (fórmulas não são editáveis pelo usuário) |

## 8. Escopo

| MVP (Fase 1) | Futuro (Fases 2–4) |
|---|---|
| Calculadora com os 4 campos, resultado e validação, tema claro/escuro, `.exe` único | Edição de preços, SQLite, ano letivo, histórico, CSV, instalador e assinatura |

## 9. Perguntas

### 9.1 Resolvidas (27/10/2026)

| ID | Pergunta | Decisão do usuário | Impacto |
|---|---|---|---|
| Q-01 ✅ | Desconto exatamente 0% deve ser válido? | **Sim.** Regra: válido se `Desconto% <= 0`; só desconto positivo (acordo acima da tabela) é erro. Desconto 0 mostra a mensagem neutra "Sem desconto aplicado". O parâmetro `desconto_zero_valido` foi **removido** | RN-06, RN-07, TC-07, TC-08, FLOW |
| Q-07 ✅ | O denominador ser o preço da acomodação é intencional? | **Sim — seguir a planilha:** `Desconto% = −(ValorTabela − ValorAcordo) / ValorDaAcomodação` | RN-04 |
| Q-02 ✅ | Externato e séries 1º–4º entram na calculadora? | Em 27/10/2026: **não**. **Substituída por D-22 em 03/11/2026: sim**, no modo Escola (mensalidade da coluna Externato) | RN-08, RN-16, DATABASE |
| Q-03 ✅ | Preços mudam por ano letivo? Qual o ano inicial? | **Sim.** O seed da 1ª execução usa o ano corrente do PC, sem perguntar. Outro ano se cria em Editar preços, copiando série e acomodação | RN-13, T-027 |
| Q-04 ✅ | Incluir nome do aluno no histórico? | **Não.** T-035 não se aplica | SECURITY §5 |
| Q-05 ✅ | Exportação: CSV, PDF ou nada? | **Só CSV** | RF-12 |
| Q-06 ✅ | N29:S31 vira função? | **Não** | RN-14 |
| Q-08 ✅ | Existe limite mínimo/máximo de desconto? | **Sem limite.** O percentual pode passar de −100% | RN-05 |
| Q-09 ✅ | Pens. e Básico (ambos 1726) ficam separados? | **Sim**, colunas/tabelas separadas | DATABASE |
| Q-10 ✅ | Editar preços exige senha? | **Não.** Quem usa o computador pode editar | RULES §1.5 |

### 9.2 Em aberto

Nenhuma.

## 10. Anexo — análise da planilha

**Aba "Dados"**: mensalidade por série (Internato: Educ. e Pens.; Externato), bolsa (0, 0,5, 1) e acomodação (Básico 1726, VIP 1 1984, VIP 2 2242). Valores completos em [banco-de-dados.md](../architecture/banco-de-dados.md).

**Aba "Calculadora VIP 2"**: entradas Série, Bolsa, Acomodação, Valor Acordo; saídas G9, G11 e H11. Exemplo: 5º, bolsa 0, Básico, acordo 2179,02 → tabela 2206 → desconto −1,56%.

**Lacunas da planilha registradas**
- A calculadora da planilha só usa a coluna Internato; Externato e 1º–4º entram no sistema pelo modo Escola (D-22).
- A aba se chama "VIP 2", mas atende os 3 tipos de acomodação.
- O dropdown de Série tem uma opção vazia.
- Fórmulas dependem de `VLOOKUP`/`IFS` (Excel 2019+).
- Não há histórico, nome do aluno nem ano letivo.
- Células N29:S31 trazem um cálculo auxiliar não ligado à calculadora (Q-06: não vira função).
