> Fonte: este arquivo.

# TASKS — Backlog

> Prioridade: **A** alta, **M** média, **B** baixa. Estimativa (Decisão proposta, relativa, 1 dev): **P** ≈ até 2 h · **M** ≈ meio dia · **G** ≈ 1 dia. Dependências por ID. Fases em [PLAN](plano.md); regras em [RULES](../product/rules.md); casos TC em [QUALITY](../operations/quality.md).

## Fase 0 — Decisões pendentes com o usuário

- [x] **T-001** (A, P) Q-01: desconto exatamente 0% é válido? **Resolvida 27/10/2026: SIM** (válido se Desconto% ≤ 0; mensagem neutra "Sem desconto aplicado"). Registrada em MEMORY §7 (D-10) e RN-07; parâmetro `desconto_zero_valido` removido.
- [x] **T-002** (M, P) Q-02: usar Externato e séries 1º–4º? **Resolvida 27/10/2026: NÃO — seguir a planilha.** Externato e 1º–4º fora do escopo; possível evolução futura.
- [x] **T-003** (A, P) Q-03: preços variam por ano letivo? Qual ano inicial? **Resolvida 27/10/2026: SIM.** Seed = ano corrente do PC, sem perguntar. Outro ano copia os preços (T-027).
- [x] **T-004** (M, P) Q-04: guardar nome do aluno? **Resolvida 27/10/2026: NÃO.** T-035 não se aplica.
- [x] **T-005** (B, P) Q-05: exportar só CSV, também PDF, ou nada? **Resolvida 27/10/2026: só CSV.**
- [x] **T-006** (M, P) Q-06: cálculo N29:S31 vira função? **Resolvida 27/10/2026: NÃO.**
- [x] **T-007** (A, P) Q-07: confirmar que o denominador é o preço da acomodação. **Resolvida 27/10/2026: confirmado, seguir a planilha** (Internato).
- [x] **T-008** (M, P) Q-08: existe limite mínimo/máximo de desconto (o % pode passar de −100%)? **Resolvida 27/10/2026: sem limite.**
- [x] **T-009** (B, P) Q-09: "Pens." de Dados e "Básico" (ambos 1726) devem ser mantidos separados? **Resolvida 27/10/2026: SIM, separados.**
- [x] **T-010** (M, P) Q-10: quem edita preços; precisa de senha? **Resolvida 27/10/2026: sem senha.** Quem usa o computador pode editar.

## Fase 1 — MVP calculadora

- [x] **T-011** (A, M) Criar solução, projetos e referências conforme SETUP §2. *Dep.:* —. *Aceite:* `dotnet build` e `dotnet test` verdes.
- [x] **T-012** (A, P) Criar `EntradaSimulacao`, `ResultadoSimulacao`, `StatusDesconto`. *Dep.:* T-011. *Aceite:* tipos conforme TRD §5.
- [x] **T-013** (A, M) Implementar `DescontoCalculator.Calcular` (RN-01…RN-05, RN-12). *Dep.:* T-012, T-007. *Aceite:* TC-01…TC-10 passam.
- [ ] **T-014** (A, M) Testes de paridade + conferência no Excel dos 10 casos (TC-01…TC-10) pelo usuário. *Dep.:* T-013. *Aceite:* 0 divergências. *Testes automatizados e `tools/verifica_casos.py` cobrem os números; a conferência lado a lado no Excel fica com o usuário.*
- [x] **T-015** (A, G) Tela principal (wireframe do DESIGN-SYSTEM §6). *Dep.:* T-011. *Aceite:* campos e cartão de resultado visíveis.
- [x] **T-016** (A, M) `MainViewModel` com recálculo automático (RF-08). *Dep.:* T-013, T-015. *Aceite:* alterar qualquer campo atualiza resultado.
- [x] **T-017** (A, M) Conversores e `CampoMonetario` pt-BR (aceita `2179,02` e `2.179,02`). *Dep.:* T-015. *Aceite:* RN-11 e testes de borda de QUALITY §8.
- [x] **T-018** (A, P) `BannerValidacao` com textos da planilha e neutro para zero (RN-06, RN-07). *Dep.:* T-016, T-001. *Aceite:* CA-04. *Validado nesta máquina: 5º, 0%, Básico, 2.179,02 mostra o banner verde.*
- [x] **T-019** (M, M) Temas claro/escuro com tokens e script de contraste AA. *Dep.:* T-015. *Aceite:* CA-07.
- [x] **T-020** (A, P) Publicar `.exe` único e executar. *Dep.:* T-016. *Aceite:* CA-05 em máquina de desenvolvimento. Publicado em `dist\CalculadoraDesconto.exe` e executado nesta máquina.
- [x] **T-042** (M, P) Preços do MVP lidos de seed embutido (somente leitura). *Dep.:* T-011. *Aceite:* nenhum preço fixo no código (CD-10).

## Fase 2 — Persistência e edição de tabelas

