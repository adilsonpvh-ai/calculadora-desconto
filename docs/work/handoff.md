# Handoff · Calculadora de Desconto
> Atualizado em 2026-12-27 por Claude Code · Branch: main · Último commit: a3a4f8a

## Estado
- Docs no layout por área e correções da auditoria (10 itens) na `main`, já em `origin/main`. Versão continua 1.1.1.
- 111 testes passaram localmente sobre o código de `a3a4f8a`. Não houve CI: os workflows `build` e `release` estão desativados no GitHub.

## Próximo passo
1. Decidir sobre o push do commit local dos docs.

## Bloqueios e decisões abertas
- Com o `release` desativado, uma tag `v*` não gera o instalador.
- T-014 (conferência no Excel), T-038 (assinatura) e T-041 (Windows limpo) em [tasks.md](tasks.md).

## Como conferir
`dotnet test -c Release` (nesta máquina o SDK está em `%LOCALAPPDATA%\Microsoft\dotnet`, fora do PATH) e `python ~/.claude/skills/padrao-docs/scripts/docs_check.py .`
