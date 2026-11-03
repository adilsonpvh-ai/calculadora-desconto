CREATE TABLE simulacao_nova (
    id                    INTEGER PRIMARY KEY AUTOINCREMENT,
    data_hora             TEXT    NOT NULL,
    ano_letivo            INTEGER NOT NULL,
    modalidade            TEXT    NOT NULL CHECK (modalidade IN ('Internato', 'Escola')),
    serie                 TEXT    NOT NULL,
    bolsa_bp              INTEGER NOT NULL CHECK (bolsa_bp BETWEEN 0 AND 10000),
    acomodacao            TEXT    NOT NULL,
    valor_educ_cent       INTEGER NOT NULL,
    valor_acomodacao_cent INTEGER NOT NULL CHECK (valor_acomodacao_cent >= 0),
    valor_tabela_cent     INTEGER NOT NULL,
    valor_acordo_cent     INTEGER NOT NULL CHECK (valor_acordo_cent > 0),
    desconto_pct_bp       INTEGER NOT NULL,
    status                TEXT    NOT NULL CHECK (status IN ('Valido', 'Zero', 'Positivo')),
    valido                INTEGER NOT NULL CHECK (valido IN (0, 1))
);

INSERT INTO simulacao_nova (
    id, data_hora, ano_letivo, modalidade, serie, bolsa_bp, acomodacao,
    valor_educ_cent, valor_acomodacao_cent, valor_tabela_cent, valor_acordo_cent,
    desconto_pct_bp, status, valido)
SELECT
    id, data_hora, ano_letivo, 'Internato', serie, bolsa_bp, acomodacao,
    valor_educ_cent, valor_acomodacao_cent, valor_tabela_cent, valor_acordo_cent,
    desconto_pct_bp, status, valido
FROM simulacao;

DROP TABLE simulacao;
ALTER TABLE simulacao_nova RENAME TO simulacao;

CREATE INDEX ix_simulacao_data_hora ON simulacao (data_hora DESC);
CREATE INDEX ix_simulacao_filtro    ON simulacao (ano_letivo, serie, acomodacao);

INSERT INTO schema_versao (versao, aplicada_em)
VALUES (2, strftime('%Y-%m-%dT%H:%M:%S', 'now', 'localtime'));
