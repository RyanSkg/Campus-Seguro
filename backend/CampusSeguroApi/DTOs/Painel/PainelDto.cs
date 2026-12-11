// Importa List e Dictionary.
using System.Collections.Generic;

// Define os números e as listas mostrados no painel da equipe.
public class PainelDto
{
    // Quantidade total de ocorrências.
    public int TotalDeOcorrencias { get; set; }

    // Quantidade de ocorrências que ainda não foram resolvidas.
    public int OcorrenciasPendentes { get; set; }

    // Quantidade de emergências simuladas que ainda não foram resolvidas.
    public int EmergenciasPendentes { get; set; }

    // Quantidade de pontos ativos que mandaram sinal nos últimos 30 segundos.
    public int PontosOnline { get; set; }

    // Quantidade de pontos ativos.
    public int PontosAtivos { get; set; }

    // Quantidade de ocorrências por tipo (ex.: ORIENTACAO = 5).
    public Dictionary<string, int> PorTipo { get; set; } = new Dictionary<string, int>();

    // Quantidade de ocorrências por categoria.
    public Dictionary<string, int> PorCategoria { get; set; } = new Dictionary<string, int>();

    // Quantidade de ocorrências por status.
    public Dictionary<string, int> PorStatus { get; set; } = new Dictionary<string, int>();

    // Situação de cada ponto (online, último sinal...).
    public List<PontoResponseDto> Pontos { get; set; } = new List<PontoResponseDto>();

    // Últimas ocorrências recebidas, da mais nova para a mais antiga.
    public List<OcorrenciaResponseDto> UltimasOcorrencias { get; set; } = new List<OcorrenciaResponseDto>();
}
