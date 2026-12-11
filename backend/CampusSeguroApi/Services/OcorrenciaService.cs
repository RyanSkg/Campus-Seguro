// Importa Array, ArgumentException e DateTime.
using System;

// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Implementa as regras de negócio das ocorrências.
public class OcorrenciaService : IOcorrenciaService
{
    // Guarda o repositório de ocorrências.
    private readonly IOcorrenciaRepository repositorio;

    // Guarda o repositório de pontos, usado para validar o ponto e a chave do ESP32.
    private readonly IPontoDeApoioRepository pontoRepositorio;

    // Guarda o repositório de usuários, usado para registrar quem atendeu.
    private readonly IUsuarioRepository usuarioRepositorio;

    // Método construtor: o ASP.NET Core entrega os repositórios (injeção de dependência).
    public OcorrenciaService(IOcorrenciaRepository repositorio, IPontoDeApoioRepository pontoRepositorio, IUsuarioRepository usuarioRepositorio)
    {
        // Guarda o repositório de ocorrências.
        this.repositorio = repositorio;

        // Guarda o repositório de pontos.
        this.pontoRepositorio = pontoRepositorio;

        // Guarda o repositório de usuários.
        this.usuarioRepositorio = usuarioRepositorio;
    }

    // Lista as ocorrências já convertidas para DTO.
    public async Task<List<OcorrenciaResponseDto>> ListarAsync(string? status, string? tipo, int? pontoId)
    {
        // Busca as ocorrências no banco.
        List<Ocorrencia> ocorrencias = await repositorio.ListarAsync(status, tipo, pontoId);

        // Cria a lista que vai ser devolvida.
        List<OcorrenciaResponseDto> resposta = new List<OcorrenciaResponseDto>();

        // Percorre cada ocorrência encontrada.
        foreach (Ocorrencia ocorrencia in ocorrencias)
        {
            // Converte a ocorrência para DTO e coloca na lista.
            resposta.Add(ConversorDeDtos.ConverterOcorrencia(ocorrencia));
        }

        // Devolve a lista convertida.
        return resposta;
    }

    // Busca uma ocorrência pelo Id.
    public async Task<OcorrenciaResponseDto> BuscarPorIdAsync(int id)
    {
        // Busca a ocorrência, lançando erro se não existir.
        Ocorrencia ocorrencia = await BuscarOuFalharAsync(id);

        // Devolve a ocorrência convertida.
        return ConversorDeDtos.ConverterOcorrencia(ocorrencia);
    }

    // Registra uma ocorrência pelo painel.
    public async Task<OcorrenciaResponseDto> RegistrarPeloPainelAsync(OcorrenciaRequestDto dto)
    {
        // Busca o ponto informado.
        PontoDeApoio? ponto = await pontoRepositorio.BuscarPorIdAsync(dto.PontoDeApoioId);

        // Verifica se o ponto não existe.
        if (ponto == null)
        {
            // Lança um erro avisando que o ponto não existe.
            throw new RecursoNaoEncontradoException($"O ponto de apoio de Id {dto.PontoDeApoioId} não foi encontrado!");
        }

        // Confere se o ponto pode receber ocorrências.
        ValidarPontoAtivo(ponto);

        // Verifica se veio categoria em uma emergência.
        if (dto.Tipo == TiposDeOcorrencia.EmergenciaSimulada && !string.IsNullOrEmpty(dto.Categoria))
        {
            // Lança um erro, porque a emergência é tratada como prioridade e não leva categoria.
            throw new ArgumentException("Emergência simulada não tem categoria. Deixe o campo categoria vazio.");
        }

        // Verifica se faltou a categoria em uma orientação ou denúncia.
        if (dto.Tipo != TiposDeOcorrencia.EmergenciaSimulada && string.IsNullOrEmpty(dto.Categoria))
        {
            // Lança um erro pedindo a categoria.
            throw new ArgumentException("Informe a categoria da orientação ou da denúncia simulada.");
        }

        // Cria a entidade com os dados do DTO.
        Ocorrencia ocorrencia = new Ocorrencia
        {
            PontoDeApoioId = ponto.Id,
            PontoDeApoio = ponto,
            Tipo = dto.Tipo,
            Categoria = dto.Tipo == TiposDeOcorrencia.EmergenciaSimulada ? null : dto.Categoria,
            Status = StatusDeOcorrencia.Aberta,
            Origem = OrigensDeOcorrencia.Painel,
            Observacao = LimparTexto(dto.Observacao),
            DataDeAbertura = DateTime.UtcNow
        };

        // Salva no banco.
        await repositorio.AdicionarAsync(ocorrencia);

        // Devolve a ocorrência criada (já com Id).
        return ConversorDeDtos.ConverterOcorrencia(ocorrencia);
    }

