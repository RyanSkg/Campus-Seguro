// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa AllowAnonymous, usado para liberar as rotas do ESP32 do token JWT.
using Microsoft.AspNetCore.Authorization;

// Importa StatusCodes.
using Microsoft.AspNetCore.Http;

// Importa ControllerBase, ApiController, Route, HttpPost, FromHeader e ProducesResponseType.
using Microsoft.AspNetCore.Mvc;

// Controller usado pelos pontos de apoio (ESP32).
// O ESP32 não faz login: ele se identifica pela chave do ponto no cabeçalho X-Chave-Dispositivo.
[ApiController]
[Route("api/dispositivos")]
[Produces("application/json")]
[AllowAnonymous]
public class DispositivosController : ControllerBase
{
    // Guarda o serviço de ocorrências.
    private readonly IOcorrenciaService ocorrenciaService;

    // Método construtor: o ASP.NET Core entrega o serviço (injeção de dependência).
    public DispositivosController(IOcorrenciaService ocorrenciaService)
    {
        // Guarda o serviço recebido.
        this.ocorrenciaService = ocorrenciaService;
    }

    /// <summary>Recebe a ocorrência enviada quando alguém aperta um botão do ponto de apoio.</summary>
    /// <param name="chave">Chave do ponto, gerada no cadastro (cabeçalho X-Chave-Dispositivo).</param>
    /// <param name="dto">Tipo e categoria (opcional) da ocorrência.</param>
    /// <response code="201">Ocorrência registrada.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">Chave ausente ou inválida.</response>
    /// <response code="409">Ponto desativado.</response>
    [HttpPost("eventos")]
    [ProducesResponseType(typeof(RespostaApi<OcorrenciaResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RespostaApi<OcorrenciaResponseDto>>> ReceberEvento([FromHeader(Name = "X-Chave-Dispositivo")] string? chave, EventoDispositivoDto dto)
    {
        // Registra a ocorrência no ponto dono da chave.
        OcorrenciaResponseDto ocorrencia = await ocorrenciaService.RegistrarPeloDispositivoAsync(chave, dto);

        // Devolve 201 Created com a ocorrência nova.
        return StatusCode(StatusCodes.Status201Created, RespostaApi<OcorrenciaResponseDto>.Ok(ocorrencia, $"Ocorrência {ocorrencia.Id} recebida do ponto {ocorrencia.PontoCodigo}."));
    }

    /// <summary>Recebe o sinal de vida do ponto (o ESP32 envia a cada 10 segundos). Sem sinal por 30 segundos, o ponto aparece como offline.</summary>
    /// <param name="chave">Chave do ponto, gerada no cadastro (cabeçalho X-Chave-Dispositivo).</param>
    /// <response code="200">Sinal registrado.</response>
    /// <response code="401">Chave ausente ou inválida.</response>
    [HttpPost("sinal")]
    [ProducesResponseType(typeof(RespostaApi<PontoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RespostaApi<PontoResponseDto>>> ReceberSinal([FromHeader(Name = "X-Chave-Dispositivo")] string? chave)
    {
        // Registra o sinal do ponto dono da chave.
        PontoResponseDto ponto = await ocorrenciaService.RegistrarSinalAsync(chave);

        // Devolve 200 OK com a situação do ponto.
        return Ok(RespostaApi<PontoResponseDto>.Ok(ponto, $"Sinal do ponto {ponto.Codigo} recebido."));
    }
}
