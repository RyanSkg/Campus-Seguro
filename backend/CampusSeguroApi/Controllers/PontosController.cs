// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa Authorize, usado para proteger as rotas.
using Microsoft.AspNetCore.Authorization;

// Importa StatusCodes.
using Microsoft.AspNetCore.Http;

// Importa ControllerBase, ApiController, Route, HttpGet, HttpPost, HttpPut, HttpDelete e ProducesResponseType.
using Microsoft.AspNetCore.Mvc;

// Controller do CRUD dos pontos de apoio (os ESP32 instalados no campus).
// [Authorize] na classe: todas as rotas exigem token; as de escrita exigem também o perfil Administrador.
[ApiController]
[Route("api/pontos")]
[Produces("application/json")]
[Authorize]
public class PontosController : ControllerBase
{
    // Guarda o serviço de pontos.
    private readonly IPontoDeApoioService pontoService;

    // Método construtor: o ASP.NET Core entrega o serviço (injeção de dependência).
    public PontosController(IPontoDeApoioService pontoService)
    {
        // Guarda o serviço recebido.
        this.pontoService = pontoService;
    }

    /// <summary>Lista os pontos de apoio com a situação de cada um (online ou offline). A chave do dispositivo só aparece para o Administrador.</summary>
    /// <response code="200">Lista de pontos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet]
    [ProducesResponseType(typeof(RespostaApi<List<PontoResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RespostaApi<List<PontoResponseDto>>>> Listar()
    {
        // Busca os pontos, mostrando a chave só se o usuário for administrador.
        List<PontoResponseDto> pontos = await pontoService.ListarAsync(User.IsInRole(Perfis.Administrador));

        // Devolve 200 OK com a lista.
        return Ok(RespostaApi<List<PontoResponseDto>>.Ok(pontos, $"{pontos.Count} ponto(s) encontrado(s)."));
    }

    /// <summary>Busca um ponto de apoio pelo Id.</summary>
    /// <param name="id">Id do ponto.</param>
    /// <response code="200">Ponto encontrado.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ponto não existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RespostaApi<PontoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RespostaApi<PontoResponseDto>>> BuscarPorId(int id)
    {
        // Busca o ponto.
        PontoResponseDto ponto = await pontoService.BuscarPorIdAsync(id, User.IsInRole(Perfis.Administrador));

        // Devolve 200 OK com o ponto.
        return Ok(RespostaApi<PontoResponseDto>.Ok(ponto, "Ponto encontrado."));
    }

    /// <summary>Cadastra um ponto de apoio (somente Administrador). A API gera a chave que deve ser gravada no ESP32.</summary>
    /// <response code="201">Ponto cadastrado.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="403">Usuário sem perfil de Administrador.</response>
    /// <response code="409">Já existe um ponto com o mesmo código.</response>
    [HttpPost]
    [Authorize(Roles = Perfis.Administrador)]
    [ProducesResponseType(typeof(RespostaApi<PontoResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RespostaApi<PontoResponseDto>>> Cadastrar(PontoRequestDto dto)
    {
        // Cadastra o ponto.
        PontoResponseDto ponto = await pontoService.CadastrarAsync(dto);

        // Devolve 201 Created com o ponto novo.
        return StatusCode(StatusCodes.Status201Created, RespostaApi<PontoResponseDto>.Ok(ponto, $"Ponto {ponto.Codigo} cadastrado com sucesso."));
    }

    /// <summary>Altera um ponto de apoio (somente Administrador). Use "ativo": false para desativar.</summary>
    /// <param name="id">Id do ponto.</param>
    /// <param name="dto">Novos dados do ponto.</param>
    /// <response code="200">Ponto alterado.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="403">Usuário sem perfil de Administrador.</response>
    /// <response code="404">Ponto não existe.</response>
    /// <response code="409">Já existe outro ponto com o mesmo código.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    [ProducesResponseType(typeof(RespostaApi<PontoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RespostaApi<PontoResponseDto>>> Atualizar(int id, PontoRequestDto dto)
    {
        // Altera o ponto.
        PontoResponseDto ponto = await pontoService.AtualizarAsync(id, dto);

        // Devolve 200 OK com o ponto alterado.
        return Ok(RespostaApi<PontoResponseDto>.Ok(ponto, $"Ponto {ponto.Codigo} alterado com sucesso."));
    }

    /// <summary>Gera uma chave nova para o ponto (somente Administrador). A chave antiga para de funcionar.</summary>
    /// <param name="id">Id do ponto.</param>
    /// <response code="200">Chave trocada.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="403">Usuário sem perfil de Administrador.</response>
    /// <response code="404">Ponto não existe.</response>
    [HttpPost("{id:int}/nova-chave")]
    [Authorize(Roles = Perfis.Administrador)]
    [ProducesResponseType(typeof(RespostaApi<PontoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RespostaApi<PontoResponseDto>>> GerarNovaChave(int id)
    {
        // Troca a chave do ponto.
        PontoResponseDto ponto = await pontoService.GerarNovaChaveAsync(id);

        // Devolve 200 OK com a chave nova.
        return Ok(RespostaApi<PontoResponseDto>.Ok(ponto, $"Chave do ponto {ponto.Codigo} trocada. Grave a chave nova no ESP32."));
    }

    /// <summary>Exclui um ponto de apoio que ainda não tem ocorrências (somente Administrador).</summary>
    /// <param name="id">Id do ponto.</param>
    /// <response code="204">Ponto excluído.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="403">Usuário sem perfil de Administrador.</response>
    /// <response code="404">Ponto não existe.</response>
    /// <response code="409">O ponto já tem ocorrências (desative em vez de excluir).</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespostaApi<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(int id)
    {
        // Exclui o ponto.
        await pontoService.ExcluirAsync(id);

        // Devolve 204 No Content (deu certo e não há nada para devolver).
        return NoContent();
    }
}
