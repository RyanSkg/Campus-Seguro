// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa AllowAnonymous, que libera a rota sem token.
using Microsoft.AspNetCore.Authorization;

// Importa ControllerBase, ApiController, Route, HttpPost, FromForm e ApiExplorerSettings.
using Microsoft.AspNetCore.Mvc;

// Controller do login: gera o token JWT.
// IgnoreApi = true esconde este controller da lista do Swagger; ele é usado pelo botão "Authorize"
// (que pede usuário e senha e busca o token aqui sozinho) e pela tela de login da interface web.
[ApiController]
[Route("api/auth")]
[ApiExplorerSettings(IgnoreApi = true)]
public class AuthController : ControllerBase
{
    // Guarda o serviço de autenticação.
    private readonly IAuthService authService;

    // Método construtor: o ASP.NET Core entrega o serviço (injeção de dependência).
    public AuthController(IAuthService authService)
    {
        // Guarda o serviço recebido.
        this.authService = authService;
    }

    // Recebe o e-mail (username) e a senha (password) em formato de formulário, no padrão OAuth2,
    // e devolve o token. Se estiverem errados, o middleware de erros devolve 401.
    [HttpPost("token")]
    [AllowAnonymous]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<ActionResult<TokenDto>> GerarToken([FromForm(Name = "username")] string? username, [FromForm(Name = "password")] string? password)
    {
        // Confere as credenciais e gera o token.
        TokenDto token = await authService.LoginAsync(username ?? string.Empty, password ?? string.Empty);

        // Devolve 200 OK com o token.
        return Ok(token);
    }
}
