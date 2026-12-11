// Importa DateTime.
using System;

// Define os dados de uma ocorrência que a API devolve.
public class OcorrenciaResponseDto
{
    // Identificador da ocorrência.
    public int Id { get; set; }

    // Id do ponto de onde a ocorrência veio.
    public int PontoDeApoioId { get; set; }

    // Código do ponto (ex.: PONTO-01).
    public string PontoCodigo { get; set; } = string.Empty;

    // Nome do ponto.
    public string PontoNome { get; set; } = string.Empty;

    // Tipo da ocorrência.
    public string Tipo { get; set; } = string.Empty;

    // Categoria (vazia na emergência).
    public string? Categoria { get; set; }

    // Situação do atendimento.
    public string Status { get; set; } = string.Empty;

    // De onde a ocorrência veio (DISPOSITIVO ou PAINEL).
    public string Origem { get; set; } = string.Empty;

    // Diz se a ocorrência é prioritária (emergência simulada).
    public bool Prioritaria { get; set; }

    // Observação da equipe.
    public string? Observacao { get; set; }

    // Data e hora (UTC) em que a ocorrência chegou.
    public DateTime DataDeAbertura { get; set; }

    // Data e hora (UTC) em que foi resolvida.
    public DateTime? DataDeConclusao { get; set; }

    // Id de quem atendeu.
    public int? ResponsavelId { get; set; }

    // Nome de quem atendeu (vazio enquanto ninguém assumiu).
    public string ResponsavelNome { get; set; } = string.Empty;
}
