// Define os dados do usuário que a API devolve (sem a senha).
public class UsuarioDto
{
    // Identificador do usuário.
    public int Id { get; set; }

    // Nome do usuário.
    public string Nome { get; set; } = string.Empty;

    // E-mail do usuário.
    public string Email { get; set; } = string.Empty;

    // Perfil do usuário ("Administrador" ou "Operador").
    public string Perfil { get; set; } = string.Empty;
}
