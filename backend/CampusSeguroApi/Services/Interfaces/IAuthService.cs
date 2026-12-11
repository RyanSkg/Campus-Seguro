// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" do login.
public interface IAuthService
{
    // Confere e-mail e senha e devolve o token JWT.
    Task<TokenDto> LoginAsync(string email, string senha);
}
