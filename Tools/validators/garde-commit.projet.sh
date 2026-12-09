#!/usr/bin/env bash
# Hook avant commit (ADR-038, ADR-039, .claude/rules/data.md) : projet de hook, installé le 2026-12-08 dans .claude/hooks/garde-commit.sh
# (déclaré dans .claude/settings.json) ; toute modification s'y reporte, par la session principale. Appelé avant chaque commande Bash ou
# PowerShell, il reçoit un JSON sur l'entrée standard : seul tool_input.command est lu (une description qui cite
# « git commit » ne déclenche rien).
#
# Règle volontairement large, refus par défaut : la garde se déclenche dès que la commande contient le mot git (git,
# git.exe, un chemin vers git, entre guillemets ou non, sans tenir compte de la casse) puis, plus loin, le mot commit
# comme mot entier, et que `git status --porcelain -- Data/` n'est pas vide (index, arbre de travail, fichiers non
# suivis : `commit -am`, `add Data/x && commit` et `commit -- chemin` y sont). Elle lance alors les validateurs
# (`dotnet run --project Tools/validators` : références, dates, contrôle « rien de privé dans Data/ » des entités
# réelles) depuis $CLAUDE_PROJECT_DIR et refuse la commande (code 2) si leur code de sortie n'est pas 0. Sinon code 0.
#
# Exclusions, et seulement elles : « commit-tree », et « commit » valeur de --grep. Faux positifs acceptés : « git log
# && echo commit », « git config user.name commit », « -c commit.gpgsign=false log ». Limites connues : un alias de git
# (« git ci ») ou un script qui lance git lui-même échappe à la garde ; `git status` est lu AVANT la commande, si bien
# qu'une même commande qui écrit dans Data/ puis commite (« echo x > Data/a.json && git add -A && git commit »,
# « stash pop && commit -am ») passe sans validation quand Data/ était propre ; merge, cherry-pick et commit-tree puis
# update-ref ne contiennent pas le mot commit attendu et passent aussi. L'extraction de tool_input.command se fait par
# python (python3, python ou py -3), sinon par sed ; si elle échoue, la commande brute (tout le JSON) est testée à sa
# place, par prudence.
# Essai : Tools/validators/garde-commit.essai.sh.
entree=$(cat)

commande=""
# Premier interpréteur qui fonctionne : python3, python, puis py -3 (sous Windows, python3 peut n'être que le raccourci
# du Store, qui échoue).
for interprete in "python3" "python" "py -3"; do
  set -- $interprete
  command -v "$1" >/dev/null 2>&1 || continue
  "$@" -c 'import sys' >/dev/null 2>&1 || continue
  commande=$(printf '%s' "$entree" | "$@" -c 'import json,sys
try:
    d = json.load(sys.stdin)
    print((d.get("tool_input") or {}).get("command") or "")
except Exception:
    sys.exit(3)' 2>/dev/null) || commande=""
  break
done
if [ -z "$commande" ]; then
  # Sans python (ou en cas d'échec) : valeur de la clé "command" de tool_input, lue par sed (les guillemets d'une chaîne
  # JSON sont échappés : la clé ne peut pas apparaître à l'intérieur d'une valeur).
  commande=$(printf '%s' "$entree" | tr -d '\n\r' \
    | sed -n -E 's/^.*"tool_input"[[:space:]]*:[[:space:]]*\{(.*)$/\1/p' \
    | sed -E 's/^(.*[,{[:space:]])?"command"[[:space:]]*:[[:space:]]*"//' \
    | sed -E 's/^(([^"\\]|\\.)*)".*$/\1/')
fi
# Aucune commande lue : par prudence, la commande brute (tout le JSON) est testée à sa place.
if [ -z "$commande" ]; then
  commande="$entree"
fi

# Les échappements JSON des fins de ligne, tabulations et guillemets deviennent des espaces ; exclusions de la règle.
texte=$(printf '%s' "$commande" \
  | tr '\n\r\t' '   ' \
  | sed -E 's/\\[ntr"]/ /g' \
  | sed -E 's/commit-tree//Ig' \
  | sed -E "s/--grep(=|[[:space:]]+)[\"']?commit([^[:alnum:]_]|\$)/ /Ig")

mot='[^[:alnum:]_]'
if ! printf '%s' "$texte" | grep -qiE "(^|${mot})git(${mot}|\$)(.*${mot})?commit(${mot}|\$)"; then
  exit 0
fi

cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
if [ -z "$(git status --porcelain -- Data/ 2>/dev/null)" ]; then
  exit 0
fi
sortie=$(dotnet run --project Tools/validators 2>&1)
code=$?
if [ "$code" -ne 0 ]; then
  echo "Commit refusé par .claude/hooks/garde-commit.sh : les validateurs de Data/ (dotnet run --project Tools/validators) sortent avec le code $code. Corriger, puis recommencer. Le détail ci-dessous cite des identifiants de fichiers de Data/ : ne pas le recopier dans un fichier versionné, un commit ni un rapport." >&2
  printf '%s\n' "$sortie" >&2
  exit 2
fi
exit 0
