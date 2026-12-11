// Importa JsonPropertyName, usado para escrever os nomes no padrão OAuth2 (access_token...).
using System.Text.Json.Serialization;

// Define o que a API devolve quando o login dá certo.
// Os nomes seguem o padrão OAuth2 para o botão "Authorize" do Swagger entender a resposta.
public class TokenDto
{
    // Token JWT que o cliente deve mandar no cabeçalho "Authorization: Bearer ...".
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    // Tipo do token (sempre "Bearer").
    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "Bearer";

    // Em quantos segundos o token expira.
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    // Dados do usuário que fez login (usados pela interface web).
    [JsonPropertyName("usuario")]
    public UsuarioDto Usuario { get; set; } = new UsuarioDto();
}
