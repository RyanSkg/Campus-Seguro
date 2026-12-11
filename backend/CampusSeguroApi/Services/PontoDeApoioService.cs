// Importa Convert e DateTime.
using System;

// Importa List.
using System.Collections.Generic;

// Importa RandomNumberGenerator, usado para gerar chaves difíceis de adivinhar.
using System.Security.Cryptography;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Implementa as regras de negócio dos pontos de apoio.
public class PontoDeApoioService : IPontoDeApoioService
{
    // Guarda o repositório de pontos.
    private readonly IPontoDeApoioRepository repositorio;

    // Método construtor: o ASP.NET Core entrega o repositório (injeção de dependência).
    public PontoDeApoioService(IPontoDeApoioRepository repositorio)
    {
        // Guarda o repositório recebido.
        this.repositorio = repositorio;
    }

    // Lista os pontos já convertidos para DTO.
    public async Task<List<PontoResponseDto>> ListarAsync(bool mostrarChave)
    {
        // Busca os pontos no banco.
        List<PontoDeApoio> pontos = await repositorio.ListarAsync();

        // Cria a lista que vai ser devolvida.
        List<PontoResponseDto> resposta = new List<PontoResponseDto>();

        // Percorre cada ponto encontrado.
        foreach (PontoDeApoio ponto in pontos)
        {
            // Converte o ponto para DTO e coloca na lista.
            resposta.Add(ConversorDeDtos.ConverterPonto(ponto, mostrarChave));
        }

        // Devolve a lista convertida.
        return resposta;
    }

    // Busca um ponto pelo Id.
    public async Task<PontoResponseDto> BuscarPorIdAsync(int id, bool mostrarChave)
    {
        // Busca o ponto, lançando erro se não existir.
        PontoDeApoio ponto = await BuscarOuFalharAsync(id);

        // Devolve o ponto convertido.
        return ConversorDeDtos.ConverterPonto(ponto, mostrarChave);
    }

    // Cadastra um ponto novo.
    public async Task<PontoResponseDto> CadastrarAsync(PontoRequestDto dto)
    {
        // Confere se o código já está sendo usado por outro ponto.
        await ValidarCodigoAsync(dto.Codigo, 0);

        // Cria a entidade com os dados do DTO.
        PontoDeApoio ponto = new PontoDeApoio
        {
            Codigo = dto.Codigo,
            Nome = dto.Nome.Trim(),
            Localizacao = dto.Localizacao.Trim(),
            CategoriaPadrao = dto.CategoriaPadrao,
            Ativo = dto.Ativo,
            ChaveDoDispositivo = GerarChave(),
            DataDeCadastro = DateTime.UtcNow
        };

        // Salva no banco.
        await repositorio.AdicionarAsync(ponto);

        // Devolve o ponto criado com a chave, para o administrador gravar no ESP32.
        return ConversorDeDtos.ConverterPonto(ponto, true);
    }

    // Altera um ponto.
    public async Task<PontoResponseDto> AtualizarAsync(int id, PontoRequestDto dto)
    {
        // Busca o ponto, lançando erro se não existir.
        PontoDeApoio ponto = await BuscarOuFalharAsync(id);

        // Confere se o código novo já está sendo usado por outro ponto.
        await ValidarCodigoAsync(dto.Codigo, id);

        // Troca o código.
        ponto.Codigo = dto.Codigo;

        // Troca o nome.
        ponto.Nome = dto.Nome.Trim();

        // Troca a localização.
        ponto.Localizacao = dto.Localizacao.Trim();

        // Troca a categoria padrão.
        ponto.CategoriaPadrao = dto.CategoriaPadrao;

        // Ativa ou desativa o ponto.
        ponto.Ativo = dto.Ativo;

        // Salva no banco.
        await repositorio.AtualizarAsync(ponto);

        // Devolve o ponto alterado.
        return ConversorDeDtos.ConverterPonto(ponto, true);
    }

    // Gera uma chave nova para o ponto.
    public async Task<PontoResponseDto> GerarNovaChaveAsync(int id)
    {
        // Busca o ponto, lançando erro se não existir.
        PontoDeApoio ponto = await BuscarOuFalharAsync(id);

        // Troca a chave; o ESP32 precisa ser gravado de novo com a chave nova.
        ponto.ChaveDoDispositivo = GerarChave();

        // Salva no banco.
        await repositorio.AtualizarAsync(ponto);

        // Devolve o ponto com a chave nova.
        return ConversorDeDtos.ConverterPonto(ponto, true);
    }

    // Exclui um ponto.
    public async Task ExcluirAsync(int id)
    {
        // Busca o ponto, lançando erro se não existir.
        PontoDeApoio ponto = await BuscarOuFalharAsync(id);

        // Verifica se o ponto já enviou ocorrências.
        if (await repositorio.PossuiOcorrenciasAsync(id))
        {
            // Lança um erro, porque apagar o ponto apagaria o histórico das ocorrências.
            throw new RegraDeNegocioException($"Não é possível excluir o ponto {ponto.Codigo}: ele já tem ocorrências registradas. Desative o ponto em vez de excluir.");
        }

        // Exclui do banco.
        await repositorio.RemoverAsync(ponto);
    }

    // Confere se o código já está sendo usado por outro ponto.
    private async Task ValidarCodigoAsync(string codigo, int idIgnorado)
    {
        // Verifica se existe outro ponto com o mesmo código.
        if (await repositorio.CodigoJaExisteAsync(codigo, idIgnorado))
        {
            // Lança um erro avisando que o código está repetido.
            throw new RegraDeNegocioException($"Já existe um ponto com o código {codigo}!");
        }
    }

    // Busca o ponto pelo Id ou lança erro se não existir.
    private async Task<PontoDeApoio> BuscarOuFalharAsync(int id)
    {
        // Busca o ponto no banco.
        PontoDeApoio? ponto = await repositorio.BuscarPorIdAsync(id);

        // Verifica se o ponto não foi encontrado.
        if (ponto == null)
        {
            // Lança um erro avisando que o ponto não existe.
            throw new RecursoNaoEncontradoException($"O ponto de apoio de Id {id} não foi encontrado!");
        }

        // Devolve o ponto encontrado.
        return ponto;
    }

    // Gera uma chave aleatória de 32 caracteres para o ESP32.
    private static string GerarChave()
    {
        // Sorteia 16 bytes aleatórios com o gerador seguro do .NET.
        byte[] bytes = RandomNumberGenerator.GetBytes(16);

        // Converte os bytes para texto em hexadecimal minúsculo (ex.: "3f9a...").
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
