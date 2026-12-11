// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" de acesso ao banco para usuários; o service só conhece esta interface.
public interface IUsuarioRepository
{
    // Busca um usuário pelo e-mail; devolve null se não existir.
    Task<Usuario?> BuscarPorEmailAsync(string email);

    // Busca um usuário pelo Id; devolve null se não existir.
    Task<Usuario?> BuscarPorIdAsync(int id);
}
