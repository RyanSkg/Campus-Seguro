# Campus Seguro — API REST + Painel Web + Pontos de Apoio ESP32

[![CI/CD](https://github.com/RyanSkg/Campus-Seguro/actions/workflows/ci-cd.yml/badge.svg)](https://github.com/RyanSkg/Campus-Seguro/actions/workflows/ci-cd.yml)

Rede de **pontos de apoio físicos** espalhados pelo campus. Cada ponto é um **ESP32** com três botões: **orientação** (verde), **denúncia simulada** (amarelo) e **emergência simulada** (vermelho). Quando alguém aperta um botão, o ponto envia a ocorrência para uma **API REST em ASP.NET Core (.NET 10)**, que grava tudo em **SQL Server**. A equipe acompanha e atende as ocorrências em um **painel web em Bootstrap**, com login **JWT** e perfis de acesso.

A aplicação é implantada na nuvem na **MonsterASP.NET** (site ASP.NET Core + banco SQL Server), com build, testes e deploy automatizados pelo **GitHub Actions**.

> Protótipo acadêmico com **dados fictícios**. O sistema não guarda nomes, documentos ou relatos que identifiquem pessoas e **não substitui** os canais oficiais da instituição nem os serviços de emergência.

| Documento | Conteúdo |
|---|---|
| **README** (este arquivo) | Documentação técnica: tecnologias, arquitetura, ambientes, execução e endpoints |
| [Documentação funcional](docs/DOCUMENTACAO_FUNCIONAL.md) | Objetivo, perfis, regras de negócio e funcionalidades |
| [Documentação da implantação (PDF)](docs/Campus-Seguro-Implantacao-e-Documentacao.pdf) | Documento completo da entrega: preparação, implantação, validação online e documentação técnica e funcional, com evidências |
| [Guia de implantação](docs/DEPLOY.md) | Passo a passo do banco na nuvem, das variáveis de ambiente e do deploy |
| [Coleção do Postman](docs/postman/CampusSeguro.postman_collection.json) | Testes de todos os endpoints, local ou em produção |
| [Script do banco](banco/script-banco.sql) | Criação das tabelas (gerado das migrations) |
| [Firmware do ponto](esp32/campus_seguro_ponto/campus_seguro_ponto.ino) | Código do ESP32 (Arduino IDE) |

## Acesso online

| O quê | Endereço |
|---|---|
| Página inicial | https://campusseguro.runasp.net |
| Painel da equipe | https://campusseguro.runasp.net/painel (entrar em /login) |
| Swagger | https://campusseguro.runasp.net/swagger |
| Saúde da API e do banco | https://campusseguro.runasp.net/health |

> Hospedado na MonsterASP.NET (datacenter na Europa). O primeiro acesso depois de um tempo parado pode levar alguns segundos. Para publicar em outro site, veja o [guia de implantação](docs/DEPLOY.md).

Usuários de demonstração:

| Usuário | Perfil | E-mail | Senha | Pode |
|---|---|---|---|---|
| Coordenação de Apoio | Administrador | admin@campusseguro.com | Admin123 | tudo, incluindo cadastrar pontos e excluir ocorrências resolvidas |
| Equipe de Atendimento | Operador | operador@campusseguro.com | Operador123 | ver o painel, registrar e atender ocorrências |

Pontos de demonstração: `PONTO-01` (Bloco A) e `PONTO-02` (Biblioteca).

## Tecnologias utilizadas

| Camada | Tecnologia |
|---|---|
| Linguagem | C# 14 |
| API | ASP.NET Core Web API (.NET 10) |
| Acesso a dados | Entity Framework Core 10 + Migrations |
| Banco de dados | SQL Server (LocalDB no desenvolvimento, SQL Server 2025 da hospedagem em produção) |
| Segurança | JWT Bearer (HMAC SHA-256), autorização por perfil, senhas com `PasswordHasher`, chave própria por ponto (`X-Chave-Dispositivo`) |
| Documentação | Swagger (Swashbuckle) com os comentários XML dos controllers |
| Painel web | HTML, CSS, JavaScript (`fetch`) e Bootstrap 5.3 |
| Hardware | ESP32 (Arduino IDE), 3 botões e 3 LEDs, HTTPS com `WiFiClientSecure` |
| Monitoramento | Health check (`/health`) com teste de conexão ao banco, sinal de vida dos pontos, gráficos e logs do painel da hospedagem |
| Nuvem | MonsterASP.NET, plano gratuito (site ASP.NET Core em IIS + banco MSSQL), publicação por Web Deploy |
| CI/CD | GitHub Actions |
| Testes | Swagger, Postman e teste de fumaça automatizado (`testes/teste-de-fumaca.sh`) |
| Versionamento | Git e GitHub |

## Arquitetura

```
Campus-Seguro/
├── backend/                 API REST em ASP.NET Core (abre no Visual Studio pelo CampusSeguroApi.sln)
│   └── CampusSeguroApi/
│       ├── Controllers/     Pontos, Ocorrencias, Painel, Dispositivos (ESP32) e Auth (token)
│       ├── DTOs/            dados que entram e saem da API (com as validações)
│       ├── Services/        regras de negócio (+ Interfaces/)
│       ├── Repositories/    acesso ao banco com o EF Core (+ Interfaces/)
│       ├── Models/          entidades que viram tabelas e listas de valores aceitos
│       ├── Data/            AppDbContext, dados iniciais e fábrica usada pelas ferramentas do EF
│       ├── Migrations/      histórico do banco
│       ├── Exceptions/      exceções próprias do sistema
│       ├── Middlewares/     tratamento de erros centralizado
│       └── Validations/     validações customizadas
├── frontend/                página inicial e painel web (login, painel, ocorrências e pontos de apoio)
├── esp32/                   firmware do ponto de apoio
├── banco/                   script SQL do banco
├── testes/                  teste de fumaça (roda local, no pipeline e contra o site publicado)
├── docs/                    documentação funcional, guia de implantação e coleção do Postman
└── .github/workflows/       pipeline de CI/CD
```

Fluxo das ocorrências:

```
Ponto de apoio (ESP32)                         Painel web / Swagger / Postman
  botão → POST /api/dispositivos/eventos         HTTPS + JSON
  a cada 10 s → POST /api/dispositivos/sinal     token JWT no cabeçalho Authorization
  cabeçalho X-Chave-Dispositivo                         │
        │                                               │
        └──────────────────────┬────────────────────────┘
                               ▼
   Controller  ──►  Service  ──►  Repository  ──►  AppDbContext  ──►  SQL Server
   (HTTP)          (regras)       (consultas)      (EF Core)          (SQL Server)
```

Cada camada só conhece a **interface** da camada de baixo (`IOcorrenciaService`, `IOcorrenciaRepository`...); as implementações são entregues pela injeção de dependência no `Program.cs` (`AddScoped`).

Implantação:

```
GitHub (push na main)
   │
   ▼
GitHub Actions ── build ── script do banco ── API em homologação + SQL Server ── teste de fumaça
   │
   ▼ (se tudo passou)
MonsterASP.NET: site (IIS, .NET 10)  ──── rede interna do datacenter ────►  banco SQL Server 2025
   │  entrega a API, o Swagger e o painel web no mesmo endereço
   ▼
Equipe no navegador ou no celular  +  pontos ESP32 pela internet (HTTPS)
```

Em produção, a própria API entrega as páginas da pasta `frontend` (um deploy só, e página e API ficam no mesmo endereço, sem precisar de CORS).

## Ambientes

| | Desenvolvimento | Homologação | Produção |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` | `Staging` | `Production` |
| Onde roda | Visual Studio / `dotnet run` | GitHub Actions (a cada push) | MonsterASP.NET |
| Banco | SQL Server LocalDB | SQL Server 2022 em container | SQL Server 2025 (MonsterASP.NET) |
| Configuração | `appsettings.Development.json` | `appsettings.Staging.json` + variáveis de ambiente | `appsettings.Production.json` + variáveis de ambiente |
| Swagger | ligado | ligado | ligado (para a validação online) |
| Logs | Information | Information | Warning |
| Dados iniciais | criados na 1ª execução | criados a cada execução do pipeline | criados na 1ª execução |

A string de conexão e a chave do JWT **não ficam no código** em homologação e produção: vêm de variáveis de ambiente. Se alguma faltar, a API não sobe e o log diz exatamente qual variável configurar.

### Variáveis de ambiente

| Variável | Obrigatória em | Exemplo / descrição |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | todos | `Production` |
| `ConnectionStrings__ConexaoPadrao` | homologação e produção | `Server=dbXXXXX.databaseasp.net; Database=dbXXXXX; User Id=dbXXXXX; Password=...; Encrypt=False; MultipleActiveResultSets=True;` (em produção vem do segredo `CONEXAO_BANCO` do GitHub) |
| `Jwt__Chave` | homologação e produção | texto aleatório com **pelo menos 32 caracteres** (em produção vem do segredo `JWT_CHAVE` do GitHub) |
| `Jwt__ExpiracaoEmHoras` | opcional | `2` (padrão) |
| `Swagger__Habilitado` | opcional | `true` (padrão) ou `false` para esconder o Swagger |

> No .NET, `__` (dois sublinhados) na variável de ambiente equivale ao `:` do `appsettings.json`: `Jwt__Chave` preenche `Jwt:Chave`.

## Instruções de execução (local)

**Pré-requisitos:** Visual Studio 2022 (ou mais novo) com o SDK do .NET 10 e o SQL Server LocalDB, que vem junto com o Visual Studio. Para o ponto de apoio: Arduino IDE com o pacote de placas ESP32.

1. Clone o repositório:

    ```
    git clone https://github.com/RyanSkg/Campus-Seguro.git
    ```

2. Abra `backend/CampusSeguroApi.sln` no Visual Studio e aperte **F5**. Ou, pelo terminal:

    ```
    cd backend/CampusSeguroApi
    dotnet run
    ```

3. A API sobe em http://localhost:5080 e abre o Swagger. A página inicial fica em http://localhost:5080 e o painel em http://localhost:5080/painel (a própria API entrega as páginas, com endereços limpos: `/login`, `/painel`, `/ocorrencias` e `/pontos`).

Na primeira execução, a API aplica as migrations sozinha (cria o banco `CampusSeguroDb`) e cadastra os dados iniciais: os dois usuários e os pontos `PONTO-01` e `PONTO-02`.

Para aplicar as migrations na mão: `dotnet ef database update` (ou `Update-Database` no Console do Gerenciador de Pacotes).

Rodando pelo Visual Studio, a API entrega as páginas direto da pasta `frontend` do repositório: depois de editar um HTML, CSS ou JavaScript, basta recarregar o navegador.

### Ponto de apoio (ESP32)

1. Monte o circuito: botões nos GPIO 17 (orientação), 19 (denúncia) e 18 (emergência), com o outro lado no GND; LEDs nos GPIO 5 (verde), 21 (amarelo) e 22 (vermelho), cada um com resistor de 220 ohms.
2. No painel, entre como Administrador, abra **Pontos de apoio**, edite (ou cadastre) o ponto e copie a **chave do dispositivo**.
3. Abra `esp32/campus_seguro_ponto/campus_seguro_ponto.ino` e preencha `WIFI_SSID`, `WIFI_PASS`, `SERVIDOR`, `PONTO_ID` e `CHAVE_DISPOSITIVO`.
    - API publicada: `SERVIDOR = "https://campusseguro.runasp.net"`.
    - API local: rode com `dotnet run --urls http://0.0.0.0:5080` e use `SERVIDOR = "http://IP_DO_COMPUTADOR:5080"` (ESP32 e computador na mesma rede, porta 5080 liberada no firewall).
4. Envie para a placa. No Monitor Serial (115200) deve aparecer `TESTE: API OK, ponto reconhecido`, e o ponto fica **Online** no painel.

No botão de **denúncia**, a quantidade de cliques escolhe a categoria: **1 clique = racismo, 2 = machismo, 3 = assédio, 4 = discriminação**. O ponto espera 1,5 segundo sem novo clique, pisca o LED amarelo uma vez por clique para confirmar e então envia.

Se o envio falhar, os três LEDs piscam três vezes.

### Rodando como em produção

```
cd backend/CampusSeguroApi
dotnet publish -c Release -o ../../publicacao
cd ../../publicacao
set ASPNETCORE_ENVIRONMENT=Production
set ConnectionStrings__ConexaoPadrao=Server=(localdb)\MSSQLLocalDB;Database=CampusSeguroDb;Trusted_Connection=True;TrustServerCertificate=True
set Jwt__Chave=uma-chave-qualquer-com-mais-de-32-caracteres
dotnet CampusSeguroApi.dll
```

(No PowerShell, use `$env:ASPNETCORE_ENVIRONMENT="Production"` no lugar de `set`.)

## Banco de dados

```
PontoDeApoio 1 ────── N Ocorrencia N ────── 0..1 Usuario (responsável)
(Ocorrencia.PontoDeApoioId → PontosDeApoio.Id)   (Ocorrencia.ResponsavelId → Usuarios.Id)
```

| Tabela | Colunas | Regras no banco |
|---|---|---|
| Usuarios | Id, Nome, Email, SenhaHash, Perfil, DataDeCadastro | E-mail único; a senha fica só como hash |
| PontosDeApoio | Id, Codigo, Nome, Localizacao, CategoriaPadrao, Ativo, ChaveDoDispositivo, UltimoSinal, DataDeCadastro | Código único; chave do dispositivo única |
| Ocorrencias | Id, PontoDeApoioId, Tipo, Categoria, Status, Origem, Observacao, DataDeAbertura, DataDeConclusao, ResponsavelId | Chaves estrangeiras com `Restrict` (não apaga ponto nem usuário com histórico); índice no status |

As datas são gravadas em UTC; o painel mostra no horário de quem está usando.

**Migration:** `CriacaoInicial`, que cria as três tabelas, os índices e os relacionamentos.

O arquivo [`banco/script-banco.sql`](banco/script-banco.sql) tem o SQL da migration em versão idempotente (pode rodar mais de uma vez). Ele é gerado pelo pipeline com `dotnet ef migrations script --idempotent` e serve para criar o banco na mão, por exemplo no **Run T-SQL** do painel da hospedagem. Na prática a API aplica as migrations sozinha ao subir.

## Endpoints da API

| Verbo | Rota | Acesso | Sucesso | Descrição |
|---|---|---|---|---|
| POST | `/api/auth/token` | público | 200 | Login (formulário `username` e `password`); devolve o token JWT |
| GET | `/api/painel` | logado | 200 | Totais por tipo, categoria e status, emergências pendentes, pontos online e últimas ocorrências |
| GET | `/api/ocorrencias?status=&tipo=&pontoId=` | logado | 200 | Lista as ocorrências, da mais nova para a mais antiga |
| GET | `/api/ocorrencias/{id}` | logado | 200 | Busca uma ocorrência |
| POST | `/api/ocorrencias` | logado | 201 | Registra uma ocorrência pelo painel |
| PUT | `/api/ocorrencias/{id}` | logado | 200 | Atualiza o atendimento (status e observação) |
| DELETE | `/api/ocorrencias/{id}` | Administrador | 204 | Exclui uma ocorrência resolvida |
| GET | `/api/pontos` | logado | 200 | Lista os pontos com a situação (a chave só aparece para o Administrador) |
| GET | `/api/pontos/{id}` | logado | 200 | Busca um ponto |
| POST | `/api/pontos` | Administrador | 201 | Cadastra um ponto (a API gera a chave) |
| PUT | `/api/pontos/{id}` | Administrador | 200 | Altera, ativa ou desativa um ponto |
| POST | `/api/pontos/{id}/nova-chave` | Administrador | 200 | Gera uma chave nova para o ponto |
| DELETE | `/api/pontos/{id}` | Administrador | 204 | Exclui um ponto sem ocorrências |
| POST | `/api/dispositivos/eventos` | chave do ponto | 201 | Ocorrência enviada pelo ESP32 |
| POST | `/api/dispositivos/sinal` | chave do ponto | 200 | Sinal de vida do ESP32 |
| GET | `/health` | público | 200 | Estado da API e da conexão com o banco |
| GET | `/swagger` | público | 200 | Documentação interativa |

Login:

```
POST /api/auth/token
Content-Type: application/x-www-form-urlencoded

username=admin@campusseguro.com&password=Admin123
```

```json
{
  "access_token": "eyJhbGciOi...",
  "token_type": "Bearer",
  "expires_in": 7200,
  "usuario": { "id": 1, "nome": "Coordenação de Apoio", "email": "admin@campusseguro.com", "perfil": "Administrador" }
}
```

Ocorrência enviada pelo ESP32:

```
POST /api/dispositivos/eventos
X-Chave-Dispositivo: chave-ponto-01-troque-esta-chave
Content-Type: application/json

{ "ponto": "PONTO-01", "tipo": "DENUNCIA_SIMULADA", "categoria": "ASSEDIO" }
```

Atendimento pelo painel (com o cabeçalho `Authorization: Bearer <token>`):

```
PUT /api/ocorrencias/7

{ "status": "RESOLVIDA", "observacao": "Orientado a procurar a ouvidoria." }
```

Valores aceitos:

| Campo | Valores |
|---|---|
| `tipo` | `ORIENTACAO`, `DENUNCIA_SIMULADA`, `EMERGENCIA_SIMULADA` |
| `categoria` | `RACISMO`, `MACHISMO`, `ASSEDIO`, `DISCRIMINACAO` (vazia na emergência) |
| `status` | `ABERTA`, `EM_ATENDIMENTO`, `RESOLVIDA` |

Health check:

```json
{
  "status": "Healthy",
  "ambiente": "Production",
  "horarioUtc": "2026-12-11T13:00:00Z",
  "verificacoes": [ { "nome": "banco", "status": "Healthy" } ]
}
```

### Padrão de resposta e códigos HTTP

Toda resposta da API segue o formato `RespostaApi<T>`:

```json
{
  "sucesso": false,
  "mensagem": "Os dados enviados são inválidos.",
  "dados": null,
  "erros": ["Tipo de ocorrência inválido. Use: ORIENTACAO, DENUNCIA_SIMULADA, EMERGENCIA_SIMULADA."]
}
```

| Situação | Código HTTP | Quem trata |
|---|---|---|
| DTO com dados inválidos ou JSON mal formatado | 400 Bad Request | `InvalidModelStateResponseFactory` (Program.cs) |
| Emergência com categoria, denúncia sem categoria, resolver sem observação | 400 Bad Request | `ArgumentException` no `OcorrenciaService` |
| Sem token, token inválido ou expirado | 401 Unauthorized | evento `OnChallenge` do JWT |
| E-mail ou senha errados, chave do dispositivo ausente ou inválida | 401 Unauthorized | `CredenciaisInvalidasException` |
| Perfil sem permissão | 403 Forbidden | evento `OnForbidden` do JWT |
| Ponto ou ocorrência não existe | 404 Not Found | `RecursoNaoEncontradoException` |
| Código repetido, ponto desativado, status voltando, excluir ponto com histórico ou ocorrência não resolvida | 409 Conflict | `RegraDeNegocioException` |
| Erro inesperado | 500 Internal Server Error | `TratamentoDeErrosMiddleware` (registra no log) |

Validações customizadas (pasta `Validations`): `[TipoDeOcorrencia]`, `[CategoriaDeOcorrencia]` e `[StatusDeOcorrencia]`, que só aceitam os valores da tabela acima.

## Segurança

- Login com senha conferida pelo `PasswordHasher`; o banco guarda só o hash.
- Token **JWT** assinado com HMAC SHA-256, válido por 2 horas, com Id, nome, e-mail e **perfil**.
- `[Authorize]` exige login em todas as rotas do painel; `[Authorize(Roles = "Administrador")]` protege o cadastro de pontos e a exclusão de ocorrências.
- O ESP32 não usa login: cada ponto tem uma **chave aleatória de 32 caracteres** (gerada com `RandomNumberGenerator`), enviada no cabeçalho `X-Chave-Dispositivo`. A chave só aparece para o Administrador e pode ser trocada a qualquer momento.
- Em produção, a chave do JWT e a senha do banco ficam nos segredos do GitHub e só são gravadas no `web.config` do servidor, como variáveis de ambiente: nunca entram no código nem no repositório.
- Site em HTTPS (certificado Let's Encrypt) e banco acessível só pela rede interna do datacenter, sem acesso pela internet.
- Nenhum dado pessoal é coletado: os pontos enviam só o tipo e a categoria, e a observação do atendimento orienta a não registrar nomes ou documentos.

## Testes

| Tipo | Como rodar | O que cobre |
|---|---|---|
| Teste de fumaça | `bash testes/teste-de-fumaca.sh [endereço] [leitura]` | health, páginas, Swagger, login, 401/403, CRUD de pontos, envio pelo ESP32, fluxo de atendimento, regras de negócio, 400/404/409 |
| Pipeline (homologação) | automático a cada push | build + API com SQL Server real + teste de fumaça completo |
| Pós-deploy (produção) | automático após o deploy | `/health` + teste de fumaça só de leitura no site publicado |
| Postman | importe `docs/postman/CampusSeguro.postman_collection.json` e ajuste `baseUrl` | todos os endpoints, com testes de status e token e chave guardados automaticamente |
| Swagger | `/swagger` → **Authorize** com `admin@campusseguro.com` / `Admin123` | teste manual de cada endpoint (o campo `X-Chave-Dispositivo` aparece nas rotas do ESP32) |
| Hardware | ESP32 ligado ao painel | botões, LEDs, sinal de vida e ponto online/offline |

Resultado do teste de fumaça em homologação:

```
Disponibilidade
  ok     GET /health (API e banco no ar)                                    200
  ok     GET / (página inicial)                                            200
  ok     GET /login (tela de login)                                         200
  ok     GET /painel (painel da equipe)                                     200
  ok     GET /ocorrencias (tela de ocorrências)                            200
  ok     GET /pontos (tela de pontos de apoio)                              200
  ok     GET /painel.html (redireciona para o endereço limpo)              301
  ok     GET /swagger/v1/swagger.json (documentação)                      200
Autenticação e autorização
  ok     GET /api/ocorrencias sem token                                     401
  ok     POST /api/auth/token com senha errada                              401
  ok     Login do Administrador e do Operador (tokens JWT gerados)
Consultas
  ok     GET /api/painel (Operador)                                         200
  ok     GET /api/pontos (Operador)                                         200
  ok     Chave do dispositivo escondida para o Operador                     null
  ok     GET /api/pontos (Administrador)                                    200
  ok     Chave do dispositivo visível para o Administrador                 sim
  ok     GET /api/ocorrencias (Operador)                                    200
  ok     GET /api/ocorrencias com filtros                                   200
  ok     GET /api/ocorrencias/999999 (não existe)                          404
Pontos de apoio (CRUD)
  ok     POST /api/pontos como Operador (sem permissão)                    403
  ok     POST /api/pontos com dados inválidos                              400
  ok     POST /api/pontos válido                                           201
  ok     POST /api/pontos com código repetido                              409
  ok     PUT /api/pontos/3 (desativa o ponto)                               200
  ok     Evento de um ponto desativado                                      409
  ok     DELETE /api/pontos/3 (sem ocorrências)                            204
  ok     DELETE /api/pontos/3 de novo (já excluído)                       404
ESP32 (chave do dispositivo)
  ok     Sinal sem chave                                                    401
  ok     Sinal com chave inválida                                          401
  ok     Sinal de vida do ponto                                             200
  ok     Ponto aparece online depois do sinal                               true
  ok     Evento com tipo inválido                                          400
  ok     Denúncia sem categoria (usa a categoria padrão do ponto)         201
  ok     Categoria preenchida com a padrão do ponto                        sim
  ok     Emergência enviada pelo ESP32                                     201
  ok     Emergência fica sem categoria e prioritária                      null-true
Atendimento das ocorrências
  ok     Emergência com categoria pelo painel (regra de negócio)          400
  ok     Orientação sem categoria pelo painel (regra de negócio)         400
  ok     Ocorrência em ponto que não existe                               404
  ok     POST /api/ocorrencias válida (Operador)                           201
  ok     DELETE de ocorrência ainda aberta                                 409
  ok     PUT status EM_ATENDIMENTO                                          200
  ok     Responsável registrado                                            Equipe de Atendimento
  ok     PUT voltando para ABERTA (não permitido)                          409
  ok     PUT RESOLVIDA sem observação                                     400
  ok     PUT RESOLVIDA com observação                                     200
  ok     Status gravado no banco                                            RESOLVIDA
  ok     PUT em ocorrência já resolvida                                   409
  ok     DELETE como Operador (sem permissão)                              403
  ok     DELETE de ocorrência resolvida (Administrador)                    204
  ok     DELETE de novo (já excluída)                                     404
  ok     DELETE de ponto com ocorrências                                   409
Resultado: 52 de 52 testes passaram.
```

## Deploy e CI/CD

O arquivo [`.github/workflows/ci-cd.yml`](.github/workflows/ci-cd.yml) faz, a cada push:

1. **Build** em modo Release.
2. **Script do banco** gerado das migrations.
3. **Homologação:** publica a API, sobe com `ASPNETCORE_ENVIRONMENT=Staging` ligada a um SQL Server 2022 em container e roda o teste de fumaça completo.
4. **Produção** (só na branch `main`): grava as variáveis de ambiente no `web.config`, publica na MonsterASP.NET com o Web Deploy e confere `/health` e os endpoints de leitura no endereço público.

O passo a passo da criação do banco, do site, das variáveis de ambiente e dos segredos do GitHub está em [docs/DEPLOY.md](docs/DEPLOY.md).

## Monitoramento

- **`/health`**: responde `Healthy` quando a API está no ar e consegue consultar o banco; `Unhealthy` (503) quando o banco não responde.
- **Sinal de vida dos pontos**: cada ESP32 avisa a cada 10 segundos; sem sinal por 30 segundos, o ponto aparece como **Offline** no painel.
- **Painel da hospedagem**: gráficos de CPU, memória e tráfego do site e logs do ASP.NET Core, incluindo os erros inesperados registrados pelo `TratamentoDeErrosMiddleware`.
- **Reconexão automática**: o EF Core tenta de novo até 5 vezes quando a conexão com o banco falha por um problema passageiro.

## Autor

Ryan Sá ([@RyanSkg](https://github.com/RyanSkg)).

## Referências

MICROSOFT. **Criar APIs Web com o ASP.NET Core**. Disponível em: https://learn.microsoft.com/pt-br/aspnet/core/web-api/. Acesso em: 11 dez. 2026.

MICROSOFT. **Usar vários ambientes no ASP.NET Core**. Disponível em: https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/environments. Acesso em: 11 dez. 2026.

MICROSOFT. **Configuração no ASP.NET Core**. Disponível em: https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/configuration/. Acesso em: 11 dez. 2026.

MICROSOFT. **Verificações de integridade no ASP.NET Core**. Disponível em: https://learn.microsoft.com/pt-br/aspnet/core/host-and-deploy/health-checks. Acesso em: 11 dez. 2026.

MICROSOFT. **Entity Framework Core: Migrations**. Disponível em: https://learn.microsoft.com/pt-br/ef/core/managing-schemas/migrations/. Acesso em: 11 dez. 2026.

MICROSOFT. **Resiliência de conexão no EF Core**. Disponível em: https://learn.microsoft.com/pt-br/ef/core/miscellaneous/connection-resiliency. Acesso em: 11 dez. 2026.

MONSTERASP.NET. **Free ASP.NET & .NET Core web hosting**. Disponível em: https://www.monsterasp.net/ASP.NET-Freehosting/. Acesso em: 20 dez. 2026.

MONSTERASP.NET. **Deploy from the command line (Web Deploy)**. Disponível em: https://help.monsterasp.net/books/deploy/page/how-to-deploy-website-content-from-command-line. Acesso em: 20 dez. 2026.

MICROSOFT. **Hospedar o ASP.NET Core no Windows com o IIS**. Disponível em: https://learn.microsoft.com/pt-br/aspnet/core/host-and-deploy/iis/. Acesso em: 20 dez. 2026.

MICROSOFT. **Autenticação de portador JWT no ASP.NET Core**. Disponível em: https://learn.microsoft.com/pt-br/aspnet/core/security/authentication/configure-jwt-bearer-authentication. Acesso em: 11 dez. 2026.

ESPRESSIF. **Arduino core for the ESP32**. Disponível em: https://docs.espressif.com/projects/arduino-esp32/en/latest/. Acesso em: 11 dez. 2026.

BOOTSTRAP. **Bootstrap 5.3 Documentation**. Disponível em: https://getbootstrap.com/docs/5.3/. Acesso em: 11 dez. 2026.
