namespace CalculadoraDesconto.Data;

/// <summary>O arquivo .db não passou na verificação de integridade (FLOW §4).</summary>
public sealed class BancoCorrompidoException : Exception
{
    public BancoCorrompidoException(string caminho, string detalhe, Exception? inner = null)
        : base($"O banco de dados '{caminho}' parece corrompido: {detalhe}", inner)
    {
        Caminho = caminho;
    }

    public string Caminho { get; }
}
