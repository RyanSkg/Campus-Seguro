// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" de acesso ao banco para os pontos de apoio; o service só conhece esta interface.
public interface IPontoDeApoioRepository
{
    // Busca todos os pontos, já com as ocorrências de cada um.
    Task<List<PontoDeApoio>> ListarAsync();

    // Busca um ponto pelo Id; devolve null se não existir.
    Task<PontoDeApoio?> BuscarPorIdAsync(int id);

    // Busca um ponto pela chave do dispositivo; devolve null se nenhum ponto usar essa chave.
    Task<PontoDeApoio?> BuscarPorChaveAsync(string chave);

    // Diz se já existe outro ponto com o mesmo código (ignorando o ponto do Id informado).
    Task<bool> CodigoJaExisteAsync(string codigo, int idIgnorado);

    // Diz se o ponto já tem alguma ocorrência.
    Task<bool> PossuiOcorrenciasAsync(int id);

    // Cadastra um ponto novo.
    Task AdicionarAsync(PontoDeApoio ponto);

    // Salva as alterações de um ponto.
    Task AtualizarAsync(PontoDeApoio ponto);

    // Exclui um ponto.
    Task RemoverAsync(PontoDeApoio ponto);
}
