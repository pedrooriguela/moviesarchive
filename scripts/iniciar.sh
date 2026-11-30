#!/usr/bin/env bash
# Sobe a API (.NET) e o front-end (Vite) juntos, já conectados.
# Uso, a partir da raiz do repositório:  bash scripts/iniciar.sh
# Ctrl+C encerra os dois.
#
# Na primeira vez, grava sozinho a configuração da API (scripts/segredos.json).
# O banco precisa estar atualizado (README, passo 2.2).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
API_DIR="$ROOT/MoviesArchive.Api"
CLIENT_DIR="$ROOT/MoviesArchive.Client"
API_URL="http://localhost:5197"
FRONT_URL="http://localhost:5173"
API_LOG="$(mktemp -t moviesarchive-api.XXXXXX)"

fail() {
  echo
  echo "ERRO: $1"
  exit 1
}

info() {
  echo "==> $1"
}

# ---------- 1. Ferramentas
command -v dotnet >/dev/null 2>&1 || fail "o .NET não está instalado. Instale o .NET SDK 10 (README, Pré-requisitos)."
dotnet --list-sdks 2>/dev/null | grep -q '^10\.' || fail "o .NET SDK 10 não foi encontrado (dotnet --list-sdks). Instale a versão 10."
command -v node >/dev/null 2>&1 || fail "o Node.js não está instalado. Instale o Node 22 LTS (README, Pré-requisitos)."
command -v npm >/dev/null 2>&1 || fail "o npm não foi encontrado. Ele vem junto com o Node.js."
command -v curl >/dev/null 2>&1 || fail "o curl não está instalado (usado para saber quando a API terminou de subir)."
node -e 'const [a, b] = process.versions.node.split(".").map(Number); process.exit(a > 22 || (a === 22 && b >= 12) || (a === 20 && b >= 19) ? 0 : 1)' \
  || fail "o Vite 8 exige Node.js 20.19+ ou 22.12+, e este é o $(node -v). Atualize com: nvm install --lts"

# ---------- 2. Portas livres (a API só aceita o front em 5173, por causa do CORS)
port_busy() {
  curl -s -o /dev/null --max-time 2 "$1"
}
port_busy "$API_URL" && fail "a porta 5197 já está em uso. Feche a outra API (ou o outro terminal com dotnet run)."
port_busy "$FRONT_URL" && fail "a porta 5173 já está em uso. Feche o outro 'npm run dev'."

# ---------- 3. Segredos da API
# Primeira vez nesta máquina: grava a configuração de scripts/segredos.json
if ! dotnet user-secrets list --project "$API_DIR" 2>/dev/null | grep -q '^PostgresSettings:ConnectionString'; then
  info "Configuração da API ainda não existe nesta máquina: gravando a partir de scripts/segredos.json"
  bash "$ROOT/scripts/configurar-segredos.sh" >/dev/null
fi

# ---------- 4. Front-end: .env e dependências
cd "$CLIENT_DIR"
if [ ! -f .env ]; then
  info "Criando MoviesArchive.Client/.env a partir do .env.example"
  cp .env.example .env
fi
# Sem VITE_USE_MOCKS=false o front mostra dados fictícios em vez dos da API
if ! grep -q '^VITE_USE_MOCKS=false' .env; then
  echo "AVISO: o .env não tem VITE_USE_MOCKS=false; o front vai usar dados fictícios em vez da API."
fi
if [ ! -d node_modules ] || [ package-lock.json -nt node_modules/.package-lock.json ]; then
  info "Instalando as dependências do front-end (npm install)"
  npm install
fi

# ---------- 5. API
API_PID=""
FRONT_PID=""
# Encerra o processo e tudo o que ele abriu (dotnet run abre a API; npm run dev abre o Vite)
kill_tree() {
  local child
  for child in $(pgrep -P "$1" 2>/dev/null); do
    kill_tree "$child"
  done
  kill "$1" 2>/dev/null || true
}
cleanup() {
  trap - INT TERM EXIT
  echo
  info "Encerrando"
  for pid in "$FRONT_PID" "$API_PID"; do
    if [ -n "$pid" ]; then
      kill_tree "$pid"
    fi
  done
}
trap cleanup INT TERM EXIT

info "Subindo a API em $API_URL (log em $API_LOG)"
dotnet run --project "$API_DIR" --launch-profile http >"$API_LOG" 2>&1 &
API_PID=$!

# A primeira compilação pode levar um ou dois minutos
for _ in $(seq 1 180); do
  if ! kill -0 "$API_PID" 2>/dev/null; then
    echo
    tail -n 30 "$API_LOG"
    fail "a API parou ao subir. As últimas linhas do log estão acima."
  fi
  code="$(curl -s -o /dev/null -w '%{http_code}' --max-time 2 "$API_URL/api/plans" || true)"
  if [ "$code" != "000" ]; then
    break
  fi
  sleep 1
done

case "$code" in
  000) fail "a API não respondeu em 3 minutos. Veja o log: $API_LOG" ;;
  200) info "API no ar e conectada ao banco" ;;
  *) echo "AVISO: a API subiu, mas não conseguiu ler o banco (HTTP $code). O servidor PostgreSQL está acessível? Teste: psql ... -c 'select 1'" ;;
esac

# ---------- 6. Front-end
info "Subindo o front-end em $FRONT_URL"
npm run dev -- --port 5173 --strictPort &
FRONT_PID=$!

echo
echo "Tudo no ar. Abra $FRONT_URL no navegador."
echo "Documentação da API: $API_URL/swagger"
echo "Ctrl+C encerra a API e o front-end."
echo

wait "$FRONT_PID"
