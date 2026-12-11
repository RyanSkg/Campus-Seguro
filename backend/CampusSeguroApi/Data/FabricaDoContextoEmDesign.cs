// Importa Environment, usado para ler a variável de ambiente da string de conexão.
using System;

// Importa DbContextOptionsBuilder e UseSqlServer.
using Microsoft.EntityFrameworkCore;

// Importa IDesignTimeDbContextFactory.
using Microsoft.EntityFrameworkCore.Design;

// Define a fábrica usada só pelas ferramentas do EF Core (Add-Migration, Update-Database e "dotnet ef").
// Sem ela, as ferramentas rodariam o Program.cs inteiro, que exige a chave do JWT e as variáveis de produção.
public class FabricaDoContextoEmDesign : IDesignTimeDbContextFactory<AppDbContext>
{
    // Cria o contexto quando as ferramentas do EF Core pedem.
    public AppDbContext CreateDbContext(string[] args)
    {
        // Lê a string de conexão da variável de ambiente (ex.: para gerar o script contra outro servidor).
        string? conexao = Environment.GetEnvironmentVariable("ConnectionStrings__ConexaoPadrao");

        // Verifica se a variável não foi definida.
        if (string.IsNullOrWhiteSpace(conexao))
        {
            // Usa o banco local de desenvolvimento.
            conexao = "Server=(localdb)\\MSSQLLocalDB;Database=CampusSeguroDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";
        }

        // Cria o construtor das opções do contexto.
        DbContextOptionsBuilder<AppDbContext> opcoes = new DbContextOptionsBuilder<AppDbContext>();

        // Diz que o contexto usa o SQL Server com a conexão escolhida.
        opcoes.UseSqlServer(conexao);

        // Devolve o contexto pronto.
        return new AppDbContext(opcoes.Options);
    }
}
