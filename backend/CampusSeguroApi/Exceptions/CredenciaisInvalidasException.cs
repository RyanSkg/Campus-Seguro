// Importa Exception.
using System;

// Exceção lançada quando o e-mail ou a senha do login estão errados (vira HTTP 401 Unauthorized).
public class CredenciaisInvalidasException : Exception
{
    // Método construtor: repassa a mensagem para a classe Exception.
    public CredenciaisInvalidasException(string mensagem) : base(mensagem)
    {
    }
}
