// Página inicial (pública).
// Se a pessoa já estiver logada, os botões levam direto ao painel em vez da tela de login.
if (localStorage.getItem('token')) {
    // Percorre os dois botões de entrada.
    for (const id of ['botao-topo', 'botao-abertura']) {
        // Pega o botão.
        const botao = document.getElementById(id);

        // Troca o destino e o texto.
        botao.href = '/painel';
        botao.textContent = 'Abrir o painel';
    }
}
