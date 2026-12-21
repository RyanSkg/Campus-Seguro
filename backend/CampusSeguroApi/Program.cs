// Importa AppContext e TimeSpan.
using System;

// Importa List.
using System.Collections.Generic;

// Importa CultureInfo, usado para configurar o padrão brasileiro.
using System.Globalization;

// Importa Path, usado para achar o arquivo XML da documentação.
using System.IO;

// Importa Assembly, usado para descobrir o nome do projeto.
using System.Reflection;

// Importa Linq (FirstOrDefault e Select), usado na pasta do front-end e no relatório do health check.
using System.Linq;

// Importa ClaimTypes, usado para dizer qual claim guarda o perfil.
using System.Security.Claims;

// Importa Encoding, usado para transformar a chave do JWT em bytes.
using System.Text;

// Importa JwtBearerDefaults e AddJwtBearer.
using Microsoft.AspNetCore.Authentication.JwtBearer;

// Importa WebApplication e WebApplicationBuilder.
using Microsoft.AspNetCore.Builder;

// Importa HealthCheckOptions, usado para configurar o endpoint /health.
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

// Importa StatusCodes e WriteAsJsonAsync.
using Microsoft.AspNetCore.Http;

// Importa BadRequestObjectResult.
using Microsoft.AspNetCore.Mvc;

// Importa ModelStateEntry e ModelError, usados para juntar os erros de validação.
using Microsoft.AspNetCore.Mvc.ModelBinding;

// Importa UseSqlServer.
using Microsoft.EntityFrameworkCore;

// Importa GetConnectionString e Get (usado para ler a lista do CORS).
using Microsoft.Extensions.Configuration;

// Importa AddScoped, CreateScope e GetRequiredService.
using Microsoft.Extensions.DependencyInjection;

// Importa PhysicalFileProvider, usado para servir as páginas do front-end.
using Microsoft.Extensions.FileProviders;

// Importa HealthReport e HealthStatus, usados no relatório do health check.
using Microsoft.Extensions.Diagnostics.HealthChecks;

// Importa IsDevelopment.
using Microsoft.Extensions.Hosting;

// Importa TokenValidationParameters e SymmetricSecurityKey.
using Microsoft.IdentityModel.Tokens;

// Importa OpenApiInfo e as classes de segurança da documentação do Swagger.
using Microsoft.OpenApi;

// Faz o programa usar o padrão brasileiro (datas e números) nas mensagens da API.
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("pt-BR");

// Cria o construtor da aplicação web, já lendo o appsettings.json.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// Banco de dados
// ---------------------------------------------------------------

// Lê a string de conexão. Em desenvolvimento ela vem do appsettings.Development.json;
// em homologação e produção vem da variável de ambiente ConnectionStrings__ConexaoPadrao
// (no servidor, gravada no web.config pelo pipeline a partir dos segredos do GitHub), para a senha do banco não ficar no código.
string conexao = builder.Configuration.GetConnectionString("ConexaoPadrao")
    ?? throw new InvalidOperationException($"A string de conexão \"ConexaoPadrao\" não foi configurada para o ambiente {builder.Environment.EnvironmentName}. Defina a variável de ambiente ConnectionStrings__ConexaoPadrao.");

// Registra o contexto do EF Core usando o SQL Server.
builder.Services.AddDbContext<AppDbContext>(opcoes => opcoes.UseSqlServer(conexao, sqlServer =>
{
    // Tenta de novo quando a conexão falha por um problema passageiro, por exemplo
    // quando o banco na nuvem demora alguns segundos para responder.
    sqlServer.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
}));

// ---------------------------------------------------------------
// Health check: monitoramento da aplicação
// O endpoint /health responde se a API está no ar e se consegue falar com o banco.
// ---------------------------------------------------------------

// Registra a verificação de saúde, incluindo um teste de conexão com o banco.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("banco");

// ---------------------------------------------------------------
// Injeção de dependência das camadas
// AddScoped: um objeto novo por requisição HTTP.
// ---------------------------------------------------------------

// Registra a camada de repositório.
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPontoDeApoioRepository, PontoDeApoioRepository>();
builder.Services.AddScoped<IOcorrenciaRepository, OcorrenciaRepository>();

// Registra a camada de serviços.
builder.Services.AddScoped<IPontoDeApoioService, PontoDeApoioService>();
builder.Services.AddScoped<IOcorrenciaService, OcorrenciaService>();
builder.Services.AddScoped<IPainelService, PainelService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();

