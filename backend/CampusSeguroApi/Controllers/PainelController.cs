// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa Authorize, usado para proteger a rota.
using Microsoft.AspNetCore.Authorization;

// Importa StatusCodes.
using Microsoft.AspNetCore.Http;

// Importa ControllerBase, ApiController, Route, HttpGet e ProducesResponseType.
using Microsoft.AspNetCore.Mvc;

// Controller do painel da equipe (os números mostrados no dashboard).
[ApiController]
[Route("api/painel")]
[Produces("application/json")]
[Authorize]
public class PainelController : ControllerBase
{
    // Guarda o serviço do painel.
    private readonly IPainelService painelService;

    // Método construtor: o ASP.NET Core entrega o serviço (injeção de dependência).
    public PainelController(IPainelService painelService)
    {
        // Guarda o serviço recebido.
        this.painelService = painelService;
    }

    /// <summary>Resumo do painel: totais por tipo, categoria e status, emergências pendentes, pontos online e últimas ocorrências.</summary>
    /// <response code="200">Resumo do painel.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet]
    [ProducesResponseType(typeof(RespostaApi<PainelDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RespostaApi<PainelDto>>> Resumo()
    {
        // Monta o painel.
        PainelDto painel = await painelService.MontarAsync();

        // Devolve 200 OK com o painel.
        return Ok(RespostaApi<PainelDto>.Ok(painel, "Painel atualizado."));
    }
}
