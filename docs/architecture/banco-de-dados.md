# DATABASE — Armazenamento local (SQLite)

> Esquema simples, só para guardar valores. **Decisão proposta:** SQLite em arquivo único, sem servidor. Alternativa mais simples: um `dados.json` (ver §8). Valores de seed vêm da aba "Dados" da planilha.
> Ver: [TRD](trd.md) · [ARCHITECTURE](overview.md) · [SECURITY](../operations/security.md).

## 1. Localização e convenções

| Item | Valor |
|---|---|
| Arquivo | `%LOCALAPPDATA%\CalculadoraDesconto\dados.db` |
| Backups | `%LOCALAPPDATA%\CalculadoraDesconto\backup\dados-AAAAMMDD-HHmmss.db` |
| Driver | `Microsoft.Data.Sqlite` |
| Dinheiro | `INTEGER` em **centavos** (sufixo `_cent`): 1726,00 → `172600`. Evita `REAL` (ponto flutuante) |
| Percentual | `INTEGER` em centésimos de ponto percentual (sufixo `_bp`): 50% → `5000`; −1,56% → `-156` |
| Datas | `TEXT` ISO 8601 local, ex.: `2026-10-27T09:30:00` |
| Booleano | `INTEGER` 0/1 |
| Nomes | `snake_case`, sem acento, singular |

## 2. Diagrama de entidades

```mermaid
erDiagram
    SERIE {
        int id PK
        int ano_letivo
        text nome
    }
    ACOMODACAO {
        int id PK
        int ano_letivo
        text nome
    }
    BOLSA {
        int id PK
        int percentual_bp
    }
    PARAMETRO {
        text chave PK
        text valor
    }
    SIMULACAO {
        int id PK
        text data_hora
        int desconto_pct_bp
        text status
    }
    SERIE ||--o{ SIMULACAO : "copia valores"
    ACOMODACAO ||--o{ SIMULACAO : "copia valores"
    BOLSA ||--o{ SIMULACAO : "copia valores"
```

`SIMULACAO` **não usa chave estrangeira**: guarda uma cópia (snapshot) dos valores usados, para que mudar preços depois não altere o histórico (Decisão proposta).

## 3. Mapa planilha → banco

| Planilha | Tabela.coluna |
|---|---|
| Dados!F5:F16 (Série) | `serie.nome` |
| Dados!H (Educ. internato) | `serie.educ_internato_cent` |
| Dados!I (Pens.) | `serie.pens_internato_cent` (informativo; o cálculo usa `acomodacao`) |
| Dados!J (Educ+Pens) | view `vw_serie_internato.total_internato_cent` (não gravado) |
| Dados!K (Externato) | `serie.educ_externato_cent` — **mensalidade da Escola** (D-22, RN-16). Editável na tela de preços quando o modo é Escola. 1º–4º nascem só com este valor |
| Dados!F19:F21 (Bolsa) | `bolsa.percentual_bp` |
| Dados!F23:G25 (Acomodação) | `acomodacao.nome`, `acomodacao.valor_cent` |
| Calculadora!G6:G10 | `simulacao.serie`, `bolsa_bp`, `acomodacao`, `valor_acordo_cent` |
| Calculadora!G9 | `simulacao.valor_tabela_cent` |
| Calculadora!G11 | `simulacao.desconto_pct_bp` |
| Calculadora!H11 | `simulacao.status` (`Valido`, `Zero`, `Positivo`) e `simulacao.valido` (1 para `Valido` e `Zero`; 0 para `Positivo`) |

## 4. DDL — versão 1 (`Migracoes/001_inicial.sql`) e versão 2 (`002_modalidade.sql`)

`PRAGMA foreign_keys = ON` é executado em **cada conexão** pelo `BancoLocal.Abrir()` (dentro de transação o PRAGMA não tem efeito, por isso não está no script). Ajustes de 27/10/2026 em relação ao rascunho inicial (v1 ainda não distribuída): `simulacao` ganhou `status`; `desconto_zero_valido` saiu de `parametro` (Q-01: 0% é sempre válido).

