namespace CalculadoraDesconto.Core.Calculo;

/// <summary>Resultado da validação do desconto (RN-06, RN-07).</summary>
public enum StatusDesconto
{
    /// <summary>Desconto &lt; 0: acordo abaixo da tabela. Válido ("Parabéns, Desconto correto!").</summary>
    Valido = 0,

    /// <summary>
    /// Desconto = 0: acordo igual à tabela. Válido, com mensagem neutra "Sem desconto aplicado".
    /// Única exceção à planilha, decidida pelo usuário (Q-01).
    /// </summary>
    Zero = 1,

    /// <summary>Desconto &gt; 0: acordo acima da tabela. Inválido.</summary>
    Positivo = 2,
}
