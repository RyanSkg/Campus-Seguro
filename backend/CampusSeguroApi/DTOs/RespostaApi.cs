// Importa List, usada para guardar a lista de erros.
using System.Collections.Generic;

// Define o formato padrão de TODAS as respostas da API.
// Assim, o front-end sempre sabe onde encontrar a mensagem, os dados e os erros.
public class RespostaApi<T>
{
    // Indica se a operação deu certo.
    public bool Sucesso { get; set; }

    // Guarda uma mensagem curta explicando o resultado.
    public string Mensagem { get; set; } = string.Empty;

    // Guarda os dados devolvidos (uma conta, uma lista...); fica nulo quando dá erro.
    public T? Dados { get; set; }

    // Guarda a lista de erros de validação; fica vazia quando dá certo.
    public List<string> Erros { get; set; } = new List<string>();

    // Monta uma resposta de sucesso com os dados e a mensagem.
    public static RespostaApi<T> Ok(T dados, string mensagem)
    {
        // Cria a resposta vazia.
        RespostaApi<T> resposta = new RespostaApi<T>();

        // Marca que deu certo.
        resposta.Sucesso = true;

        // Guarda a mensagem.
        resposta.Mensagem = mensagem;

        // Guarda os dados.
        resposta.Dados = dados;

        // Devolve a resposta montada.
        return resposta;
    }

    // Monta uma resposta de erro com a mensagem e a lista de erros.
    public static RespostaApi<T> Falha(string mensagem, List<string> erros)
    {
        // Cria a resposta vazia.
        RespostaApi<T> resposta = new RespostaApi<T>();

        // Marca que deu errado.
        resposta.Sucesso = false;

        // Guarda a mensagem.
        resposta.Mensagem = mensagem;

        // Guarda a lista de erros.
        resposta.Erros = erros;

        // Devolve a resposta montada.
        return resposta;
    }
}
