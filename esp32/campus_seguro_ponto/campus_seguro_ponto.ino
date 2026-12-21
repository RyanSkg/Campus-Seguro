// Campus Seguro - ponto de apoio ESP32 (protótipo acadêmico, dados fictícios)
// 3 botões (orientação, denúncia simulada, emergência simulada) + 3 LEDs.
// Botão de denúncia: o número de cliques escolhe a categoria (1 = racismo, 2 = machismo, 3 = assédio, 4 = discriminação).
// Envia as ocorrências para a API do Campus Seguro (publicada ou local) e um sinal de vida a cada 10 segundos.
// O ponto se identifica pela chave gerada no cadastro (tela "Pontos de apoio"), enviada no cabeçalho X-Chave-Dispositivo.
// A rede roda em uma tarefa separada, para não travar a leitura dos botões.
#include <WiFi.h>
#include <WiFiClientSecure.h>
#include <HTTPClient.h>

// ====== CONFIGURE AQUI ======
const char* WIFI_SSID = "NOME_DA_REDE";   // rede 2,4 GHz
const char* WIFI_PASS = "SENHA_DA_REDE";
const bool  NO_WOKWI  = false;            // true = simulador Wokwi | false = ESP32 físico

// Endereço da API, sem barra no final:
//  - publicada: "https://campusseguro.runasp.net"
//  - local:     "http://IP_DO_COMPUTADOR:5080" (rode a API com: dotnet run --urls http://0.0.0.0:5080)
const char* SERVIDOR = "https://campusseguro.runasp.net";

// Código e chave do ponto (copie da tela "Pontos de apoio", logado como Administrador)
const char* PONTO_ID          = "PONTO-01";
const char* CHAVE_DISPOSITIVO = "chave-ponto-01-troque-esta-chave";

// Categoria enviada na orientação ("" = usar a categoria padrão do ponto, definida no painel)
const char* CATEGORIA_ORIENTACAO = "";    // "", RACISMO, MACHISMO, ASSEDIO ou DISCRIMINACAO

// Categoria da denúncia pelo número de cliques no botão amarelo (1, 2, 3 ou 4 cliques)
const char* CATEGORIAS_DENUNCIA[4] = {"RACISMO", "MACHISMO", "ASSEDIO", "DISCRIMINACAO"};
const unsigned long JANELA_CLIQUES = 1500;   // espera 1,5 s sem clique para fechar a contagem
// ============================

// Botões: um lado no GPIO, o outro no GND (usam o resistor interno INPUT_PULLUP)
const int BTN_ORIENTACAO = 17;   // TX2
const int BTN_DENUNCIA   = 19;   // D19
const int BTN_EMERGENCIA = 18;   // D18  (não use o GPIO 1/TX0: é o pino do Monitor Serial)

// LEDs (cada um com resistor de 220 ohms)
const int LED_VERDE    = 5;      // D5   orientação
const int LED_AMARELO  = 21;     // D21  denúncia simulada
const int LED_VERMELHO = 22;     // D22  emergência simulada

const unsigned long TEMPO_LED = 5000;          // o LED do botão apertado apaga sozinho depois de 5 s
const unsigned long INTERVALO_SINAL = 10000;   // sinal de vida a cada 10 s (a API marca offline depois de 30 s)

const char* TIPOS[4] = {"NENHUM", "ORIENTACAO", "DENUNCIA_SIMULADA", "EMERGENCIA_SIMULADA"};

// Ocorrência que vai para a fila de envio: botão + categoria (vazia = padrão do ponto ou emergência)
struct Evento {
  int botao;
  const char* categoria;
};

int botaoAtual = 0;
int ledAceso = 0;                         // botão cujo LED está aceso (0 = nenhum)
unsigned long ledAcesoEm = 0;
int cliquesDenuncia = 0;                  // cliques no botão de denúncia ainda não enviados
unsigned long ultimoCliqueDenuncia = 0;
QueueHandle_t filaEventos;
volatile bool falhaEnvio = false;

int lerBotao() {
  if (digitalRead(BTN_ORIENTACAO) == LOW) return 1;
  if (digitalRead(BTN_DENUNCIA)   == LOW) return 2;
  if (digitalRead(BTN_EMERGENCIA) == LOW) return 3;
  return 0;
}

