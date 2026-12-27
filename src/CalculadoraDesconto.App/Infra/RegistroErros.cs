using System.IO;
using System.Text;

namespace CalculadoraDesconto.App.Infra;

/// <summary>Log local de erros inesperados: tipo e pilha, nunca a mensagem, que pode carregar dados do usuário (SECURITY A-08).</summary>
public static class RegistroErros
{
    public const string NomeArquivo = "erros.log";

    // shortcut: sem rotação; limitar o tamanho se o arquivo crescer.
    public static void Gravar(Exception erro, string pasta)
    {
        try
        {
            var texto = new StringBuilder().AppendLine(DateTime.Now.ToString("s"));
            for (Exception? e = erro; e is not null; e = e.InnerException)
                texto.AppendLine(e.GetType().FullName).AppendLine(e.StackTrace);
            Directory.CreateDirectory(pasta);
            File.AppendAllText(Path.Combine(pasta, NomeArquivo), texto.ToString());
        }
        catch (Exception) { /* falha no log não pode derrubar o aviso ao usuário */ }
    }
}
