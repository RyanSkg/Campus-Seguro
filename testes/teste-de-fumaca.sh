#!/usr/bin/env bash
# Teste de fumaça da API do Campus Seguro.
# Confere, de ponta a ponta, se a aplicação publicada responde como esperado:
# saúde da API e do banco, páginas do front-end, Swagger, login JWT, perfis, pontos de apoio,
# envio de ocorrências pelo ESP32 (chave do dispositivo) e o fluxo de atendimento.
#
# Uso:
#   ./testes/teste-de-fumaca.sh                                          (API local em http://localhost:5080)
#   ./testes/teste-de-fumaca.sh https://SEU-SITE.runasp.net        (API publicada)
#   ./testes/teste-de-fumaca.sh https://SEU-SITE.runasp.net leitura (só testes que não alteram dados)
#
# Precisa de curl e jq. Termina com código 0 se tudo passou e 1 se algum teste falhou.

set -u

BASE="${1:-http://localhost:5080}"
BASE="${BASE%/}"
MODO="${2:-completo}"

TOTAL=0
FALHAS=0
CORPO="$(mktemp)"

# Faz uma requisição e guarda o código HTTP em CODIGO e o corpo no arquivo $CORPO.
# Parâmetros: método, caminho, [corpo JSON], [token], [chave do dispositivo]
requisicao() {
    local metodo="$1" caminho="$2" dados="${3:-}" token="${4:-}" chave="${5:-}"
    local argumentos=(-s -o "$CORPO" -w '%{http_code}' -X "$metodo" "$BASE$caminho" --max-time 60)
    if [ -n "$token" ]; then argumentos+=(-H "Authorization: Bearer $token"); fi
    if [ -n "$chave" ]; then argumentos+=(-H "X-Chave-Dispositivo: $chave"); fi
    if [ -n "$dados" ]; then argumentos+=(-H "Content-Type: application/json" -d "$dados"); fi
    CODIGO="$(curl "${argumentos[@]}")"
}

# Compara o código HTTP recebido com o esperado e mostra o resultado.
conferir() {
    local descricao="$1" esperado="$2"
    TOTAL=$((TOTAL + 1))
    if [ "$CODIGO" = "$esperado" ]; then
        printf '  ok     %-66s %s\n' "$descricao" "$CODIGO"
    else
        FALHAS=$((FALHAS + 1))
        printf '  FALHOU %-66s esperado %s, recebido %s\n' "$descricao" "$esperado" "$CODIGO"
        head -c 300 "$CORPO"; echo
    fi
}

# Confere uma condição qualquer (1º parâmetro: descrição, 2º: valor recebido, 3º: valor esperado).
conferirValor() {
    local descricao="$1" recebido="$2" esperado="$3"
    TOTAL=$((TOTAL + 1))
    if [ "$recebido" = "$esperado" ]; then
        printf '  ok     %-66s %s\n' "$descricao" "$recebido"
    else
        FALHAS=$((FALHAS + 1))
        printf '  FALHOU %-66s esperado %s, recebido %s\n' "$descricao" "$esperado" "$recebido"
    fi
}

# Faz o login (OAuth2 password, formulário) e devolve o token.
login() {
    curl -s --max-time 60 -X POST "$BASE/api/auth/token" \
        --data-urlencode "username=$1" --data-urlencode "password=$2" | jq -r '.access_token // empty'
}

echo "Teste de fumaça em $BASE (modo: $MODO)"
echo

echo "Disponibilidade"
requisicao GET /health
conferir "GET /health (API e banco no ar)" 200
if [ "$CODIGO" = "200" ]; then
    echo "         estado: $(jq -r '.status' "$CORPO"), ambiente: $(jq -r '.ambiente' "$CORPO")"
fi
requisicao GET /
conferir "GET / (página inicial)" 200
requisicao GET /login
conferir "GET /login (tela de login)" 200
requisicao GET /painel
conferir "GET /painel (painel da equipe)" 200
requisicao GET /ocorrencias
conferir "GET /ocorrencias (tela de ocorrências)" 200
requisicao GET /pontos
conferir "GET /pontos (tela de pontos de apoio)" 200
requisicao GET /painel.html
conferir "GET /painel.html (redireciona para o endereço limpo)" 301
requisicao GET /swagger/v1/swagger.json
conferir "GET /swagger/v1/swagger.json (documentação)" 200

echo
echo "Autenticação e autorização"
requisicao GET /api/ocorrencias
conferir "GET /api/ocorrencias sem token" 401
CODIGO="$(curl -s -o "$CORPO" -w '%{http_code}' --max-time 60 -X POST "$BASE/api/auth/token" --data-urlencode "username=admin@campusseguro.com" --data-urlencode "password=senha-errada")"
conferir "POST /api/auth/token com senha errada" 401
TOKEN_ADMIN="$(login admin@campusseguro.com Admin123)"
TOKEN_OPERADOR="$(login operador@campusseguro.com Operador123)"
TOTAL=$((TOTAL + 1))
if [ -n "$TOKEN_ADMIN" ] && [ -n "$TOKEN_OPERADOR" ]; then
    printf '  ok     %-66s\n' "Login do Administrador e do Operador (tokens JWT gerados)"
