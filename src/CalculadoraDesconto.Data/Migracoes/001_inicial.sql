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
    valido                INTEGER NOT NULL CHECK (valido IN (0, 1))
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