void acenderLed(int botao) {
  ledAceso = botao;
  ledAcesoEm = millis();
  digitalWrite(LED_VERDE,    botao == 1 ? HIGH : LOW);
  digitalWrite(LED_AMARELO,  botao == 2 ? HIGH : LOW);
  digitalWrite(LED_VERMELHO, botao == 3 ? HIGH : LOW);
}

void piscarTodos(int vezes) {
  for (int i = 0; i < vezes; i++) {
    digitalWrite(LED_VERDE, HIGH); digitalWrite(LED_AMARELO, HIGH); digitalWrite(LED_VERMELHO, HIGH);
    delay(200);
    digitalWrite(LED_VERDE, LOW); digitalWrite(LED_AMARELO, LOW); digitalWrite(LED_VERMELHO, LOW);
    delay(200);
  }
}

void conectarWifi() {
  Serial.print("Conectando ao Wi-Fi");
  WiFi.mode(WIFI_STA);
  WiFi.setAutoReconnect(true);
  if (NO_WOKWI) WiFi.begin(WIFI_SSID, WIFI_PASS, 6);
  else          WiFi.begin(WIFI_SSID, WIFI_PASS);
  unsigned long ini = millis();
  while (WiFi.status() != WL_CONNECTED && millis() - ini < 15000) { delay(300); Serial.print("."); }
  if (WiFi.status() == WL_CONNECTED) {
    Serial.println(" conectado!");
    Serial.printf("Rede: %s | IP do ESP32: %s | sinal: %d dBm\n", WIFI_SSID, WiFi.localIP().toString().c_str(), WiFi.RSSI());
  } else {
    Serial.printf(" falhou (status %d). Confira nome, senha e se a rede e 2,4 GHz.\n", (int)WiFi.status());
  }
}

// Faz um POST na API com a chave do ponto. Devolve o código HTTP (negativo = erro de conexão).
int enviar(const char* rota, const String& corpo) {
  if (WiFi.status() != WL_CONNECTED) return -1;

  String url = String(SERVIDOR) + rota;
  bool https = url.startsWith("https://");

  // HTTPS (site publicado): conexão criptografada sem conferir o certificado, suficiente para o protótipo.
  WiFiClientSecure clienteSeguro;
  clienteSeguro.setInsecure();
  WiFiClient clienteSimples;

  HTTPClient http;
  http.setConnectTimeout(8000);
  http.setTimeout(15000);   // o plano gratuito da hospedagem pode levar alguns segundos para acordar
  bool iniciou = https ? http.begin(clienteSeguro, url) : http.begin(clienteSimples, url);
  if (!iniciou) { Serial.println("URL invalida"); return -1; }

  http.addHeader("Content-Type", "application/json");
  http.addHeader("X-Chave-Dispositivo", CHAVE_DISPOSITIVO);
  int code = http.POST(corpo);

  if (code < 0) {
    Serial.printf("POST %s -> %d (%s)\n", rota, code, http.errorToString(code).c_str());
  } else {
    Serial.printf("POST %s -> %d\n", rota, code);
    if (code >= 400) Serial.println(http.getString());   // mostra a mensagem de erro da API
  }
  http.end();
  return code;
}

bool enviarEvento(const Evento& evento) {
  String corpo = String("{\"ponto\":\"") + PONTO_ID + "\",\"tipo\":\"" + TIPOS[evento.botao] + "\"";
  if (evento.botao != 3 && strlen(evento.categoria) > 0) corpo += String(",\"categoria\":\"") + evento.categoria + "\"";   // emergência não tem categoria
  corpo += "}";
  for (int tentativa = 1; tentativa <= 3; tentativa++) {
    int code = enviar("/api/dispositivos/eventos", corpo);
    if (code >= 200 && code < 300) return true;
    if (code >= 400 && code < 500) return false;   // chave errada, ponto desativado...: repetir não resolve
    Serial.printf("Tentativa %d falhou\n", tentativa);
    delay(1000 * tentativa);
  }
  return false;
}

