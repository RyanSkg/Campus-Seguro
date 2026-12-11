// Se o usuário já estiver logado, vai direto para o painel.
if (obterToken()) {
    window.location.href = 'painel.html';
}

// Pega o formulário de login.
const formLogin = document.getElementById('form-login');

// Trata o envio do formulário de login.
formLogin.addEventListener('submit', async (evento) => {
    // Impede o navegador de recarregar a página.
    evento.preventDefault();

    // Mostra os erros de validação do Bootstrap e para se o formulário estiver inválido.
    formLogin.classList.add('was-validated');
    if (!formLogin.checkValidity()) {
        return;
    }

    // Pega o botão para mostrar que está carregando.
    const botao = document.getElementById('botao-login');
    botao.disabled = true;

    // Tenta fazer o login na API.
    try {
        // POST /api/auth/token com e-mail e senha.
        const dados = await fazerLogin(
            document.getElementById('login-email').value,
            document.getElementById('login-senha').value
        );

        // Guarda o token e o usuário no navegador.
        salvarSessao(dados);

        // Vai para o painel.
        window.location.href = 'painel.html';
    } catch (erro) {
        // Mostra a mensagem que veio da API (ex.: "E-mail ou senha inválidos.").
        mostrarAlerta('alerta', 'danger', erro.message, erro.erros);
    } finally {
        // Libera o botão de novo.
        botao.disabled = false;
    }
});
