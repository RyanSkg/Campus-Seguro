// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa PasswordHasher e PasswordVerificationResult, usados para conferir senhas.
using Microsoft.AspNetCore.Identity;

// Implementa o login.
public class AuthService : IAuthService
{
    // Guarda o repositório de usuários.
    private readonly IUsuarioRepository repositorio;

    // Guarda o serviço que gera o token.
    private readonly ITokenService tokenService;

    // Guarda o objeto que confere os hashes das senhas.
    private readonly PasswordHasher<Usuario> hasher = new PasswordHasher<Usuario>();

    // Método construtor: o ASP.NET Core entrega as dependências (injeção de dependência).
    public AuthService(IUsuarioRepository repositorio, ITokenService tokenService)
    {
        // Guarda o repositório.
        this.repositorio = repositorio;

        // Guarda o serviço de token.
        this.tokenService = tokenService;
    }

    // Confere e-mail e senha e devolve o token JWT.
    public async Task<TokenDto> LoginAsync(string email, string senha)
    {
        // Verifica se o e-mail ou a senha vieram vazios.
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            // Lança o erro pedindo os dois campos.
            throw new CredenciaisInvalidasException("Informe o e-mail e a senha.");
        }

        // Busca o usuário pelo e-mail (sem espaços e em minúsculas).
        Usuario? usuario = await repositorio.BuscarPorEmailAsync(email.Trim().ToLowerInvariant());

        // Verifica se o usuário não existe.
        if (usuario == null)
        {
            // Lança o erro com mensagem genérica, para não revelar quais e-mails existem.
            throw new CredenciaisInvalidasException("E-mail ou senha inválidos.");
        }

        // Compara a senha digitada com o hash salvo no banco.
        PasswordVerificationResult resultado = hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, senha);

        // Verifica se a senha não bate.
        if (resultado == PasswordVerificationResult.Failed)
        {
            // Lança o mesmo erro genérico.
            throw new CredenciaisInvalidasException("E-mail ou senha inválidos.");
        }

        // Gera e devolve o token.
        return tokenService.GerarToken(usuario);
    }
}
