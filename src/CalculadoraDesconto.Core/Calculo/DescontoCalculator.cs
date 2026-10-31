namespace CalculadoraDesconto.Core.Calculo;

/// <summary>
/// Cálculo puro (sem UI, banco ou I/O) do valor de tabela e do desconto, igual à aba "Calculadora VIP 2" (RT-07, CD-05).
/// Usa apenas <see cref="decimal"/>; sem arredondamentos intermediários (RN-12).
/// </summary>
public static class DescontoCalculator
{
    /// <exception cref="ArgumentOutOfRangeException">
    /// Bolsa fora de 0–1, educacional &lt; 0, acomodação ≤ 0 ou acordo ≤ 0.
    /// </exception>
    public static ResultadoSimulacao Calcular(EntradaSimulacao entrada)
    {
        ArgumentNullException.ThrowIfNull(entrada);
        Validar(entrada);

        // RN-01 (G9): a bolsa incide somente na parte Educacional (RN-02), nunca na acomodação.
        decimal valorTabela = entrada.ValorAcomodacao + entrada.EducInternato * (1m - entrada.Bolsa);

        // RN-04 (G11, Q-07 confirmada): o denominador é o preço da ACOMODAÇÃO, não o total.
        decimal desconto = -(valorTabela - entrada.ValorAcordo) / entrada.ValorAcomodacao;

        // RN-06 / RN-07 (Q-01): válido se Desconto% <= 0; zero = "sem desconto"; só positivo é erro.
        StatusDesconto status = desconto < 0m
            ? StatusDesconto.Valido
            : desconto == 0m ? StatusDesconto.Zero : StatusDesconto.Positivo;

        return new ResultadoSimulacao(valorTabela, desconto, status);
    }

    private static void Validar(EntradaSimulacao e)
    {
        if (e.Bolsa < 0m || e.Bolsa > 1m)
            throw new ArgumentOutOfRangeException(nameof(e), e.Bolsa, "Bolsa deve estar entre 0 e 1.");
        if (e.EducInternato < 0m)
            throw new ArgumentOutOfRangeException(nameof(e), e.EducInternato, "Educacional não pode ser negativo.");
        if (e.ValorAcomodacao <= 0m)
            throw new ArgumentOutOfRangeException(nameof(e), e.ValorAcomodacao, "Acomodação deve ser maior que zero (é o denominador).");
        if (e.ValorAcordo <= 0m)
            throw new ArgumentOutOfRangeException(nameof(e), e.ValorAcordo, "Valor Acordo deve ser maior que zero (RN-11).");
    }
}
