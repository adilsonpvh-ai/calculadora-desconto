#!/usr/bin/env python3
"""Confere os casos de paridade (TC-xx) com aritmetica decimal exata, seguindo a planilha (so Internato).

Formulas (aba "Calculadora VIP 2"):
  Tabela   = Acomodacao + Educ*(1-Bolsa)            (G9)
  Desconto = -(Tabela - Acordo) / Acomodacao         (G11)
Valido se Desconto <= 0 (unica excecao a planilha, decidida pelo usuario: 0% e valido - Q-01).
Uso: python3 tools/verifica_casos.py
"""
from decimal import Decimal as D, ROUND_HALF_UP

EDUC_INT = {'5º': 480, '6º': 480, '7º': 480, '8º': 480, '9º': 480,
            '1º E.M': 698, '2º E.M': 698, '3º E.M': 698}
ACO = {'Básico': 1726, 'VIP 1': 1984, 'VIP 2': 2242}

# (id, serie, bolsa, acomodacao, acordo)
CASOS = [
    ("TC-01", "5º", "0", "Básico", "2179.02"),
    ("TC-02", "1º E.M", "0.5", "VIP 2", "2500"),
    ("TC-03", "6º", "0.5", "VIP 1", "2100"),
    ("TC-04", "7º", "1", "VIP 2", "2000"),
    ("TC-05", "1º E.M", "0", "VIP 2", "2500"),
    ("TC-06", "8º", "1", "Básico", "1500"),
    ("TC-07", "3º E.M", "1", "Básico", "1726"),
    ("TC-08", "9º", "0", "VIP 1", "2464"),
    ("TC-09", "5º", "0", "Básico", "2300"),
    ("TC-10", "2º E.M", "0.5", "Básico", "2000"),
]


def calcular(serie, bolsa, aco, acordo):
    b, ac = D(bolsa), D(acordo)
    e, p = D(EDUC_INT[serie]), D(ACO[aco])
    tabela = p + e * (1 - b)          # G9
    d = -(tabela - ac) / p            # G11: denominador = acomodacao (Q-07)
    st = "Válido" if d < 0 else ("Zero (válido, sem desconto)" if d == 0 else "Positivo (inválido)")
    return tabela, d, st


def br(x):
    s = f"{x:,.2f}"
    return s.replace(",", "X").replace(".", ",").replace("X", ".")


if __name__ == "__main__":
    for c in CASOS:
        t, d, st = calcular(*c[1:])
        pct = (d * 100).quantize(D('0.01'), ROUND_HALF_UP)
        print(f"| {c[0]} | {c[1]} | {int(D(c[2])*100)}% | {c[3]} | {br(D(c[4]))} | {br(t)} | {str(pct).replace('.', ',')}% | {st} |   frac6={d.quantize(D('0.000001'), ROUND_HALF_UP)}")
