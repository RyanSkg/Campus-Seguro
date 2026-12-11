// Importa Exception.
using System;

// Importa List, usada para montar a lista de erros.
using System.Collections.Generic;

// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Importa HttpContext, RequestDelegate e StatusCodes.
using Microsoft.AspNetCore.Http;

// Importa ILogger, usado para registrar erros inesperados no console.
using Microsoft.Extensions.Logging;

// Middleware que fica "em volta" de todas as requisições e transforma as exceções em respostas HTTP padronizadas.
// Assim, os controllers não precisam repetir try/catch em todo endpoint.
public class TratamentoDeErrosMiddleware
{
    // Guarda o próximo passo da fila de requisição (o resto da API).
    private readonly RequestDelegate proximo;

    // Guarda o logger, usado para escrever os erros inesperados no console.
    private readonly ILogger<TratamentoDeErrosMiddleware> logger;

    // Método construtor: o ASP.NET Core entrega o próximo passo e o logger.
    public TratamentoDeErrosMiddleware(RequestDelegate proximo, ILogger<TratamentoDeErrosMiddleware> logger)
    {
        // Guarda o próximo passo.
        this.proximo = proximo;

        // Guarda o logger.
        this.logger = logger;
    }

    // Método chamado em cada requisição.
    public async Task InvokeAsync(HttpContext contexto)
    {
        // Tenta seguir com a requisição normalmente; se algo lançar exceção, cai em um dos catch.
        try
        {
            // Chama o resto da API (controllers, services...).
            await proximo(contexto);
        }
        // Cai aqui quando o item procurado não existe.
        catch (RecursoNaoEncontradoException erro)
        {
            // Responde 404 com a mensagem do erro.
            await EscreverErro(contexto, StatusCodes.Status404NotFound, erro.Message);
        }
        // Cai aqui quando uma regra de negócio foi quebrada.
        catch (RegraDeNegocioException erro)
        {
            // Responde 409 com a mensagem do erro.
            await EscreverErro(contexto, StatusCodes.Status409Conflict, erro.Message);
        }
        // Cai aqui quando o login foi feito com e-mail ou senha errados.
        catch (CredenciaisInvalidasException erro)
        {
            // Responde 401 com a mensagem do erro.
            await EscreverErro(contexto, StatusCodes.Status401Unauthorized, erro.Message);
        }
        // Cai aqui quando algum dado inválido passou pela validação dos DTOs.
        catch (ArgumentException erro)
        {
            // Responde 400 com a mensagem do erro.
            await EscreverErro(contexto, StatusCodes.Status400BadRequest, erro.Message);
        }
        // Cai aqui em qualquer outro erro que ninguém esperava (banco fora do ar, bug...).
        catch (Exception erro)
        {
            // Registra o erro completo no console para quem estiver desenvolvendo.
            logger.LogError(erro, "Erro inesperado ao processar {Metodo} {Caminho}", contexto.Request.Method, contexto.Request.Path);

            // Responde 500 sem mostrar detalhes internos para o cliente.
            await EscreverErro(contexto, StatusCodes.Status500InternalServerError, "Ocorreu um erro interno no servidor. Tente novamente mais tarde.");
        }
    }

    // Escreve a resposta de erro no formato padrão da API.
    private static async Task EscreverErro(HttpContext contexto, int codigoHttp, string mensagem)
    {
        // Monta a lista de erros com a mensagem recebida.
        List<string> erros = new List<string>();

        // Coloca a mensagem na lista.
        erros.Add(mensagem);

        // Monta a resposta padrão de falha.
        RespostaApi<object> resposta = RespostaApi<object>.Falha(mensagem, erros);

        // Define o código HTTP da resposta.
        contexto.Response.StatusCode = codigoHttp;

        // Escreve a resposta em JSON.
        await contexto.Response.WriteAsJsonAsync(resposta);
    }
}
