# FLOW — Fluxos do sistema

> Diagramas em Mermaid. Regras de negócio vêm da planilha (G9, G11, H11); o fluxo de telas e de primeira execução é **Decisão proposta**. Ver [RULES](../product/rules.md) e [TRD](trd.md).

## 1. Cálculo (fluxo principal)

```mermaid
flowchart TD
    A([Usuário altera um campo]) --> B{Série e Bolsa escolhidas? No Internato, também Acomodação}
    B -- Não --> L[Limpar resultado]
    B -- Sim --> C{Valor Acordo maior que zero?}
    C -- Não --> E["Mostrar erro: Informe o Valor Acordo"]
    C -- Sim --> M{Modo?}
    M -- Internato --> D["Buscar Educ. internato da série e valor da acomodação"]
    D --> F["ValorTabela = Acomodação + Educ x (1 - Bolsa)"]
    F --> G["Desconto = -(ValorTabela - Acordo) / Acomodação"]
    M -- Escola --> N["Buscar mensalidade da série"]
    N --> O["ValorTabela = Mensalidade x (1 - Bolsa)"]
    O --> P["Desconto = -(ValorTabela - Acordo) / Mensalidade"]
    G --> H[Exibir ValorTabela e Desconto com 2 casas]
    P --> H
    H --> V([Ir para validação])
```

## 2. Validação do desconto

```mermaid
flowchart TD
    V([Desconto calculado]) --> Q{Desconto menor que zero?}
    Q -- Sim --> OK["Banner verde: Parabéns, Desconto correto!"]
    Q -- Não --> Z{Desconto igual a zero?}
    Z -- Sim --> AV["Banner neutro: Sem desconto aplicado (válido, Q-01)"]
    Z -- Não --> ERR["Banner vermelho: Desconto não pode ser Positivo, Favor Corrigir!"]
    OK --> S{Usuário clica em Salvar?}
    AV --> S
    ERR --> S
    S -- Sim --> R["Gravar snapshot em simulacao"]
    S -- Não --> FIM([Fim])
    R --> FIM
```

**Q-01 resolvida:** o acordo é válido se `Desconto% <= 0`. Desconto exatamente 0 mostra o banner neutro "Sem desconto aplicado" (válido); só `Desconto% > 0` é erro.

## 3. Edição de tabelas de preços

```mermaid
flowchart TD
    A([Abrir Editar preços]) --> B["Carregar séries do modo, acomodações (Internato) e ano letivo ativo"]
    B --> C[Usuário edita valores na grade]
    C --> D{Valores válidos e nomes únicos?}
    D -- Não --> E[Marcar célula inválida e bloquear Salvar]
    E --> C
    D -- Sim --> F[Clicar em Salvar]
    F --> G["Copiar dados.db para backup"]
    G --> H["UPDATE em transação"]
    H --> I{Gravou com sucesso?}
    I -- Não --> J["Reverter, restaurar valores e avisar"]
    I -- Sim --> K[Recarregar cache de preços]
    K --> M([Calculadora recalcula])
    J --> C
```

A validade segue RULES §1.5: Educ. e Pens. ≥ 0; acomodação e mensalidade > 0. **Incluir** e **Excluir** série fazem backup e gravam na hora, sem passar pelo botão Salvar.

O ano letivo ativo aparece na mesma tela. Trocar o ano grava `ano_letivo_ativo` e recarrega a grade. "Criar ano" copia série e acomodação do ano exibido e não copia simulações (Q-03).

## 4. Primeira execução

```mermaid
flowchart TD
    A([Abrir CalculadoraDesconto.exe]) --> B{Existe dados.db em LOCALAPPDATA?}
    B -- Sim --> C["Executar integrity_check"]
    C --> D{Banco íntegro?}
    D -- Não --> R["Oferecer restaurar backup ou recriar com seed"]
    D -- Sim --> M["Aplicar migrações pendentes"]
    B -- Não --> N["Criar pasta e banco"]
    N --> O["Usar o ano corrente do PC, sem perguntar (Q-03)"]
    O --> P["Aplicar DDL v1 e seed da planilha"]
    P --> M
    R --> M
    M --> T["Carregar tema e preços"]
    T --> U([Mostrar tela principal])
```

## 5. Histórico e exportação (opcional, Fase 3)

```mermaid
flowchart LR
    A[Tela Histórico] --> B[Filtrar por data, série ou acomodação]
    B --> C[Lista paginada]
    C --> D{Ação}
    D -- Exportar --> E["Escolher destino e gravar CSV UTF-8 com BOM, separador ponto e vírgula"]
    D -- Excluir --> F["Confirmar e apagar linhas selecionadas"]
    D -- Reabrir --> G["Preencher a calculadora com os campos da simulação"]
```

## 6. Tabela de estados da tela principal

| Estado | Condição | Resultado | Banner |
|---|---|---|---|
| Vazio | Série ou Bolsa vazia (Internato: também Acomodação) | "—" | oculto |
| Acordo ausente | Valor Acordo vazio ou ≤ 0 | "—" | erro de campo |
| Desconto | Desconto < 0 | tabela e % | verde |
| Zero | Desconto = 0 | tabela e 0,00% | neutro "Sem desconto aplicado" (válido) |
| Acréscimo | Desconto > 0 | tabela e % positivo | vermelho |

## 7. Exemplo percorrido

Internato: 5º, 0%, Básico, 2.179,02 → tabela 1726 + 480 = 2206 → desconto −(2206 − 2179,02)/1726 = −1,56% → menor que zero → banner verde "Parabéns, Desconto correto!".

Escola: mensalidade 450, bolsa 0%, acordo 400 → tabela 450 → desconto −(450 − 400)/450 = −11,11% → banner verde.
