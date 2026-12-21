# Guia de implantação — Campus Seguro na MonsterASP.NET

Este guia mostra como colocar o Campus Seguro no ar: banco **SQL Server** na nuvem, site **ASP.NET Core (.NET 10)** e deploy automático pelo **GitHub Actions**. A hospedagem usada é a [MonsterASP.NET](https://www.monsterasp.net), que tem plano gratuito sem cartão de crédito, com 1 site e 1 banco MSSQL.

Depois de configurado, cada push na branch `main` compila, testa e publica a aplicação sozinho.

## 1. Criar a conta

1. Acesse https://www.monsterasp.net e crie uma conta no plano **Free**.
2. Entre no painel de controle (https://admin.monsterasp.net).

## 2. Criar o banco de dados

1. **Databases → Create database**.
2. Tipo: **SQL Server 2025** (MSSQL).
3. Plano: **Free**. Datacenter: **EU** (o site precisa ficar no mesmo datacenter).
4. Configurações:
   - **Collation:** `SQL_Latin1_General_CP1_CI_AS` (padrão; aceita acentos e não diferencia maiúsculas).
   - **User language:** `English` (evita problemas com formato de datas em comandos SQL).
5. Abra o banco criado, aba **Local access**, e anote **Server**, **Login** e **Password**.

A string de conexão fica assim (é a da aba *Local access*, que só funciona a partir dos sites hospedados lá):

```
Server=dbXXXXX.databaseasp.net; Database=dbXXXXX; User Id=dbXXXXX; Password=SENHA_DO_BANCO; Encrypt=False; MultipleActiveResultSets=True;
```

Não é preciso criar as tabelas: a API aplica as migrations e cadastra os dados iniciais sozinha na primeira execução. Se quiser criar na mão, rode o [`banco/script-banco.sql`](../banco/script-banco.sql) em **Run T-SQL** ou no **WebMSSQL**.

## 3. Criar o site

1. **Websites → Create website**.
2. Plano: **Free**. Datacenter: **EU** (o mesmo do banco).
3. O site recebe um nome interno (`siteXXXXX`) e um endereço público como `https://SEU-SITE.runasp.net`. Anote os dois.
4. Abra o site → **Deploy** → no cartão **Visual Studio access**, ligue o **WebDeploy (Enabled)**.
5. Anote o **servidor** do Web Deploy (`siteXXXXX.siteasp.net`) e a **senha** mostrada no cartão.
6. Em **HTTPS / SSL**, ative o certificado gratuito (Let's Encrypt), se ainda não estiver ativo.

## 4. Configurar o GitHub

No repositório, abra **Settings → Secrets and variables → Actions**.

**Secrets** (aba *Secrets*, ficam escondidos e nunca aparecem nos logs):

| Nome | Valor |
|---|---|
| `CONEXAO_BANCO` | a string de conexão do passo 2, com a senha do banco |
| `JWT_CHAVE` | texto aleatório com **pelo menos 32 caracteres** (ex.: gere uma senha longa num gerenciador de senhas) |
| `MONSTERASP_SENHA` | a senha do Web Deploy do passo 3 |

**Variables** (aba *Variables*):

| Nome | Valor |
|---|---|
| `MONSTERASP_SITE` | nome interno do site, ex.: `site12345` |
| `MONSTERASP_SERVIDOR` | servidor do Web Deploy, ex.: `site12345.siteasp.net` |
| `URL_PRODUCAO` | endereço público, ex.: `https://campus-seguro.runasp.net` (sem barra no final) |

O job de deploy só roda depois que a variável `MONSTERASP_SITE` existir.

## 5. Publicar

Faça um push na `main` (ou, na aba **Actions**, abra o último workflow e clique em **Re-run all jobs**). O pipeline:

1. Compila, gera o script do banco e roda o teste de fumaça completo contra um SQL Server em container.
2. Grava a string de conexão, a chave do JWT e `ASPNETCORE_ENVIRONMENT=Production` no `web.config` do pacote, como variáveis de ambiente do processo da API.
3. Publica no site com o **Web Deploy** (o site fica em manutenção por alguns segundos durante a troca dos arquivos).
4. Confere o `/health` e roda o teste de fumaça só de leitura no endereço público.

Os valores secretos entram só no `web.config` do servidor: não ficam no código nem no repositório.

### Publicar pelo Visual Studio (alternativa)

1. No painel do site, em **Deploy → Visual Studio access**, clique em **Download publish profile**.
2. No Visual Studio: botão direito no projeto `CampusSeguroApi` → **Publicar** → **Importar perfil** → escolha o arquivo baixado.
3. Antes de publicar, crie no servidor as variáveis de ambiente `ConnectionStrings__ConexaoPadrao` e `Jwt__Chave` (editando o `web.config` publicado, seção `<environmentVariables>` do `<aspNetCore>`).

## 6. Validar online

Troque `SEU-SITE` pelo endereço do seu site.

| O quê | Como | Esperado |
|---|---|---|
| Saúde | abrir `https://SEU-SITE.runasp.net/health` | `"status": "Healthy"` e `"ambiente": "Production"` |
| Painel web | abrir `https://SEU-SITE.runasp.net/login` e entrar com `admin@campusseguro.com` / `Admin123` | painel com os pontos `PONTO-01` e `PONTO-02` |
| Swagger | abrir `https://SEU-SITE.runasp.net/swagger`, clicar em **Authorize** e testar os endpoints | respostas 200/201/204 e os erros 400/401/403/404/409 documentados |
| Postman | importar `docs/postman/CampusSeguro.postman_collection.json`, mudar `baseUrl` e rodar a coleção (**Run collection**) | todos os testes passando |
| Teste de fumaça | `bash testes/teste-de-fumaca.sh https://SEU-SITE.runasp.net` (no Git Bash; acrescente `leitura` no final para não criar dados de teste) | `Resultado: 52 de 52 testes passaram.` (ou 19 de 19 no modo `leitura`) |
| Ponto ESP32 | no firmware, `SERVIDOR = "https://SEU-SITE.runasp.net"` e a chave do ponto | Monitor Serial com `TESTE: API OK, ponto reconhecido`; ponto **Online** no painel e ocorrência aparecendo ao apertar um botão |

Depois de validar, troque a senha dos usuários de demonstração se o endereço for divulgado.

## 7. Monitoramento

- **`/health`**: mostra se a API está no ar e se consegue consultar o banco.
- **Painel da MonsterASP**: em **Resources**, gráficos de CPU, memória e tráfego; no banco, **Access log** mostra quem se conectou.
- **Logs da aplicação**: no painel do site, ative os logs do ASP.NET Core (*stdout logging*) para ver os erros registrados pelo `TratamentoDeErrosMiddleware`.
- **Sinal de vida dos pontos**: no painel web, cada ponto aparece **Online** ou **Offline** (sem sinal por 30 segundos).

## 8. Problemas comuns

| Sintoma | Causa provável | Solução |
|---|---|---|
| **HTTP 500.30** ou site não sobe | Falta variável de ambiente | Confira os segredos `CONEXAO_BANCO` e `JWT_CHAVE` (passo 4) e publique de novo; nos logs, procure a mensagem "não foi configurada" |
| `/health` responde **Unhealthy** | Banco inacessível | Confira se o site e o banco estão no **mesmo datacenter** e se a string de conexão é a de *Local access* |
| Job **Deploy** não aparece | Variável não criada | Crie a variável `MONSTERASP_SITE` no GitHub (passo 4) |
| Web Deploy com erro **401** | Senha errada | Confira o segredo `MONSTERASP_SENHA` e se o WebDeploy está **Enabled** |
| Web Deploy com erro de arquivo em uso | Site rodando durante a cópia | Rode o job de novo (o pipeline já usa a regra *AppOffline* para parar o site durante a troca) |
| ESP32 mostra `TESTE: API nao respondeu` | Endereço ou internet | Confira o `SERVIDOR` (com `https://` e sem barra no final) e se o Wi-Fi tem internet |
| ESP32 mostra `chave do dispositivo invalida` | Chave errada | Copie de novo a chave na tela **Pontos de apoio** (logado como Administrador) |
