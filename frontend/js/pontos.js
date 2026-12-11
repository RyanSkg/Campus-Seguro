// Manda para o login se não estiver logado.
exigirLogin();

// Monta a barra de navegação marcando "Pontos de apoio".
montarNavbar('pontos');

// Guarda os modais do Bootstrap.
const modalPonto = new bootstrap.Modal(document.getElementById('modal-ponto'));
const modalExcluir = new bootstrap.Modal(document.getElementById('modal-excluir'));

// Pega o formulário do ponto.
const formPonto = document.getElementById('form-ponto');

// Guarda a lista de pontos carregada (usada para preencher o formulário de edição).
let pontos = [];

// Guarda o Id do ponto que vai ser excluído.
let idParaExcluir = null;

// Só o administrador vê o botão "Cadastrar ponto" e a coluna de ações.
if (ehAdministrador()) {
    document.getElementById('botao-novo').classList.remove('d-none');
    document.querySelectorAll('.acoes-admin').forEach(elemento => elemento.classList.remove('d-none'));
}

// Carrega os pontos na tabela usando GET /api/pontos.
async function carregarPontos() {
    try {
        // Busca os pontos.
        const resposta = await api.get('/pontos');

        // Guarda a lista.
        pontos = resposta.dados;

        // Mostra a quantidade encontrada.
        document.getElementById('contador').textContent = resposta.mensagem;

        // Atualiza a tabela.
        desenharTabela();
    } catch (erro) {
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
}

// Desenha as linhas da tabela com a lista de pontos.
function desenharTabela() {
    // Pega o corpo da tabela.
    const tabela = document.getElementById('tabela-pontos');

    // Se não houver pontos, mostra uma linha avisando.
    if (pontos.length === 0) {
        tabela.innerHTML = '<tr><td colspan="8" class="text-center text-muted py-4">Nenhum ponto cadastrado.</td></tr>';
        return;
    }

    // Monta uma linha para cada ponto.
    tabela.innerHTML = pontos.map(p => `
        <tr>
            <td class="fw-semibold">${escaparHtml(p.codigo)}</td>
            <td>${escaparHtml(p.nome)}</td>
            <td class="d-none d-md-table-cell">${escaparHtml(p.localizacao)}</td>
            <td class="d-none d-lg-table-cell">${escaparHtml(rotulo(p.categoriaPadrao))}</td>
            <td>${seloOnline(p)}</td>
            <td class="d-none d-lg-table-cell">${formatarDataHora(p.ultimoSinal)}</td>
            <td class="text-end d-none d-md-table-cell"><a href="ocorrencias.html?pontoId=${p.id}">${p.totalDeOcorrencias}</a></td>
            <td class="coluna-acoes text-end ${ehAdministrador() ? '' : 'd-none'}">
                <button class="btn btn-sm btn-outline-primary" onclick="abrirEdicao(${p.id})" title="Editar"><i class="bi bi-pencil"></i></button>
                <button class="btn btn-sm btn-outline-danger" onclick="abrirExclusao(${p.id})" title="Excluir"><i class="bi bi-trash"></i></button>
            </td>
        </tr>`).join('');
}

// Abre o formulário vazio para cadastrar um ponto novo.
function abrirCadastro() {
    // Limpa o formulário.
    formPonto.reset();
    formPonto.classList.remove('was-validated');
    document.getElementById('alerta-modal').innerHTML = '';

    // Sem Id = ponto novo; a chave só existe depois de salvar.
    document.getElementById('ponto-id').value = '';
    document.getElementById('grupo-chave').classList.add('d-none');

    // Troca o título.
    document.getElementById('titulo-modal').textContent = 'Cadastrar ponto';

    // Abre o modal.
    modalPonto.show();
}

// Preenche o formulário com os dados de um ponto (usado na edição e depois de cadastrar).
function preencherFormulario(ponto) {
    document.getElementById('ponto-id').value = ponto.id;
    document.getElementById('ponto-codigo').value = ponto.codigo;
    document.getElementById('ponto-nome').value = ponto.nome;
    document.getElementById('ponto-localizacao').value = ponto.localizacao;
    document.getElementById('ponto-categoria').value = ponto.categoriaPadrao;
    document.getElementById('ponto-ativo').checked = ponto.ativo;
    document.getElementById('ponto-chave').value = ponto.chaveDoDispositivo || '';
    document.getElementById('grupo-chave').classList.remove('d-none');
    document.getElementById('titulo-modal').textContent = 'Editar ponto ' + ponto.codigo;
}

// Abre o formulário preenchido para editar um ponto.
function abrirEdicao(id) {
    // Limpa a validação anterior.
    formPonto.classList.remove('was-validated');
    document.getElementById('alerta-modal').innerHTML = '';

    // Preenche os campos com o ponto da lista.
    preencherFormulario(pontos.find(p => p.id === id));

    // Abre o modal.
    modalPonto.show();
}

// Salva o formulário: POST quando é ponto novo e PUT quando é edição.
formPonto.addEventListener('submit', async (evento) => {
    // Impede o navegador de recarregar a página.
    evento.preventDefault();

    // Mostra os erros de validação do Bootstrap e para se o formulário estiver inválido.
    formPonto.classList.add('was-validated');
    if (!formPonto.checkValidity()) {
        return;
    }

    // Monta o objeto no formato do PontoRequestDto (código sempre em maiúsculas).
    const dados = {
        codigo: document.getElementById('ponto-codigo').value.trim().toUpperCase(),
        nome: document.getElementById('ponto-nome').value,
        localizacao: document.getElementById('ponto-localizacao').value,
        categoriaPadrao: document.getElementById('ponto-categoria').value,
        ativo: document.getElementById('ponto-ativo').checked
    };

    // Pega o Id (vazio = ponto novo).
    const id = document.getElementById('ponto-id').value;

    // Bloqueia o botão enquanto salva.
    const botao = document.getElementById('botao-salvar');
    botao.disabled = true;

    try {
        // Escolhe entre POST (novo) e PUT (edição).
        const resposta = id ? await api.put('/pontos/' + id, dados) : await api.post('/pontos', dados);

        // Atualiza a tabela.
        await carregarPontos();

        if (id) {
            // Na edição, fecha o modal e avisa.
            modalPonto.hide();
            mostrarAlerta('alerta', 'success', resposta.mensagem);
        } else {
            // No cadastro, deixa o modal aberto mostrando a chave gerada para gravar no ESP32.
            preencherFormulario(resposta.dados);
            mostrarAlerta('alerta-modal', 'success', resposta.mensagem + ' Copie a chave abaixo para o ESP32.');
        }
    } catch (erro) {
        // Mostra os erros da API dentro do modal.
        mostrarAlerta('alerta-modal', 'danger', erro.message, erro.erros);
    } finally {
        botao.disabled = false;
    }
});

// Gera uma chave nova usando POST /api/pontos/{id}/nova-chave.
document.getElementById('botao-nova-chave').addEventListener('click', async () => {
    // Pega o Id do ponto aberto no formulário.
    const id = document.getElementById('ponto-id').value;

    try {
        // Troca a chave.
        const resposta = await api.post(`/pontos/${id}/nova-chave`);

        // Mostra a chave nova e avisa.
        document.getElementById('ponto-chave').value = resposta.dados.chaveDoDispositivo;
        mostrarAlerta('alerta-modal', 'warning', resposta.mensagem);

        // Atualiza a lista guardada.
        await carregarPontos();
    } catch (erro) {
        mostrarAlerta('alerta-modal', 'danger', erro.message, erro.erros);
    }
});

// Copia a chave para a área de transferência.
document.getElementById('botao-copiar').addEventListener('click', async () => {
    try {
        await navigator.clipboard.writeText(document.getElementById('ponto-chave').value);
        mostrarAlerta('alerta-modal', 'info', 'Chave copiada.');
    } catch {
        // Sem permissão para copiar (ex.: página sem HTTPS): seleciona o texto para copiar com Ctrl+C.
        document.getElementById('ponto-chave').select();
    }
});

// Abre a confirmação de exclusão.
function abrirExclusao(id) {
    // Procura o ponto na lista.
    const ponto = pontos.find(p => p.id === id);

    // Guarda o Id.
    idParaExcluir = id;

    // Mostra o código e o nome no modal.
    document.getElementById('nome-excluir').textContent = ponto.codigo + ' (' + ponto.nome + ')';

    // Abre o modal.
    modalExcluir.show();
}

// Confirma a exclusão usando DELETE /api/pontos/{id}.
document.getElementById('botao-confirmar-exclusao').addEventListener('click', async () => {
    try {
        // Exclui o ponto.
        await api.delete('/pontos/' + idParaExcluir);

        // Fecha o modal, avisa e atualiza a tabela.
        modalExcluir.hide();
        mostrarAlerta('alerta', 'success', 'Ponto excluído com sucesso.');
        await carregarPontos();
    } catch (erro) {
        // Ex.: 409 "Não é possível excluir o ponto ...: ele já tem ocorrências registradas".
        modalExcluir.hide();
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
});

// Botão "Cadastrar ponto".
document.getElementById('botao-novo').addEventListener('click', abrirCadastro);

// Carrega a tabela quando a página abre.
carregarPontos();
