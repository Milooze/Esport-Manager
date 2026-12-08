#!/usr/bin/env bash
# Essai du hook garde-commit.projet.sh sur un dépôt jetable (dossier temporaire, supprimé à la fin) : un faux `dotnet`
# remplace les validateurs (code de sortie fixé par FAKE_DOTNET_CODE), aucun fichier du projet n'est touché.
# Usage : bash Tools/validators/garde-commit.essai.sh   (code 0 si tous les cas donnent le résultat attendu)
# Chaque cas : l'entrée JSON du hook (tool_input.command), le code attendu (2 refusé, 0 accepté).
hook="$(cd "$(dirname "$0")" && pwd)/garde-commit.projet.sh"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/bin" "$tmp/repo/Data"
printf '#!/bin/sh\nexit "${FAKE_DOTNET_CODE:-1}"\n' > "$tmp/bin/dotnet"
chmod +x "$tmp/bin/dotnet"
export PATH="$tmp/bin:$PATH"
export CLAUDE_PROJECT_DIR="$tmp/repo"
cd "$tmp/repo" || exit 1
git init -q . && git config user.email essai@example.invalid && git config user.name essai
echo base > Data/base.json && git add -A && git -c commit.gpgsign=false commit -q -m init

echec=0
total=0
# essai <nom> <état de Data/ : propre|sale> <code de dotnet> <code attendu> <JSON de l'entrée>
essai() {
  local nom=$1 etat=$2 dotnet=$3 attendu=$4 json=$5
  git checkout -q -- Data/ 2>/dev/null; git clean -fdq Data/ 2>/dev/null
  if [ "$etat" = sale ]; then echo modif >> Data/base.json; fi
  printf '%s' "$json" | FAKE_DOTNET_CODE=$dotnet bash "$hook" >/dev/null 2>&1
  local code=$?
  total=$((total + 1))
  if [ "$code" -ne "$attendu" ]; then
    echo "ECHEC : $nom (attendu $attendu, obtenu $code)"
    echec=$((echec + 1))
  fi
}
cmd() { printf '{"tool_name":"Bash","tool_input":{"command":"%s"}}' "$1"; }

# --- Refusés : Data/ modifié, validateurs en échec ---
essai "commit simple" sale 1 2 "$(cmd 'git commit -m x')"
essai "-C" sale 1 2 "$(cmd 'git -C chemin commit -m x')"
essai "-C entre guillemets avec espace" sale 1 2 "$(cmd 'git -C \"chemin avec espace\" commit -m x')"
essai "-c entre guillemets avec espace" sale 1 2 "$(cmd 'git -c \"k=v w\" commit -m x')"
essai "--no-pager" sale 1 2 "$(cmd 'git --no-pager commit')"
essai "--git-dir valeur séparée" sale 1 2 "$(cmd 'git --git-dir .git commit -m x')"
essai "--work-tree=" sale 1 2 "$(cmd 'git --work-tree=. commit -m x')"
essai "git.exe" sale 1 2 "$(cmd 'git.exe commit -m x')"
essai "chemin vers git" sale 1 2 "$(cmd '/usr/bin/git commit -m x')"
essai "chemin Windows entre guillemets" sale 1 2 "$(cmd '\"C:/Program Files/Git/cmd/git.exe\" commit -m x')"
essai "PowerShell &" sale 1 2 "$(cmd '& \"C:/Program Files/Git/cmd/git.exe\" commit -m x')"
essai "majuscule" sale 1 2 "$(cmd 'Git commit -am x')"
essai "COMMIT en majuscules" sale 1 2 "$(cmd 'GIT COMMIT -m x')"
essai "tabulation" sale 1 2 "$(cmd 'git\tcommit -m x')"
essai "add puis commit" sale 1 2 "$(cmd 'git add -A && git commit -m x')"
essai "cd puis commit" sale 1 2 "$(cmd 'cd d && git commit -m x')"
essai "status; commit" sale 1 2 "$(cmd 'git status; git commit')"
essai "commit -am" sale 1 2 "$(cmd 'git commit -am x')"
essai "commit avec chemin" sale 1 2 "$(cmd 'git commit -- Data/base.json')"
essai "commit nu" sale 1 2 "$(cmd 'git commit')"
essai "retour à la ligne" sale 1 2 "$(cmd 'git status\ngit commit')"
essai "variable d'environnement" sale 1 2 "$(cmd 'env GIT_X=1 git commit')"
essai "here-string PowerShell" sale 1 2 "$(cmd "git commit -m @'\\nx\\n'@")"
essai "git -P commit" sale 1 2 "$(cmd 'git -P commit')"
essai "commit --amend" sale 1 2 "$(cmd 'git commit --amend --no-edit')"
essai "git log puis echo commit (faux positif accepté)" sale 1 2 "$(cmd 'git log && echo commit')"
essai "config user.name commit (faux positif accepté)" sale 1 2 "$(cmd 'git config user.name commit')"
essai "-c commit.gpgsign=false log (faux positif accepté)" sale 1 2 "$(cmd 'git -c commit.gpgsign=false log')"
# Fichier non suivi dans Data/
git checkout -q -- Data/; echo x > Data/neuf.json
printf '%s' "$(cmd 'git commit -m x')" | FAKE_DOTNET_CODE=1 bash "$hook" >/dev/null 2>&1; code=$?
total=$((total + 1)); if [ "$code" -ne 2 ]; then echo "ECHEC : fichier non suivi (attendu 2, obtenu $code)"; echec=$((echec + 1)); fi
rm -f Data/neuf.json

# --- Acceptés ---
essai "ls" sale 1 0 "$(cmd 'ls')"
essai "description qui cite git commit" sale 1 0 '{"tool_name":"Bash","tool_input":{"command":"ls","description":"git commit ensuite"}}'
essai "description avant la commande" sale 1 0 '{"tool_name":"Bash","tool_input":{"description":"git commit ensuite","command":"ls"}}'
essai "git status" sale 1 0 "$(cmd 'git status')"
essai "git diff" sale 1 0 "$(cmd 'git diff')"
essai "git log --oneline" sale 1 0 "$(cmd 'git log --oneline')"
essai "log --grep commit" sale 1 0 "$(cmd 'git log --grep commit')"
essai "log --grep=commit" sale 1 0 "$(cmd 'git log --grep=commit')"
essai "log --grep entre guillemets" sale 1 0 "$(cmd 'git log --grep \"commit\"')"
essai "commit-tree" sale 1 0 "$(cmd 'git commit-tree abc')"
essai "echo commit sans git" sale 1 0 "$(cmd 'echo commit')"
essai "alias git ci (limite connue)" sale 1 0 "$(cmd 'git ci -m x')"
essai "outil sans commande" sale 1 0 '{"tool_name":"Read","tool_input":{"file_path":"x"}}'
essai "commit, Data/ propre" propre 1 0 "$(cmd 'git commit -m x')"
essai "commit -am, Data/ propre" propre 1 0 "$(cmd 'git commit -am x')"
essai "commit, Data/ sale, validateurs à 0" sale 0 0 "$(cmd 'git commit -m x')"

echo "$((total - echec)) cas conformes sur $total."
[ "$echec" -eq 0 ]
