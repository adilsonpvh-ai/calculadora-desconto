# Handoff · Calculadora de Desconto
> Atualizado em 2026-12-27 por Claude Code · Branch: docs/reorganizacao · Último commit: 1fe4c26

## Estado
Docs alinhados à 1.1.1 e migrados para o layout por área. Tudo em commits locais na branch, sem merge nem push.

## Próximo passo
1. Revisar a branch (`git diff main --stat -M`) e decidir sobre o merge na `main`; o push dispara o `build.yml`.

## Bloqueios e decisões abertas
- Merge e push dependem de aprovação.
- T-014 (conferência no Excel), T-038 (assinatura) e T-041 (Windows limpo) em [tasks.md](tasks.md).

## Como conferir
`python ~/.claude/skills/padrao-docs/scripts/docs_check.py .`
