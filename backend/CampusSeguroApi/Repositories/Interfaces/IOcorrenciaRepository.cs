// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" de acesso ao banco para as ocorrências; o service só conhece esta interface.
public interface IOcorrenciaRepository
{
    // Busca as ocorrências, podendo filtrar por status, tipo e ponto.
    Task<List<Ocorrencia>> ListarAsync(string? status, string? tipo, int? pontoId);

    // Busca as últimas ocorrências, da mais nova para a mais antiga.
    Task<List<Ocorrencia>> ListarUltimasAsync(int quantidade);

    // Busca todas as ocorrências sem os dados relacionados (usado nos totais do painel).
    Task<List<Ocorrencia>> ListarTodasAsync();

    // Busca uma ocorrência pelo Id; devolve null se não existir.
    Task<Ocorrencia?> BuscarPorIdAsync(int id);

    // Cadastra uma ocorrência nova.
    Task AdicionarAsync(Ocorrencia ocorrencia);

    // Salva as alterações de uma ocorrência.
    Task AtualizarAsync(Ocorrencia ocorrencia);

    // Exclui uma ocorrência.
    Task RemoverAsync(Ocorrencia ocorrencia);
}
