// Importa List.
using System.Collections.Generic;

// Importa IQueryable e os métodos de consulta (OrderBy, Where...).
using System.Linq;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa Include, ToListAsync, FirstOrDefaultAsync e AnyAsync do Entity Framework Core.
using Microsoft.EntityFrameworkCore;

// Implementa o acesso ao banco para os pontos de apoio usando o Entity Framework Core.
public class PontoDeApoioRepository : IPontoDeApoioRepository
{
    // Guarda o contexto do banco.
    private readonly AppDbContext contexto;

    // Método construtor: o ASP.NET Core entrega o contexto (injeção de dependência).
    public PontoDeApoioRepository(AppDbContext contexto)
    {
        // Guarda o contexto recebido.
        this.contexto = contexto;
    }

    // Busca todos os pontos, ordenados pelo código.
    public async Task<List<PontoDeApoio>> ListarAsync()
    {
        // Traz as ocorrências junto (JOIN), para contar quantas cada ponto tem.
        return await contexto.PontosDeApoio
            .Include(ponto => ponto.Ocorrencias)
            .OrderBy(ponto => ponto.Codigo)
            .ToListAsync();
    }

    // Busca um ponto pelo Id.
    public async Task<PontoDeApoio?> BuscarPorIdAsync(int id)
    {
        // Devolve o primeiro ponto com o Id informado (já com as ocorrências), ou null.
        return await contexto.PontosDeApoio
            .Include(ponto => ponto.Ocorrencias)
            .FirstOrDefaultAsync(ponto => ponto.Id == id);
    }

    // Busca um ponto pela chave do dispositivo.
    public async Task<PontoDeApoio?> BuscarPorChaveAsync(string chave)
    {
        // Devolve o ponto dono da chave, ou null.
        return await contexto.PontosDeApoio.FirstOrDefaultAsync(ponto => ponto.ChaveDoDispositivo == chave);
    }

    // Diz se já existe outro ponto com o mesmo código.
    public async Task<bool> CodigoJaExisteAsync(string codigo, int idIgnorado)
    {
        // Procura um ponto com o código que não seja o próprio ponto que está sendo alterado.
        return await contexto.PontosDeApoio.AnyAsync(ponto => ponto.Codigo == codigo && ponto.Id != idIgnorado);
    }

    // Diz se o ponto já tem alguma ocorrência.
    public async Task<bool> PossuiOcorrenciasAsync(int id)
    {
        // Procura qualquer ocorrência ligada ao ponto.
        return await contexto.Ocorrencias.AnyAsync(ocorrencia => ocorrencia.PontoDeApoioId == id);
    }

    // Cadastra um ponto novo.
    public async Task AdicionarAsync(PontoDeApoio ponto)
    {
        // Marca o ponto para ser inserido.
        contexto.PontosDeApoio.Add(ponto);

        // Executa o INSERT no banco.
        await contexto.SaveChangesAsync();
    }

    // Salva as alterações de um ponto.
    public async Task AtualizarAsync(PontoDeApoio ponto)
    {
        // Marca o ponto como alterado.
        contexto.PontosDeApoio.Update(ponto);

        // Executa o UPDATE no banco.
        await contexto.SaveChangesAsync();
    }

    // Exclui um ponto.
    public async Task RemoverAsync(PontoDeApoio ponto)
    {
        // Marca o ponto para ser excluído.
        contexto.PontosDeApoio.Remove(ponto);

        // Executa o DELETE no banco.
        await contexto.SaveChangesAsync();
    }
}