    // Registra uma ocorrência enviada pelo ESP32.
    public async Task<OcorrenciaResponseDto> RegistrarPeloDispositivoAsync(string? chave, EventoDispositivoDto dto)
    {
        // Descobre qual ponto mandou a ocorrência pela chave.
        PontoDeApoio ponto = await BuscarPontoPelaChaveAsync(chave);

        // Verifica se o código enviado é diferente do código do ponto dono da chave.
        if (!string.IsNullOrWhiteSpace(dto.Ponto) && dto.Ponto != ponto.Codigo)
        {
            // Lança um erro, porque o firmware está configurado com o código ou a chave errados.
            throw new ArgumentException($"A chave enviada é do ponto {ponto.Codigo}, mas o campo ponto veio como {dto.Ponto}. Confira a configuração do ESP32.");
        }

        // Confere se o ponto pode receber ocorrências.
        ValidarPontoAtivo(ponto);

        // Começa sem categoria (é o caso da emergência).
        string? categoria = null;

        // Verifica se o tipo não é emergência.
        if (dto.Tipo != TiposDeOcorrencia.EmergenciaSimulada)
        {
            // Usa a categoria enviada; se não veio, usa a categoria padrão do ponto.
            categoria = string.IsNullOrEmpty(dto.Categoria) ? ponto.CategoriaPadrao : dto.Categoria;
        }

        // Quem envia uma ocorrência também está vivo, então atualiza o último sinal.
        ponto.UltimoSinal = DateTime.UtcNow;

        // Cria a entidade com os dados recebidos.
        Ocorrencia ocorrencia = new Ocorrencia
        {
            PontoDeApoioId = ponto.Id,
            PontoDeApoio = ponto,
            Tipo = dto.Tipo,
            Categoria = categoria,
            Status = StatusDeOcorrencia.Aberta,
            Origem = OrigensDeOcorrencia.Dispositivo,
            DataDeAbertura = DateTime.UtcNow
        };

        // Salva a ocorrência (e o último sinal do ponto, no mesmo SaveChanges).
        await repositorio.AdicionarAsync(ocorrencia);

        // Devolve a ocorrência criada.
        return ConversorDeDtos.ConverterOcorrencia(ocorrencia);
    }

    // Registra o sinal de vida do ESP32.
    public async Task<PontoResponseDto> RegistrarSinalAsync(string? chave)
    {
        // Descobre qual ponto mandou o sinal pela chave.
        PontoDeApoio ponto = await BuscarPontoPelaChaveAsync(chave);

        // Guarda o horário do sinal.
        ponto.UltimoSinal = DateTime.UtcNow;

        // Salva no banco.
        await pontoRepositorio.AtualizarAsync(ponto);

        // Devolve a situação do ponto, sem a chave.
        return ConversorDeDtos.ConverterPonto(ponto, false);
    }

    // Atualiza o atendimento de uma ocorrência.
    public async Task<OcorrenciaResponseDto> AtualizarAsync(int id, OcorrenciaAtualizacaoDto dto, int usuarioId)
    {
        // Busca a ocorrência, lançando erro se não existir.
        Ocorrencia ocorrencia = await BuscarOuFalharAsync(id);

        // Verifica se a ocorrência já foi resolvida.
        if (ocorrencia.Status == StatusDeOcorrencia.Resolvida)
        {
            // Lança um erro, porque o atendimento já foi encerrado.
            throw new RegraDeNegocioException($"A ocorrência {ocorrencia.Id} já foi resolvida e não pode mais ser alterada.");
        }

        // Pega a posição do status atual e do status novo no fluxo (ABERTA = 0, EM_ATENDIMENTO = 1, RESOLVIDA = 2).
        int posicaoAtual = Array.IndexOf(StatusDeOcorrencia.Todos, ocorrencia.Status);
        int posicaoNova = Array.IndexOf(StatusDeOcorrencia.Todos, dto.Status);

        // Verifica se o status novo volta no fluxo.
        if (posicaoNova < posicaoAtual)
        {
            // Lança um erro, porque o atendimento só anda para frente.
            throw new RegraDeNegocioException($"Não é possível voltar a ocorrência {ocorrencia.Id} de {ocorrencia.Status} para {dto.Status}.");
        }

        // Limpa os espaços da observação.
        string? observacao = LimparTexto(dto.Observacao);

        // Verifica se está resolvendo sem dizer o que foi feito.
        if (dto.Status == StatusDeOcorrencia.Resolvida && string.IsNullOrEmpty(observacao))
        {
            // Lança um erro pedindo a observação do encaminhamento.
            throw new ArgumentException("Para resolver a ocorrência, informe na observação o encaminhamento dado (sem dados pessoais).");
        }

        // Verifica se a ocorrência está saindo de ABERTA e ainda não tem responsável.
        if (dto.Status != StatusDeOcorrencia.Aberta && ocorrencia.ResponsavelId == null)
        {
            // Busca o usuário logado.
            Usuario? usuario = await usuarioRepositorio.BuscarPorIdAsync(usuarioId);

            // Verifica se o usuário não existe (ex.: usuário apagado depois de gerar o token).
            if (usuario == null)
            {
                // Lança um erro avisando que o usuário não foi encontrado.
                throw new RecursoNaoEncontradoException($"O usuário de Id {usuarioId} não foi encontrado!");
            }

            // Registra quem assumiu o atendimento.
            ocorrencia.ResponsavelId = usuario.Id;
            ocorrencia.Responsavel = usuario;
        }

        // Verifica se está resolvendo agora.
        if (dto.Status == StatusDeOcorrencia.Resolvida)
        {
            // Guarda a data de conclusão.
            ocorrencia.DataDeConclusao = DateTime.UtcNow;
        }

        // Troca o status.
        ocorrencia.Status = dto.Status;

        // Troca a observação.
        ocorrencia.Observacao = observacao;

        // Salva no banco.
        await repositorio.AtualizarAsync(ocorrencia);

        // Devolve a ocorrência alterada.
        return ConversorDeDtos.ConverterOcorrencia(ocorrencia);
    }

