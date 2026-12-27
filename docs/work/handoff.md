# Handoff · Calculadora de Desconto
> Atualizado em 2026-12-27 por Claude Code · Branch: main · Último commit: 955fa37

## Estado
- Docs alinhados à 1.1.1 e no layout por área, na `main` local, ainda sem push.
- Correções da auditoria (10 itens) aplicadas e **sem commit**; 111 testes passam localmente. Versão continua 1.1.1.

## Próximo passo
1. Revisar (`git diff`) e decidir sobre o commit.
2. Depois, decidir sobre o push; ele dispara o `build.yml`.

## Bloqueios e decisões abertas
- Commit e push dependem de aprovação.
- [N] desatualizados, aguardando ok: `operations/security.md` §4 e `operations/runbooks/release.md` ainda dizem que ficam 10 backups (agora são 60).
- T-014 (conferência no Excel), T-038 (assinatura) e T-041 (Windows limpo) em [tasks.md](tasks.md).

## Como conferir
`dotnet test -c Release` (nesta máquina o SDK está em `%LOCALAPPDATA%\Microsoft\dotnet`, fora do PATH) e `python ~/.claude/skills/padrao-docs/scripts/docs_check.py .`
