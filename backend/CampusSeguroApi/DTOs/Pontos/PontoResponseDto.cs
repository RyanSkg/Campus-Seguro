// Importa DateTime.
using System;

// Define os dados de um ponto de apoio que a API devolve.
public class PontoResponseDto
{
    // Identificador do ponto.
    public int Id { get; set; }

    // Código do ponto (ex.: PONTO-01).
    public string Codigo { get; set; } = string.Empty;

    // Nome do ponto.
    public string Nome { get; set; } = string.Empty;

    // Onde o ponto está instalado.
    public string Localizacao { get; set; } = string.Empty;

    // Categoria usada quando o ponto não informa a categoria.
    public string CategoriaPadrao { get; set; } = string.Empty;

    // Diz se o ponto está ativo.
    public bool Ativo { get; set; }

    // Diz se o ponto mandou sinal de vida nos últimos 30 segundos.
    public bool Online { get; set; }

    // Data e hora (UTC) do último sinal de vida.
    public DateTime? UltimoSinal { get; set; }

    // Quantidade de ocorrências enviadas pelo ponto.
    public int TotalDeOcorrencias { get; set; }

    // Chave que o ESP32 usa para enviar ocorrências; só aparece para o Administrador.
    public string? ChaveDoDispositivo { get; set; }

    // Data e hora (UTC) do cadastro.
    public DateTime DataDeCadastro { get; set; }
}
