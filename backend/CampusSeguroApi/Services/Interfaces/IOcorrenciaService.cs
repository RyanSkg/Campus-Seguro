// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" das regras de negócio das ocorrências.
public interface IOcorrenciaService
{
    // Lista as ocorrências com filtros opcionais.
    Task<List<OcorrenciaResponseDto>> ListarAsync(string? status, string? tipo, int? pontoId);

    // Busca uma ocorrência pelo Id; lança RecursoNaoEncontradoException se não existir.
    Task<OcorrenciaResponseDto> BuscarPorIdAsync(int id);

    // Registra uma ocorrência pelo painel (atendimento presencial, por exemplo).
    Task<OcorrenciaResponseDto> RegistrarPeloPainelAsync(OcorrenciaRequestDto dto);

    // Registra uma ocorrência enviada pelo ESP32, identificando o ponto pela chave.
    Task<OcorrenciaResponseDto> RegistrarPeloDispositivoAsync(string? chave, EventoDispositivoDto dto);

    // Registra o sinal de vida do ESP32 e devolve o ponto.
    Task<PontoResponseDto> RegistrarSinalAsync(string? chave);

    // Atualiza o atendimento (status e observação), registrando quem atendeu.
    Task<OcorrenciaResponseDto> AtualizarAsync(int id, OcorrenciaAtualizacaoDto dto, int usuarioId);

    // Exclui uma ocorrência já resolvida.
    Task ExcluirAsync(int id);
}
