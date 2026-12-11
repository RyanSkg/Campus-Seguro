# Guia de implantação na Microsoft Azure

Passo a passo para colocar o Campus Seguro em produção na Azure: banco no **Azure SQL Database**, API e painel web no **Azure App Service** e deploy automático pelo **GitHub Actions**.

Custo previsto: **zero**, usando a assinatura **Azure for Students** (sem cartão de crédito), o plano gratuito **F1** do App Service e a **oferta gratuita** do Azure SQL Database.

```
GitHub (push na main) ──► GitHub Actions ──► Azure App Service (API + painel web)
                                                     │
                                                     ▼
                                           Azure SQL Database (CampusSeguroDb)
```

Nomes usados neste guia (troque `SEUNOME` por algo seu, porque os nomes do servidor e do app precisam ser únicos na Azure):

| Recurso | Nome |
|---|---|
| Grupo de recursos | `rg-campus-seguro` |
| Servidor SQL | `sql-campus-seguro-SEUNOME` |
| Banco de dados | `CampusSeguroDb` |
| App Service | `campus-seguro-SEUNOME` → https://campus-seguro-SEUNOME.azurewebsites.net |

## 1. Criar a assinatura Azure for Students

1. Acesse https://azure.microsoft.com/free/students e clique em **Start free** (Comece gratuitamente).
2. Entre com uma conta Microsoft e confirme com o **e-mail da instituição de ensino**.
3. Ao terminar, abra o portal: https://portal.azure.com.

## 2. Criar o grupo de recursos

1. No portal, pesquise **Resource groups** → **Create**.
2. Assinatura: **Azure for Students**. Nome: `rg-campus-seguro`. Região: **Brazil South** (se a assinatura não permitir, use **East US**).
3. **Review + create** → **Create**.

Todos os recursos abaixo ficam nesse grupo. Para apagar tudo depois da avaliação, basta excluir o grupo.

## 3. Criar o banco (Azure SQL Database)

1. Pesquise **SQL databases** → **Create**.
2. Se aparecer o aviso da oferta gratuita (*Want to try Azure SQL Database for free?*), clique em **Apply offer**.
3. Aba **Basics**:
    - Grupo de recursos: `rg-campus-seguro`.
    - Nome do banco: `CampusSeguroDb`.
    - Servidor: **Create new** → nome `sql-campus-seguro-SEUNOME`, mesma região do grupo, autenticação **Use SQL authentication**, com um usuário administrador (ex.: `admincampus`) e uma senha forte. **Anote o usuário e a senha.**
    - Na oferta gratuita, em *Behavior when free limit reached*, escolha **Auto-pause the database until next month** (assim nunca há cobrança).
4. Aba **Networking**:
    - Método de conectividade: **Public endpoint**.
    - **Allow Azure services and resources to access this server**: **Yes** (permite que o App Service acesse o banco).
    - **Add current client IP address**: **Yes** (permite acessar pelo seu computador, para testar).
5. **Review + create** → **Create**. Aguarde alguns minutos.

> Se a oferta gratuita não aparecer, escolha o tier **Basic** (5 DTUs, 2 GB) em *Configure database*: ele custa poucos dólares por mês e é pago pelos créditos da assinatura de estudante.

### String de conexão

1. Abra o banco `CampusSeguroDb` → **Settings** → **Connection strings** → aba **ADO.NET (SQL authentication)**.
2. Copie o texto e troque `{your_password}` pela senha do administrador. Ele fica parecido com:

    ```
    Server=tcp:sql-campus-seguro-SEUNOME.database.windows.net,1433;Initial Catalog=CampusSeguroDb;Persist Security Info=False;User ID=admincampus;Password=SUA-SENHA;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
    ```

As tabelas **não** precisam ser criadas na mão: a API aplica as migrations e cadastra os dados iniciais na primeira vez que sobe. Se quiser criar pelo portal mesmo assim, abra o banco → **Query editor**, entre com o usuário do SQL e execute o arquivo [`banco/script-banco.sql`](../banco/script-banco.sql).

## 4. Criar o App Service

1. Pesquise **App Services** → **Create** → **Web App**.
2. Aba **Basics**:
    - Grupo de recursos: `rg-campus-seguro`.
    - Nome: `campus-seguro-SEUNOME`.
    - Publish: **Code**.
    - Runtime stack: **.NET 10 (LTS)**.
    - Sistema operacional: **Linux**.
    - Região: a mesma do banco.
    - Plano: **Create new** → em *Pricing plan*, escolha **Free F1**.
3. **Review + create** → **Create**.

## 5. Configurar as variáveis de ambiente

No App Service → **Settings** → **Environment variables**:

1. Aba **App settings** → **Add**, uma de cada vez:

    | Nome | Valor |
    |---|---|
    | `ASPNETCORE_ENVIRONMENT` | `Production` |
    | `Jwt__Chave` | uma frase aleatória com **pelo menos 32 caracteres** (não use a do desenvolvimento) |

2. Aba **Connection strings** → **Add**:

    | Nome | Valor | Tipo |
    |---|---|---|
    | `ConexaoPadrao` | a string de conexão do passo 3 | **SQLAzure** |

3. Clique em **Apply** e confirme. O app reinicia com as novas configurações.

