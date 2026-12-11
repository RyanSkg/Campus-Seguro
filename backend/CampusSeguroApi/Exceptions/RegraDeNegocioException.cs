// Importa Exception.
using System;

// Exceção lançada quando uma regra do sistema é quebrada, como nome repetido (vira HTTP 409 Conflict).
public class RegraDeNegocioException : Exception
{
    // Método construtor: repassa a mensagem para a classe Exception.
    public RegraDeNegocioException(string mensagem) : base(mensagem)
    {
    }
}
