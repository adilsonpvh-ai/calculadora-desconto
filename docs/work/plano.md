# PLAN — Plano em fases

> Fases e prazos são **Decisão proposta**. Durações são **estimativas relativas** para 1 desenvolvedor, sem datas de calendário (nenhuma data foi definida pelo usuário). Detalhe das tarefas em [tasks.md](tasks.md).

## 1. Visão geral

```mermaid
flowchart LR
    F0["Fase 0 - Decisões"] --> F1["Fase 1 - MVP calculadora"]
    F1 --> F2["Fase 2 - Persistência e edição de preços"]
    F2 --> F3["Fase 3 - Histórico e CSV"]
    F3 --> F4["Fase 4 - Instalador e assinatura"]
```

| Fase | Entrega | Duração estimada | Depende de |
|---|---|---|---|
| 0 | Perguntas Q-01…Q-10 respondidas | 1–2 dias úteis (depende do usuário) | — |
| 1 | MVP: calculadora funcional em `.exe` único | 3–5 dias úteis | Q-01 e Q-07 (resolvidas em 27/10/2026) |
| 2 | SQLite, seed, edição de preços, ano letivo, backup | 4–6 dias úteis | Fase 1, Q-03, Q-09, Q-10 |
| 3 | Histórico, filtros, exportação CSV | 3–4 dias úteis | Fase 2, Q-04, Q-05 |
| 4 | Instalador, assinatura, SBOM, manual | 3–5 dias úteis | Fase 3 |

Total estimado: 14–22 dias úteis de trabalho efetivo. As faixas não incluem tempo de espera por respostas do usuário.

## 2. Fase 0 — Decisões

- **Objetivo:** remover dúvidas que mudam regra ou modelo.
- **Entregas:** respostas registradas em [memory.md](memory.md) §7 e [rules.md](../product/rules.md).
- **Prioridade:** Q-01…Q-10 **resolvidas em 27/10/2026** (ver MEMORY §7).
- **Saída:** se o usuário não responder, seguir com as Decisões propostas e sinalizar nos documentos.

## 3. Fase 1 — MVP calculadora

| Marco | Critério de saída |
|---|---|
| M1.1 Solução criada | `dotnet build` e `dotnet test` verdes |
| M1.2 `DescontoCalculator` | TC-01…TC-10 passando (feito no Linux em 27/10/2026) |
| M1.3 Tela principal | Wireframe do [DESIGN-SYSTEM](../product/design-system.md) implementado, tema claro/escuro |
| M1.4 `.exe` único | Executa em Windows sem .NET e sem Excel |

Neste ponto os preços ainda ficam em um arquivo de seed embutido (somente leitura).

## 4. Fase 2 — Persistência e edição de tabelas

| Marco | Critério de saída |
|---|---|
| M2.1 Banco e migração 001 | `dados.db` criado na 1ª execução com seed idêntico à planilha |
| M2.2 Repositórios | Testes de integração verdes |
| M2.3 Tela Editar preços | Alterar um valor altera o cálculo sem reiniciar |
| M2.4 Backup/restauração | Restaurar backup devolve valores anteriores |

## 5. Fase 3 — Histórico e exportação CSV

| Marco | Critério de saída |
|---|---|
| M3.1 Salvar simulação | Registro com snapshot de valores |
| M3.2 Tela Histórico | Lista paginada com filtros |
| M3.3 CSV | Arquivo abre no Excel com acentos e vírgulas corretos |
| M3.4 Nome do aluno | Não se aplica (Q-04: não guardar) |

## 6. Fase 4 — Instalador e assinatura

| Marco | Critério de saída |
|---|---|
| M4.1 Metadados e ícone | Versão e nome corretos nas propriedades do `.exe` |
| M4.2 Instalador (opcional) | Instala e desinstala sem apagar `dados.db` sem confirmação |
| M4.3 Assinatura de código | SmartScreen sem alerta crítico (reputação pode levar tempo) |
| M4.4 SBOM e vulnerabilidades | `dotnet list package --vulnerable` sem pendências altas |
| M4.5 Teste em máquina limpa | Win10 e Win11 conforme checklist de [QUALITY](../operations/quality.md) |

## 7. Riscos

| ID | Risco | Prob. | Impacto | Mitigação |
|---|---|---|---|---|
| R-01 | ~~Regra do desconto 0 mal interpretada~~ (resolvido: Q-01, 0% é válido) | Baixa | Médio | Testes TC-07 e TC-08 |
| R-02 | Implementar denominador errado (total em vez de acomodação) | Média | Alto | Testes de paridade TC-01…TC-10 |
| R-03 | Preços da planilha mudarem durante o projeto | Média | Médio | Edição de preços (Fase 2) e `ano_letivo` |
| R-04 | SmartScreen bloqueia o `.exe` sem assinatura | Alta | Médio | Orientação no ONBOARDING; assinatura na Fase 4 |
| R-05 | Single-file com WPF/SQLite falha em máquina limpa | Baixa | Alto | `IncludeNativeLibrariesForSelfExtract`; teste T-041 |
| R-06 | Escopo crescer (PDF, nome do aluno) | Média | Médio | PDF fora (Q-05: só CSV); nome fora (Q-04). Externato/1º–4º entraram pelo modo Escola (D-22) |
| R-07 | Perda do `.db` | Baixa | Alto | Backup automático e restauração |
| R-08 | Dados pessoais de alunos sem proteção | Baixa | Alto | Q-04 resolvida: o sistema não guarda nome |

## 8. Critérios de avanço entre fases

1. Todas as tarefas da fase concluídas ou explicitamente adiadas em tasks.md.
2. Definição de pronto de [QUALITY](../operations/quality.md) atendida.
3. Documentos atualizados (MEMORY, RULES, TRD, DATABASE quando afetados).
