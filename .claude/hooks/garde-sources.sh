#!/usr/bin/env bash
# Garde-fou des sources (CLAUDE.md §5, .claude/rules/data.md), appelé avant chaque commande
# Bash ou PowerShell. Il refuse une requête réseau lancée en ligne de commande vers hltv.org ou
# liquipedia.net : Liquipedia passe par le script d'ingestion (API MediaWiki, ADR-024), HLTV n'est
# jamais extrait automatiquement. Code 2 = commande refusée ; 0 = commande autorisée.
entree=$(cat)
if printf '%s' "$entree" | grep -qiE '(curl|wget|invoke-webrequest|invoke-restmethod|iwr |irm |start-bitstransfer|urllib|requests\.|httpx|aiohttp)[^|;&]{0,300}(hltv\.org|liquipedia\.net)'; then
  echo "Refusé par .claude/hooks/garde-sources.sh : pas de requête directe vers hltv.org ni liquipedia.net. Liquipedia : script d'ingestion seulement (ADR-024) ; HLTV : lecture manuelle ponctuelle." >&2
  exit 2
fi
exit 0
