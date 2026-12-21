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

        // Mostra ou esconde o aviso de emergência.
        atualizarAvisoDeEmergencia(painel.emergenciasPendentes);

        // Desenha cada parte da tela.
        desenharPontos(painel.pontos, painel.pontosOnline, painel.pontosAtivos);
        desenharFila(painel.ultimasOcorrencias);
        desenharResumo(painel);

        // Mostra a hora da atualização e limpa um erro anterior.
        document.getElementById('atualizado-em').textContent = 'Atualizado às ' + new Date().toLocaleTimeString('pt-BR');
        document.getElementById('alerta').innerHTML = '';
    } catch (erro) {
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    }
}

// Mostra o aviso vermelho quando existe emergência pendente.
function atualizarAvisoDeEmergencia(quantidade) {
    // Esconde quando não há emergência.
    document.getElementById('aviso-emergencia').classList.toggle('d-none', quantidade === 0);

    // Escreve o número e o texto no singular ou no plural.
    document.getElementById('numero-emergencias').textContent = quantidade;
    document.getElementById('texto-emergencia').textContent = quantidade === 1
        ? 'emergência simulada aguardando atendimento'
        : 'emergências simuladas aguardando atendimento';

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
        // Cria o gerador de som do navegador.
        const audio = new AudioContext();
        const oscilador = audio.createOscillator();

        // Define o tom do bipe (880 Hz) e liga na saída de som.
        oscilador.frequency.value = 880;
        oscilador.connect(audio.destination);

        // Toca por 0,3 segundo.
        oscilador.start();
        oscilador.stop(audio.currentTime + 0.3);
    } catch {
        // Alguns navegadores bloqueiam o som antes de um clique na página; nesse caso fica só o aviso visual.
    }
}

// Escreve há quanto tempo algo aconteceu (ex.: "há 12 s", "há 3 min").
function tempoDecorrido(data) {
    // Datas vazias aparecem como "nunca".
    if (!data) {
        return 'nunca';
    }

    // Calcula a diferença em segundos.
    const segundos = Math.max(0, Math.round((Date.now() - new Date(data).getTime()) / 1000));

    // Menos de 1 minuto: mostra em segundos.
    if (segundos < 60) {
        return `há ${segundos} s`;
    }

    // Menos de 1 hora: mostra em minutos.
    if (segundos < 3600) {
        return `há ${Math.floor(segundos / 60)} min`;
    }

    // Menos de 1 dia: mostra em horas.
    if (segundos < 86400) {
        return `há ${Math.floor(segundos / 3600)} h`;
    }

    // Mais de 1 dia: mostra a data e a hora.
    return formatarDataHora(data);
}

// Desenha a faixa de pontos de apoio com a luz de situação de cada um.
function desenharPontos(pontos, online, ativos) {
    // Mostra quantos pontos ativos estão online.
    document.getElementById('resumo-pontos').textContent = `${online} de ${ativos} online`;

    // Pega a faixa.
    const lista = document.getElementById('lista-pontos');

    // Se não houver pontos, convida a cadastrar.
    if (pontos.length === 0) {
        lista.innerHTML = '<a class="ponto" href="/pontos">Nenhum ponto cadastrado. Cadastre o primeiro em Pontos de apoio.</a>';
        return;
    }

    // Monta um bloco para cada ponto; o clique abre as ocorrências daquele ponto.
    lista.innerHTML = pontos.map(p => {
        // Escolhe a luz e o texto da situação.
        let luz = 'luz';
        let situacao = 'Desativado';
        if (p.ativo) {
            luz = p.online ? 'luz luz-online' : 'luz luz-offline';
            situacao = p.online ? 'Online' : 'Offline';
        }

        return `
            <a class="ponto" href="/ocorrencias?pontoId=${p.id}" title="Ver as ocorrências do ${escaparHtml(p.codigo)}">
                <span class="${luz}" aria-hidden="true"></span>
                <span>
                    <span class="codigo d-block">${escaparHtml(p.codigo)}</span>
                    <span class="detalhe d-block">${escaparHtml(p.nome)}, ${p.ultimoSinal ? 'sinal ' + tempoDecorrido(p.ultimoSinal) : 'ainda sem sinal'}</span>
                </span>
                <span class="situacao">${situacao}</span>
            </a>`;
    }).join('');
}

