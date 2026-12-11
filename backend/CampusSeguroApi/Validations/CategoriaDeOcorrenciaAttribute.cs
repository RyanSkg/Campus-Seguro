// Importa ValidationAttribute e ValidationResult, usados para criar validações próprias.
using System.ComponentModel.DataAnnotations;

// Validação customizada: só aceita as categorias de ocorrência que o sistema trabalha.
public class CategoriaDeOcorrenciaAttribute : ValidationAttribute
{
    // Método chamado pelo ASP.NET Core para validar o valor do campo.
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // Converte o valor recebido para texto.
        string? texto = value as string;

        // Verifica se o campo veio vazio; quem cuida de campo obrigatório é o [Required].
        if (string.IsNullOrEmpty(texto))
        {
            // Considera válido.
            return ValidationResult.Success;
        }

        // Percorre cada valor aceito.
        foreach (string valorAceito in CategoriasDeOcorrencia.Todas)
        {
            // Verifica se o valor recebido é um dos aceitos.
            if (texto == valorAceito)
            {
                // Se for, o valor é válido.
                return ValidationResult.Success;
            }
        }

        // Se o laço terminou sem encontrar, retorna o erro listando os valores aceitos.
        return new ValidationResult($"Categoria inválida. Use: {string.Join(", ", CategoriasDeOcorrencia.Todas)}.");
    }
}
