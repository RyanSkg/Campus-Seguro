// Define os tipos de ocorrência em um só lugar; são os mesmos textos que o ESP32 envia.
public static class TiposDeOcorrencia
{
    // Pessoa precisa encontrar os canais e serviços de apoio (botão verde).
    public const string Orientacao = "ORIENTACAO";

    // Registro de uma situação de racismo, machismo, assédio ou discriminação, com dados fictícios (botão amarelo).
    public const string DenunciaSimulada = "DENUNCIA_SIMULADA";

    // Pedido de ajuda prioritário; não leva categoria (botão vermelho).
    public const string EmergenciaSimulada = "EMERGENCIA_SIMULADA";

    // Lista com todos os tipos aceitos.
    public static readonly string[] Todos = { Orientacao, DenunciaSimulada, EmergenciaSimulada };
}
