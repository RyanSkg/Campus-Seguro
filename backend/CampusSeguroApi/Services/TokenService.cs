// Importa DateTime e Convert.
using System;

// Importa List, usada para guardar as claims.
using System.Collections.Generic;

// Importa JwtSecurityToken e JwtSecurityTokenHandler, usados para montar o token.
using System.IdentityModel.Tokens.Jwt;

// Importa Claim e ClaimTypes, as "informações" que vão dentro do token.
using System.Security.Claims;

// Importa Encoding, usado para transformar a chave secreta em bytes.
using System.Text;

// Importa IConfiguration, usado para ler a seção "Jwt" do appsettings.json.
using Microsoft.Extensions.Configuration;

// Importa SymmetricSecurityKey e SigningCredentials, usados para assinar o token.
using Microsoft.IdentityModel.Tokens;

// Gera os tokens JWT entregues no login.
public class TokenService : ITokenService
{
    // Guarda as configurações da aplicação.
    private readonly IConfiguration configuracao;

    // Método construtor: o ASP.NET Core entrega as configurações (injeção de dependência).
    public TokenService(IConfiguration configuracao)
    {
        // Guarda as configurações recebidas.
        this.configuracao = configuracao;
    }

    // Gera o token JWT do usuário informado.
    public TokenDto GerarToken(Usuario usuario)
    {
        // Lê a chave secreta do appsettings.json.
        string chave = configuracao["Jwt:Chave"] ?? throw new InvalidOperationException("A chave do JWT não foi configurada.");

        // Lê por quantas horas o token vale.
        int horas = Convert.ToInt32(configuracao["Jwt:ExpiracaoEmHoras"] ?? "2");

        // Calcula quando o token expira (em UTC, como o padrão JWT pede).
        DateTime expiracao = DateTime.UtcNow.AddHours(horas);

        // Cria a lista de claims (informações do usuário guardadas dentro do token).
        List<Claim> claims = new List<Claim>();

        // Guarda o Id do usuário.
        claims.Add(new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()));

        // Guarda o nome do usuário.
        claims.Add(new Claim(ClaimTypes.Name, usuario.Nome));

        // Guarda o e-mail do usuário.
        claims.Add(new Claim(ClaimTypes.Email, usuario.Email));

        // Guarda o perfil do usuário; é essa claim que o [Authorize(Roles = ...)] confere.
        claims.Add(new Claim(ClaimTypes.Role, usuario.Perfil));

        // Transforma a chave secreta em uma chave de segurança.
        SymmetricSecurityKey chaveDeSeguranca = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave));

        // Define que o token vai ser assinado com HMAC SHA-256.
        SigningCredentials credenciais = new SigningCredentials(chaveDeSeguranca, SecurityAlgorithms.HmacSha256);

        // Monta o token com emissor, público, claims, validade e assinatura.
        JwtSecurityToken token = new JwtSecurityToken(
            issuer: configuracao["Jwt:Emissor"],
            audience: configuracao["Jwt:Publico"],
            claims: claims,
            expires: expiracao,
            signingCredentials: credenciais);

        // Transforma o token em texto (o "eyJhbGciOi...").
        string tokenEmTexto = new JwtSecurityTokenHandler().WriteToken(token);

        // Monta o DTO de resposta no padrão OAuth2.
        return new TokenDto
        {
            AccessToken = tokenEmTexto,
            TokenType = "Bearer",
            ExpiresIn = horas * 60 * 60,
            Usuario = new UsuarioDto { Id = usuario.Id, Nome = usuario.Nome, Email = usuario.Email, Perfil = usuario.Perfil }
        };
    }
}
