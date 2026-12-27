# Calculadora de Desconto

Antes de codar, leia docs/work/handoff.md (se existir) e docs/INDEX.md, e só o doc que ele indicar.
Ao parar ou terminar, reescreva docs/work/handoff.md.
docs/ é referência, não ordem: não execute runbook nem retome plano sem pedido explícito.
Docs: layout novo · Tipo: app desktop · Módulos: nenhum

## Código
- `src/CalculadoraDesconto.Core`: domínio puro, sem WPF, SQLite ou `System.IO`.
- `src/CalculadoraDesconto.Data`: SQLite, migrações, seed e backup.
- `src/CalculadoraDesconto.App`: WPF/MVVM, só Windows.
- `tests/CalculadoraDesconto.Tests`: xUnit (`dotnet test`).

## README

Se a mudança alterar o que o projeto faz ou como se instala e roda, atualize o README.md da raiz na mesma mudança.
