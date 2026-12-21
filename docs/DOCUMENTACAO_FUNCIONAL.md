# Documentação funcional — Campus Seguro

Este documento descreve **o que o sistema faz** do ponto de vista de quem usa: objetivo, perfis de acesso, regras de negócio e funcionalidades. Os detalhes técnicos (tecnologias, instalação, endpoints e deploy) estão no [README](../README.md) e no [guia de implantação](DEPLOY.md).

## 1. Objetivo do sistema

O Campus Seguro é uma rede de **pontos de apoio físicos** instalados no campus para situações de **racismo, machismo, assédio e discriminação**. Cada ponto tem três botões:

| Botão | Cor do LED | Tipo | Quando usar |
|---|---|---|---|
| Orientação | Verde | `ORIENTACAO` | A pessoa quer saber onde buscar apoio |
| Denúncia simulada | Amarelo | `DENUNCIA_SIMULADA` | Registrar que uma situação aconteceu |
| Emergência simulada | Vermelho | `EMERGENCIA_SIMULADA` | Pedido de ajuda prioritário |

Quando alguém aperta um botão, o ponto envia a ocorrência pela internet. A equipe de atendimento vê a ocorrência no **painel web**, assume o atendimento e registra o encaminhamento dado. A coordenação cadastra os pontos e acompanha os números.

O sistema resolve dois problemas da primeira versão do protótipo: os dados ficavam só na memória (sumiam ao desligar) e não havia controle de acesso. Agora tudo fica em um **banco de dados na nuvem** e só pessoas autorizadas entram no painel.

**Limites do projeto:**

- É um **protótipo acadêmico** com **dados fictícios**.
- **Não substitui** os canais oficiais da instituição, a polícia ou os serviços de emergência.
- **Não coleta dados pessoais**: o ponto envia só o tipo e a categoria. O sistema não promete anonimato absoluto, mas não pede nem guarda nomes, documentos ou relatos.
- Denúncia e emergência são **fluxos diferentes**: a emergência é tratada como prioridade e não leva categoria.

## 2. Perfis de acesso

| Perfil | Quem é | O que pode fazer |
|---|---|---|
| **Administrador** | Coordenação do programa | Tudo o que o Operador faz, mais: cadastrar, alterar, desativar e excluir pontos de apoio, ver e trocar a chave dos pontos e excluir ocorrências resolvidas |
| **Operador** | Equipe de atendimento | Acompanhar o painel, consultar pontos e ocorrências, registrar ocorrências pelo painel e atender ocorrências |

Todo acesso ao painel exige login. Depois de entrar, o usuário recebe uma sessão válida por **2 horas**; quando ela expira, é preciso entrar de novo.

Os pontos de apoio (ESP32) não fazem login: cada um se identifica por uma **chave própria**, gerada pelo sistema no cadastro do ponto.

Usuários cadastrados para demonstração:

| Nome | Perfil | E-mail | Senha |
|---|---|---|---|
| Coordenação de Apoio | Administrador | admin@campusseguro.com | Admin123 |
| Equipe de Atendimento | Operador | operador@campusseguro.com | Operador123 |

## 3. Ciclo de vida de uma ocorrência

```
ABERTA ──► EM_ATENDIMENTO ──► RESOLVIDA
  (chegou)   (alguém assumiu)   (encaminhamento registrado)
```

- Toda ocorrência nasce **ABERTA**.
- Quem muda o status pela primeira vez vira o **responsável** pelo atendimento.
- O atendimento **só anda para frente**: não dá para voltar uma ocorrência para um status anterior.
- Uma ocorrência **RESOLVIDA** não pode mais ser alterada.

## 4. Regras de negócio