else
    FALHAS=$((FALHAS + 1))
    printf '  FALHOU %-66s\n' "Login do Administrador e do Operador (tokens JWT gerados)"
fi

echo
echo "Consultas"
requisicao GET /api/painel "" "$TOKEN_OPERADOR"
conferir "GET /api/painel (Operador)" 200
requisicao GET /api/pontos "" "$TOKEN_OPERADOR"
conferir "GET /api/pontos (Operador)" 200
conferirValor "Chave do dispositivo escondida para o Operador" "$(jq -r '.dados[0].chaveDoDispositivo' "$CORPO")" "null"
requisicao GET /api/pontos "" "$TOKEN_ADMIN"
conferir "GET /api/pontos (Administrador)" 200
CHAVE="$(jq -r '[.dados[] | select(.ativo)][0].chaveDoDispositivo // empty' "$CORPO")"
PONTO_ID="$(jq -r '[.dados[] | select(.ativo)][0].id // empty' "$CORPO")"
conferirValor "Chave do dispositivo visível para o Administrador" "$([ -n "$CHAVE" ] && echo sim || echo nao)" "sim"
requisicao GET /api/ocorrencias "" "$TOKEN_OPERADOR"
conferir "GET /api/ocorrencias (Operador)" 200
requisicao GET "/api/ocorrencias?status=ABERTA&tipo=EMERGENCIA_SIMULADA" "" "$TOKEN_OPERADOR"
conferir "GET /api/ocorrencias com filtros" 200
requisicao GET /api/ocorrencias/999999 "" "$TOKEN_OPERADOR"
conferir "GET /api/ocorrencias/999999 (não existe)" 404

