# Esport Manager — mémoire du projet

Chargé à chaque session ; moins de 200 lignes. Le détail vit dans `.claude/rules/` (règles ciblées par chemin) et dans `Docs/`.
Phase en cours et prochaine action : @Docs/STATUS.md

## 1. Projet

- **Pitch** : jeu PC solo de management esport centré sur Counter-Strike, dans la lignée de Football Manager. Un monde historique vivant (1999 → aujourd'hui, puis au-delà), des joueurs avec une personnalité, un monde qui réagit (transferts en cascade), une influence réelle du manager sur les matchs.
- **Piliers** (détail : `Docs/GDD.md`) : simulation profonde et explicable ; monde vivant qui diverge ; personnalités et vestiaire ; règles et économie datées par version ; interface de régie lisible.
- **Cible** : joueurs PC de jeux de gestion sportive et amateurs de CS. Niveau visé : un jeu crédible de studio indé sérieux. Profondeur de simulation d'abord, interface aboutie ensuite, jamais l'inverse.
- **Périmètre** : solo, hors ligne, sauvegardes locales ; ni monétisation, ni Steamworks, ni services en ligne. Multi-jeux plus tard (`IGameModule`), seul Counter-Strike est implémenté.
- **v0.1** (ADR-022) : ère moderne CS2, départ à la date d'état de `Data/` (ADR-043, qui amende l'ADR-036 : sans date d'état, la date du pack réel chargé ; sans l'une ni l'autre, toute date que couvrent les données), deux modes de carrière, Europe et Amérique du Nord, environ 40 équipes et 250 joueurs, 2 à 3 saisons. Ensuite, remontée ère par ère jusqu'à 1999.
- **Usage et cadre légal** (ADR-012, ADR-033, ADR-039) : jeu personnel, jamais distribué. Le jeu n'affiche que les vrais joueurs, équipes, staffs et tournois, sourcés et écrits dans `Data/` (dépôt public, choix de l'utilisateur du 2026-12-08) ; les données tirées de Liquipedia y restent sous CC-BY-SA 3.0 (`Data/LICENSES.md`). Personnalités, attributs estimés, notes, logos et photos des personnes et structures réelles restent dans `UserData/`, jamais versionné. On peut fonder son équipe et créer des joueurs personnalisés ; les joueurs du mode A restent générés (ADR-015).
- Brief complet : `PROMPT_MAITRE.md`. Ne pas le déplacer : c'est le repère de racine de `ProjectPaths.RootMarker`.

## 2. Rôles

- **Claude Code (toi)** : directeur technique, game designer principal et chercheur : architecture, code, données, recherche, coordination.
- **Sous-agents** (`.claude/agents/`) : `historien` (recherche sourcée), `ingenieur-donnees` (schéma, ingestion, validateurs), `designer-simulation` (systèmes, équilibrage, calibration), `designer-ui` (écrans UI Toolkit), `critique-qa` (relit et teste ce qu'il n'a pas produit ; son rôle est de trouver ce qui ne va pas).
- **Skills projet** (`.claude/skills/`) : `ajouter-entite`, `simuler-periode`, `revue-realisme`.
- **Unity 6.3 LTS** (6000.3.29f1, URP, UI Toolkit), éditeur dans `D:\Unity\Editors`, piloté par le plugin Unity (skills `unity:*`) et la Unity CLI.
- **Higgsfield** : non installé, budget 0 (ADR-021, aucune image générée). **Meshy** : seulement si une vue 3D est validée (phase 6).

## 3. Autonomie

- **Tu agis seul** sur : code, scènes (via skills et CLI), packages, données, recherche, organisation des fichiers, commits et push sur `origin`.
- **Dépôt public** (ADR-028, ADR-031) : rien de personnel dans les fichiers versionnés ni dans les commits ; ce dépôt commite avec l'adresse noreply de GitHub (`git config user.email`), à vérifier avant chaque commit.
- **Tu demandes** : portes des phases 2 et 6 (choix créatifs majeurs), usage de Claude in Chrome, création de compte, toute dépense ou crédit, suppression de travail significatif, push forcé, toute question légale, chaque exécution qui interroge Liquipedia (ADR-048 : accord explicite, sans option « choisis »).
- **Sollicitations minimales** : en dehors de ces cas, l'utilisateur n'est sollicité que pour les connexions de compte, les fenêtres UAC et l'acceptation de conditions. Le reste se tranche et se documente en ADR.
- Questions groupées en un seul message, chacune avec ta recommandation et une option « choisis ». Arbitrages : `QUESTIONS.md` (racine).

## 4. Vérité et sources

