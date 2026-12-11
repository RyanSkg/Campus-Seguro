// Define os perfis de acesso do sistema em um só lugar, para não escrever o texto solto pelo código.
public static class Perfis
{
    // Perfil da coordenação: cadastra os pontos de apoio e pode excluir ocorrências resolvidas.
    public const string Administrador = "Administrador";

    // Perfil da equipe de atendimento: acompanha o painel e atende as ocorrências.
    public const string Operador = "Operador";
}