if [ "$MODO" != "leitura" ]; then
    echo
    echo "Pontos de apoio (CRUD)"
    CODIGO_PONTO="TESTE-$RANDOM"
    requisicao POST /api/pontos "{\"codigo\":\"$CODIGO_PONTO\",\"nome\":\"Ponto de teste\",\"localizacao\":\"Laboratório\",\"categoriaPadrao\":\"RACISMO\",\"ativo\":true}" "$TOKEN_OPERADOR"
    conferir "POST /api/pontos como Operador (sem permissão)" 403
    requisicao POST /api/pontos '{"codigo":"ponto minúsculo","nome":"X","localizacao":"","categoriaPadrao":"OUTRA"}' "$TOKEN_ADMIN"
    conferir "POST /api/pontos com dados inválidos" 400
    requisicao POST /api/pontos "{\"codigo\":\"$CODIGO_PONTO\",\"nome\":\"Ponto de teste\",\"localizacao\":\"Laboratório\",\"categoriaPadrao\":\"RACISMO\",\"ativo\":true}" "$TOKEN_ADMIN"
    conferir "POST /api/pontos válido" 201
    NOVO_PONTO_ID="$(jq -r '.dados.id // empty' "$CORPO")"
    NOVA_CHAVE="$(jq -r '.dados.chaveDoDispositivo // empty' "$CORPO")"
    requisicao POST /api/pontos "{\"codigo\":\"$CODIGO_PONTO\",\"nome\":\"Repetido\",\"localizacao\":\"Laboratório\",\"categoriaPadrao\":\"RACISMO\",\"ativo\":true}" "$TOKEN_ADMIN"
    conferir "POST /api/pontos com código repetido" 409
    requisicao PUT "/api/pontos/$NOVO_PONTO_ID" "{\"codigo\":\"$CODIGO_PONTO\",\"nome\":\"Ponto de teste alterado\",\"localizacao\":\"Laboratório 2\",\"categoriaPadrao\":\"ASSEDIO\",\"ativo\":false}" "$TOKEN_ADMIN"
    conferir "PUT /api/pontos/$NOVO_PONTO_ID (desativa o ponto)" 200
    requisicao POST /api/dispositivos/eventos '{"tipo":"ORIENTACAO"}' "" "$NOVA_CHAVE"
    conferir "Evento de um ponto desativado" 409
    requisicao DELETE "/api/pontos/$NOVO_PONTO_ID" "" "$TOKEN_ADMIN"
    conferir "DELETE /api/pontos/$NOVO_PONTO_ID (sem ocorrências)" 204
    requisicao DELETE "/api/pontos/$NOVO_PONTO_ID" "" "$TOKEN_ADMIN"
    conferir "DELETE /api/pontos/$NOVO_PONTO_ID de novo (já excluído)" 404

    echo
    echo "ESP32 (chave do dispositivo)"
    requisicao POST /api/dispositivos/sinal ""
    conferir "Sinal sem chave" 401
    requisicao POST /api/dispositivos/sinal "" "" "chave-que-nao-existe"
    conferir "Sinal com chave inválida" 401
    requisicao POST /api/dispositivos/sinal "" "" "$CHAVE"
    conferir "Sinal de vida do ponto" 200
    conferirValor "Ponto aparece online depois do sinal" "$(jq -r '.dados.online' "$CORPO")" "true"
    requisicao POST /api/dispositivos/eventos '{"tipo":"QUALQUER"}' "" "$CHAVE"
    conferir "Evento com tipo inválido" 400
    requisicao POST /api/dispositivos/eventos '{"tipo":"DENUNCIA_SIMULADA"}' "" "$CHAVE"
    conferir "Denúncia sem categoria (usa a categoria padrão do ponto)" 201
    DENUNCIA_ID="$(jq -r '.dados.id // empty' "$CORPO")"
    conferirValor "Categoria preenchida com a padrão do ponto" "$([ "$(jq -r '.dados.categoria' "$CORPO")" != "null" ] && echo sim || echo nao)" "sim"
    requisicao POST /api/dispositivos/eventos '{"tipo":"EMERGENCIA_SIMULADA","categoria":"RACISMO"}' "" "$CHAVE"
    conferir "Emergência enviada pelo ESP32" 201
    conferirValor "Emergência fica sem categoria e prioritária" "$(jq -r '"\(.dados.categoria)-\(.dados.prioritaria)"' "$CORPO")" "null-true"

    echo
    echo "Atendimento das ocorrências"
    requisicao POST /api/ocorrencias "{\"pontoDeApoioId\":$PONTO_ID,\"tipo\":\"EMERGENCIA_SIMULADA\",\"categoria\":\"ASSEDIO\"}" "$TOKEN_OPERADOR"
    conferir "Emergência com categoria pelo painel (regra de negócio)" 400
    requisicao POST /api/ocorrencias "{\"pontoDeApoioId\":$PONTO_ID,\"tipo\":\"ORIENTACAO\"}" "$TOKEN_OPERADOR"
    conferir "Orientação sem categoria pelo painel (regra de negócio)" 400
    requisicao POST /api/ocorrencias '{"pontoDeApoioId":999999,"tipo":"ORIENTACAO","categoria":"RACISMO"}' "$TOKEN_OPERADOR"
    conferir "Ocorrência em ponto que não existe" 404
    requisicao POST /api/ocorrencias "{\"pontoDeApoioId\":$PONTO_ID,\"tipo\":\"ORIENTACAO\",\"categoria\":\"MACHISMO\",\"observacao\":\"Atendimento presencial (teste)\"}" "$TOKEN_OPERADOR"
    conferir "POST /api/ocorrencias válida (Operador)" 201
    requisicao DELETE "/api/ocorrencias/$DENUNCIA_ID" "" "$TOKEN_ADMIN"
    conferir "DELETE de ocorrência ainda aberta" 409
    requisicao PUT "/api/ocorrencias/$DENUNCIA_ID" '{"status":"EM_ATENDIMENTO"}' "$TOKEN_OPERADOR"
    conferir "PUT status EM_ATENDIMENTO" 200
    conferirValor "Responsável registrado" "$(jq -r '.dados.responsavelNome' "$CORPO")" "Equipe de Atendimento"
    requisicao PUT "/api/ocorrencias/$DENUNCIA_ID" '{"status":"ABERTA"}' "$TOKEN_OPERADOR"
    conferir "PUT voltando para ABERTA (não permitido)" 409
    requisicao PUT "/api/ocorrencias/$DENUNCIA_ID" '{"status":"RESOLVIDA"}' "$TOKEN_OPERADOR"
    conferir "PUT RESOLVIDA sem observação" 400
    requisicao PUT "/api/ocorrencias/$DENUNCIA_ID" '{"status":"RESOLVIDA","observacao":"Encaminhada ao canal institucional (teste)."}' "$TOKEN_OPERADOR"
    conferir "PUT RESOLVIDA com observação" 200
    requisicao GET "/api/ocorrencias/$DENUNCIA_ID" "" "$TOKEN_OPERADOR"
    conferirValor "Status gravado no banco" "$(jq -r '.dados.status' "$CORPO")" "RESOLVIDA"
    requisicao PUT "/api/ocorrencias/$DENUNCIA_ID" '{"status":"RESOLVIDA","observacao":"De novo"}' "$TOKEN_OPERADOR"
    conferir "PUT em ocorrência já resolvida" 409
    requisicao DELETE "/api/ocorrencias/$DENUNCIA_ID" "" "$TOKEN_OPERADOR"
    conferir "DELETE como Operador (sem permissão)" 403
    requisicao DELETE "/api/ocorrencias/$DENUNCIA_ID" "" "$TOKEN_ADMIN"
    conferir "DELETE de ocorrência resolvida (Administrador)" 204
    requisicao DELETE "/api/ocorrencias/$DENUNCIA_ID" "" "$TOKEN_ADMIN"
    conferir "DELETE de novo (já excluída)" 404
    requisicao DELETE "/api/pontos/$PONTO_ID" "" "$TOKEN_ADMIN"
    conferir "DELETE de ponto com ocorrências" 409
fi

rm -f "$CORPO"
echo
echo "Resultado: $((TOTAL - FALHAS)) de $TOTAL testes passaram."
[ "$FALHAS" -eq 0 ]