    // Exclui uma ocorrência.
    public async Task ExcluirAsync(int id)
    {
        // Busca a ocorrência, lançando erro se não existir.
        Ocorrencia ocorrencia = await BuscarOuFalharAsync(id);

        // Verifica se a ocorrência ainda não foi resolvida.
        if (ocorrencia.Status != StatusDeOcorrencia.Resolvida)
        {
            // Lança um erro, porque uma ocorrência em aberto não pode sumir do painel.
            throw new RegraDeNegocioException($"Não é possível excluir a ocorrência {ocorrencia.Id}: ela ainda está {ocorrencia.Status}. Só ocorrências resolvidas podem ser excluídas.");
        }

        // Exclui do banco.
        await repositorio.RemoverAsync(ocorrencia);
    }

    // Busca o ponto dono da chave ou lança erro.
    private async Task<PontoDeApoio> BuscarPontoPelaChaveAsync(string? chave)
    {
        // Verifica se a chave não veio no cabeçalho.
        if (string.IsNullOrWhiteSpace(chave))
        {
            // Lança um erro pedindo a chave.
            throw new CredenciaisInvalidasException("Envie a chave do ponto no cabeçalho X-Chave-Dispositivo.");
        }

        // Busca o ponto pela chave.
        PontoDeApoio? ponto = await pontoRepositorio.BuscarPorChaveAsync(chave.Trim());

        // Verifica se nenhum ponto usa essa chave.
        if (ponto == null)
        {
            // Lança um erro sem dizer qual ponto existe, para não ajudar quem tenta adivinhar chaves.
            throw new CredenciaisInvalidasException("Chave do dispositivo inválida.");
        }

        // Devolve o ponto encontrado.
        return ponto;
    }

    // Confere se o ponto está ativo.
    private static void ValidarPontoAtivo(PontoDeApoio ponto)
    {
        // Verifica se o ponto está desativado.
        if (!ponto.Ativo)
        {
            // Lança um erro, porque ponto desativado não recebe ocorrências.
            throw new RegraDeNegocioException($"O ponto {ponto.Codigo} está desativado e não pode receber ocorrências.");
        }
    }

    // Tira os espaços do começo e do fim e transforma texto vazio em null.
    private static string? LimparTexto(string? texto)
    {
        // Verifica se o texto está vazio ou só tem espaços.
        if (string.IsNullOrWhiteSpace(texto))
        {
            // Devolve vazio.
            return null;
        }

        // Devolve o texto sem os espaços sobrando.
        return texto.Trim();
    }

    // Busca a ocorrência pelo Id ou lança erro se não existir.
    private async Task<Ocorrencia> BuscarOuFalharAsync(int id)
    {
        // Busca a ocorrência no banco.
        Ocorrencia? ocorrencia = await repositorio.BuscarPorIdAsync(id);

        // Verifica se a ocorrência não foi encontrada.
        if (ocorrencia == null)
        {
            // Lança um erro avisando que a ocorrência não existe.
            throw new RecursoNaoEncontradoException($"A ocorrência de Id {id} não foi encontrada!");
        }

        // Devolve a ocorrência encontrada.
        return ocorrencia;
    }
}