| Código | Regra |
|---|---|
| RN01 | Só usuários logados acessam o painel e as rotas da API (exceto as rotas dos pontos, que usam a chave do dispositivo). |
| RN02 | Só o **Administrador** cadastra, altera e exclui pontos de apoio, vê a chave dos pontos e exclui ocorrências. |
| RN03 | Os tipos aceitos são **orientação**, **denúncia simulada** e **emergência simulada**. As categorias aceitas são **racismo**, **machismo**, **assédio** e **discriminação**. |
| RN04 | A **emergência simulada não tem categoria**. Orientação e denúncia precisam de categoria. |
| RN05 | No ponto, a categoria da **denúncia** é escolhida pelo número de cliques no botão amarelo (1 = racismo, 2 = machismo, 3 = assédio, 4 = discriminação). Quando o ponto envia uma orientação ou denúncia sem categoria, o sistema usa a **categoria padrão do ponto**, definida no cadastro. |
| RN06 | O ponto só é aceito com uma **chave válida**. A chave é gerada pelo sistema (32 caracteres aleatórios), só aparece para o Administrador e pode ser trocada; a antiga para de funcionar. |
| RN07 | **Ponto desativado não recebe ocorrências**, nem pelo botão nem pelo painel. |
| RN08 | O ponto envia um **sinal de vida a cada 10 segundos**. Sem sinal por **30 segundos**, ele aparece como **offline** no painel. |
| RN09 | O status segue o fluxo **ABERTA → EM_ATENDIMENTO → RESOLVIDA**, sem voltar. Ocorrência resolvida não pode mais ser alterada. |
| RN10 | Quem tira a ocorrência de ABERTA fica registrado como **responsável**. |
| RN11 | Para **resolver**, é obrigatório escrever na observação o **encaminhamento** dado (até 500 caracteres, sem dados pessoais). A data de conclusão é registrada automaticamente. |
| RN12 | **Só ocorrências resolvidas podem ser excluídas**: uma ocorrência em aberto não pode sumir do painel. |
| RN13 | **Ponto com ocorrências não pode ser excluído**, para não apagar o histórico; nesse caso, o ponto deve ser desativado. |
| RN14 | Não podem existir dois pontos com o mesmo código, nem dois usuários com o mesmo e-mail. O código do ponto usa letras maiúsculas, números e hífen (ex.: `PONTO-01`). |
| RN15 | As senhas dos usuários nunca são guardadas como texto: o sistema guarda apenas uma versão criptografada (hash). |

## 5. Funcionalidades principais

### 5.0 Página inicial

- Página pública (sem login) no endereço principal do site.
- Explica o que é o Campus Seguro, mostra os três botões do ponto, o passo a passo do atendimento e as categorias pelo número de cliques.
- Lembra que o sistema não substitui os serviços de emergência (190 e 192).
- O botão **Entrar no painel** leva ao login; para quem já está logado, vira **Abrir o painel**.
- As páginas usam endereços limpos: `/login`, `/painel`, `/ocorrencias` e `/pontos`.

### 5.1 Login

- O usuário informa e-mail e senha.
- Se estiverem corretos, entra no painel; se não, vê a mensagem "E-mail ou senha inválidos".
- O nome e o perfil do usuário aparecem no topo da tela, com o botão **Sair**.

### 5.2 Painel

- Cartões com o total de ocorrências, as **pendentes** de atendimento, as **emergências pendentes** e os **pontos online**.
- **Aviso vermelho** piscando enquanto houver emergência não resolvida, com um bipe quando chega uma nova e um atalho para a lista de emergências.
- Barras com a quantidade de ocorrências **por tipo**, **por categoria** e **por status**.
- Lista dos pontos com a situação (online, offline ou desativado) e o horário do último sinal.
- Tabela com as **10 últimas ocorrências**; emergências pendentes ficam destacadas.
- Atualização automática a cada **5 segundos** (pode ser desligada).

### 5.3 Ocorrências

- Tabela com todas as ocorrências, da mais nova para a mais antiga, com tipo, categoria, ponto, status, responsável, data e origem (ponto de apoio ou painel).
- **Filtros** por status, tipo e ponto.
- **Registrar ocorrência**: para um atendimento presencial; o campo de categoria some quando o tipo é emergência.
- **Atender**: escolhe o próximo status (só aparecem os permitidos) e escreve a observação.
- **Ver encaminhamento** de uma ocorrência resolvida.
- **Excluir** (Administrador, só ocorrências resolvidas).

