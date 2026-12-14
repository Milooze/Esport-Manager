# TOOLS.md — Outils et capacités (phase 0)

Dernière vérification : 2026-11-29 (chaque ligne porte sa date), session Claude Code (app desktop, onglet Code, mode auto), dossier `D:\JEUX\CLAUDE`.

## État des outils

| Outil | État | Détail | Vérifié par |
| --- | --- | --- | --- |
| Claude Code | OK | 2.1.332, CLI dans `%USERPROFILE%\.local\bin\claude.exe` | `claude --version` |
| Git | OK | 2.56.1.windows.1 ; helper d'identifiants : Git Credential Manager | `git --version`, `unity doctor` |
| Git LFS | OK | 3.8.1 ; `git lfs install` fait, filtres dans `%USERPROFILE%\.gitconfig` | `git lfs version`, `git config --global --show-origin` |
| Identité git | OK | nom `Milooze` (global, 2026-11-28) ; pour ce dépôt, adresse noreply de GitHub depuis le 2026-11-29 (`git config user.email`, ADR-031) ; les trois premiers commits publiés portent encore l'adresse personnelle | `git config user.email` |
| Node.js | OK | 26.13.1 LTS (winget) ; npm et npx 11.20.0 | `node -v`, `npx -v` dans un onglet Terminal |
| Python | OK | 3.12.10, lanceur `py`, pip 26.2.1 | `python --version`, `py -0p` |
| Unity CLI | OK | 1.1.0 (MSIX, winget) ; compte Unity connecté ; tous les contrôles de `unity doctor` passent | `unity --version`, `unity auth status`, `unity doctor` |
| Éditeur Unity 6 | OK | 6.3 LTS (6000.3.29f1) dans `D:\Unity\Editors` (2026-11-28) ; licence Unity Personal active ; Software Terms acceptés par l'utilisateur | `unity install-path`, `unity license status`, `unity terms status` (onglet Terminal) |
| Plugin Unity pour Claude Code | OK | Installé le 2026-11-28 par l'utilisateur depuis l'annuaire Anthropic (plugin synchronisé depuis claude.ai, donc absent de `claude plugin list`) ; skills `unity:*` disponibles dans la session, dont `unity:new-unity-project`, `unity:unity-cli`, `unity:unity-package-management`, `unity:ui-uitk` | liste des skills de la session |
| Higgsfield | Non installé (volontaire) | Pas d'abonnement payant au 2026-11-27 (réponse de l'utilisateur) | — |
| Meshy | Non configuré | `MESHY_API_KEY` absente ; optionnel (vue 3D seulement) | variables d'environnement |
| LiquipediaDB | Clé absente | `LPDB_API_KEY` absente ; pour la v0.1, API MediaWiki de Liquipedia (ADR-024) | variables d'environnement |
| Claude in Chrome | Disponible | 1 navigateur connecté (Windows, cette machine) ; usage uniquement avec accord explicite | `list_connected_browsers` |
| WebSearch / WebFetch | OK | WebSearch dans la session ; WebFetch via les sous-agents | — |
| GitHub | OK | https://github.com/Milooze/Esport-Manager, public, remote `origin`, branche `main` poussée le 2026-11-28 ; `gh` absent ; push HTTPS par Git Credential Manager | `git ls-remote origin` |

## Système

