// Importa DateTime e DateTimeKind.
using System;

// Classe com os métodos que convertem as entidades em DTOs; usada por mais de um service.
public static class ConversorDeDtos
{
    // Tempo sem sinal de vida para o ponto ser considerado fora do ar (o ESP32 manda sinal a cada 10 segundos).
    public const int SegundosParaFicarOffline = 30;

    // Converte um ponto de apoio para DTO; a chave só vai junto quando "mostrarChave" for verdadeiro.
    public static PontoResponseDto ConverterPonto(PontoDeApoio ponto, bool mostrarChave)
    {
        // Cria e devolve o DTO com os dados do ponto.
        return new PontoResponseDto
        {
            Id = ponto.Id,
            Codigo = ponto.Codigo,
            Nome = ponto.Nome,
            Localizacao = ponto.Localizacao,
            CategoriaPadrao = ponto.CategoriaPadrao,
            Ativo = ponto.Ativo,
            Online = EstaOnline(ponto),
            UltimoSinal = ComoUtc(ponto.UltimoSinal),
            TotalDeOcorrencias = ponto.Ocorrencias.Count,
            ChaveDoDispositivo = mostrarChave ? ponto.ChaveDoDispositivo : null,
            DataDeCadastro = ComoUtc(ponto.DataDeCadastro)
        };
    }

    // Converte uma ocorrência para DTO (o ponto e o responsável precisam vir carregados).
    public static OcorrenciaResponseDto ConverterOcorrencia(Ocorrencia ocorrencia)
    {
        // Cria e devolve o DTO com os dados da ocorrência.
        return new OcorrenciaResponseDto
        {
            Id = ocorrencia.Id,
            PontoDeApoioId = ocorrencia.PontoDeApoioId,
            PontoCodigo = ocorrencia.PontoDeApoio?.Codigo ?? string.Empty,
            PontoNome = ocorrencia.PontoDeApoio?.Nome ?? string.Empty,
            Tipo = ocorrencia.Tipo,
            Categoria = ocorrencia.Categoria,
            Status = ocorrencia.Status,
            Origem = ocorrencia.Origem,
            Prioritaria = ocorrencia.Tipo == TiposDeOcorrencia.EmergenciaSimulada,
            Observacao = ocorrencia.Observacao,
            DataDeAbertura = ComoUtc(ocorrencia.DataDeAbertura),
            DataDeConclusao = ComoUtc(ocorrencia.DataDeConclusao),
            ResponsavelId = ocorrencia.ResponsavelId,
            ResponsavelNome = ocorrencia.Responsavel?.Nome ?? string.Empty
        };
    }

    // Diz se o ponto está ativo e mandou sinal de vida dentro do tempo limite.
    public static bool EstaOnline(PontoDeApoio ponto)
    {
        // Verifica se o ponto está desativado ou nunca mandou sinal.
        if (!ponto.Ativo || ponto.UltimoSinal == null)
        {
            // Nesses casos o ponto está fora do ar.
            return false;
        }

        // Calcula há quantos segundos chegou o último sinal.
        double segundosSemSinal = (DateTime.UtcNow - ponto.UltimoSinal.Value).TotalSeconds;

        // Está online se o último sinal chegou dentro do tempo limite.
        return segundosSemSinal <= SegundosParaFicarOffline;
    }

    // Marca a data como UTC, para o JSON sair com "Z" no final e o navegador converter para o horário local.
    private static DateTime ComoUtc(DateTime data)
    {
        // O SQL Server não guarda o fuso; as datas são sempre gravadas em UTC.
        return DateTime.SpecifyKind(data, DateTimeKind.Utc);
    }

    // Mesma coisa para datas que podem estar vazias.
    private static DateTime? ComoUtc(DateTime? data)
    {
        // Verifica se a data está vazia.
        if (data == null)
        {
            // Devolve vazio.
            return null;
        }

        // Marca a data como UTC.
        return ComoUtc(data.Value);
    }
}
