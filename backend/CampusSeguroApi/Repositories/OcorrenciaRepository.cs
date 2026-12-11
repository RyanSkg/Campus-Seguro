// Importa List.
using System.Collections.Generic;

// Importa IQueryable e os métodos de consulta (OrderBy, Where, Take...).
using System.Linq;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa Include, ToListAsync e FirstOrDefaultAsync do Entity Framework Core.
using Microsoft.EntityFrameworkCore;

// Implementa o acesso ao banco para as ocorrências usando o Entity Framework Core.
public class OcorrenciaRepository : IOcorrenciaRepository
{
    // Guarda o contexto do banco.
    private readonly AppDbContext contexto;

    // Método construtor: o ASP.NET Core entrega o contexto (injeção de dependência).
    public OcorrenciaRepository(AppDbContext contexto)
    {
        // Guarda o contexto recebido.
        this.contexto = contexto;
    }

    // Busca as ocorrências, podendo filtrar por status, tipo e ponto.
    public async Task<List<Ocorrencia>> ListarAsync(string? status, string? tipo, int? pontoId)
    {
        // Começa a consulta com todas as ocorrências, trazendo o ponto e o responsável junto (JOIN).
        IQueryable<Ocorrencia> consulta = ConsultaComRelacionamentos();

        // Verifica se foi informado um status.
        if (!string.IsNullOrWhiteSpace(status))
        {
            // Filtra as ocorrências com o status informado.
            consulta = consulta.Where(ocorrencia => ocorrencia.Status == status);
        }

        // Verifica se foi informado um tipo.
        if (!string.IsNullOrWhiteSpace(tipo))
        {
            // Filtra as ocorrências do tipo informado.
            consulta = consulta.Where(ocorrencia => ocorrencia.Tipo == tipo);
        }

        // Verifica se foi informado um ponto.
        if (pontoId != null)
        {
            // Filtra as ocorrências do ponto informado.
            consulta = consulta.Where(ocorrencia => ocorrencia.PontoDeApoioId == pontoId);
        }

        // Ordena da mais nova para a mais antiga e executa a consulta no banco.
        return await consulta.OrderByDescending(ocorrencia => ocorrencia.DataDeAbertura).ToListAsync();
    }

    // Busca as últimas ocorrências.
    public async Task<List<Ocorrencia>> ListarUltimasAsync(int quantidade)
    {
        // Ordena da mais nova para a mais antiga e pega só a quantidade pedida.
        return await ConsultaComRelacionamentos()
            .OrderByDescending(ocorrencia => ocorrencia.DataDeAbertura)
            .Take(quantidade)
            .ToListAsync();
    }

    // Busca todas as ocorrências sem os dados relacionados.
    public async Task<List<Ocorrencia>> ListarTodasAsync()
    {
        // AsNoTracking: só leitura, o EF não precisa acompanhar alterações.
        return await contexto.Ocorrencias.AsNoTracking().ToListAsync();
    }

    // Busca uma ocorrência pelo Id.
    public async Task<Ocorrencia?> BuscarPorIdAsync(int id)
    {
        // Devolve a primeira ocorrência com o Id informado (já com o ponto e o responsável), ou null.
        return await ConsultaComRelacionamentos().FirstOrDefaultAsync(ocorrencia => ocorrencia.Id == id);
    }

    // Cadastra uma ocorrência nova.
    public async Task AdicionarAsync(Ocorrencia ocorrencia)
    {
        // Marca a ocorrência para ser inserida.
        contexto.Ocorrencias.Add(ocorrencia);

        // Executa o INSERT no banco.
        await contexto.SaveChangesAsync();
    }

    // Salva as alterações de uma ocorrência.
    public async Task AtualizarAsync(Ocorrencia ocorrencia)
    {
        // Marca a ocorrência como alterada.
        contexto.Ocorrencias.Update(ocorrencia);

        // Executa o UPDATE no banco.
        await contexto.SaveChangesAsync();
    }

    // Exclui uma ocorrência.
    public async Task RemoverAsync(Ocorrencia ocorrencia)
    {
        // Marca a ocorrência para ser excluída.
        contexto.Ocorrencias.Remove(ocorrencia);

        // Executa o DELETE no banco.
        await contexto.SaveChangesAsync();
    }

    // Monta a consulta base com o ponto e o responsável de cada ocorrência.
    private IQueryable<Ocorrencia> ConsultaComRelacionamentos()
    {
        // Devolve a consulta com os dois JOINs.
        return contexto.Ocorrencias
            .Include(ocorrencia => ocorrencia.PontoDeApoio)
            .Include(ocorrencia => ocorrencia.Responsavel);
    }
}
