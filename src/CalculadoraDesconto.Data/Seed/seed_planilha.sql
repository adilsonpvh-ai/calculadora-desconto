-- Seed idêntico à aba "Dados" da planilha. Valores em centavos. Parâmetro: :ano_letivo
-- A calculadora usa só o Internato (séries com educ_internato_cent). As colunas de Externato e as séries 1º–4º
-- ficam apenas como dados de referência da aba Dados; nenhum cálculo as usa.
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
