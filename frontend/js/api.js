// Arquivo com as funções usadas por todas as páginas: chamadas à API, sessão do usuário e mensagens na tela.

// Endereço do back-end.
// - Publicado (MonsterASP.NET) ou aberto pela própria API: as páginas e a API estão no mesmo endereço,
//   então basta usar a origem da página (location.origin).
// - Live Server (porta 5500) ou arquivo aberto direto: a API roda separada em http://localhost:5080.
//   Troque aqui se a API local rodar em outra porta.
const SERVIDOR_API = (location.port === '5500' || location.protocol === 'file:')
    ? 'http://localhost:5080'
    : location.origin;

// Endereço base dos endpoints da API.
const API_URL = SERVIDOR_API + '/api';

// Pega o token JWT guardado no navegador.
function obterToken() {
    // Devolve o token ou null se o usuário não fez login.
    return localStorage.getItem('token');
}

// Pega os dados do usuário logado guardados no navegador.
function obterUsuario() {
    // Lê o texto salvo.
    const texto = localStorage.getItem('usuario');

    // Converte de volta para objeto (ou devolve null se não houver).
    return texto ? JSON.parse(texto) : null;
}

// Guarda o token e os dados do usuário depois do login.
function salvarSessao(dados) {
    // Guarda o token (o nome "access_token" segue o padrão OAuth2).
    localStorage.setItem('token', dados.access_token);

    // Guarda o usuário em texto JSON.
    localStorage.setItem('usuario', JSON.stringify(dados.usuario));
}

// Apaga a sessão e volta para a tela de login.
function sair() {
    // Apaga o token.
    localStorage.removeItem('token');

    // Apaga o usuário.
    localStorage.removeItem('usuario');

    // Volta para o login.
    window.location.href = 'index.html';
}

// Diz se o usuário logado é administrador.
function ehAdministrador() {
    // Pega o usuário logado.
    const usuario = obterUsuario();

    // Confere o perfil.
    return usuario !== null && usuario.perfil === 'Administrador';
}

// Manda para o login quem tentar abrir uma página protegida sem estar logado.
function exigirLogin() {
    // Verifica se não existe token.
    if (!obterToken()) {
        // Redireciona para o login.
        window.location.href = 'index.html';
    }
}

// Faz uma requisição para a API, já mandando o token e tratando os erros.
async function requisicao(metodo, caminho, corpo) {
    // Monta as opções da requisição.
    const opcoes = { method: metodo, headers: { 'Content-Type': 'application/json' } };

    // Pega o token.
    const token = obterToken();

    // Se existir token, manda no cabeçalho Authorization.
    if (token) {
        opcoes.headers['Authorization'] = 'Bearer ' + token;
    }

    // Se existir corpo (POST e PUT), transforma em JSON.
    if (corpo !== undefined) {
        opcoes.body = JSON.stringify(corpo);
    }

    // Envia a requisição e espera a resposta (se a API estiver desligada, o fetch lança erro).
    let resposta;
    try {
        resposta = await fetch(API_URL + caminho, opcoes);
    } catch {
        throw new Error('Não foi possível conectar à API em ' + SERVIDOR_API + '. Verifique se o back-end está rodando.');
    }

    // Se o token expirou durante o uso, encerra a sessão.
    if (resposta.status === 401 && token) {
        sair();
        return null;
    }

    // 204 No Content não tem corpo (é a resposta do DELETE).
    if (resposta.status === 204) {
        return null;
    }

    // Lê o corpo da resposta no formato padrão { sucesso, mensagem, dados, erros }.
    const json = await resposta.json();

    // Se o código HTTP for de erro (400, 403, 404, 409...), lança um erro com as mensagens da API.
    if (!resposta.ok) {
        const erro = new Error(json.mensagem || 'Erro ao comunicar com a API.');
        erro.erros = json.erros || [];
        erro.status = resposta.status;
        throw erro;
    }

    // Devolve a resposta.
    return json;
}

// Atalhos para cada verbo HTTP (GET, POST, PUT e DELETE).
const api = {
    get: (caminho) => requisicao('GET', caminho),
    post: (caminho, corpo) => requisicao('POST', caminho, corpo),
    put: (caminho, corpo) => requisicao('PUT', caminho, corpo),
    delete: (caminho) => requisicao('DELETE', caminho)
};

// Evita que textos digitados pelo usuário sejam interpretados como HTML.
function escaparHtml(texto) {
    // Cria um elemento vazio.
    const div = document.createElement('div');

    // Coloca o texto como texto puro.
    div.textContent = texto ?? '';

    // Devolve o HTML seguro.
    return div.innerHTML;
}

// Mostra um alerta do Bootstrap dentro do elemento informado.
function mostrarAlerta(idElemento, tipo, mensagem, erros) {
    // Monta a lista de erros (se houver mais de um, ou se forem diferentes da mensagem).
    let lista = '';
    if (erros && erros.length > 0 && !(erros.length === 1 && erros[0] === mensagem)) {
        lista = '<ul class="mb-0 mt-1">' + erros.map(e => `<li>${escaparHtml(e)}</li>`).join('') + '</ul>';
    }

    // Escreve o alerta na tela.
    document.getElementById(idElemento).innerHTML = `
        <div class="alert alert-${tipo} alert-dismissible fade show" role="alert">
            ${escaparHtml(mensagem)}${lista}
            <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Fechar"></button>
        </div>`;
}

