// Manda para o login se não estiver logado.
exigirLogin();

// Monta a barra de navegação marcando "Painel".
montarNavbar('painel');

// Tempo entre uma atualização e outra (5 segundos).
const INTERVALO_DE_ATUALIZACAO = 5000;

// Guarda o temporizador da atualização automática.
let temporizador = null;

// Guarda quantas emergências pendentes havia na última atualização (para saber se chegou uma nova).
let emergenciasAnteriores = null;

// Busca o painel na API (GET /api/painel) e desenha tudo na tela.
async function carregarPainel() {
    try {
        // Busca os dados do painel.
        const resposta = await api.get('/painel');

        // Se a sessão acabou, a função sair() já foi chamada.
        if (!resposta) {
            return;
        }

        // Pega os dados.
        const painel = resposta.dados;

        // Atualiza os números dos cartões.
        document.getElementById('numero-total').textContent = painel.totalDeOcorrencias;
        document.getElementById('numero-pendentes').textContent = painel.ocorrenciasPendentes;
        document.getElementById('numero-emergencias').textContent = painel.emergenciasPendentes;
        document.getElementById('numero-online').textContent = `${painel.pontosOnline} de ${painel.pontosAtivos}`;

        // Mostra ou esconde o aviso de emergência.
        atualizarAvisoDeEmergencia(painel.emergenciasPendentes);

        // Desenha as barras de quantidade.
        desenharBarras('lista-tipos', painel.porTipo, painel.totalDeOcorrencias, CORES_DOS_TIPOS);
        desenharBarras('lista-categorias', painel.porCategoria, painel.totalDeOcorrencias, {});
        desenharBarras('lista-status', painel.porStatus, painel.totalDeOcorrencias, CORES_DOS_STATUS);

        // Desenha os pontos e as últimas ocorrências.
        desenharPontos(painel.pontos);
        desenharUltimas(painel.ultimasOcorrencias);

        // Mostra a hora da atualização e limpa um erro anterior.
        document.getElementById('atualizado-em').textContent = 'Atualizado em ' + new Date().toLocaleTimeString('pt-BR');
        document.getElementById('alerta').innerHTML = '';
    } catch (erro) {
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
}

// Mostra o aviso vermelho quando existe emergência pendente.
function atualizarAvisoDeEmergencia(quantidade) {
    // Pega o aviso.
    const aviso = document.getElementById('aviso-emergencia');

    // Esconde quando não há emergência.
    aviso.classList.toggle('d-none', quantidade === 0);

    // Escreve o texto no singular ou no plural.
    document.getElementById('texto-emergencia').textContent = quantidade === 1
        ? '1 emergência simulada aguardando atendimento.'
        : `${quantidade} emergências simuladas aguardando atendimento.`;

    // Se chegou uma emergência nova desde a última atualização, toca um bipe curto.
    if (emergenciasAnteriores !== null && quantidade > emergenciasAnteriores) {
        tocarBipe();
    }

    // Guarda a quantidade para comparar na próxima vez.
    emergenciasAnteriores = quantidade;
}

// Toca um bipe curto usando o próprio navegador (sem arquivo de áudio).
function tocarBipe() {
    try {
        const audio = new AudioContext();
        const oscilador = audio.createOscillator();
        oscilador.frequency.value = 880;
        oscilador.connect(audio.destination);
        oscilador.start();
        oscilador.stop(audio.currentTime + 0.3);
    } catch {
        // Alguns navegadores bloqueiam o som antes de um clique na página; nesse caso fica só o aviso visual.
    }
}

// Desenha uma barra para cada item (tipo, categoria ou status) com a quantidade.
function desenharBarras(idElemento, contagem, total, cores) {
    // Monta uma linha para cada item.
    document.getElementById(idElemento).innerHTML = Object.entries(contagem).map(([codigo, quantidade]) => {
        // Calcula o tamanho da barra em porcentagem.
        const porcentagem = total > 0 ? Math.round((quantidade / total) * 100) : 0;

        // Pega a cor da barra (azul quando não houver cor específica).
        const cor = (cores[codigo] || 'text-bg-primary').replace('text-bg-', 'bg-');

        return `
            <div class="mb-2">
                <div class="d-flex justify-content-between small"><span>${escaparHtml(rotulo(codigo))}</span><strong>${quantidade}</strong></div>
                <div class="progress barra-quantidade"><div class="progress-bar ${cor}" style="width: ${porcentagem}%"></div></div>
            </div>`;
    }).join('');
}

// Desenha a lista de pontos com a situação de cada um.
function desenharPontos(pontos) {
    // Pega a lista.
    const lista = document.getElementById('lista-pontos');

    // Se não houver pontos, avisa.
    if (pontos.length === 0) {
        lista.innerHTML = '<li class="list-group-item text-muted">Nenhum ponto cadastrado.</li>';
        return;
    }

    // Monta um item para cada ponto.
    lista.innerHTML = pontos.map(p => `
        <li class="list-group-item d-flex justify-content-between align-items-center gap-2">
            <div>
                <div class="fw-semibold">${escaparHtml(p.codigo)} · ${escaparHtml(p.nome)}</div>
                <div class="small text-muted">Último sinal: ${formatarDataHora(p.ultimoSinal)}</div>
            </div>
            ${seloOnline(p)}
        </li>`).join('');
}

// Desenha a tabela das últimas ocorrências.
function desenharUltimas(ocorrencias) {
    // Pega o corpo da tabela.
    const tabela = document.getElementById('tabela-ultimas');

    // Se não houver ocorrências, avisa.
    if (ocorrencias.length === 0) {
        tabela.innerHTML = '<tr><td colspan="6" class="text-center text-muted py-4">Nenhuma ocorrência recebida ainda.</td></tr>';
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
            <td class="d-none d-lg-table-cell">${formatarDataHora(o.dataDeAbertura)}</td>
        </tr>`).join('');
}

// Liga ou desliga a atualização automática.
function configurarAtualizacao() {
    // Para o temporizador anterior.
    clearInterval(temporizador);

    // Se a chave estiver ligada, cria um novo.
    if (document.getElementById('atualizar-sozinho').checked) {
        temporizador = setInterval(carregarPainel, INTERVALO_DE_ATUALIZACAO);
    }
}

// Liga ou desliga a atualização ao mexer na chave.
document.getElementById('atualizar-sozinho').addEventListener('change', configurarAtualizacao);

// Carrega o painel quando a página abre e liga a atualização automática.
carregarPainel();
configurarAtualizacao();