- Windows 11 Pro 10.0.26300 ; chemins longs activés (`unity doctor`).
- Espace disque : **C: 4,3 Go libres** sur 124,8 Go le 2026-11-29 (8,9 Go le 2026-11-27) ; D: 1 666 Go et E: 137,7 Go libres le 2026-11-27.
- Chemins Unity : éditeurs dans `D:\Unity\Editors` (`unity install-path`, 2026-11-28) ; cache de téléchargement dans `%APPDATA%\UnityHub\downloads` ; configuration dans `%APPDATA%\UnityHub\user-settings.json`.
- Dossier du projet : `D:\JEUX\CLAUDE` (le guide de mise en place, local et non versionné, proposait `C:\Dev\EsportManager` ; D: convient mieux vu l'espace libre sur C:). Chemin court, sans espace ni accent.
- Stratégie d'exécution PowerShell : RemoteSigned (portée CurrentUser) depuis le 2026-11-27.

## Plugin Unity : skills disponibles

Source : fiche de l'annuaire Anthropic (version 0.1.9-beta, dépôt amont `github.com/unity-technologies/unity-agent-plugin`).

- Utiles au projet : `new-unity-project`, `unity-cli`, `unity-package-management`, `ui-uitk`, `ui`, `localization`, `audio-setup-mixers`, `optimize-text-mesh-pro`, `urp-postprocessing`, `generate-editor-search-query`.
- Autres : `2d-pixel-perfect`, `asset-transformer-toolkit`, `build-gtk`, `build-live-game`, `craft-game-floors`, `create-2d-physics`, `create-tile-palette-or-rule-tiles`, `implement-in-app-purchases`, `initialize-ai-navigation`, `levelplay-unity-integration`, `manage-sprite-atlas`, `migrate-birp-to-urp`, `optimize-audio`, `optimize-web`, `physics-3d-collision`, `setup-multiplayer-services`, `setup-vivox-voice-chat`, `shader-graph-create-custom-node`, `sprite-editor`, `sprite-segment-3x3grid`, `ui-imgui`, `ui-ugui`, `validate-urp-render-graph-renderer-feature`.
- Les skills qui pilotent l'éditeur demandent la Unity CLI, le package Pipeline dans le projet (`unity pipeline install`) et l'éditeur ouvert ; `unity status` confirme le lien (guide de mise en place, local et non versionné).
- Solution de repli sans plugin : `unity skill install claude-code` installe les skills de la Unity CLI (dont `unity-cli` et `new-unity-project`) dans `~/.claude/skills/`. Elle modifie aussi la configuration de Claude : à faire par l'utilisateur ou avec son accord.
- Le plugin n'est chargé qu'au démarrage d'une session : relancer Claude Code après l'installation.

## Higgsfield et Meshy : capacités et budget

- Modèles Higgsfield par type et soldes de crédits : inconnus tant que la CLI n'est pas installée.
- Plafond de crédits par phase : **non défini, donc 0 crédit autorisé**. Toute génération attend un plafond fixé par l'utilisateur.

| Phase | Plafond Higgsfield | Plafond Meshy |
| --- | --- | --- |
| Toutes | 0 (non défini) | 0 (non défini) |

### Journal des générations

| Date | Outil | Modèle | Crédits | Usage |
| --- | --- | --- | --- | --- |
| — | — | — | — | — |

## Données

- Liquipedia : pas de clé LiquipediaDB. L'API MediaWiki reste possible (1 requête toutes les 2 s, `action=parse` 1 toutes les 30 s) mais exige un User-Agent qui identifie le projet avec un contact : variable `EM_LIQUIPEDIA_CONTACT`, définie par l'utilisateur (ADR-026).
- HLTV : aucune extraction automatisée, lecture ponctuelle seulement.
- Outil d'ingestion `Tools/ingestion` (essai borné, ADR-024 et ADR-026) : API MediaWiki `action=query` seulement (wikitext des révisions, plusieurs titres par requête), un seul client HTTP en gzip, une requête toutes les 2 s au plus, arrêt sur 429 ou 5xx sans nouvelle tentative, cache par page dans `Data/_cache/liquipedia/` (ignoré par git, une page en cache n'est pas redemandée). Il n'écrit rien dans `Data/` hors du cache et affiche, par page, la révision, la taille, les modèles de premier niveau et le permalien à citer.
  - Lancement, depuis un onglet du Terminal, la variable définie dans cette seule session (jamais écrite dans un fichier) : `$env:EM_LIQUIPEDIA_CONTACT = '<contact>'` puis `dotnet run --project Tools/ingestion -- --pages "Titre 1|Titre 2|Titre 3"` (trois titres au plus ; `--help` pour l'aide). Sans la variable, l'outil refuse de démarrer.
  - Lancement par l'agent (essai du 2026-12-14) : la variable en préfixe de la commande dans l'outil Bash (`EM_LIQUIPEDIA_CONTACT='…' dotnet run --project Tools/ingestion -- --pages "…"`), propre au seul processus ; une ligne tapée dans un onglet du Terminal peut, elle, finir dans l'historique de PSReadLine, un fichier, que l'outil du Terminal ne permet pas de couper.
  - Cadence et instances : l'horodatage de la dernière requête est gardé dans `Data/_cache/liquipedia/.cadence` ; l'exécution suivante attend le reste des 2 s. Le fichier `.lock`, ouvert en exclusif pendant l'exécution, empêche deux instances en même temps (la seconde s'arrête avec un message, code 1). Les deux fichiers sont ignorés par git avec le cache.
  - Codes de sortie : 0 fait (pages manquantes signalées) ; 1 arrêt (429 avec `Retry-After` affiché s'il est fourni, 5xx, réseau, réponse illisible ou incomplète (`continue`), écriture du cache impossible, autre instance, erreur inattendue : seul le type est affiché) ; 2 arguments invalides, `--root` sans `PROMPT_MAITRE.md`, contact absent ou refusé (hors ASCII imprimable ou plus de 200 caractères ; la valeur n'est jamais affichée). Une réponse avec `warnings` est signalée sur la sortie d'erreur.
  - Cache : une fiche illisible, incomplète ou d'un autre titre est signalée puis remplacée ; un titre normalisé par l'API est retrouvé par une fiche d'alias. Chaque fiche garde l'instant de lecture en UTC (`retrievedAt`) et le jour local de consultation (`retrievedLocalDay`), repris dans « consulté le AAAA-MM-JJ » (ADR-043).
  - Résultats d'un tournoi, hors ligne (ADR-044) : `dotnet run --project Tools/ingestion -- --results "<page du tournoi>"`. Aucun contact exigé, aucune requête, aucun verrou : la commande lit la page et ses sous-pages dans `Data/_cache/liquipedia/` (les `tournamentN` de `TeamPrizePool`, `#Stage 1` devenant `<page>/Stage 1`). Elle affiche les pages lues avec leur permalien, les phases, les constats et, si tout est contrôlé, les plages par code d'équipe. Élimination simple (`Bracket/N`) et phase suisse (`Matchlist` + `SwissTableLeague`, bilans refaits depuis les matchs, l'ordre affiché ignoré) ; les tailles des plages doivent reproduire les `count` des `Slot` et `team_number`. Code 0 : classement complet et contrôlé ; 1 : incomplet ou incohérent (sous-page manquante, match non terminé, format inconnu, contrôle raté) ; 2 : arguments ou racine. Sans cache de codes, les plages sont données par code d'équipe et plusieurs codes d'une même équipe (alias) produisent un constat, jamais un classement deviné ; avec `--teamcodes` (ADR-045), les codes sont résolus. Formats non couverts (constat ou classement refusé, jamais un classement deviné) : dotation ancienne `{{prize pool slot|place=…}}` (hors `TeamPrizePool` ; sur la page d'Austin, un `prize pool slot` décrit un match d'exhibition et ne doit jamais être pris pour le classement), match pour la 3e place (clés `RxMTP` et voisines), double élimination, poules, forfait ou `walkover`, sous-pages trouvées seulement par des ancres `#X` (la résolution `#X` vers `<page>/X` est une heuristique ; les liens de la section des résultats ne sont pas lus). Préalable constaté sur le cache réel : une même équipe porte plusieurs codes dans une même page (`fq` et `flyquest`, `vit` et `vitality`, `tl` et `liquid`) ; à résoudre par `--teamcodes` avant tout classement. Chaque page lue garde son jour de consultation ; des pages lues des jours différents donnent un constat. Un tableau de plus de 256 équipes est refusé.
  - Modèles utilisés par une page : `dotnet run --project Tools/ingestion -- --templates "<titre de page>"` (un seul titre, seul sans `--pages` ni `--results`). Une requête `action=query`, `prop=templates`, `tlnamespace=10`, `tllimit=max` (jamais `action=parse`), avec le même client, User-Agent, cadence (`.cadence`), verrou et arrêts 429 et 5xx que `--pages`. Si la réponse porte `continue`, la liste est incomplète : message, code 1, rien en cache, aucune seconde requête automatique. La liste est mise en cache sous `templates~<nom de fichier de la page>` avec la date de lecture et n'est pas redemandée. Sortie : le nombre de modèles, ceux dont le titre contient « Team » (sans tenir compte de la casse), puis un échantillon de 20 des autres. Codes : 0 fait (page manquante signalée), 1 arrêt ou réponse de forme inattendue, 2 arguments, racine ou contact. Sert à connaître la forme réelle des pages de modèles d'équipe (codes `vit`, `tl`, `fq`).
  - Codes d'équipe (ADR-045) : `dotnet run --project Tools/ingestion -- --teamcodes "<page du tournoi>"` (seul ; contact exigé, même client, User-Agent, verrou et arrêts 429 et 5xx que `--pages`). Il rassemble, dans la page et ses sous-pages en cache (même découverte que `--results` ; page ou sous-page absente : constat, code 1, sans requête si la page du tournoi manque), les codes de `{{TeamOpponent|code}}` et les `teamN` de `SwissTableLeague`, retire ceux déjà résolus, puis envoie **une** requête `action=expandtemplates` (POST, `format=json`, `formatversion=2`, `prop=wikitext`, `title` = la page du tournoi, `text` = une ligne `code<TAB>{{Team|code}}` par code ; jamais `action=parse`). Plafond : 50 codes par requête ; au-delà, seule la première tranche part, la sortie le dit, et on relance pour la suite. Cadence : 2 s générales (`.cadence`) plus 30 s au moins entre deux `expandtemplates` (état distinct `.cadence-expand`) : 30 s en tout, non 32. Lecture de chaque ligne : le premier lien `[[Cible|…]]` ou `[[Cible]]` (hors `File:`, `Image:`, `Category:`, `Media:`) donne la page de l'équipe (souligné et espaces normalisés, ancre retirée) ; un lien rouge (`redlink=1`, classe `new`), l'absence de lien ou de ligne laissent le code non résolu, jamais deviné ; une ligne inattendue est signalée et ignorée. Réponse sans `expandtemplates.wikitext`, avec `error` ou illisible : code 1, rien écrit. Le modèle `{{Team|code}}` reste à confirmer par l'essai réel (ADR-045). **Vérification d'existence (relecture QA 14, I1)** : en `prop=wikitext` un lien rouge ressemble à un autre lien, donc un lien n'est retenu que dans l'espace de noms principal (refusés : « : » en tête, `Template:`, `Special:`, `Liquipedia:`, `User:`, `Help:`, `Module:`, `Talk:`, `MediaWiki:` et leurs variantes « talk », lien relatif `/…` ou `../…`, lien HTML externe). Puis, dans la même exécution, **une** requête `action=query&prop=info&redirects=1&titles=…` (GET, `format=json`, `formatversion=2`, 50 pages distinctes au plus, 2 s générales, jamais `action=parse`) contrôle les pages des codes rendus et des codes déjà en cache mais non vérifiés (le cache d'avant la vérification n'a aucun code vérifié : la requête `expandtemplates` n'est alors pas envoyée). Page manquante, titre invalide, autre espace de noms ou page absente de la réponse : le code devient non résolu, avec la raison écrite (« vérification : page manquante : … ») ; redirection : la page cible est gardée et le titre rendu est noté (`redirectedFrom`) ; sinon le code est vérifié. Le rendu est enregistré avant la vérification (un échec de la vérification ne le perd pas). Rien n'est envoyé (code 1) tant que la page du tournoi ou une sous-page manque en cache. `--refresh-codes` (avec `--teamcodes`) oublie les codes du tournoi et les rend et les vérifie à nouveau (50 codes par requête ; la suite se relance sans l'option). Un état de cadence `.cadence-expand` présent mais illisible impose l'attente pleine de 30 s ; absent, aucune attente.
  - Cache de codes : `Data/_cache/liquipedia/teamcodes.json` (ignoré par git), `codes` : code vers `{ page, retrievedLocalDay, retrievedAt }`, et `unresolved` : code vers `{ reason, retrievedLocalDay, retrievedAt }` ; relu sans requête, un code résolu n'est jamais redemandé, un code non résolu l'est au lancement suivant. Aucun contact dedans. Chaque code porte `state` (`unverified` par défaut, y compris pour un ancien fichier sans le champ, ou `verified`), `verifiedLocalDay`, `verifiedAt` et, après une redirection, `redirectedFrom`. Au chargement : clés normalisées (minuscules, sans `[ ] { } |`, tabulation ni retour à la ligne), page de l'espace principal (normalisée, sans balisage, sans « : » ni « / » en tête), état connu, jour et instant d'un code vérifié ; sinon constat « cache de codes d'équipe invalide » et code 1 (le fichier est remplacé par `--teamcodes`).
  - `--results` avec le cache de codes : chaque code de match et de `teamN` est remplacé par sa page d'équipe **vérifiée** avant le classement (fusion des alias `vit` et `vitality`), et les plages sortent par page d'équipe. Un seul normalisateur de codes (minuscules, rognage) sert au collecteur, au lecteur de matchs et à la liste `teamN` ; un code refusé (`[[…]]`, `{{…}}`, `|`) est un constat et bloque. Un code des phases non résolu, jamais demandé ou **non vérifié** donne un constat et bloque le classement (code 1) ; un code présent seulement dans la dotation de la page du tournoi ne bloque pas. Postcondition : chaque équipe classée est une page de la table des codes vérifiés, sinon constat et aucune plage. Une équipe listée deux fois dans la table suisse est un constat. Les jours de consultation des codes (rendu, vérification) sont affichés (« Codes lus ») et entrent dans le constat « pages lues des jours différents » : même sévérité que pour les pages, **bloquant** (code 1) ; il faut donc refaire `--teamcodes` le jour des pages (`--refresh-codes`). Cache de codes illisible ou invalide : constat, code 1. **Sans `teamcodes.json`** : les plages s'affichent par code, mais le code de sortie est 1 (« Codes non résolus : lancer --teamcodes »). Code 0 seulement avec des codes vérifiés et un classement complet.
  - Tests : `dotnet test Tools/ingestion/EM.Ingestion.Tests` (faux serveur, contact factice, aucune requête réelle).
