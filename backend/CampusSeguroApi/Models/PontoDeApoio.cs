// Importa DateTime.
using System;

// Importa List, usada para guardar as ocorrências do ponto.
using System.Collections.Generic;

// Define a entidade PontoDeApoio (o ESP32 instalado no campus), que vira a tabela "PontosDeApoio" no banco.
public class PontoDeApoio
{
    // Guarda o identificador interno do ponto; o banco gera o número sozinho.
    public int Id { get; set; }

    // Guarda o código que identifica o ponto no painel e no firmware (ex.: "PONTO-01"); não pode repetir.
    public string Codigo { get; set; } = string.Empty;

    // Guarda o nome do ponto (ex.: "Biblioteca central").
    public string Nome { get; set; } = string.Empty;

    // Guarda onde o ponto está instalado (ex.: "Térreo, ao lado da recepção").
    public string Localizacao { get; set; } = string.Empty;

    // Guarda a categoria usada quando o ponto envia orientação ou denúncia sem informar a categoria.
    public string CategoriaPadrao { get; set; } = CategoriasDeOcorrencia.Racismo;

    // Guarda se o ponto está ativo; ponto desativado não pode enviar ocorrências.
    public bool Ativo { get; set; } = true;

    // Guarda a chave secreta que o ESP32 manda no cabeçalho X-Chave-Dispositivo; não pode repetir.
    public string ChaveDoDispositivo { get; set; } = string.Empty;

    // Guarda a data e hora (UTC) do último sinal de vida recebido do ponto (null se nunca enviou).
    public DateTime? UltimoSinal { get; set; }

    // Guarda a data e hora (UTC) em que o ponto foi cadastrado.
    public DateTime DataDeCadastro { get; set; }

    // Guarda as ocorrências enviadas por este ponto (lado "muitos" do relacionamento 1:N).
    public List<Ocorrencia> Ocorrencias { get; set; } = new List<Ocorrencia>();
}
