// Importa DbContext, DbSet, ModelBuilder e DeleteBehavior do Entity Framework Core.
using Microsoft.EntityFrameworkCore;

// Define o "contexto" do banco: a classe que liga as entidades do C# às tabelas do SQL Server.
public class AppDbContext : DbContext
{
    // Método construtor: recebe as opções (string de conexão, provedor...) configuradas no Program.cs.
    public AppDbContext(DbContextOptions<AppDbContext> opcoes) : base(opcoes)
    {
    }

    // Representa a tabela de usuários.
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    // Representa a tabela de pontos de apoio.
    public DbSet<PontoDeApoio> PontosDeApoio => Set<PontoDeApoio>();

    // Representa a tabela de ocorrências.
    public DbSet<Ocorrencia> Ocorrencias => Set<Ocorrencia>();

    // Configura as tabelas e colunas (Fluent API); roda quando o EF monta o modelo.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Mantém as configurações padrão do EF Core.
        base.OnModelCreating(modelBuilder);

        // Configura a tabela de usuários.
        modelBuilder.Entity<Usuario>(entidade =>
        {
            // Define o nome da tabela.
            entidade.ToTable("Usuarios");

            // Define a chave primária.
            entidade.HasKey(usuario => usuario.Id);

            // Nome obrigatório com até 100 caracteres.
            entidade.Property(usuario => usuario.Nome).IsRequired().HasMaxLength(100);

            // E-mail obrigatório com até 150 caracteres.
            entidade.Property(usuario => usuario.Email).IsRequired().HasMaxLength(150);

            // Cria um índice único para o banco não aceitar dois usuários com o mesmo e-mail.
            entidade.HasIndex(usuario => usuario.Email).IsUnique();

            // Hash da senha obrigatório.
            entidade.Property(usuario => usuario.SenhaHash).IsRequired();

            // Perfil obrigatório com até 20 caracteres.
            entidade.Property(usuario => usuario.Perfil).IsRequired().HasMaxLength(20);
        });

        // Configura a tabela de pontos de apoio.
        modelBuilder.Entity<PontoDeApoio>(entidade =>
        {
            // Define o nome da tabela.
            entidade.ToTable("PontosDeApoio");

            // Define a chave primária.
            entidade.HasKey(ponto => ponto.Id);

            // Código obrigatório com até 20 caracteres.
            entidade.Property(ponto => ponto.Codigo).IsRequired().HasMaxLength(20);

            // Cria um índice único para o banco não aceitar dois pontos com o mesmo código.
            entidade.HasIndex(ponto => ponto.Codigo).IsUnique();

            // Nome obrigatório com até 100 caracteres.
            entidade.Property(ponto => ponto.Nome).IsRequired().HasMaxLength(100);

            // Localização obrigatória com até 150 caracteres.
            entidade.Property(ponto => ponto.Localizacao).IsRequired().HasMaxLength(150);

            // Categoria padrão obrigatória com até 20 caracteres.
            entidade.Property(ponto => ponto.CategoriaPadrao).IsRequired().HasMaxLength(20);

            // Chave do dispositivo obrigatória com até 64 caracteres.
            entidade.Property(ponto => ponto.ChaveDoDispositivo).IsRequired().HasMaxLength(64);

            // Cria um índice único, porque a chave identifica o ponto quando o ESP32 envia uma ocorrência.
            entidade.HasIndex(ponto => ponto.ChaveDoDispositivo).IsUnique();
        });

        // Configura a tabela de ocorrências.
        modelBuilder.Entity<Ocorrencia>(entidade =>
        {
            // Define o nome da tabela.
            entidade.ToTable("Ocorrencias");

            // Define a chave primária.
            entidade.HasKey(ocorrencia => ocorrencia.Id);

            // Tipo obrigatório com até 30 caracteres.
            entidade.Property(ocorrencia => ocorrencia.Tipo).IsRequired().HasMaxLength(30);

            // Categoria opcional (emergência não tem) com até 20 caracteres.
            entidade.Property(ocorrencia => ocorrencia.Categoria).HasMaxLength(20);

            // Status obrigatório com até 20 caracteres.
            entidade.Property(ocorrencia => ocorrencia.Status).IsRequired().HasMaxLength(20);

            // Origem obrigatória com até 20 caracteres.
            entidade.Property(ocorrencia => ocorrencia.Origem).IsRequired().HasMaxLength(20);

            // Observação opcional com até 500 caracteres.
            entidade.Property(ocorrencia => ocorrencia.Observacao).HasMaxLength(500);

            // Cria um índice no status, que é o filtro mais usado no painel.
            entidade.HasIndex(ocorrencia => ocorrencia.Status);

            // Relacionamento 1:N: um ponto envia muitas ocorrências e cada ocorrência vem de um ponto.
            entidade.HasOne(ocorrencia => ocorrencia.PontoDeApoio)
                .WithMany(ponto => ponto.Ocorrencias)
                .HasForeignKey(ocorrencia => ocorrencia.PontoDeApoioId)
                // Restrict: o banco não deixa apagar um ponto que já tem ocorrências.
                .OnDelete(DeleteBehavior.Restrict);

            // Relacionamento 1:N: um usuário atende muitas ocorrências e cada ocorrência tem no máximo um responsável.
            entidade.HasOne(ocorrencia => ocorrencia.Responsavel)
                .WithMany(usuario => usuario.OcorrenciasAtendidas)
                .HasForeignKey(ocorrencia => ocorrencia.ResponsavelId)
                // Restrict: o banco não deixa apagar um usuário que já atendeu ocorrências.
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