- Séparer strictement **historique** (sourcé) et **simulé ou estimé** (marqué). N'invente jamais un fait réel.
- Chaque fichier de données porte `provenance.status` : `Sourced`, `Estimated` (avec sa méthode), `Unverified` ou `Design`. Une valeur `Unverified` ne s'affiche jamais comme un fait.
- En cas de doute : `"uncertain": true` et une entrée dans `Research/questions-ouvertes.md`, sauf sur une personne réelle (notes du bloc de son complément de pack, dans `UserData/`).
- Jamais de triche, de crime, d'addiction, de santé ni d'accusation pour une personne réelle, et aucun défaut inventé : ses traits de caractère viennent de comportements publics documentés et sourcés, sinon d'un tirage de fiction propre à chaque partie (ADR-015, ADR-035) : pour un joueur réel, ce tirage se fait dans une bande `Design` autour du neutre, avec un plancher sur le fair-play, la maîtrise de soi, la discipline et le professionnalisme, pour ne jamais lui prêter un défaut marqué (ADR-037). Son identité publique, ses équipes et ses résultats sourcés vont dans `Data/` (ADR-039) ; ses traits, ses attributs estimés, les notes et les doutes à son sujet restent dans `UserData/`, jamais dans `Research/` ni `Data/`.

## 5. Collecte de données (détail : `.claude/rules/data.md`)

