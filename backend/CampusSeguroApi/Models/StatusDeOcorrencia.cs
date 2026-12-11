// Define as situações de uma ocorrência em um só lugar.
public static class StatusDeOcorrencia
{
    // Ocorrência recebida, ainda sem ninguém atendendo.
    public const string Aberta = "ABERTA";

    // Alguém da equipe assumiu o atendimento.
    public const string EmAtendimento = "EM_ATENDIMENTO";

    // Atendimento concluído, com o encaminhamento registrado.
    public const string Resolvida = "RESOLVIDA";

    // Lista com todas as situações aceitas.
    public static readonly string[] Todos = { Aberta, EmAtendimento, Resolvida };
}