// Desenha a fila das últimas ocorrências.
function desenharFila(ocorrencias) {
    // Pega a lista.
    const fila = document.getElementById('fila-ocorrencias');

    // Se não houver ocorrências, avisa.
    if (ocorrencias.length === 0) {
        fila.innerHTML = '<li class="px-4 py-4 text-secondary">Nenhuma ocorrência recebida. Quando alguém apertar um botão de um ponto, ela aparece aqui.</li>';
        return;
    }

    // Monta uma linha para cada ocorrência.
    fila.innerHTML = ocorrencias.map(o => {
        // Classes da linha: cor do tipo, destaque da emergência pendente e resolvida apagada.
        const classes = ['item-fila', `tipo-${o.tipo}`];
        if (o.prioritaria && o.status !== 'RESOLVIDA') classes.push('prioritaria');
        if (o.status === 'RESOLVIDA') classes.push('resolvida');

        // Título: tipo e, quando houver, a categoria.
        const titulo = o.categoria ? `${rotulo(o.tipo)}: ${rotulo(o.categoria)}` : rotulo(o.tipo);

        // Linha de detalhes: ponto, horário e responsável.
        let detalhes = `${escaparHtml(o.pontoCodigo)}, ${tempoDecorrido(o.dataDeAbertura)}`;
        if (o.responsavelNome) detalhes += `, com ${escaparHtml(o.responsavelNome)}`;

        // Botão de atender só para as que ainda não foram resolvidas.
        const botao = o.status !== 'RESOLVIDA'
            ? `<a class="btn btn-sm btn-outline-primary" href="/ocorrencias?atender=${o.id}">Atender</a>`
            : '';

        return `
            <li class="${classes.join(' ')}">
                <span class="barra-tipo" aria-hidden="true"></span>
                <div>
                    <div class="titulo-item">${escaparHtml(titulo)} <span class="text-secondary fw-normal small">#${o.id}</span></div>
                    <div class="meta" title="${formatarDataHora(o.dataDeAbertura)}">${detalhes}</div>
                </div>
                <div class="acoes-item">
                    <span class="status-texto status-${o.status}">${escaparHtml(rotulo(o.status))}</span>
                    ${botao}
                </div>
            </li>`;
    }).join('');
}

// Desenha a coluna de resumo.
function desenharResumo(painel) {
    // Número principal: ocorrências que ainda precisam de alguém.
    document.getElementById('numero-pendentes').textContent = painel.ocorrenciasPendentes;
    document.getElementById('numero-total').textContent = `de ${painel.totalDeOcorrencias} registradas`;

    // Total usado para calcular as porcentagens.
    const total = painel.totalDeOcorrencias;

    // Monta a barra dividida por tipo (nas cores dos botões) e a legenda.
    let barra = '';
    let legenda = '';
    for (const tipo in painel.porTipo) {
        // Pega a quantidade do tipo.
        const quantidade = painel.porTipo[tipo];

        // Só desenha um pedaço da barra se o tipo tiver ocorrências.
        if (quantidade > 0) {
            barra += `<span class="cor-${tipo}" style="width: ${(quantidade / total) * 100}%" title="${escaparHtml(rotulo(tipo))}: ${quantidade}"></span>`;
        }

        // Escreve a linha da legenda.
        legenda += `
            <div class="resumo-linha">
                <span><span class="legenda-cor cor-${tipo}" aria-hidden="true"></span>${escaparHtml(rotulo(tipo))}</span>
                <strong>${quantidade}</strong>
            </div>`;
    }
    document.getElementById('barra-tipos').innerHTML = barra;
    document.getElementById('lista-tipos').innerHTML = legenda;

    // Monta os status com o mesmo marcador da fila.
    let linhasDeStatus = '';
    for (const status in painel.porStatus) {
        linhasDeStatus += `
            <div class="resumo-linha">
                <span class="status-texto status-${status}">${escaparHtml(rotulo(status))}</span>
                <strong>${painel.porStatus[status]}</strong>
            </div>`;
    }
    document.getElementById('lista-status').innerHTML = linhasDeStatus;

    // Descobre a maior categoria, para a barra dela ocupar a largura toda.
    let maiorCategoria = 1;
    for (const categoria in painel.porCategoria) {
        maiorCategoria = Math.max(maiorCategoria, painel.porCategoria[categoria]);
    }

    // Monta as categorias com uma barra fina proporcional.
    let linhasDeCategoria = '';
    for (const categoria in painel.porCategoria) {
        // Pega a quantidade da categoria.
        const quantidade = painel.porCategoria[categoria];

        linhasDeCategoria += `
            <div class="mb-2">
                <div class="resumo-linha pb-1"><span>${escaparHtml(rotulo(categoria))}</span><strong>${quantidade}</strong></div>
                <div class="barra-fina"><span style="width: ${(quantidade / maiorCategoria) * 100}%"></span></div>
            </div>`;
    }
    document.getElementById('lista-categorias').innerHTML = linhasDeCategoria;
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
