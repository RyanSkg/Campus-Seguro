// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" das regras de negócio dos pontos de apoio.
public interface IPontoDeApoioService
{
    // Lista os pontos; a chave do dispositivo só aparece quando "mostrarChave" for verdadeiro.
    Task<List<PontoResponseDto>> ListarAsync(bool mostrarChave);

    // Busca um ponto pelo Id; lança RecursoNaoEncontradoException se não existir.
    Task<PontoResponseDto> BuscarPorIdAsync(int id, bool mostrarChave);

    // Cadastra um ponto novo, gerando a chave do dispositivo.
    Task<PontoResponseDto> CadastrarAsync(PontoRequestDto dto);

    // Altera um ponto.
    Task<PontoResponseDto> AtualizarAsync(int id, PontoRequestDto dto);

    // Gera uma chave nova para o ponto (a antiga para de funcionar).
    Task<PontoResponseDto> GerarNovaChaveAsync(int id);

    // Exclui um ponto que ainda não tem ocorrências.
    Task ExcluirAsync(int id);
}
