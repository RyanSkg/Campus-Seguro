// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa FirstOrDefaultAsync do Entity Framework Core.
using Microsoft.EntityFrameworkCore;

// Implementa o acesso ao banco para usuários usando o Entity Framework Core.
public class UsuarioRepository : IUsuarioRepository
{
    // Guarda o contexto do banco.
    private readonly AppDbContext contexto;

    // Método construtor: o ASP.NET Core entrega o contexto (injeção de dependência).
    public UsuarioRepository(AppDbContext contexto)
    {
        // Guarda o contexto recebido.
        this.contexto = contexto;
    }

    // Busca um usuário pelo e-mail.
    public async Task<Usuario?> BuscarPorEmailAsync(string email)
    {
        // Devolve o primeiro usuário com o e-mail informado, ou null.
        return await contexto.Usuarios.FirstOrDefaultAsync(usuario => usuario.Email == email);
    }

    // Busca um usuário pelo Id.
    public async Task<Usuario?> BuscarPorIdAsync(int id)
    {
        // Devolve o primeiro usuário com o Id informado, ou null.
        return await contexto.Usuarios.FirstOrDefaultAsync(usuario => usuario.Id == id);
    }
}