- **Liquipedia** : API seulement, jamais de scraping HTML. Sans `LPDB_API_KEY` : API MediaWiki (ADR-024), 1 requête toutes les 2 s au plus, `action=parse` évité (1 toutes les 30 s au plus), `action=expandtemplates` réservé aux codes d'équipe (même cadence, ADR-045), gzip, un client HTTP réutilisé, une seule IP, cache local systématique dans `Data/_cache/` (ignoré par git).
- **User-Agent** : `EsportManager/0.1 (<contact>)`, contact lu dans la variable `EM_LIQUIPEDIA_CONTACT` ; le script refuse de démarrer sans elle (ADR-026). Tu la passes en préfixe d'une seule commande réseau lancée par l'outil Bash, après l'accord de l'utilisateur pour cette exécution (ADR-048) ; jamais `export`, jamais dans un shell interactif ni dans un fichier.
- Attribution CC-BY-SA 3.0 dans `Data/LICENSES.md` (liste des fichiers tirés de Liquipedia écrite par l'import, jamais à la main, ADR-046) et dans les crédits du jeu. Identités, équipes, tournois et résultats réels vont dans `Data/` ; personnalités, attributs estimés et images dans `UserData/` (ADR-039).
- **HLTV** : aucune extraction automatisée, lecture ponctuelle seulement. `WebFetch` est refusé sur ces deux sites, et un hook refuse les requêtes en ligne de commande vers eux (`.claude/settings.json`, `.claude/hooks/garde-sources.sh`).
- Toute source : URL et date de consultation dans le fichier de l'entité.
- Recherche bornée : un sujet à la fois, plafond de requêtes fixé d'avance, fichier écrit au fil de l'eau (ADR-011, ADR-019).

## 6. Règles Unity (détail : `.claude/rules/unity.md`)

- Skills du plugin d'abord ; éditeur piloté par la CLI (`unity status`, `unity command … --caller plugin --skill <skill>`).
- Packages seulement via le skill `unity:unity-package-management` ; jamais d'édition manuelle de `Packages/manifest.json`. Pas d'Asset Store.
- Jamais d'édition manuelle du YAML des scènes, prefabs ou assets : on passe par l'éditeur ouvert.
- Interface en UI Toolkit (UXML/USS), jamais `OnGUI`. Valeurs de gameplay en JSON dans `Data/` ; ScriptableObjects seulement pour la présentation (interface, audio), jamais pour la simulation.
- Assembly Definitions et espaces de noms `EM.<Module>` ; sérialisation texte, fichiers meta visibles, espace colorimétrique linéaire.

## 7. Règles de simulation (détail : `.claude/rules/sim.md`)

- Noyau en C# pur sans Unity (`noEngineReferences`), netstandard2.1 et C# 9, déterministe : un `DeterministicRng` seedé par sauvegarde, aucune horloge système.
- Tout paramètre réglable vit dans `Data/` ; aucun nombre magique dans le code.
- Chaque mécanique a un test et une sortie lisible dans le `DecisionLog` (« pourquoi ce joueur a refusé la consigne »).
- L'interface ne contient aucune règle : elle lit des instantanés et envoie des commandes.

## 8. Boucle de travail

Plan court → une fonctionnalité à la fois → implémentation → vérification → commit → `Docs/STATUS.md`, `JOURNAL.md`, `CHANGELOG.md` et `BACKLOG.md` à jour. Le jeu reste toujours compilable et lançable.

Vérifications :
- Hors Unity : `dotnet test Tools/SimHarness/EM.Sim.Tests` (compile avec les contraintes d'Unity et lance les tests NUnit) ; si `Tools/ingestion/` ou `Assets/_Project/Scripts/` change, aussi `dotnet test Tools/ingestion/EM.Ingestion.Tests` (faux serveur, aucune requête), que SimHarness ne lance pas.
- Avant tout commit qui touche `Data/` : `dotnet run --project Tools/validators` doit sortir avec 0 (références, dates, rien de privé, date d'état, liste des licences, import interrompu : ADR-038, ADR-039, ADR-043, ADR-046), lancé dans sa propre commande. Le hook `.claude/hooks/garde-commit.sh` refuse alors le commit, mais il lit `git status` avant la commande : jamais d'écriture dans `Data/` (dont `--import --apply`) et de commit dans la même commande.
- Dans Unity : tests EditMode par la CLI (`unity test D:\JEUX\CLAUDE --mode EditMode`, éditeur fermé) ou depuis l'éditeur ouvert ; console sans erreur ; capture d'écran relue pour tout changement visible.
- Runner headless (`Tools/runner`, skill `simuler-periode`) : données et calendrier depuis la phase 3 ; critères de calibration avec le moteur de saison (phase 5).

## 9. Assets

- Ordre : Higgsfield (budget 0 aujourd'hui), puis solution procédurale ou vectorielle, puis source libre CC0 ou OFL (demande groupée avec source et licence, stockage dans `Assets/_Project/ThirdParty/`, licence dans `LICENSES.md`).
- Jamais de logo réel, de visage réel ni de marque générés. Logos et photos réels : seulement par les packs de l'utilisateur dans `UserData/`.
- Suivi : `ArtDirection/assets.md` (phase 6).

## 10. Budget de crédits

- Plafond par phase dans `Docs/TOOLS.md` (0 aujourd'hui). Chaque génération journalisée (outil, modèle, crédits) ; 2 à 4 variantes au plus, la meilleure gardée ; demande avant de dépasser.
- **Usage Claude (plan Pro)** : vérifie `get_usage` avant chaque grosse étape ; au-delà de 80 % de la fenêtre de 5 h, arrête-toi proprement avec `Docs/STATUS.md` à jour. Pas de chercheurs web en parallèle.

## 11. Qualité de l'interface (détail : `.claude/rules/ui.md`)

Lisibilité d'abord (densité de grand jeu de gestion sans surcharge), cohérence avec la bible (phase 6) et `Docs/memory/UI_BENCHMARK.md`, hiérarchie claire, info-bulles explicatives, raccourcis clavier, comparaison de joueurs, animations sobres, compteurs animés, 60 fps, aucune action au-delà de 200 ms hors avance du temps.

## 12. Debug

Menu de triche F1 (phase 7 ; gardé dans les builds de l'utilisateur, ADR-033) : créer des joueurs et des équipes personnalisés, argent, moral, saut dans le temps, simuler N jours, révéler les attributs cachés, journal des décisions de consignes, capture HD.

## 13. Journal et décisions

- `Docs/JOURNAL.md` horodaté et honnête : jalons, problèmes, corrections, générations ; ce qui ne marche pas y est écrit.
- Décisions au format ADR court dans `Docs/memory/DECISIONS.md` (ADR-002). Architecture : `Docs/memory/ARCHITECTURE.md`. Monde : `Docs/memory/WORLD_MODEL.md`.

## 14. Contexte

- En début de session : lis `Docs/STATUS.md` (un hook le réinjecte après chaque compaction).
- En fin de session ou avant une compaction : mets-le à jour (moins de 200 lignes).
- Particularités du poste (détail : `Docs/TOOLS.md`) : C: n'a que quelques Go libres, tout ce qui est lourd va sur D: ; l'outil PowerShell de Claude voit une copie virtualisée de HKCU (et, par prudence, d'AppData) : réglages de ce type dans un onglet du Terminal, vérifiés dans le même onglet.

## 15. Conflits

Quand deux règles se contredisent, la plus stricte s'applique.

## Carte du dépôt

```
CLAUDE.md · PROMPT_MAITRE.md · QUESTIONS.md
.claude/       settings.json · agents/ · skills/ · rules/ · hooks/
Docs/          STATUS · GDD · BACKLOG · JOURNAL · CHANGELOG · TOOLS · DATA_SCHEMA · memory/ · Calibration/ · QA/ · Screenshots/ (à venir)
Research/      recherche sourcée (genre/, histoire/, economie/, ecosysteme/, questions-ouvertes.md)
Data/          données du jeu, vrais noms sourcés compris (eras/, world/, teams/, …) · LICENSES.md (attributions) · _cache/ (ignoré)
Tools/         SimHarness/ (tests hors Unity) · runner/ (runner headless) · validators/ (validation entre fichiers, ADR-038) · ingestion/ (import Liquipedia vers Data/, ADR-044 à 046 ; tests : EM.Ingestion.Tests) · migrations/ (mise à jour du schéma, ADR-034)
UserData/      données privées : personnalités, attributs estimés, images, packs personnels (ignoré par git)
Assets/_Project/  Scripts/ (Sim/Core, Sim/Games/CounterStrike, Data, Game, UI, DebugTools, Editor) · UI/ · Scenes/ · Tests/EditMode/ · Art/ · Audio/ · Data/ · Settings/ · ThirdParty/
```
