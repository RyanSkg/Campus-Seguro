// Manda para o login se não estiver logado.
exigirLogin();

// Monta a barra de navegação marcando "Ocorrências".
montarNavbar('ocorrencias');

// Guarda os modais do Bootstrap.
const modalRegistro = new bootstrap.Modal(document.getElementById('modal-registro'));
const modalAtendimento = new bootstrap.Modal(document.getElementById('modal-atendimento'));
const modalExcluir = new bootstrap.Modal(document.getElementById('modal-excluir'));

// Pega os formulários.
const formRegistro = document.getElementById('form-registro');
const formAtendimento = document.getElementById('form-atendimento');

// Ordem do fluxo de atendimento (usada para mostrar só os próximos status possíveis).
const FLUXO_DE_STATUS = ['ABERTA', 'EM_ATENDIMENTO', 'RESOLVIDA'];

// Guarda a lista de ocorrências carregada.
let ocorrencias = [];

// Guarda o Id da ocorrência que vai ser excluída.
let idParaExcluir = null;

// Preenche os filtros com o que veio na URL (ex.: o link "Ver emergências" do painel).
const parametrosDaUrl = new URLSearchParams(location.search);
document.getElementById('filtro-status').value = parametrosDaUrl.get('status') || '';
document.getElementById('filtro-tipo').value = parametrosDaUrl.get('tipo') || '';

