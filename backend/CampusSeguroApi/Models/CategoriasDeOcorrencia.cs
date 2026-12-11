// Define as categorias das ocorrências em um só lugar; são os mesmos textos que o ESP32 envia.
public static class CategoriasDeOcorrencia
{
    // Situação de racismo.
    public const string Racismo = "RACISMO";

    // Situação de machismo.
    public const string Machismo = "MACHISMO";

    // Situação de assédio.
    public const string Assedio = "ASSEDIO";

    // Outras situações de discriminação.
    public const string Discriminacao = "DISCRIMINACAO";

    // Lista com todas as categorias aceitas.
    public static readonly string[] Todas = { Racismo, Machismo, Assedio, Discriminacao };
}
