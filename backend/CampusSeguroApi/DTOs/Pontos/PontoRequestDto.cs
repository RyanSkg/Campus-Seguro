// Importa Required, StringLength, RegularExpression e as outras validações prontas.
using System.ComponentModel.DataAnnotations;

// Define os dados que o administrador envia para cadastrar ou alterar um ponto de apoio (POST e PUT).
public class PontoRequestDto
{
    // Código do ponto: obrigatório, de 3 a 20 caracteres, só letras maiúsculas, números e hífen (ex.: PONTO-01).
    [Required(ErrorMessage = "O código do ponto é obrigatório.")]
    [RegularExpression("^[A-Z0-9-]{3,20}$", ErrorMessage = "O código deve ter de 3 a 20 caracteres, usando só letras maiúsculas, números e hífen (ex.: PONTO-01).")]
    public string Codigo { get; set; } = string.Empty;

    // Nome do ponto: obrigatório, de 3 a 100 caracteres.
    [Required(ErrorMessage = "O nome do ponto é obrigatório.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome do ponto deve ter entre 3 e 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    // Localização: obrigatória, de 3 a 150 caracteres.
    [Required(ErrorMessage = "A localização é obrigatória.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "A localização deve ter entre 3 e 150 caracteres.")]
    public string Localizacao { get; set; } = string.Empty;

    // Categoria padrão: obrigatória e precisa ser uma das categorias aceitas (validação customizada).
    [Required(ErrorMessage = "A categoria padrão é obrigatória.")]
    [CategoriaDeOcorrencia]
    public string CategoriaPadrao { get; set; } = string.Empty;

    // Diz se o ponto está ativo (pode enviar ocorrências).
    public bool Ativo { get; set; } = true;
}