// Tarefa de rede: mantém o Wi-Fi, envia as ocorrências da fila e o sinal de vida
void tarefaRede(void* param) {
  unsigned long ultimoSinal = 0;
  bool primeiroSinal = true;
  for (;;) {
    if (WiFi.status() != WL_CONNECTED) { conectarWifi(); continue; }

    Evento evento;
    if (xQueueReceive(filaEventos, &evento, pdMS_TO_TICKS(100)) == pdTRUE) {
      if (!enviarEvento(evento)) {
        Serial.println("FALHA ao enviar a ocorrencia");
        falhaEnvio = true;
      }
    }

    if (primeiroSinal || millis() - ultimoSinal > INTERVALO_SINAL) {
      ultimoSinal = millis();
      int code = enviar("/api/dispositivos/sinal", "{}");
      if (primeiroSinal) {
        if (code == 200)      Serial.println("TESTE: API OK, ponto reconhecido");
        else if (code == 401) Serial.println("TESTE: chave do dispositivo invalida (confira CHAVE_DISPOSITIVO)");
        else                  Serial.println("TESTE: API nao respondeu (confira SERVIDOR e a internet)");
      }
      primeiroSinal = false;
    }
  }
}

void setup() {
  Serial.begin(115200);
  pinMode(BTN_ORIENTACAO, INPUT_PULLUP);
  pinMode(BTN_DENUNCIA, INPUT_PULLUP);
  pinMode(BTN_EMERGENCIA, INPUT_PULLUP);
  pinMode(LED_VERDE, OUTPUT); pinMode(LED_AMARELO, OUTPUT); pinMode(LED_VERMELHO, OUTPUT);
  piscarTodos(1);                         // teste de LEDs na partida
  Serial.printf("%s iniciado. API: %s\n", PONTO_ID, SERVIDOR);
  filaEventos = xQueueCreate(8, sizeof(Evento));
  conectarWifi();
  xTaskCreate(tarefaRede, "rede", 12288, NULL, 1, NULL);   // pilha maior por causa do HTTPS
}

// Coloca uma ocorrência na fila de envio
void enfileirar(int botao, const char* categoria) {
  Evento evento = {botao, categoria};
  Serial.printf("Ocorrencia: %s | %s | %s\n", PONTO_ID, TIPOS[botao], strlen(categoria) > 0 ? categoria : "categoria padrao");
  xQueueSend(filaEventos, &evento, 0);
}

// Pisca o LED amarelo uma vez por clique, confirmando a categoria escolhida
void confirmarCliques(int cliques) {
  for (int i = 0; i < cliques; i++) {
    digitalWrite(LED_AMARELO, LOW);  delay(150);
    digitalWrite(LED_AMARELO, HIGH); delay(150);
  }
}

void loop() {
  if (falhaEnvio) {                       // sinaliza falha de envio no próprio ponto
    falhaEnvio = false;
    piscarTodos(3);
    acenderLed(0);
  }

  // Apaga o LED depois de alguns segundos (a contagem de cliques da denúncia mantém o amarelo aceso)
  if (ledAceso != 0 && cliquesDenuncia == 0 && millis() - ledAcesoEm > TEMPO_LED) {
    acenderLed(0);
  }

  // Fecha a contagem da denúncia quando passa a janela sem novo clique
  if (cliquesDenuncia > 0 && millis() - ultimoCliqueDenuncia > JANELA_CLIQUES) {
    int cliques = min(cliquesDenuncia, 4);
    cliquesDenuncia = 0;
    confirmarCliques(cliques);
    acenderLed(2);                        // mantém o amarelo aceso por mais TEMPO_LED depois do envio
    enfileirar(2, CATEGORIAS_DENUNCIA[cliques - 1]);
  }

  int lido = lerBotao();
  if (lido != botaoAtual) {
    delay(30);                            // antirruído (debounce)
    if (lerBotao() == lido) {
      botaoAtual = lido;
      if (botaoAtual != 0) {
        acenderLed(botaoAtual);           // o LED acende e apaga sozinho depois de TEMPO_LED
        if (botaoAtual == 2) {
          // Denúncia: só conta o clique; o envio acontece quando a contagem fecha
          cliquesDenuncia++;
          ultimoCliqueDenuncia = millis();
        } else {
          enfileirar(botaoAtual, botaoAtual == 1 ? CATEGORIA_ORIENTACAO : "");
        }
      }
    }
  }
  delay(10);
}
