// Importa Required e as outras validações prontas.
using System.ComponentModel.DataAnnotations;

// Define os dados que o ESP32 envia quando alguém aperta um botão do ponto.
public class EventoDispositivoDto
{
    // Código do ponto (opcional); se vier, precisa ser o mesmo do ponto dono da chave.
    public string? Ponto { get; set; }

    // Tipo: obrigatório e precisa ser um dos tipos aceitos (validação customizada).
    [Required(ErrorMessage = "O tipo da ocorrência é obrigatório.")]
    [TipoDeOcorrencia]
    public string Tipo { get; set; } = string.Empty;

    // Categoria (opcional); se não vier, a API usa a categoria padrão do ponto.
    [CategoriaDeOcorrencia]
    public string? Categoria { get; set; }
}