// ---------------------------------------------------------------
// Controllers e padronização dos erros de validação
// ---------------------------------------------------------------

// Registra os controllers e troca a resposta padrão de erro de validação pelo formato RespostaApi.
builder.Services.AddControllers().ConfigureApiBehaviorOptions(opcoes =>
{
    // Define o que a API devolve quando um DTO chega com dados inválidos.
    opcoes.InvalidModelStateResponseFactory = contexto =>
    {
        // Cria a lista de erros.
        List<string> erros = new List<string>();

        // Começa supondo que o JSON do corpo veio bem formatado.
        bool jsonInvalido = false;

        // Percorre cada campo validado (a chave é o nome do campo).
        foreach (KeyValuePair<string, ModelStateEntry> campo in contexto.ModelState)
        {
            // Chaves vazias ou começando com "$" são erros de leitura do JSON (mal formatado ou tipo errado).
            if (campo.Key == string.Empty || campo.Key.StartsWith("$"))
            {
                // Marca que o JSON veio com problema.
                jsonInvalido = true;
            }

            // Percorre cada erro do campo.
            foreach (ModelError erro in campo.Value.Errors)
            {
                // Guarda a mensagem do erro.
                erros.Add(erro.ErrorMessage);
            }
        }

        // Verifica se o problema foi no JSON; nesse caso as mensagens do .NET vêm em inglês.
        if (jsonInvalido)
        {
            // Troca a lista por uma mensagem só, em português.
            erros = new List<string> { "O corpo da requisição não é um JSON válido ou algum campo foi enviado com o tipo errado." };
        }

        // Monta a resposta padrão de falha.
        RespostaApi<object> resposta = RespostaApi<object>.Falha("Os dados enviados são inválidos.", erros);

        // Devolve 400 Bad Request com a resposta.
        return new BadRequestObjectResult(resposta);
    };
});

// ---------------------------------------------------------------
// CORS: liberação do front-end
// O front-end roda em outro endereço (ex.: Live Server na porta 5500), e o navegador
// bloqueia chamadas entre endereços diferentes, a não ser que a API libere.
// ---------------------------------------------------------------

// Lê do appsettings.json os endereços do front-end que podem chamar a API.
string[] origensPermitidas = builder.Configuration.GetSection("Cors:OrigensPermitidas").Get<string[]>() ?? new string[0];

// Registra a política "Frontend": libera esses endereços, qualquer cabeçalho (inclusive o Authorization) e os verbos GET, POST, PUT e DELETE.
builder.Services.AddCors(opcoes =>
{
    // Cria a política com as regras acima.
    opcoes.AddPolicy("Frontend", politica => politica
        .WithOrigins(origensPermitidas)
        .AllowAnyHeader()
        .WithMethods("GET", "POST", "PUT", "DELETE"));
});

// ---------------------------------------------------------------
// Autenticação JWT e autorização por perfil
// ---------------------------------------------------------------

// Lê a chave secreta usada para assinar e conferir os tokens.
// Em homologação e produção ela vem da variável de ambiente Jwt__Chave (nunca do código).
string chaveJwt = builder.Configuration["Jwt:Chave"]
    ?? throw new InvalidOperationException($"A chave do JWT não foi configurada para o ambiente {builder.Environment.EnvironmentName}. Defina a variável de ambiente Jwt__Chave.");

// O HMAC SHA-256 exige uma chave de pelo menos 32 caracteres; confere logo na partida.
if (chaveJwt.Length < 32)
{
    // Para a aplicação com uma mensagem clara, em vez de falhar só no primeiro login.
    throw new InvalidOperationException("A chave do JWT (Jwt__Chave) precisa ter pelo menos 32 caracteres.");
}

