// Define o "contrato" de quem gera o token JWT.
public interface ITokenService
{
    // Gera o token JWT do usuário informado.
    TokenDto GerarToken(Usuario usuario);
}
