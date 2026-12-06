#!/usr/bin/env bash
# Barra o merge por gravidade usando o Scrutin (plano Free, sem IA, sem nuvem).
#
# Uso:
#   ci/scrutin-gate.sh                 -> analisa o repositório inteiro (branch principal)
#   ci/scrutin-gate.sh origin/main     -> analisa só os arquivos alterados em relação à branch base (MR/PR)
#
# O próprio Scrutin devolve código de saída 1 quando encontra apontamento nas gravidades
# de BARRAR_EM (padrão: critical, high e medium) e 0 quando não encontra. Supressões marcadas no
# código (scrutin suppressions add) são respeitadas. Dependência com vulnerabilidade conhecida
# também barra, desde que a base do ecossistema esteja baixada (passo abaixo).
set -euo pipefail

BASE="${1:-}"
BARRAR_EM="${BARRAR_EM:-critical,high,medium}"

# Base local de vulnerabilidades das dependências (OSV). O Scrutin descobre pelos lockfiles
# do projeto quais baixar (aqui, NuGet, ~5 MB). Sem ela as dependências não são conferidas.
scrutin vulndb download --path . --no-banner

if [[ -z "$BASE" ]]; then
  scrutin local . --no-ai --no-banner -r --fail-on "$BARRAR_EM" -o terminal
else
  scrutin local . --no-ai --no-banner -r --incremental --base "$BASE" --fail-on "$BARRAR_EM" -o terminal
fi
