# 0001 · Documentação organizada por área
Status: Aceito
Data: 2026-12-27
Escopo: global

## Contexto
`docs/` tinha 14 arquivos numerados em ordem de leitura. Não havia índice por assunto, e parte deles não tinha acompanhado o modo Escola (1.1.0).

## Decisão
Usamos o layout por área (`00-getting-started`, `architecture`, `product`, `operations`, `work`) com `docs/INDEX.md` como roteador.

## Alternativas descartadas
- Manter a numeração: a ordem não diz onde mora cada assunto e o verificador não confere o núcleo.
- Reescrever os documentos: perderia o histórico; a mudança usou `git mv`.

## Consequências
Os nomes antigos (`01-MEMORY.md` a `14-ONBOARDING.md`) deixam de existir; `git log --follow` mostra o histórico. A numeração das seções foi mantida, então citações no código como `RULES §1.5` e `FLOW §4` continuam válidas.
