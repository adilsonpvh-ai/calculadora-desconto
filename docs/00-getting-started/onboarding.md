# ONBOARDING — Comece aqui

> Duas partes: (A) para quem vai desenvolver, (B) para quem vai usar o app. Itens de ferramenta e telas são **Decisão proposta**; as regras vêm da planilha.

# Parte A — Novo desenvolvedor

## A.1 Entenda o projeto em 15 minutos

| Minuto | Ação |
|---|---|
| 0–3 | Leia o resumo e as fórmulas em [01-MEMORY.md](01-MEMORY.md) §1–§2 |
| 3–6 | Leia o problema e os requisitos em [02-PRD.md](02-PRD.md) §1–§4 |
| 6–9 | Leia as regras RN-01…RN-16 em [03-RULES.md](03-RULES.md) |
| 9–12 | Veja a arquitetura em [05-ARCHITECTURE.md](05-ARCHITECTURE.md) e as tabelas em [06-DATABASE.md](06-DATABASE.md) |
| 12–15 | Rode os testes (ver A.3) e abra os casos TC-01…TC-10 em [12-QUALITY.md](12-QUALITY.md) |

## A.2 Ordem de leitura dos 14 documentos

1. [01-MEMORY.md](01-MEMORY.md) → 2. [02-PRD.md](02-PRD.md) → 3. [03-RULES.md](03-RULES.md) → 4. [04-TRD.md](04-TRD.md) → 5. [05-ARCHITECTURE.md](05-ARCHITECTURE.md) → 6. [06-DATABASE.md](06-DATABASE.md) → 7. [07-FLOW.md](07-FLOW.md) → 8. [08-DESIGN-SYSTEM.md](08-DESIGN-SYSTEM.md) → 9. [09-SETUP.md](09-SETUP.md) → 10. [10-PLAN.md](10-PLAN.md) → 11. [11-TASKS.md](11-TASKS.md) → 12. [12-QUALITY.md](12-QUALITY.md) → 13. [13-SECURITY.md](13-SECURITY.md) → 14. [14-ONBOARDING.md](14-ONBOARDING.md).

## A.3 Rodar o projeto

```powershell
git clone https://github.com/adilsonpvh-ai/calculadora-desconto.git
cd calculadora-desconto
dotnet restore
dotnet test
dotnet run --project src/CalculadoraDesconto.App
```

Pré-requisitos e criação da solução do zero estão em [09-SETUP.md](09-SETUP.md). A solução base já existe (ver "Status do código-base" em [11-TASKS.md](11-TASKS.md)); o App WPF só executa no Windows.

## A.4 Primeiro commit

1. Crie uma branch: `git checkout -b feat/t-013-descontocalculator`.
2. Escolha uma tarefa de [11-TASKS.md](11-TASKS.md) cujas dependências estejam concluídas.
3. Escreva primeiro o teste com um caso de [12-QUALITY.md](12-QUALITY.md) (TC-01 é o mais simples).
4. Faça o teste passar e rode `dotnet test`.
5. Commit no padrão: `feat(dominio): calcula valor de tabela e desconto (T-013)`.
6. Marque a tarefa em 11-TASKS.md e, se tomou uma decisão, registre em [01-MEMORY.md](01-MEMORY.md) §7.

## A.5 Checklist do primeiro dia

- [ ] Li MEMORY e RULES
- [ ] Entendi que o denominador do desconto é a **acomodação** no Internato (Q-07) e a **mensalidade** na Escola (D-22)
- [ ] Sei que desconto 0% é **válido** (Q-01)
- [ ] `dotnet test` passa
- [ ] Sei onde fica o banco: `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`
- [ ] Sei que não há perguntas em aberto (MEMORY §6)

# Parte B — Guia rápido do usuário final

## B.1 Abrir o programa

Dê duplo clique em `CalculadoraDesconto.exe`. Não precisa do Excel nem de internet. Na primeira vez, o programa cria seus dados com o ano letivo igual ao ano do computador, sem perguntar.

## B.2 Fazer uma simulação

| Passo | O que fazer |
|---|---|
| 1 | Escolha o **Modo**: Internato ou Escola |
| 2 | Escolha a **Série** (na primeira instalação: Internato 5º a 3º E.M; Escola 1º a 3º E.M) |
| 3 | Escolha a **Bolsa** (0%, 50% ou 100%) |
| 4 | Só no Internato: escolha a **Acomodação** (Básico, VIP 1 ou VIP 2) |
| 5 | Digite o **Valor Acordo**, por exemplo `2179,02` |
| 6 | Leia **Acomd. + Educacional** (na Escola, **Mensalidade com bolsa**), **%Desconto Aplicado** e a mensagem colorida |

Exemplo: 5º, bolsa 0%, Básico, acordo 2.179,02 → tabela R$ 2.206,00, desconto −1,56%, mensagem verde "Parabéns, Desconto correto!".

Exemplo da Escola: mensalidade R$ 450,00, bolsa 0%, acordo 400,00 → tabela R$ 450,00, desconto −11,11%.

## B.3 Entenda as mensagens

| Mensagem | Significado | O que fazer |
|---|---|---|
| Parabéns, Desconto correto! (verde) | O acordo é menor que o valor de tabela | Pode seguir |
| Sem desconto aplicado (neutro) | O acordo é exatamente igual ao valor de tabela (0%). É válido | Pode seguir, se for essa a intenção |
| Desconto não pode ser Positivo, Favor Corrigir! (vermelho) | O acordo é **maior** que o valor de tabela | Corrija o Valor Acordo |

## B.4 Outras telas (quando disponíveis)

- **Editar preços:** escolha o modo. No Internato você altera Educ., Pens. e acomodações; na Escola, a mensalidade. Os dois modos incluem, renomeiam e excluem séries: **Incluir** e **Excluir** gravam na hora (Cancelar não desfaz); preços e nomes editados só valem depois de **Salvar**. O programa faz backup antes de gravar. Para outro ano letivo, escolha o ano ou crie um novo: os preços são copiados do ano que está na tela, e o histórico antigo não muda.
- **Histórico:** consulte simulações salvas, filtre por data, série ou acomodação, e exporte em CSV.
- **Tema:** Sistema, Claro ou Escuro, no canto superior.

## B.5 Atalhos

`Ctrl+L` limpar · `Ctrl+S` salvar no histórico · `Ctrl+H` abrir histórico · `Ctrl+P` editar preços · `Tab` próximo campo.

## B.6 Problemas comuns

| Sintoma | Causa provável | Solução |
|---|---|---|
| Windows avisa "O Windows protegeu o computador" | Executável sem assinatura (até a Fase 4) | Clique em "Mais informações" → "Executar assim mesmo", se o arquivo veio de fonte confiável |
| Valor Acordo não aceita o número | Formato inválido ou valor zero | Use vírgula decimal, ex.: `2179,02`; ponto decimal vira vírgula sozinho |
| Preços parecem antigos | Tabela não atualizada para o ano | Abra Editar preços |
