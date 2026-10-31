using CalculadoraDesconto.Core.Contratos;

namespace CalculadoraDesconto.Data.Repositorios;

public sealed class ParametroRepository : IParametroRepository
{
    private readonly BancoLocal _banco;

    public ParametroRepository(BancoLocal banco) => _banco = banco;

    public string? Obter(string chave)
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = "SELECT valor FROM parametro WHERE chave = $chave;";
        cmd.Parameters.AddWithValue("$chave", chave);
        return cmd.ExecuteScalar() as string;
    }

    public void Definir(string chave, string valor)
    {
        using var conexao = _banco.Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            INSERT INTO parametro (chave, valor) VALUES ($chave, $valor)
            ON CONFLICT(chave) DO UPDATE SET valor = excluded.valor;
            """;
        cmd.Parameters.AddWithValue("$chave", chave);
        cmd.Parameters.AddWithValue("$valor", valor);
        cmd.ExecuteNonQuery();
    }
}
