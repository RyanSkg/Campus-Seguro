// Importa Convert.
using System;

// Importa List.
using System.Collections.Generic;

// Importa ClaimTypes, usado para ler o Id do usuário de dentro do token.
using System.Security.Claims;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa Authorize, usado para proteger as rotas.
using Microsoft.AspNetCore.Authorization;

// Importa StatusCodes.
using Microsoft.AspNetCore.Http;

// Importa ControllerBase, ApiController, Route, HttpGet, HttpPost, HttpPut, HttpDelete, FromQuery e ProducesResponseType.
using Microsoft.AspNetCore.Mvc;

// Controller das ocorrências recebidas pelos pontos de apoio.
// [Authorize] na classe: todas as rotas exigem token; a exclusão exige também o perfil Administrador.
[ApiController]
[Route("api/ocorrencias")]
[Produces("application/json")]
[Authorize]
public class OcorrenciasController : ControllerBase
{
    // Guarda o serviço de ocorrências.
    private readonly IOcorrenciaService ocorrenciaService;

    // Método construtor: o ASP.NET Core entrega o serviço (injeção de dependência).
    public OcorrenciasController(IOcorrenciaService ocorrenciaService)
    {
        // Guarda o serviço recebido.
        this.ocorrenciaService = ocorrenciaService;
    }

    /// <summary>Lista as ocorrências da mais nova para a mais antiga, com filtros opcionais.</summary>
    /// <param name="status">ABERTA, EM_ATENDIMENTO ou RESOLVIDA.</param>
    /// <param name="tipo">ORIENTACAO, DENUNCIA_SIMULADA ou EMERGENCIA_SIMULADA.</param>
    /// <param name="pontoId">Id do ponto de apoio.</param>
    /// <response code="200">Lista de ocorrências.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet]
    [ProducesResponseType(typeof(RespostaApi<List<OcorrenciaResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RespostaApi<List<OcorrenciaResponseDto>>>> Listar([FromQuery] string? status, [FromQuery] string? tipo, [FromQuery] int? pontoId)
    {
        // Busca as ocorrências com os filtros recebidos na URL.
        List<OcorrenciaResponseDto> ocorrencias = await ocorrenciaService.ListarAsync(status, tipo, pontoId);

        // Devolve 200 OK com a lista.
        return Ok(RespostaApi<List<OcorrenciaResponseDto>>.Ok(ocorrencias, $"{ocorrencias.Count} ocorrência(s) encontrada(s)."));
    }

    /// <summary>Busca uma ocorrência pelo Id.</summary>
    /// <param name="id">Id da ocorrência.</param>
    /// <response code="200">Ocorrência encontrada.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ocorrência não existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RespostaApi<OcorrenciaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RespostaApi<OcorrenciaResponseDto>>> BuscarPorId(int id)
    {
        // Busca a ocorrência.
        OcorrenciaResponseDto ocorrencia = await ocorrenciaService.BuscarPorIdAsync(id);

        // Devolve 200 OK com a ocorrência.
        return Ok(RespostaApi<OcorrenciaResponseDto>.Ok(ocorrencia, "Ocorrência encontrada."));
    }

    /// <summary>Registra uma ocorrência pelo painel (ex.: atendimento presencial). Emergência não leva categoria; orientação e denúncia precisam de categoria.</summary>
    /// <response code="201">Ocorrência registrada.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ponto de apoio não existe.</response>
    /// <response code="409">Ponto de apoio desativado.</response>
    [HttpPost]
    [ProducesResponseType(typeof(RespostaApi<OcorrenciaResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RespostaApi<OcorrenciaResponseDto>>> Registrar(OcorrenciaRequestDto dto)
    {
        // Registra a ocorrência.
        OcorrenciaResponseDto ocorrencia = await ocorrenciaService.RegistrarPeloPainelAsync(dto);

        // Devolve 201 Created com a ocorrência nova.
        return StatusCode(StatusCodes.Status201Created, RespostaApi<OcorrenciaResponseDto>.Ok(ocorrencia, $"Ocorrência {ocorrencia.Id} registrada com sucesso."));
    }

    /// <summary>Atualiza o atendimento: ABERTA → EM_ATENDIMENTO → RESOLVIDA (não volta). Quem assume vira o responsável; para resolver, a observação é obrigatória.</summary>
    /// <param name="id">Id da ocorrência.</param>
    /// <param name="dto">Novo status e observação.</param>
    /// <response code="200">Ocorrência atualizada.</response>
    /// <response code="400">Dados inválidos (ex.: resolver sem observação).</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ocorrência não existe.</response>
    /// <response code="409">Mudança de status não permitida.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(RespostaApi<OcorrenciaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RespostaApi<OcorrenciaResponseDto>>> Atualizar(int id, OcorrenciaAtualizacaoDto dto)
    {
        // Lê o Id do usuário logado, que vem dentro do token, para registrar quem atendeu.
        int usuarioId = Convert.ToInt32(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

        // Atualiza a ocorrência.
        OcorrenciaResponseDto ocorrencia = await ocorrenciaService.AtualizarAsync(id, dto, usuarioId);

        // Devolve 200 OK com a ocorrência atualizada.
        return Ok(RespostaApi<OcorrenciaResponseDto>.Ok(ocorrencia, $"Ocorrência {ocorrencia.Id} atualizada para {ocorrencia.Status}."));
    }

    /// <summary>Exclui uma ocorrência já resolvida (somente Administrador).</summary>
    /// <param name="id">Id da ocorrência.</param>
    /// <response code="204">Ocorrência excluída.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="403">Usuário sem perfil de Administrador.</response>
    /// <response code="404">Ocorrência não existe.</response>
    /// <response code="409">A ocorrência ainda não foi resolvida.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(int id)
    {
        // Exclui a ocorrência.
        await ocorrenciaService.ExcluirAsync(id);

        // Devolve 204 No Content (deu certo e não há nada para devolver).
        return NoContent();
    }
}