Depois, em **Settings** → **Configuration** → **General settings**:

- **HTTPS Only**: **On**.
- **SCM Basic Auth Publishing Credentials**: **On** (necessário para o deploy pelo GitHub Actions com perfil de publicação).
- **Save**.

> A senha do banco e a chave do JWT ficam só aqui, na Azure. Elas nunca vão para o código nem para o GitHub.

## 6. Fazer o deploy

### Opção A — GitHub Actions (automático, recomendado)

1. No App Service → **Overview** → **Download publish profile**. Abra o arquivo baixado no Bloco de Notas e copie todo o conteúdo.
2. No GitHub, abra o repositório → **Settings** → **Secrets and variables** → **Actions**:
    - Aba **Secrets** → **New repository secret**: nome `AZURE_WEBAPP_PUBLISH_PROFILE`, valor = conteúdo do arquivo.
    - Aba **Variables** → **New repository variable**: nome `AZURE_WEBAPP_NAME`, valor = `campus-seguro-SEUNOME`.
3. Faça um push na branch `main` (ou, na aba **Actions**, abra **CI/CD** → **Run workflow**).
4. Acompanhe na aba **Actions**: o job **Build e testes (homologação)** compila e testa; depois o job **Deploy na Azure (produção)** publica e confere o endereço público.

A partir daí, todo push na `main` que passar nos testes é publicado sozinho.

### Opção B — Visual Studio

1. Clique com o botão direito no projeto **CampusSeguroApi** → **Publish**.
2. **Azure** → **Azure App Service (Linux)** → entre com a conta da Azure → selecione `campus-seguro-SEUNOME` → **Finish**.
3. Clique em **Publish**.

As páginas da pasta `frontend` vão junto no pacote, então a painel web fica disponível no mesmo endereço.

## 7. Validar o funcionamento online

| Teste | Endereço | Esperado |
|---|---|---|
| Saúde | `https://campus-seguro-SEUNOME.azurewebsites.net/health` | `"status": "Healthy"` e `"ambiente": "Production"` |
| Painel web | `https://campus-seguro-SEUNOME.azurewebsites.net` | tela de login; entrar com `admin@campusseguro.com` / `Admin123` |
| Swagger | `https://campus-seguro-SEUNOME.azurewebsites.net/swagger` | documentação; **Authorize** com o mesmo usuário e testar os endpoints |
| Postman | importe `docs/postman/CampusSeguro.postman_collection.json`, mude `baseUrl` para o endereço da Azure e rode a coleção | todos os testes verdes |
| Teste de fumaça | `bash testes/teste-de-fumaca.sh https://campus-seguro-SEUNOME.azurewebsites.net` (no Git Bash; acrescente `leitura` no final para não criar dados de teste) | `Resultado: 50 de 50 testes passaram.` (ou 17 de 17 no modo `leitura`) |
| Ponto ESP32 | no firmware, `SERVIDOR = "https://campus-seguro-SEUNOME.azurewebsites.net"` e a chave do ponto | Monitor Serial com `TESTE: API OK, ponto reconhecido`; ponto **Online** no painel e ocorrência aparecendo ao apertar um botão |

> A primeira requisição depois de um tempo parado pode demorar alguns segundos: o plano F1 e o banco gratuito "dormem" quando ninguém usa. Antes de apresentar, abra o `/health` uma vez para acordar a aplicação.

Guarde prints de cada um desses testes: eles são a evidência de funcionamento da entrega.

## 8. Monitorar

- **Log stream** (App Service → **Monitoring** → **Log stream**): logs da aplicação em tempo real. Antes, ligue em **Monitoring** → **App Service logs** → *Application logging* (**File System**).
- **Metrics** (App Service → **Monitoring** → **Metrics**): requisições, erros HTTP 5xx e tempo de resposta.
- **Health check** (App Service → **Monitoring** → **Health check**, se disponível no seu plano): caminho `/health`.
- **Banco** (SQL database → **Overview**): uso de CPU e armazenamento e, na oferta gratuita, quanto do limite mensal já foi usado.

## 9. Problemas comuns

| Sintoma | Causa provável | Solução |
|---|---|---|
| Página de erro **HTTP 500.30** ou app não sobe | Falta variável de ambiente | No **Log stream**, procure a mensagem "não foi configurada" e cadastre a variável indicada (passo 5) |
| `/health` responde `Unhealthy` | API sem acesso ao banco | Confira a string de conexão (senha!) e se **Allow Azure services** está ligado no firewall do servidor SQL |
| Primeira requisição demora ou dá tempo esgotado | Banco gratuito acordando | Aguarde alguns segundos e tente de novo; a API já tenta reconectar sozinha |
| Login não funciona no Swagger online | Token gerado em outro ambiente | Faça **Logout** e **Authorize** de novo no Swagger da Azure |
| Deploy do GitHub Actions falha com 401 | Autenticação básica desligada ou perfil antigo | Ligue **SCM Basic Auth Publishing Credentials**, baixe o perfil de novo e atualize o segredo |
| Job **Deploy na Azure** não aparece | Variável não criada | Crie a variável `AZURE_WEBAPP_NAME` no GitHub (passo 6) |
