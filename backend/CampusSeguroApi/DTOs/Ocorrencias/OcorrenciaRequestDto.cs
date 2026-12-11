// Importa Required, Range, StringLength e as outras validações prontas.
using System.ComponentModel.DataAnnotations;

// Define os dados que a equipe envia para registrar uma ocorrência pelo painel (POST).
public class OcorrenciaRequestDto
{
    // Ponto de apoio relacionado: obrigatório.
    [Range(1, int.MaxValue, ErrorMessage = "Informe o ponto de apoio.")]
    public int PontoDeApoioId { get; set; }

    // Tipo: obrigatório e precisa ser um dos tipos aceitos (validação customizada).
    [Required(ErrorMessage = "O tipo da ocorrência é obrigatório.")]
    [TipoDeOcorrencia]
    public string Tipo { get; set; } = string.Empty;

    // Categoria: obrigatória para orientação e denúncia e vazia para emergência (a regra fica no service).
    [CategoriaDeOcorrencia]
    public string? Categoria { get; set; }

    // Observação da equipe: opcional, até 500 caracteres, sem dados pessoais.
    [StringLength(500, ErrorMessage = "A observação deve ter no máximo 500 caracteres.")]
    public string? Observacao { get; set; }
}