// Faz o login enviando e-mail e senha como formulário (padrão OAuth2, o mesmo que o Swagger usa).
async function fazerLogin(email, senha) {
    // Monta o formulário com os nomes que o endpoint espera.
    const formulario = new URLSearchParams();
    formulario.append('grant_type', 'password');
    formulario.append('username', email);
    formulario.append('password', senha);

    // Envia para POST /api/auth/token (se a API estiver desligada, o fetch lança erro).
    let resposta;
    try {
        resposta = await fetch(API_URL + '/auth/token', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: formulario
        });
    } catch {
        throw new Error('Não foi possível conectar à API em ' + SERVIDOR_API + '. Verifique se o back-end está rodando.');
    }

    // Lê o corpo da resposta.
    const json = await resposta.json();

    // Se deu erro, lança com a mensagem da API.
    if (!resposta.ok) {
        const erro = new Error(json.mensagem || 'Não foi possível fazer login.');
        erro.erros = json.erros || [];
        throw erro;
    }

    // Devolve o token e os dados do usuário.
    return json;
}

// Textos que aparecem na tela para cada código usado pela API.
const ROTULOS = {
    ORIENTACAO: 'Orientação',
    DENUNCIA_SIMULADA: 'Denúncia simulada',
    EMERGENCIA_SIMULADA: 'Emergência simulada',
    RACISMO: 'Racismo',
    MACHISMO: 'Machismo',
    ASSEDIO: 'Assédio',
    DISCRIMINACAO: 'Discriminação',
    ABERTA: 'Aberta',
    EM_ATENDIMENTO: 'Em atendimento',
    RESOLVIDA: 'Resolvida',
    DISPOSITIVO: 'Ponto de apoio',
    PAINEL: 'Painel'
};

// Cor do selo de cada tipo (a mesma cor do botão do ponto: verde, amarelo e vermelho).
const CORES_DOS_TIPOS = {
    ORIENTACAO: 'text-bg-success',
    DENUNCIA_SIMULADA: 'text-bg-warning',
    EMERGENCIA_SIMULADA: 'text-bg-danger'
};

// Cor do selo de cada status.
const CORES_DOS_STATUS = {
    ABERTA: 'text-bg-danger',
    EM_ATENDIMENTO: 'text-bg-primary',
    RESOLVIDA: 'text-bg-secondary'
};

// Devolve o texto de tela de um código (ou o próprio código, se não houver texto).
function rotulo(codigo) {
    return ROTULOS[codigo] || codigo || '-';
}

// Monta o selo colorido do tipo da ocorrência.
function seloTipo(tipo) {
    return `<span class="badge ${CORES_DOS_TIPOS[tipo] || 'text-bg-light'}">${escaparHtml(rotulo(tipo))}</span>`;
}

// Monta o selo colorido do status da ocorrência.
function seloStatus(status) {
    return `<span class="badge ${CORES_DOS_STATUS[status] || 'text-bg-light'}">${escaparHtml(rotulo(status))}</span>`;
}

// Monta o selo de online/offline de um ponto.
function seloOnline(ponto) {
    // Ponto desativado não conta como offline, ele está fora de uso.
    if (!ponto.ativo) {
        return '<span class="badge text-bg-secondary">Desativado</span>';
    }
    return ponto.online
        ? '<span class="badge text-bg-success"><i class="bi bi-wifi"></i> Online</span>'
        : '<span class="badge text-bg-danger"><i class="bi bi-wifi-off"></i> Offline</span>';
}

// Formata uma data da API (UTC) no horário local, no padrão brasileiro.
function formatarDataHora(data) {
    // Datas vazias aparecem como traço.
    if (!data) {
        return '-';
    }
    return new Date(data).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'medium' });
}

// Monta a barra de navegação no topo das páginas protegidas.
function montarNavbar(paginaAtiva) {
    // Pega o usuário logado.
    const usuario = obterUsuario();

    // Escolhe a cor do selo do perfil.
    const corPerfil = ehAdministrador() ? 'bg-warning text-dark' : 'bg-light text-dark';

    // Monta um item do menu, marcando a página atual.
    const item = (pagina, rotuloDoItem, icone) =>
        `<li class="nav-item"><a class="nav-link ${paginaAtiva === pagina ? 'active' : ''}" href="${pagina}.html"><i class="bi ${icone}"></i> ${rotuloDoItem}</a></li>`;

    // Escreve a navbar.
    document.getElementById('navbar').innerHTML = `
        <nav class="navbar navbar-expand-md navbar-dark barra-topo shadow-sm">
            <div class="container">
                <a class="navbar-brand fw-semibold" href="painel.html"><i class="bi bi-shield-check"></i> Campus Seguro</a>
                <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#menu" aria-label="Abrir menu">
                    <span class="navbar-toggler-icon"></span>
                </button>
                <div class="collapse navbar-collapse" id="menu">
                    <ul class="navbar-nav me-auto">
                        ${item('painel', 'Painel', 'bi-speedometer2')}
                        ${item('ocorrencias', 'Ocorrências', 'bi-list-check')}
                        ${item('pontos', 'Pontos de apoio', 'bi-geo-alt')}
                        <li class="nav-item"><a class="nav-link" href="${SERVIDOR_API}/swagger" target="_blank"><i class="bi bi-braces"></i> Swagger</a></li>
                    </ul>
                    <div class="d-flex align-items-center gap-2 text-white">
                        <span class="small"><i class="bi bi-person-circle"></i> ${escaparHtml(usuario ? usuario.nome : '')}</span>
                        <span class="badge ${corPerfil}">${escaparHtml(usuario ? usuario.perfil : '')}</span>
                        <button class="btn btn-outline-light btn-sm" onclick="sair()"><i class="bi bi-box-arrow-right"></i> Sair</button>
                    </div>
                </div>
            </div>
        </nav>`;
}
