// Importa Required, StringLength e as outras validações prontas.
using System.ComponentModel.DataAnnotations;

// Define os dados que a equipe envia para atualizar o atendimento de uma ocorrência (PUT).
public class OcorrenciaAtualizacaoDto
{
    // Nova situação: obrigatória e precisa ser uma das situações aceitas (validação customizada).
    [Required(ErrorMessage = "O status é obrigatório.")]
    [StatusDeOcorrencia]
    public string Status { get; set; } = string.Empty;

    // Observação do atendimento: até 500 caracteres; obrigatória para resolver (a regra fica no service).
    [StringLength(500, ErrorMessage = "A observação deve ter no máximo 500 caracteres.")]
    public string? Observacao { get; set; }
}
