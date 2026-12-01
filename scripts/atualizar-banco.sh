#!/usr/bin/env bash
# Roda, em ordem, os scripts de banco de database/ que a versão atual da API precisa.
# Todos são idempotentes: rodar de novo não quebra nada, então dá para usar sempre que alguém
# do grupo subir um script novo. Os dois scripts que APAGAM dados (remover_*) ficam de fora.
#
# Uso, a partir da raiz do repositório:  bash scripts/atualizar-banco.sh
# Para outro banco: PGHOST=... PGPORT=... PGDATABASE=... PGUSER=... bash scripts/atualizar-banco.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"

export PGHOST="${PGHOST:-143.107.102.29}"
export PGPORT="${PGPORT:-65432}"
export PGDATABASE="${PGDATABASE:-t3_grupo_6}"
export PGUSER="${PGUSER:-admin_t3_g6}"

# Ordem importa: cada script depende das tabelas criadas pelos anteriores
SCRIPTS=(
  2026-11-03_avaliacoes_e_watchlist.sql
  2026-11-07_assinaturas.sql
  2026-11-17_respostas_curtidas_tokens_video.sql
  2026-11-17_notificacoes.sql
  2026-11-17_admin_e_watchlist_nas_listas.sql
  2026-11-17_notificacoes_plano.sql
  2026-11-30_social.sql
  2026-11-30_filmes_dominio_publico.sql
  2026-11-30_mais_filmes_dominio_publico.sql
  2026-11-30_perfil_personalizacao.sql
  2026-11-30_ajustes_enquadramento_avatar.sql
  2026-12-01_privacidade_por_secao.sql
)

command -v psql >/dev/null 2>&1 || { echo "ERRO: o psql não está instalado (README, Pré-requisitos)."; exit 1; }

if [ -z "${PGPASSWORD:-}" ]; then
  read -r -s -p "Senha do usuário $PGUSER no banco $PGDATABASE: " PGPASSWORD
  echo
  export PGPASSWORD
fi

echo "==> Testando a conexão com $PGHOST:$PGPORT/$PGDATABASE"
psql -X -q -c 'select 1' >/dev/null || { echo "ERRO: não foi possível conectar ao banco. Ele está no ar?"; exit 1; }

for script in "${SCRIPTS[@]}"; do
  echo "==> $script"
  # ON_ERROR_STOP: no primeiro erro o script para; como cada arquivo é uma transação, nada fica pela metade
  set +e
  psql -X -q -v ON_ERROR_STOP=1 -f "$ROOT/database/$script" 2>&1 | grep -v 'NOTICE:'
  status=${PIPESTATUS[0]}
  set -e
  if [ "$status" -ne 0 ]; then
    echo "ERRO em $script. Os scripts anteriores foram aplicados; corrija e rode de novo."
    exit 1
  fi
done

echo
echo "Banco atualizado. As linhas NOTICE (o que já existia) foram omitidas."