// Registra a autenticação usando tokens JWT no cabeçalho "Authorization: Bearer ...".
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(opcoes =>
{
    // Define o que é conferido em cada token recebido.
    opcoes.TokenValidationParameters = new TokenValidationParameters
    {
        // Confere quem emitiu o token.
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Emissor"],

        // Confere para quem o token foi emitido.
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Publico"],

        // Confere se o token não expirou (sem tolerância extra).
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,

        // Confere a assinatura com a chave secreta.
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chaveJwt)),

        // Diz quais claims guardam o nome e o perfil do usuário.
        NameClaimType = ClaimTypes.Name,
        RoleClaimType = ClaimTypes.Role
    };

    // Troca as respostas 401 e 403 (que vêm vazias) pelo formato RespostaApi.
    opcoes.Events = new JwtBearerEvents
    {
        // Chamado quando a rota exige login e o token não veio, é inválido ou expirou.
        OnChallenge = async contexto =>
        {
            // Avisa o ASP.NET Core que esta resposta já está sendo tratada aqui.
            contexto.HandleResponse();

            // Define o código 401 Unauthorized.
            contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;

            // Escreve a resposta padrão.
            await contexto.Response.WriteAsJsonAsync(RespostaApi<object>.Falha("Você precisa estar logado. Envie um token válido.", new List<string> { "Token ausente, inválido ou expirado." }));
        },

        // Chamado quando o usuário está logado, mas o perfil dele não tem permissão.
        OnForbidden = async contexto =>
        {
            // Define o código 403 Forbidden.
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;

            // Escreve a resposta padrão.
            await contexto.Response.WriteAsJsonAsync(RespostaApi<object>.Falha("Seu perfil não tem permissão para esta ação.", new List<string> { "Acesso permitido somente para Administrador." }));
        }
    };
});

// Registra a autorização (usada pelo [Authorize] e pelo [Authorize(Roles = ...)]).
builder.Services.AddAuthorization();

// ---------------------------------------------------------------
// Swagger
// ---------------------------------------------------------------

// Faz o ASP.NET Core enxergar os endpoints para documentar.
builder.Services.AddEndpointsApiExplorer();

// Configura a documentação do Swagger.
builder.Services.AddSwaggerGen(opcoes =>
{
    // Define o título e a versão da documentação.
    opcoes.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API do Campus Seguro",
        Version = "v1",
        Description = $"API REST da rede de pontos de apoio do campus: recebe as ocorrências dos ESP32 e organiza o atendimento da equipe. Ambiente: {builder.Environment.EnvironmentName}."
    });

    // Monta o caminho do XML gerado com os comentários /// dos controllers.
    string arquivoXml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");

    // Usa os comentários /// como descrição dos endpoints.
    opcoes.IncludeXmlComments(arquivoXml);

    // Cria o botão "Authorize" do Swagger no modo usuário e senha (OAuth2 "password"):
    // o Swagger manda o e-mail e a senha para /api/auth/token, recebe o JWT e passa a enviá-lo sozinho.
    opcoes.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Description = "Informe o e-mail em \"username\" e a senha em \"password\" (ex.: admin@campusseguro.com / Admin123). Deixe client_id e client_secret em branco.",
        Flows = new OpenApiOAuthFlows
        {
            Password = new OpenApiOAuthFlow
            {
                TokenUrl = new Uri("/api/auth/token", UriKind.Relative),
                Scopes = new Dictionary<string, string>()
            }
        }
    });

    // Coloca o cadeado em todos os endpoints, para o Swagger mandar o token em todas as requisições.
    opcoes.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("oauth2", documento)] = new List<string>()
    });
});

// Monta a aplicação com tudo que foi registrado acima.
WebApplication app = builder.Build();

// ---------------------------------------------------------------
// Migrations e dados iniciais
// ---------------------------------------------------------------

// Cria um escopo só para pegar o contexto do banco fora de uma requisição.
using (IServiceScope escopo = app.Services.CreateScope())
{
    // Pega o contexto do banco.
    AppDbContext contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

    // Aplica as migrations e cadastra os dados iniciais.
    await SeedDeDados.InicializarAsync(contexto);
}

// ---------------------------------------------------------------
// Pipeline (a ordem importa: cada requisição passa por estes passos de cima para baixo)
// ---------------------------------------------------------------

// Libera o front-end (que roda em outro endereço) para chamar a API; fica primeiro para valer até nas respostas de erro.
app.UseCors("Frontend");

// Transforma as exceções em respostas HTTP padronizadas; fica antes do resto para pegar erro de qualquer lugar.
app.UseMiddleware<TratamentoDeErrosMiddleware>();

// O Swagger fica sempre ligado em desenvolvimento e, nos outros ambientes, só se "Swagger:Habilitado" for true
// (ligado em homologação e produção para testar a API online).
bool swaggerHabilitado = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Habilitado");

// Verifica se o Swagger deve ser publicado.
if (swaggerHabilitado)
{
    // Publica o JSON da documentação em /swagger/v1/swagger.json.
    app.UseSwagger();

    // Publica a tela do Swagger em /swagger.
    app.UseSwaggerUI(opcoes =>
    {
        // Diz qual JSON a tela deve ler.
        opcoes.SwaggerEndpoint("/swagger/v1/swagger.json", "API do Campus Seguro v1");

        // Define o título da aba do navegador.
        opcoes.DocumentTitle = "Swagger - Campus Seguro";
    });
}