```sql
CREATE TABLE schema_versao (
    versao      INTEGER NOT NULL PRIMARY KEY,
    aplicada_em TEXT    NOT NULL
);

CREATE TABLE serie (
    id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    ano_letivo          INTEGER NOT NULL,
    nome                TEXT    NOT NULL,
    ordem               INTEGER NOT NULL,
    educ_internato_cent INTEGER CHECK (educ_internato_cent IS NULL OR educ_internato_cent >= 0),
    pens_internato_cent INTEGER CHECK (pens_internato_cent IS NULL OR pens_internato_cent >= 0),
    educ_externato_cent INTEGER CHECK (educ_externato_cent IS NULL OR educ_externato_cent >= 0),
    UNIQUE (ano_letivo, nome),
    CHECK ((educ_internato_cent IS NULL) = (pens_internato_cent IS NULL))
);

CREATE TABLE acomodacao (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    ano_letivo  INTEGER NOT NULL,
    nome        TEXT    NOT NULL,
    ordem       INTEGER NOT NULL,
    valor_cent  INTEGER NOT NULL CHECK (valor_cent > 0),
    UNIQUE (ano_letivo, nome)
);

CREATE TABLE bolsa (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    rotulo        TEXT    NOT NULL UNIQUE,
    percentual_bp INTEGER NOT NULL UNIQUE CHECK (percentual_bp BETWEEN 0 AND 10000)
);

CREATE TABLE parametro (
    chave TEXT PRIMARY KEY,
    valor TEXT NOT NULL
);

CREATE TABLE simulacao (
    id                    INTEGER PRIMARY KEY AUTOINCREMENT,
    data_hora             TEXT    NOT NULL,
    ano_letivo            INTEGER NOT NULL,
    serie                 TEXT    NOT NULL,
    bolsa_bp              INTEGER NOT NULL CHECK (bolsa_bp BETWEEN 0 AND 10000),
    acomodacao            TEXT    NOT NULL,
    valor_educ_cent       INTEGER NOT NULL,
    valor_acomodacao_cent INTEGER NOT NULL CHECK (valor_acomodacao_cent > 0),
    valor_tabela_cent     INTEGER NOT NULL,
    valor_acordo_cent     INTEGER NOT NULL CHECK (valor_acordo_cent > 0),
    desconto_pct_bp       INTEGER NOT NULL,
    status                TEXT    NOT NULL CHECK (status IN ('Valido', 'Zero', 'Positivo')),
    valido                INTEGER NOT NULL CHECK (valido IN (0, 1))   -- 1 = Valido ou Zero
);

CREATE INDEX ix_simulacao_data_hora ON simulacao (data_hora DESC);
CREATE INDEX ix_simulacao_filtro    ON simulacao (ano_letivo, serie, acomodacao);

CREATE VIEW vw_serie_internato AS
SELECT id, ano_letivo, nome, ordem,
       educ_internato_cent,
       pens_internato_cent,
       educ_internato_cent + pens_internato_cent AS total_internato_cent
FROM serie
WHERE educ_internato_cent IS NOT NULL;

INSERT INTO schema_versao (versao, aplicada_em)
VALUES (1, strftime('%Y-%m-%dT%H:%M:%S', 'now', 'localtime'));
```

A versão 2 (`Migracoes/002_modalidade.sql`) recria `simulacao` e os dois índices. O que muda em relação ao DDL acima:

```sql
    modalidade            TEXT    NOT NULL CHECK (modalidade IN ('Internato', 'Escola')),  -- novo; linhas antigas ficam 'Internato'
    valor_acomodacao_cent INTEGER NOT NULL CHECK (valor_acomodacao_cent >= 0),             -- era > 0; a Escola grava 0
```

## 5. Seed inicial (valores exatos da planilha) — `Seed/seed_planilha.sql`

O app executa o seed na 1ª execução (banco sem bolsas/séries/acomodações), passando `:ano_letivo`. **Q-03 resolvida:** o ano corrente do computador, sem perguntar ao usuário. Um ano posterior é criado copiando `serie` e `acomodacao`; simulações não são copiadas. Séries 1º–4º não têm internato (`NULL`) e entram só na Escola. Valores em centavos. **D-22 (03/11/2026):** `educ_externato_cent` é a mensalidade da Escola e é editável. A tela "Editar preços" lista, no Internato, as séries com Educ. e Pens. e as acomodações; na Escola, as séries com mensalidade. Os dois modos incluem, renomeiam e excluem séries.

