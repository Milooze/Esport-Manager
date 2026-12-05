#!/usr/bin/env bash
# Garde avant commit (ADR-038, .claude/rules/data.md) : appelé avant chaque commande Bash ou PowerShell. Si la
# commande contient un `git commit` et que l'index touche un chemin sous Data/, lance les validateurs
# (`dotnet run --project Tools/validators`, garde des noms réels des packs locaux comprise) depuis
# $CLAUDE_PROJECT_DIR et refuse le commit (code 2) si leur code de sortie n'est pas 0. Sinon code 0.
entree=$(cat)
if ! printf '%s' "$entree" | grep -qE 'git[^|;&]{0,200}[[:space:]]commit([[:space:]\\"]|$)'; then
  exit 0
fi
cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
if ! git diff --cached --name-only 2>/dev/null | grep -qE '^Data/'; then
  exit 0
fi
sortie=$(dotnet run --project Tools/validators 2>&1)
code=$?
if [ "$code" -ne 0 ]; then
  echo "Commit refusé par .claude/hooks/garde-commit.sh : les validateurs de Data/ (dotnet run --project Tools/validators) sortent avec le code $code. Corriger, puis recommencer. Le détail peut citer des noms réels : ne pas le recopier dans un fichier versionné." >&2
  printf '%s\n' "$sortie" >&2
  exit 2
fi
exit 0