- `.claude/settings.json` refuse WebFetch sur `liquipedia.net`, `www.liquipedia.net`, `hltv.org` et `www.hltv.org` ; le hook `.claude/hooks/garde-sources.sh` refuse les requêtes en ligne de commande (curl, Invoke-WebRequest…) vers ces deux sites (2026-11-29).

## Particularités de l'environnement

- L'outil PowerShell de Claude voit une copie virtualisée de HKCU : ses écritures n'atteignent pas les shells de l'utilisateur. Les réglages HKCU, et par prudence les fichiers de configuration sous AppData (dont la configuration Unity Hub), se font depuis un onglet Terminal, puis se vérifient dans cet onglet.
- Les shells lancés par l'app avant une installation gardent un PATH périmé : recharger le PATH depuis le registre.
- La Unity CLI envoie par défaut des statistiques d'usage et des rapports de plantage (réglable : `unity analytics`).
- Accepter les conditions de l'éditeur Unity (`unity terms`) revient à l'utilisateur.

## Vrais blocages

Blocages levés, et contraintes qui restent :

1. ~~Espace sur C:~~ : éditeurs installés sur D: (`unity install-path --set D:\Unity\Editors`, 2026-11-28). Le cache de téléchargement reste sur C: (`AppData\Roaming\UnityHub\downloads`, environ 6 Go libres) : le vider après une installation (`unity cache`).
2. ~~Identité git~~ : configurée le 2026-11-28.
3. ~~Plugin Unity~~ : installé le 2026-11-28.
4. ~~Dépôt GitHub~~ : https://github.com/Milooze/Esport-Manager, **public** par choix de l'utilisateur (2026-11-28) ; premier commit poussé sur `main`. Le push passe par Git Credential Manager, à lancer depuis un onglet du Terminal.
5. Les éditeurs Unity se lancent depuis un onglet du Terminal : lancés par l'outil de Claude, ils peuvent échouer sur la licence (code 198). `unity status` et `unity command` marchent depuis l'outil.

Non bloquant pour les phases 1 et 2 : LiquipediaDB (phase 4), Higgsfield (phase 6), Meshy (optionnel).