- [x] **T-021** (A, M) Migração 001 (DDL de DATABASE §4) e `schema_versao`. *Dep.:* T-011. *Aceite:* banco criado em memória e em arquivo.
- [x] **T-022** (A, P) `BancoLocal`: caminho em `%LOCALAPPDATA%`, `PRAGMA foreign_keys`, `integrity_check`. *Dep.:* T-021. *Aceite:* fluxo FLOW §4.
- [x] **T-023** (A, M) Seed da planilha com `:ano_letivo`. *Dep.:* T-021, T-003. *Aceite:* conferência de SETUP §6.
- [x] **T-024** (A, M) `PrecosRepository`, `ParametroRepository`. *Dep.:* T-022. *Aceite:* leitura de séries/acomodações/bolsas.
- [x] **T-025** (A, G) Tela Editar preços. *Dep.:* T-024, T-010. *Aceite:* FLOW §3; valor alterado reflete no cálculo.
- [x] **T-026** (A, P) Validação de edição (≥ 0; acomodação > 0). *Dep.:* T-025. *Aceite:* célula inválida bloqueia Salvar.
- [x] **T-027** (M, M) Seleção/criação de ano letivo. *Dep.:* T-024, T-003. *Aceite:* copiar preços do ano anterior.
- [x] **T-028** (A, M) Backup automático e restauração do `.db`. *Dep.:* T-022. *Aceite:* restaurar devolve valores anteriores.
- [x] **T-029** (A, M) Testes de integração dos repositórios. *Dep.:* T-024. *Aceite:* verdes em SQLite `:memory:`.

## Fase 3 — Histórico e exportação CSV

- [x] **T-030** (M, M) Botão "Salvar no histórico" gravando snapshot (RN-15). *Dep.:* T-024, T-016. *Aceite:* linha em `simulacao`.
- [x] **T-031** (M, G) Tela Histórico paginada. *Dep.:* T-030. *Aceite:* DESIGN-SYSTEM §5.
- [x] **T-032** (B, M) Filtros por data, série e acomodação. *Dep.:* T-031. A paginação e o CSV usam o mesmo filtro.
- [x] **T-033** (M, M) Exportar CSV (UTF-8 com BOM, `;`, vírgula decimal). *Dep.:* T-031, T-005. *Aceite:* abre corretamente no Excel.
- [x] **T-034** (B, P) Excluir simulações com confirmação. *Dep.:* T-031.
- [x] **T-035** (B, G) *(Condicional a T-004 = sim)* Campo nome do aluno + medidas LGPD. **Não se aplica:** T-004 = não.

## Fase 4 — Instalador e assinatura

- [x] **T-036** (M, P) Ícone, versão e metadados do `.exe`. *Dep.:* T-020. Versão 1.0.0, produto "Calculadora de Desconto".
- [x] **T-037** (B, M) Instalador opcional (Inno Setup ou MSIX). *Dep.:* T-036. *Aceite:* instala/desinstala sem apagar `dados.db`. Saída: `dist\CalculadoraDesconto-Setup.exe`.
- [ ] **T-038** (M, M) Assinatura de código e verificação (`signtool verify`). *Dep.:* T-036. *Aceite:* assinatura válida. Sem certificado neste ciclo.
- [x] **T-039** (M, P) SBOM e `dotnet list package --vulnerable --include-transitive`. *Dep.:* T-021. SBOM em `dist\sbom.cdx.json`. Nenhuma vulnerabilidade alta com `Microsoft.Data.Sqlite` 8.0.33.
- [x] **T-040** (M, M) Manual do usuário (ONBOARDING Parte B) e CHANGELOG. *Dep.:* T-031.
- [ ] **T-041** (A, M) Teste em Windows 10 e 11 limpos (checklist de QUALITY §6). *Dep.:* T-020. *Aceite:* checklist 100%. Nesta máquina: cálculo, seed, histórico e instalador. Windows 10 limpo e Windows 11 limpo continuam pendentes.

## Pendências da auditoria de docs (27/12/2026)

- [ ] **T-043** (B, M) Reabrir simulação do histórico na calculadora (FLOW §5). Descrito no doc, não existe no código. *Alternativa:* decidir retirar do FLOW.
- [ ] **T-044** (M, M) Botões "Fazer backup agora" e "Restaurar" (SECURITY §4). Hoje o backup é só automático e a restauração só aparece com banco corrompido.
- [ ] **T-045** (B, P) Mostrar a versão em "Sobre" (SECURITY §7).
- [ ] **T-046** (M, P) A confirmação de "Excluir série" deve avisar que a exclusão grava na hora e que Cancelar não desfaz.
- [ ] **T-047** (B, P) `build.yml` roda também em push só de documentação. Filtrar `docs/**` e `*.md` (`paths-ignore`).
- [ ] **T-048** (B, P) Refazer `docs/imagens/calculadora.png`: falta o campo Modo e os valores (R$ 2.480,00 / −15,05%) diferem do exemplo dos docs.
- [ ] **T-049** (B, M) Criar `product/design.md` (telas, estados, acessibilidade). Hoje está em `product/design-system.md` §6–7 e `architecture/fluxos.md` §6.

## Status do código-base (27/10/2026)

`dotnet test -c Release` passou (80 testes) nesta máquina Windows. O `.exe` único foi publicado e executado: o caso 5º / 0% / Básico / 2.179,02 mostrou o banner verde e gravou tabela 220600 centavos e desconto −156 bp. O instalador instala e desinstala sem alterar `dados.db`. Pendentes: T-014 (conferência no Excel, com você), T-038 (assinatura, sem certificado) e T-041 (Windows 10 e 11 limpos).

## Resumo

| Fase | Tarefas | Observação |
|---|---|---|
| 0 | T-001…T-010 | Decisões resolvidas em 27/10/2026 |
| 1 | T-011…T-020, T-042 | MVP |
| 2 | T-021…T-029 | Persistência |
| 3 | T-030…T-035 | Histórico (opcional) |
| 4 | T-036…T-041 | Distribuição |
