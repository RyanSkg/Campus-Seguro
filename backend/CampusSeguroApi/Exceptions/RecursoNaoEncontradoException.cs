// Importa Exception.
using System;

// Exceção lançada quando o item procurado não existe (vira HTTP 404 Not Found).
public class RecursoNaoEncontradoException : Exception
{
    // Método construtor: repassa a mensagem para a classe Exception.
    public RecursoNaoEncontradoException(string mensagem) : base(mensagem)
    {
    }
}