// Carrega os pontos de apoio no filtro e no formulário de registro.
async function carregarPontos() {
    try {
        // Busca os pontos (GET /api/pontos).
        const resposta = await api.get('/pontos');

        // Monta as opções do filtro (todos os pontos).
        const opcoesFiltro = resposta.dados.map(p => `<option value="${p.id}">${escaparHtml(p.codigo)} · ${escaparHtml(p.nome)}</option>`).join('');
        document.getElementById('filtro-ponto').insertAdjacentHTML('beforeend', opcoesFiltro);

        // Monta as opções do registro (só pontos ativos, porque ponto desativado não recebe ocorrência).
        document.getElementById('registro-ponto').innerHTML = resposta.dados
            .filter(p => p.ativo)
            .map(p => `<option value="${p.id}">${escaparHtml(p.codigo)} · ${escaparHtml(p.nome)}</option>`).join('');

        // Aplica o filtro de ponto que veio na URL, se houver.
        document.getElementById('filtro-ponto').value = parametrosDaUrl.get('pontoId') || '';
    } catch (erro) {
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
}

// Carrega as ocorrências na tabela usando GET /api/ocorrencias (com os filtros na URL).
async function carregarOcorrencias() {
    // Monta os filtros da URL.
    const parametros = new URLSearchParams();
    const status = document.getElementById('filtro-status').value;
    const tipo = document.getElementById('filtro-tipo').value;
    const pontoId = document.getElementById('filtro-ponto').value;
    if (status) parametros.append('status', status);
    if (tipo) parametros.append('tipo', tipo);
    if (pontoId) parametros.append('pontoId', pontoId);

    try {
        // Busca as ocorrências.
        const resposta = await api.get('/ocorrencias?' + parametros.toString());

        // Guarda a lista.
        ocorrencias = resposta.dados;

        // Mostra a quantidade encontrada.
        document.getElementById('contador').textContent = resposta.mensagem;

        // Atualiza a tabela.
        desenharTabela();
    } catch (erro) {
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
}

// Desenha as linhas da tabela com a lista de ocorrências.
function desenharTabela() {
    // Pega o corpo da tabela.
    const tabela = document.getElementById('tabela-ocorrencias');

    // Se não houver ocorrências, mostra uma linha avisando.
    if (ocorrencias.length === 0) {
        tabela.innerHTML = '<tr><td colspan="9" class="text-center text-muted py-4">Nenhuma ocorrência encontrada.</td></tr>';
        return;
    }

    // Monta uma linha para cada ocorrência (emergência pendente fica destacada).
    tabela.innerHTML = ocorrencias.map(o => `
        <tr class="${o.prioritaria && o.status !== 'RESOLVIDA' ? 'linha-prioritaria' : ''}">
            <td class="fw-semibold">${o.id}</td>
            <td>${seloTipo(o.tipo)}</td>
            <td class="d-none d-md-table-cell">${escaparHtml(rotulo(o.categoria))}</td>
            <td>${escaparHtml(o.pontoCodigo)}</td>
            <td>${seloStatus(o.status)}</td>
            <td class="d-none d-lg-table-cell">${escaparHtml(o.responsavelNome || '-')}</td>
            <td class="d-none d-lg-table-cell">${formatarDataHora(o.dataDeAbertura)}</td>
            <td class="d-none d-xl-table-cell">${escaparHtml(rotulo(o.origem))}</td>
            <td class="coluna-acoes text-end">
                ${o.status !== 'RESOLVIDA'
                    ? `<button class="btn btn-sm btn-outline-primary" onclick="abrirAtendimento(${o.id})" title="Atender"><i class="bi bi-headset"></i></button>`
                    : `<button class="btn btn-sm btn-outline-secondary" onclick="verObservacao(${o.id})" title="Ver encaminhamento"><i class="bi bi-eye"></i></button>`}
                ${ehAdministrador() && o.status === 'RESOLVIDA'
                    ? `<button class="btn btn-sm btn-outline-danger" onclick="abrirExclusao(${o.id})" title="Excluir"><i class="bi bi-trash"></i></button>`
                    : ''}
            </td>
        </tr>`).join('');
}

// Esconde a categoria quando o tipo é emergência (emergência não leva categoria).
function atualizarCampoCategoria() {
    // Verifica o tipo escolhido.
    const ehEmergencia = document.getElementById('registro-tipo').value === 'EMERGENCIA_SIMULADA';

    // Mostra ou esconde o campo.
    document.getElementById('grupo-categoria').classList.toggle('d-none', ehEmergencia);

    // A categoria só é obrigatória quando não é emergência.
    document.getElementById('registro-categoria').required = !ehEmergencia;
}

// Abre o formulário vazio para registrar uma ocorrência.
function abrirRegistro() {
    // Limpa o formulário.
    formRegistro.reset();
    formRegistro.classList.remove('was-validated');
    document.getElementById('alerta-registro').innerHTML = '';

    // Ajusta o campo de categoria.
    atualizarCampoCategoria();

    // Abre o modal.
    modalRegistro.show();
}

// Registra a ocorrência usando POST /api/ocorrencias.
formRegistro.addEventListener('submit', async (evento) => {
    // Impede o navegador de recarregar a página.
    evento.preventDefault();

    // Mostra os erros de validação do Bootstrap e para se o formulário estiver inválido.
    formRegistro.classList.add('was-validated');
    if (!formRegistro.checkValidity()) {
        return;
    }

    // Pega o tipo escolhido.
    const tipo = document.getElementById('registro-tipo').value;

    // Monta o objeto no formato do OcorrenciaRequestDto (sem categoria na emergência).
    const dados = {
        pontoDeApoioId: Number(document.getElementById('registro-ponto').value),
        tipo: tipo,
        categoria: tipo === 'EMERGENCIA_SIMULADA' ? null : document.getElementById('registro-categoria').value,
        observacao: document.getElementById('registro-observacao').value
    };

    // Bloqueia o botão enquanto salva.
    const botao = document.getElementById('botao-registrar');
    botao.disabled = true;

    try {
        // Registra a ocorrência.
        const resposta = await api.post('/ocorrencias', dados);

        // Fecha o modal, avisa e atualiza a tabela.
        modalRegistro.hide();
        mostrarAlerta('alerta', 'success', resposta.mensagem);
        await carregarOcorrencias();
    } catch (erro) {
        // Mostra os erros da API dentro do modal.
        mostrarAlerta('alerta-registro', 'danger', erro.message, erro.erros);
    } finally {
        botao.disabled = false;
    }
});

// Abre o formulário de atendimento de uma ocorrência.
function abrirAtendimento(id) {
    // Procura a ocorrência na lista carregada.
    const ocorrencia = ocorrencias.find(o => o.id === id);

    // Limpa a validação anterior.
    formAtendimento.classList.remove('was-validated');
    document.getElementById('alerta-atendimento').innerHTML = '';

    // Mostra só o status atual e os próximos do fluxo (não dá para voltar).
    const posicaoAtual = FLUXO_DE_STATUS.indexOf(ocorrencia.status);
    const proximos = FLUXO_DE_STATUS.slice(posicaoAtual);
    document.getElementById('atendimento-status').innerHTML = proximos.map(s => `<option value="${s}">${rotulo(s)}</option>`).join('');

    // Já sugere o próximo passo do fluxo.
    document.getElementById('atendimento-status').value = proximos[1] || proximos[0];

    // Preenche os campos.
    document.getElementById('atendimento-id').value = ocorrencia.id;
    document.getElementById('atendimento-observacao').value = ocorrencia.observacao || '';

    // Troca o título.
    document.getElementById('titulo-atendimento').textContent = `Atendimento da ocorrência ${ocorrencia.id} (${rotulo(ocorrencia.tipo)})`;

    // Abre o modal.
    modalAtendimento.show();
}

// Salva o atendimento usando PUT /api/ocorrencias/{id}.
formAtendimento.addEventListener('submit', async (evento) => {
    // Impede o navegador de recarregar a página.
    evento.preventDefault();

    // Pega o Id da ocorrência.
    const id = document.getElementById('atendimento-id').value;

    // Monta o objeto no formato do OcorrenciaAtualizacaoDto.
    const dados = {
        status: document.getElementById('atendimento-status').value,
        observacao: document.getElementById('atendimento-observacao').value
    };

    // Bloqueia o botão enquanto salva.
    const botao = document.getElementById('botao-atender');
    botao.disabled = true;

    try {
        // Atualiza a ocorrência.
        const resposta = await api.put('/ocorrencias/' + id, dados);

        // Fecha o modal, avisa e atualiza a tabela.
        modalAtendimento.hide();
        mostrarAlerta('alerta', 'success', resposta.mensagem);
        await carregarOcorrencias();
    } catch (erro) {
        // Ex.: 400 "Para resolver a ocorrência, informe na observação...".
        mostrarAlerta('alerta-atendimento', 'danger', erro.message, erro.erros);
    } finally {
        botao.disabled = false;
    }
});

// Mostra o encaminhamento de uma ocorrência resolvida.
function verObservacao(id) {
    // Procura a ocorrência na lista.
    const ocorrencia = ocorrencias.find(o => o.id === id);

    // Mostra o encaminhamento em um alerta azul.
    mostrarAlerta('alerta', 'info', `Ocorrência ${ocorrencia.id}, resolvida em ${formatarDataHora(ocorrencia.dataDeConclusao)} por ${ocorrencia.responsavelNome}: ${ocorrencia.observacao}`);
}

// Abre a confirmação de exclusão.
function abrirExclusao(id) {
    // Guarda o Id.
    idParaExcluir = id;

    // Mostra o número no modal.
    document.getElementById('nome-excluir').textContent = id;

    // Abre o modal.
    modalExcluir.show();
}

// Confirma a exclusão usando DELETE /api/ocorrencias/{id}.
document.getElementById('botao-confirmar-exclusao').addEventListener('click', async () => {
    try {
        // Exclui a ocorrência.
        await api.delete('/ocorrencias/' + idParaExcluir);

        // Fecha o modal, avisa e atualiza a tabela.
        modalExcluir.hide();
        mostrarAlerta('alerta', 'success', 'Ocorrência excluída com sucesso.');
        await carregarOcorrencias();
    } catch (erro) {
        modalExcluir.hide();
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
});

// Botão "Registrar ocorrência".
document.getElementById('botao-novo').addEventListener('click', abrirRegistro);

// Mostra ou esconde a categoria ao trocar o tipo.
document.getElementById('registro-tipo').addEventListener('change', atualizarCampoCategoria);

// Filtra ao trocar qualquer filtro.
document.getElementById('filtro-status').addEventListener('change', carregarOcorrencias);
document.getElementById('filtro-tipo').addEventListener('change', carregarOcorrencias);
document.getElementById('filtro-ponto').addEventListener('change', carregarOcorrencias);

// Carrega os pontos e depois as ocorrências quando a página abre.
// Se veio "?atender=ID" (botão Atender do painel), já abre o atendimento dessa ocorrência.
carregarPontos().then(carregarOcorrencias).then(() => {
    const idParaAtender = Number(parametrosDaUrl.get('atender'));
    if (idParaAtender && ocorrencias.some(o => o.id === idParaAtender && o.status !== 'RESOLVIDA')) {
        abrirAtendimento(idParaAtender);
    }
});