### 5.4 Pontos de apoio

- Tabela com código, nome, localização, categoria padrão, situação, último sinal e quantidade de ocorrências (o número leva à lista filtrada).
- **Cadastrar** (Administrador): depois de salvar, o formulário mostra a **chave** para gravar no ESP32, com botão de copiar.
- **Editar** (Administrador): muda os dados, ativa ou desativa o ponto e permite **gerar uma chave nova**.
- **Excluir** (Administrador): só pontos sem ocorrências.

### 5.5 Ponto de apoio físico (ESP32)

- Ao apertar um botão, o LED da cor correspondente acende e apaga sozinho depois de 5 segundos.
- No botão de **denúncia**, o número de cliques escolhe a categoria: **1 clique = racismo**, **2 = machismo**, **3 = assédio** e **4 = discriminação**. Depois de 1,5 segundo sem novo clique, o LED amarelo pisca uma vez por clique, confirmando a categoria, e a denúncia é enviada.
- A ocorrência é enviada na hora; se a internet falhar, o ponto tenta mais duas vezes.
- Se não conseguir enviar, os **três LEDs piscam três vezes**, avisando quem está no ponto.
- O ponto manda o sinal de vida sozinho, a cada 10 segundos.

### 5.6 Acesso pelo celular

- O painel se adapta a telas pequenas: o menu vira um botão, colunas menos importantes da tabela são escondidas e os formulários abrem em tela cheia.

## 6. Fluxo de uso

1. Uma pessoa em situação de assédio aperta o botão **amarelo** do ponto da biblioteca. O LED amarelo acende.
2. No painel, a ocorrência aparece em segundos como **Denúncia simulada · Assédio · PONTO-02 · Aberta**.
3. Um operador clica em **Atender**, escolhe **Em atendimento** e salva: ele vira o responsável.
4. Depois de orientar a pessoa, o operador volta, escolhe **Resolvida**, descreve o encaminhamento (ex.: "Encaminhada à ouvidoria") e salva.
5. Se alguém aperta o botão **vermelho**, o painel mostra o aviso de emergência e toca um bipe, até que a ocorrência seja resolvida.
6. A coordenação acompanha os números no painel, cadastra novos pontos e desativa os que estiverem em manutenção.

## 7. Mensagens ao usuário

| Situação | Mensagem exibida |
|---|---|
| E-mail ou senha errados | E-mail ou senha inválidos. |
| Sessão expirada | Você precisa estar logado. Envie um token válido. |
| Perfil sem permissão | Seu perfil não tem permissão para esta ação. |
| Emergência com categoria | Emergência simulada não tem categoria. Deixe o campo categoria vazio. |
| Orientação ou denúncia sem categoria (painel) | Informe a categoria da orientação ou da denúncia simulada. |
| Resolver sem observação | Para resolver a ocorrência, informe na observação o encaminhamento dado (sem dados pessoais). |
| Voltar o status | Não é possível voltar a ocorrência 7 de EM_ATENDIMENTO para ABERTA. |
| Alterar ocorrência resolvida | A ocorrência 7 já foi resolvida e não pode mais ser alterada. |
| Excluir ocorrência não resolvida | Não é possível excluir a ocorrência 7: ela ainda está ABERTA. Só ocorrências resolvidas podem ser excluídas. |
| Ponto desativado | O ponto PONTO-02 está desativado e não pode receber ocorrências. |
| Excluir ponto com histórico | Não é possível excluir o ponto PONTO-01: ele já tem ocorrências registradas. Desative o ponto em vez de excluir. |
| Código de ponto repetido | Já existe um ponto com o código PONTO-01! |
| Chave do ponto errada | Chave do dispositivo inválida. |
