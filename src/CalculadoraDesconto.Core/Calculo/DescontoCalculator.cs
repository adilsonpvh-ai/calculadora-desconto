namespace CalculadoraDesconto.Core.Calculo;

/// <summary>
/// Cálculo puro (sem UI, banco ou I/O) do valor de tabela e do desconto.
/// Internato segue a aba "Calculadora VIP 2" (RT-07, CD-05). Escola usa a mensalidade como denominador.
/// Usa apenas <see cref="decimal"/>; sem arredondamentos intermediários (RN-12).
/// </summary>
public static class DescontoCalculator
{
    /// <exception cref="ArgumentOutOfRangeException">
    /// Bolsa fora de 0–1, acordo ≤ 0, educacional inválido ou denominador ≤ 0.
    /// </exception>
    public static ResultadoSimulacao Calcular(EntradaSimulacao entrada)
    {
        ArgumentNullException.ThrowIfNull(entrada);
        Validar(entrada);

        decimal valorTabela;
        decimal denominador;
        switch (entrada.Modalidade)
        {
            case Modalidade.Internato:
                // RN-01 (G9): a bolsa incide somente na parte Educacional (RN-02), nunca na acomodação.
                valorTabela = entrada.ValorAcomodacao + entrada.Educacional * (1m - entrada.Bolsa);
                // RN-04 (G11): o denominador é o preço da ACOMODAÇÃO, não o total.
                denominador = entrada.ValorAcomodacao;
                break;
            case Modalidade.Escola:
                // RN-16: a bolsa incide na mensalidade; o denominador é a mensalidade cheia, não a tabela.
                valorTabela = entrada.Educacional * (1m - entrada.Bolsa);
                denominador = entrada.Educacional;
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(entrada), entrada.Modalidade, RotulosModalidade.NaoTratada(entrada.Modalidade));
        }

        decimal desconto = -(valorTabela - entrada.ValorAcordo) / denominador;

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
        if (e.ValorAcordo <= 0m)
            throw new ArgumentOutOfRangeException(nameof(e), e.ValorAcordo, "Valor Acordo deve ser maior que zero (RN-11).");

        switch (e.Modalidade)
        {
            case Modalidade.Internato:
                if (e.Educacional < 0m)
                    throw new ArgumentOutOfRangeException(nameof(e), e.Educacional, "Educacional não pode ser negativo.");
                if (e.ValorAcomodacao <= 0m)
                    throw new ArgumentOutOfRangeException(nameof(e), e.ValorAcomodacao, "Acomodação deve ser maior que zero (é o denominador).");
                break;
            case Modalidade.Escola:
                if (e.Educacional <= 0m)
                    throw new ArgumentOutOfRangeException(nameof(e), e.Educacional, "Mensalidade deve ser maior que zero (é o denominador).");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(e), e.Modalidade, RotulosModalidade.NaoTratada(e.Modalidade));
        }
    }
}
