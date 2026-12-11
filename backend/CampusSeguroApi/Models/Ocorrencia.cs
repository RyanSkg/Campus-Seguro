// Importa DateTime.
using System;

// Define a entidade Ocorrencia (cada acionamento de um ponto ou registro da equipe), que vira a tabela "Ocorrencias".
public class Ocorrencia
{
    // Guarda o identificador da ocorrência; o banco gera o número sozinho.
    public int Id { get; set; }

    // Guarda o Id do ponto de onde a ocorrência veio (chave estrangeira para a tabela PontosDeApoio).
    public int PontoDeApoioId { get; set; }

    // Guarda o ponto de onde a ocorrência veio (propriedade de navegação do EF Core).
    public PontoDeApoio? PontoDeApoio { get; set; }

    // Guarda o tipo ("ORIENTACAO", "DENUNCIA_SIMULADA" ou "EMERGENCIA_SIMULADA").
    public string Tipo { get; set; } = TiposDeOcorrencia.Orientacao;

    // Guarda a categoria ("RACISMO", "MACHISMO", "ASSEDIO" ou "DISCRIMINACAO"); emergência não tem categoria.
    public string? Categoria { get; set; }

    // Guarda a situação ("ABERTA", "EM_ATENDIMENTO" ou "RESOLVIDA").
    public string Status { get; set; } = StatusDeOcorrencia.Aberta;

    // Guarda de onde a ocorrência veio ("DISPOSITIVO" ou "PAINEL").
    public string Origem { get; set; } = OrigensDeOcorrencia.Dispositivo;

    // Guarda a observação da equipe sobre o atendimento (sem dados pessoais).
    public string? Observacao { get; set; }

    // Guarda a data e hora (UTC) em que a ocorrência chegou.
    public DateTime DataDeAbertura { get; set; }

    // Guarda a data e hora (UTC) em que a ocorrência foi resolvida (null enquanto não for).
    public DateTime? DataDeConclusao { get; set; }

    // Guarda o Id de quem atendeu (chave estrangeira para a tabela Usuarios; null enquanto ninguém assumiu).
    public int? ResponsavelId { get; set; }

    // Guarda quem atendeu (propriedade de navegação do EF Core).
    public Usuario? Responsavel { get; set; }
}
