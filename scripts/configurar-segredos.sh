#!/usr/bin/env bash
# Grava de uma vez, nesta máquina, a configuração local da API (banco, JWT e e-mail),
# a partir de scripts/segredos.json. Usa o "dotnet user-secrets", que guarda os valores
# fora do repositório, no perfil do usuário. Valores que já existem são substituídos;
# outros que você tenha configurado continuam lá.
#
# Uso, a partir da raiz do repositório:  bash scripts/configurar-segredos.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
API_DIR="$ROOT/MoviesArchive.Api"
SECRETS="$ROOT/scripts/segredos.json"

command -v dotnet >/dev/null 2>&1 || { echo "ERRO: o .NET não está instalado. Instale o .NET SDK 10 (README, Pré-requisitos)."; exit 1; }
[ -f "$SECRETS" ] || { echo "ERRO: não encontrei $SECRETS."; exit 1; }

echo "==> Gravando a configuração da API a partir de scripts/segredos.json"
dotnet user-secrets set --project "$API_DIR" < "$SECRETS"

echo
echo "Configuração gravada. Chaves configuradas:"
dotnet user-secrets list --project "$API_DIR" | sed -E 's/ = .*//; s/^/  /'
