// Importa DateTime.
using System;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa PasswordHasher, usado para criptografar as senhas iniciais.
using Microsoft.AspNetCore.Identity;

// Importa MigrateAsync e AnyAsync do Entity Framework Core.
using Microsoft.EntityFrameworkCore;

// Classe que prepara o banco quando a API sobe: aplica as migrations e cadastra os dados iniciais.
// Todos os dados são fictícios, usados só para demonstração.
public static class SeedDeDados
{
    // Aplica as migrations pendentes e cadastra os dados iniciais, se o banco estiver vazio.
    public static async Task InicializarAsync(AppDbContext contexto)
    {
        // Cria o banco (se não existir) e aplica as migrations que ainda não foram aplicadas.
        await contexto.Database.MigrateAsync();

        // Verifica se ainda não existe nenhum usuário.
        if (!await contexto.Usuarios.AnyAsync())
        {
            // Cadastra a coordenação, que cuida dos pontos de apoio e pode excluir ocorrências resolvidas.
            contexto.Usuarios.Add(CriarUsuario("Coordenação de Apoio", "admin@campusseguro.com", "Admin123", Perfis.Administrador));

            // Cadastra a equipe de atendimento, que acompanha o painel e atende as ocorrências.
            contexto.Usuarios.Add(CriarUsuario("Equipe de Atendimento", "operador@campusseguro.com", "Operador123", Perfis.Operador));
        }

        // Verifica se ainda não existe nenhum ponto de apoio.
        if (!await contexto.PontosDeApoio.AnyAsync())
        {
            // Cadastra o ponto usado no protótipo com o ESP32 (a chave é a mesma do firmware de exemplo).
            contexto.PontosDeApoio.Add(CriarPonto("PONTO-01", "Bloco A", "Térreo, ao lado da secretaria", CategoriasDeOcorrencia.Racismo, "chave-ponto-01-troque-esta-chave"));

            // Cadastra um segundo ponto, para o painel não ter só um.
            contexto.PontosDeApoio.Add(CriarPonto("PONTO-02", "Biblioteca", "Entrada principal", CategoriasDeOcorrencia.Assedio, "chave-ponto-02-troque-esta-chave"));
        }

        // Salva os dados iniciais no banco.
        await contexto.SaveChangesAsync();
    }

    // Monta um usuário com a senha já criptografada.
    private static Usuario CriarUsuario(string nome, string email, string senha, string perfil)
    {
        // Cria o usuário com os dados recebidos.
        Usuario usuario = new Usuario { Nome = nome, Email = email, Perfil = perfil, DataDeCadastro = DateTime.UtcNow };

        // Cria o objeto que gera o hash da senha (o mesmo usado pelo ASP.NET Core Identity).
        PasswordHasher<Usuario> hasher = new PasswordHasher<Usuario>();

        // Guarda só o hash; a senha original não fica salva.
        usuario.SenhaHash = hasher.HashPassword(usuario, senha);

        // Devolve o usuário montado.
        return usuario;
    }

    // Monta um ponto de apoio com os dados recebidos.
    private static PontoDeApoio CriarPonto(string codigo, string nome, string localizacao, string categoriaPadrao, string chave)
    {
        // Cria e devolve o ponto.
        return new PontoDeApoio
        {
            Codigo = codigo,
            Nome = nome,
            Localizacao = localizacao,
            CategoriaPadrao = categoriaPadrao,
            Ativo = true,
            ChaveDoDispositivo = chave,
            DataDeCadastro = DateTime.UtcNow
        };
    }
}
