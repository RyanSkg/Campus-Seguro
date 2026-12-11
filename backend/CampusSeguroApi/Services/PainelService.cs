// Importa List.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Implementa o painel da equipe: totais por tipo, categoria e status, situação dos pontos e últimas ocorrências.
public class PainelService : IPainelService
{
    // Quantidade de ocorrências mostradas na lista de "últimas".
    private const int QuantidadeDeUltimas = 10;

    // Guarda o repositório de ocorrências.
    private readonly IOcorrenciaRepository ocorrenciaRepositorio;

    // Guarda o repositório de pontos.
    private readonly IPontoDeApoioRepository pontoRepositorio;

    // Método construtor: o ASP.NET Core entrega os repositórios (injeção de dependência).
    public PainelService(IOcorrenciaRepository ocorrenciaRepositorio, IPontoDeApoioRepository pontoRepositorio)
    {
        // Guarda o repositório de ocorrências.
        this.ocorrenciaRepositorio = ocorrenciaRepositorio;

        // Guarda o repositório de pontos.
        this.pontoRepositorio = pontoRepositorio;
    }

    // Monta os números e as listas do painel.
    public async Task<PainelDto> MontarAsync()
    {
        // Cria o painel vazio.
        PainelDto painel = new PainelDto();

        // Começa todos os contadores com zero, para o painel mostrar até os que ainda não tiveram ocorrência.
        foreach (string tipo in TiposDeOcorrencia.Todos)
        {
            // Zera o contador do tipo.
            painel.PorTipo[tipo] = 0;
        }
        foreach (string categoria in CategoriasDeOcorrencia.Todas)
        {
            // Zera o contador da categoria.
            painel.PorCategoria[categoria] = 0;
        }
        foreach (string status in StatusDeOcorrencia.Todos)
        {
            // Zera o contador do status.
            painel.PorStatus[status] = 0;
        }

        // Busca todas as ocorrências.
        List<Ocorrencia> ocorrencias = await ocorrenciaRepositorio.ListarTodasAsync();

        // Percorre cada ocorrência somando nos contadores.
        foreach (Ocorrencia ocorrencia in ocorrencias)
        {
            // Soma no total.
            painel.TotalDeOcorrencias++;

            // Soma no contador do tipo.
            painel.PorTipo[ocorrencia.Tipo] = painel.PorTipo.GetValueOrDefault(ocorrencia.Tipo) + 1;

            // Soma no contador do status.
            painel.PorStatus[ocorrencia.Status] = painel.PorStatus.GetValueOrDefault(ocorrencia.Status) + 1;

            // Verifica se a ocorrência tem categoria (emergência não tem).
            if (ocorrencia.Categoria != null)
            {
                // Soma no contador da categoria.
                painel.PorCategoria[ocorrencia.Categoria] = painel.PorCategoria.GetValueOrDefault(ocorrencia.Categoria) + 1;
            }

            // Verifica se a ocorrência ainda não foi resolvida.
            if (ocorrencia.Status != StatusDeOcorrencia.Resolvida)
            {
                // Soma nas pendentes.
                painel.OcorrenciasPendentes++;

                // Verifica se é uma emergência.
                if (ocorrencia.Tipo == TiposDeOcorrencia.EmergenciaSimulada)
                {
                    // Soma nas emergências pendentes.
                    painel.EmergenciasPendentes++;
                }
            }
        }

        // Busca os pontos de apoio.
        List<PontoDeApoio> pontos = await pontoRepositorio.ListarAsync();

        // Percorre cada ponto.
        foreach (PontoDeApoio ponto in pontos)
        {
            // Coloca o ponto na lista, sem a chave.
            painel.Pontos.Add(ConversorDeDtos.ConverterPonto(ponto, false));

            // Verifica se o ponto está ativo.
            if (ponto.Ativo)
            {
                // Soma nos pontos ativos.
                painel.PontosAtivos++;
            }

            // Verifica se o ponto está online.
            if (ConversorDeDtos.EstaOnline(ponto))
            {
                // Soma nos pontos online.
                painel.PontosOnline++;
            }
        }

        // Busca as últimas ocorrências.
        List<Ocorrencia> ultimas = await ocorrenciaRepositorio.ListarUltimasAsync(QuantidadeDeUltimas);

        // Percorre cada uma convertendo para DTO.
        foreach (Ocorrencia ocorrencia in ultimas)
        {
            // Coloca a ocorrência na lista.
            painel.UltimasOcorrencias.Add(ConversorDeDtos.ConverterOcorrencia(ocorrencia));
        }

        // Devolve o painel montado.
        return painel;
    }
}