// ---------------------------------------------------------------
// Front-end servido pela própria API
// Em produção, as páginas da pasta frontend são entregues no mesmo endereço da API:
// um deploy só, e o navegador não precisa de CORS porque página e API têm a mesma origem.
// ---------------------------------------------------------------

// Lugares onde a pasta frontend pode estar: ao lado do executável (depois do publish/build)
// ou na raiz do repositório (rodando pelo Visual Studio, com as páginas sendo editadas).
string[] pastasPossiveis =
{
    Path.Combine(AppContext.BaseDirectory, "frontend"),
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "frontend"))
};

// Em desenvolvimento usa primeiro a pasta do repositório, para as alterações aparecerem sem recompilar.
if (app.Environment.IsDevelopment())
{
    // Inverte a ordem da busca.
    Array.Reverse(pastasPossiveis);
}

// Pega a primeira pasta que existe e tem o index.html.
string? pastaFrontend = pastasPossiveis.FirstOrDefault(pasta => File.Exists(Path.Combine(pasta, "index.html")));

// Só liga as páginas se a pasta foi encontrada.
if (pastaFrontend != null)
{
    // Cria o leitor de arquivos da pasta do front-end.
    PhysicalFileProvider arquivosDoFrontend = new PhysicalFileProvider(pastaFrontend);

    // Endereços limpos: /painel abre o painel.html, e quem digitar /painel.html é levado para /painel.
    app.Use(async (contexto, proximo) =>
    {
        // Pega o caminho pedido (ex.: "/painel").
        string caminho = contexto.Request.Path.Value ?? "/";

        // Verifica se o endereço termina em ".html".
        if (caminho.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            // Tira o ".html"; o "/index" vira só "/".
            string semExtensao = caminho.Substring(0, caminho.Length - ".html".Length);
            string destino = semExtensao.Equals("/index", StringComparison.OrdinalIgnoreCase) ? "/" : semExtensao;

            // Redireciona para o endereço limpo, mantendo os filtros da URL (ex.: ?status=ABERTA).
            contexto.Response.Redirect(destino + contexto.Request.QueryString, permanent: true);
            return;
        }

        // Verifica se é um endereço sem extensão que não é da API, do Swagger ou do health check.
        bool ehPagina = caminho != "/"
            && !Path.HasExtension(caminho)
            && !caminho.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
            && !caminho.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            && !caminho.StartsWith("/health", StringComparison.OrdinalIgnoreCase);

        // Se for, e existir a página com esse nome, entrega o arquivo .html correspondente.
        if (ehPagina)
        {
            // Monta o nome do arquivo (ex.: "/painel" -> "/painel.html").
            string arquivo = caminho.TrimEnd('/') + ".html";

            // Troca o caminho só se o arquivo existir; senão segue e dá 404 normalmente.
            if (arquivosDoFrontend.GetFileInfo(arquivo).Exists)
            {
                contexto.Request.Path = arquivo;
            }
        }

        // Continua para o próximo passo do pipeline.
        await proximo();
    });

    // Faz o endereço "/" abrir o index.html (página inicial).
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = arquivosDoFrontend });

    // Entrega os arquivos HTML, CSS e JavaScript.
    app.UseStaticFiles(new StaticFileOptions { FileProvider = arquivosDoFrontend });
}

// Lê o token de cada requisição e descobre quem é o usuário.
app.UseAuthentication();

// Confere se o usuário pode acessar a rota pedida.
app.UseAuthorization();

// Liga as rotas dos controllers.
app.MapControllers();

// Publica o health check em /health (sem login), devolvendo um JSON com o estado da API e do banco.
// Usado no monitoramento da hospedagem e para conferir rapidamente se o deploy funcionou.
app.MapHealthChecks("/health", new HealthCheckOptions
{
    // Monta a resposta em JSON.
    ResponseWriter = async (contexto, relatorio) =>
    {
        // Define o tipo da resposta.
        contexto.Response.ContentType = "application/json; charset=utf-8";

        // Escreve o estado geral, o ambiente e o estado de cada verificação (ex.: "banco").
        await contexto.Response.WriteAsJsonAsync(new
        {
            status = relatorio.Status.ToString(),
            ambiente = app.Environment.EnvironmentName,
            horarioUtc = DateTime.UtcNow,
            verificacoes = relatorio.Entries.Select(item => new { nome = item.Key, status = item.Value.Status.ToString() })
        });
    }
});

// Inicia a API.
app.Run();
