# Changelog

## 1.1.1 — 2026-11-03

- Campos de dinheiro trocam apóstrofo e ponto decimal por vírgula sozinhos. `1200'` e `1200.50` passam a valer. O ponto de milhar (`2.179`) permanece.

## 1.1.0 — 2026-11-03

- Calculadora de Escola: tabela = mensalidade × (1 − bolsa); desconto sobre a mensalidade. Sem acomodação.
- Internato permanece com a fórmula da planilha.
- Editar preços inclui, renomeia e exclui séries nos dois modos. Renomear vale para os dois; excluir tira só o modo atual.
- Histórico e CSV mostram a modalidade. Simulações antigas ficam como Internato.

## 1.0.0 — 2026-10-27

Primeira versão usada no Windows.

- Calculadora com as fórmulas da planilha (só Internato, 5º a 3º E.M). Desconto 0% é válido.
- Preços em SQLite local, com backup antes de gravar e restauração.
- Edição de preços e ano letivo: o primeiro ano é o ano do computador; um ano novo copia os preços e não mexe no histórico.
- Histórico paginado, com filtro por data, série e acomodação, exclusão e exportação CSV.
- Tema claro, escuro ou do sistema.
- Instalador que não apaga `%LOCALAPPDATA%\CalculadoraDesconto\dados.db`.
- `Microsoft.Data.Sqlite` 8.0.33. Nenhuma vulnerabilidade alta conhecida nas dependências.
- Sem nome de aluno, sem PDF e sem senha para editar preços.