```sql
INSERT INTO bolsa (rotulo, percentual_bp) VALUES
    ('0%',   0),
    ('50%',  5000),
    ('100%', 10000);

INSERT INTO acomodacao (ano_letivo, nome, ordem, valor_cent) VALUES
    (:ano_letivo, 'Básico', 1, 172600),
    (:ano_letivo, 'VIP 1',  2, 198400),
    (:ano_letivo, 'VIP 2',  3, 224200);

INSERT INTO serie (ano_letivo, nome, ordem, educ_internato_cent, pens_internato_cent, educ_externato_cent) VALUES
    (:ano_letivo, '1º',     1,  NULL,  NULL,   45000),
    (:ano_letivo, '2º',     2,  NULL,  NULL,   45000),
    (:ano_letivo, '3º',     3,  NULL,  NULL,   45000),
    (:ano_letivo, '4º',     4,  NULL,  NULL,   45000),
    (:ano_letivo, '5º',     5,  48000, 172600, 45000),
    (:ano_letivo, '6º',     6,  48000, 172600, 48000),
    (:ano_letivo, '7º',     7,  48000, 172600, 48000),
    (:ano_letivo, '8º',     8,  48000, 172600, 48000),
    (:ano_letivo, '9º',     9,  48000, 172600, 48000),
    (:ano_letivo, '1º E.M', 10, 69800, 172600, 69800),
    (:ano_letivo, '2º E.M', 11, 69800, 172600, 69800),
    (:ano_letivo, '3º E.M', 12, 69800, 172600, 69800);

INSERT INTO parametro (chave, valor) VALUES
    ('ano_letivo_ativo', CAST(:ano_letivo AS TEXT)),
    ('tema',             'sistema');
```

Conferência: total internato 220600 (5º–9º) e 242400 (E.M), ou seja, R$ 2.206,00 e R$ 2.424,00.
## 6. Consultas principais

```sql
-- Séries do Internato
SELECT nome, educ_internato_cent FROM serie
WHERE ano_letivo = :ano AND educ_internato_cent IS NOT NULL ORDER BY ordem;

-- Séries da Escola (mensalidade)
SELECT nome, educ_externato_cent FROM serie
WHERE ano_letivo = :ano AND educ_externato_cent IS NOT NULL ORDER BY ordem;

SELECT * FROM simulacao ORDER BY data_hora DESC LIMIT :limite OFFSET :deslocamento;
```

## 7. Migrações, integridade e backup

| Tema | Regra |
|---|---|
| Versão | `schema_versao` guarda a última versão; scripts `001_inicial.sql`, `002_modalidade.sql` aplicados em ordem dentro de transação. A versão 2 recria `simulacao` com `modalidade` (`Internato` ou `Escola`; linhas antigas ficam `Internato`) e passa a aceitar `valor_acomodacao_cent >= 0` (Escola grava 0 e acomodação "—") |
| Chaves estrangeiras | `PRAGMA foreign_keys = ON` em toda conexão |
| Validação | `CHECK` no banco repete as regras (valores ≥ 0, bolsa 0–10000, acordo > 0) |
| Backup | Cópia do `.db` (API de backup do SQLite) ao abrir o app (se o arquivo mudou desde o último backup) e antes de salvar, incluir ou excluir preços e criar ano; manter os 60 últimos (implementado). Restauração: `BancoLocal.RestaurarUltimoBackup()` (preserva o arquivo ruim como `.corrompido-*`) |
| Integridade | `PRAGMA integrity_check` ao abrir; resultado diferente de `ok` ou erro `CORRUPT`/`NOTADB` dispara o fluxo de restauração; outros erros (arquivo travado, sem permissão) não |

## 8. Alternativa: JSON

Um único `dados.json` com `precos` (séries, acomodações, bolsas) e `simulacoes`. Vantagem: editável e simples. Desvantagens: sem consultas/filtros, risco de arquivo parcialmente gravado (mitigar com escrita em arquivo temporário e `File.Replace`). Escolher JSON apenas se o histórico for descartado. Q-05 ficou em CSV sobre SQLite; esta alternativa não foi adotada.
