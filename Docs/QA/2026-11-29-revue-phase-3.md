# Revue de la phase 3 — 2026-11-29

Revue adversariale des livrables de la phase 3 (commits `0cf1a90` et `e569d55`), faite par la session principale de la phase 3 pendant que la session « Fin de la phase 3 » terminait les points P0 1 à 3 (`5be3fbf`).

## Méthode

- Quatre agents `critique-qa` en lecture seule : trois critiques (configuration et confidentialité, configuration Claude Code, documentation), puis un sceptique chargé de réfuter chaque constat. Gravité : bloquant, important, mineur.
- Ni `dotnet` ni Unity pendant la revue, que l'autre session utilisait ; le travail de celle-ci était hors périmètre.
- Hors revue : justesse historique de `Research/` et de `Data/` (seul l'alignement de `DATA_SCHEMA.md` sur le code a été vérifié).
- Ensuite, vérification du commit `5be3fbf` : `dotnet test` (60 tests verts) et runner sur 3 ans et 5 graines (code 0, rapport qui dit qu'aucune saison n'est simulée).

## Résultat

45 constats : 31 confirmés, 8 doublons, 6 réfutés. Le seul bloquant confirmé touche l'identité des commits publiés (Q18).

| # | Gravité | Verdict | Fichier | Constat | Suite |
| --- | --- | --- | --- | --- | --- |
| A1 | bloquant | confirmé | `métadonnées git` | Les métadonnées des commits publiés (auteur et committer) portent une adresse e-mail personnelle, et non l'adresse noreply de GitHub. | Q18 tranchée : adresse noreply pour la suite, historique non réécrit (ADR-031). |
| A2 | mineur | confirmé | `.gitignore:37` | La règle globale `*.csproj` n'a d'exception que pour Tools/SimHarness. | Corrigé : exceptions génériques pour `Tools/` (l'autre session avait déjà versionné le runner). |
| A3 | mineur | confirmé | `Packages/manifest.json:5` | Le manifeste publié garde des packages qui contredisent « aucun service en ligne, solo hors ligne, UI Toolkit » ou qui ne servent pas au projet. | Fait le 2026-11-29 : cinq packages retirés par `package remove` ; modules moteur à élaguer avant le premier build (ADR-032, BACKLOG P1 n°13). |
| A4 | important | confirmé | `ProjectSettings/ProjectSettings.asset:96` | Des collectes de données vers Unity restent actives dans les réglages publiés, alors que l'ADR-027 et le CHANGELOG annoncent « sans service en ligne ». | Fait le 2026-11-29 : valeur par défaut des diagnostics du moteur à 0 ; statistiques matérielles laissées, faute d'interface dans l'éditeur 6000.3, quelle que soit la licence (ADR-032). |
| A5 | important | confirmé | `Assets/_Project/Scripts/Data/ProjectPaths.cs:22` | Les données du jeu vivent dans Data/ à la racine du dépôt, hors de Assets/. | Noté : BACKLOG P1 n°12 et ARCHITECTURE (points d'attention). |
| A6 | mineur | confirmé | `Esport Manager CS — Guide de mise en place.md:13` | Le guide de mise en place, personnel et périmé, est publié à la racine. | Q20 tranchée : guide retiré du dépôt (ADR-031). |
| A7 | mineur | confirmé | `Docs/TOOLS.md:9` | Le fichier publié contient des chemins personnels inutiles : le nom du compte Windows (l.9, l.11, l.29) et un dossier personnel d'installation de Git (l.10). | Corrigé : `%USERPROFILE%` et `%APPDATA%` ; chemin d'installation de Git retiré. |
| A8 | mineur | confirmé | `ProjectSettings/ProjectSettings.asset:15` | Des réglages du modèle sont restés dans Player Settings. | Fait le 2026-11-29 : `companyName` `EsportManager`, identifiant `com.esportmanager.game`, fenêtre redimensionnable de 1920 × 1080 en mode fenêtré ; démarrage en plein écran fenêtré natif (ADR-032). |
| A9 | mineur | réfuté | `Assets/InputSystem_Actions.inputactions:5` | Le seul fichier suivi sous Assets/ hors de Assets/_Project/ est l'asset d'actions du modèle, pensé pour un jeu de tir (carte « Player » avec Move, Look, Attack, Crouch, Jump, Sprint). | — |
| A10 | mineur | réfuté | `.gitattributes:5` | `merge=unityyamlmerge` est déclaré pour tout le YAML Unity, mais aucun pilote `merge.unityyamlmerge` n'est configuré sur la machine et TOOLS.md n'explique pas comment le faire. | — |
| A11 | mineur | confirmé | `.claude/settings.json:4` | Les garde-fous ne couvrent que l'outil WebFetch. | Corrigé : WebFetch refusé aussi sur `www.liquipedia.net` ; hook `garde-sources.sh` sur Bash et PowerShell. |
| A12 | mineur | doublon de B7 | `CLAUDE.md:112` | Le dépôt est public mais n'a aucun fichier de licence (ni LICENSE à la racine, ni Data/LICENSES.md). | Q21 tranchée : tous droits réservés (ADR-031). |
| B1 | mineur | doublon de A11 | `CLAUDE.md:43` | Les interdits HLTV et Liquipedia (pas de HTML) ne sont imposés qu'à WebFetch. | Voir A11. |
| B2 | important | confirmé | `.claude/agents/designer-ui.md:10` | designer-ui doit charger des skills, mais son allowlist `tools` ne contient pas l'outil Skill et le frontmatter n'a pas de champ `skills`. | Corrigé : outil `Skill` pour `designer-ui` et `designer-simulation`. |
| B3 | important | doublon de C7 | `.claude/rules/data.md:19` | La règle de neutralité est absolue (« aucun nom réel ... | Voir C7. |
| B4 | bloquant | doublon de A1 | `CLAUDE.md:26` | CLAUDE.md autorise commit et push sur un dépôt public sans reprendre l'ADR-028 (identité des commits comprise). | Voir A1. |
| B5 | mineur | doublon de A2 | `.claude/skills/simuler-periode/SKILL.md:13` | Ce point resterait faux une fois le runner ajouté. | Voir A2. |
| B6 | mineur | confirmé | `.claude/rules/sim.md:42` | Ce texte restera périmé et contradictoire après l'ajout du runner. | Corrigé : `sim.md` et `CLAUDE.md`. |
| B7 | mineur | confirmé | `CLAUDE.md:110` | La carte du dépôt et deux règles présentent comme existants des fichiers et dossiers absents, sans la mention « à venir » utilisée ailleurs. | Corrigé : carte de `CLAUDE.md` ; BACKLOG P0 n°3 et P2 n°2. |
| B8 | mineur | confirmé | `CLAUDE.md:52` | Contradiction interne. | Corrigé : `CLAUDE.md` §6. |
| B9 | mineur | réfuté | `CLAUDE.md:80` | La règle de budget d'usage dépend d'un outil `get_usage` qu'aucun sous-agent n'a dans sa liste `tools`, et dont la présence dans la session principale n'est attestée par aucun document du dépôt. | — |
| B10 | mineur | réfuté | `CLAUDE.md:26` | CLAUDE.md dit que l'agent pousse seul. | — |
| B11 | mineur | réfuté | `.claude/skills/ajouter-entite/SKILL.md:13` | Le skill envoie vers des outils et formats qui n'existent pas encore, sans dire de s'arrêter. | — |
| B12 | mineur | confirmé | `.claude/agents/ingenieur-donnees.md:16` | Les règles Liquipedia sont recopiées partiellement dans l'agent, ce qui fait une seconde source qui diverge déjà de data.md et de l'ADR-024 : il manque le plafond d'action=parse, la règle d'une seule IP et l'absence de parallélisation, et le préalable de relecture des conditions de l'API par l'utilisateur. | Corrigé : renvoi à `data.md`. |
| B13 | mineur | confirmé | `.claude/skills/revue-realisme/SKILL.md:8` | La seule période de calibration de la v0.1 n'a quasiment pas d'équivalent réel : 3 saisons depuis janvier 2026, alors qu'on est le 2026-11-29. | Corrigé : cas de la période projetée. |
| C1 | bloquant | doublon de A1 | `Docs/memory/DECISIONS.md:131` | L'ADR-028 promet aucune donnée personnelle, mais les commits publiés portent une adresse e-mail personnelle. | Voir A1. |
| C2 | important | confirmé | `Docs/DATA_SCHEMA.md:15` | DATA_SCHEMA déclare l'objet `provenance` « obligatoire », mais rien ne l'impose. | Fait le 2026-11-29 : `ProvenanceStatus.Unknown = 0`, signalé par chaque `Validate()` et par `GameDataCatalog.Errors`, avec ses tests (ADR-032). |
| C3 | important | confirmé | `Docs/DATA_SCHEMA.md:31` | DATA_SCHEMA présente `killRewards` comme « par catégorie ou par arme ». | Corrigé : `DATA_SCHEMA.md`. |
| C4 | important | confirmé | `Docs/memory/ARCHITECTURE.md:80` | ARCHITECTURE présente encore comme « limite connue » et « correction de code à faire » le plafond du compteur de défaites. | Déjà corrigé par `5be3fbf`. |
| C5 | mineur | confirmé | `Docs/memory/ARCHITECTURE.md:79` | Les décomptes d'ARCHITECTURE sont périmés et se contredisent : 21 règles datées et onze patchs de CS:GO, alors qu'il y a 22 fichiers et douze patchs (csgo-2019-05-14 manque). | Déjà corrigé par `5be3fbf`. |
| C6 | mineur | doublon de A3 | `Docs/memory/DECISIONS.md:123` | L'ADR-027 s'intitule « aucun service en ligne », et CHANGELOG, STATUS et ARCHITECTURE répètent « sans service en ligne ». | Voir A3. |
| C7 | important | confirmé | `Docs/memory/DECISIONS.md:130` | L'ADR-028 rend le dépôt public sans dire comment elle s'articule avec l'ADR-012, qui exige le renommage des armes et des cartes réelles « avant toute publication ». | Q19 tranchée : le dépôt public n'est pas une publication du jeu ; neutralisation avant le premier build distribué (ADR-031). |
| C8 | mineur | confirmé | `Docs/TOOLS.md:29` | TOOLS.md place encore les éditeurs Unity dans « C:\Program Files\Unity\Hub\Editor ». | Corrigé : `TOOLS.md`. |
| C9 | mineur | confirmé | `Docs/TOOLS.md:28` | Plusieurs passages de TOOLS.md sont périmés ou se contredisent : l'espace libre sur C:, la date de dernière vérification, le contact Liquipedia, le chargement des règles deny et le titre « Avant la phase 3 ». | Corrigé : `TOOLS.md`. |
| C10 | mineur | confirmé | `Docs/GDD.md:119` | Le critère C14 ne peut pas être mesuré par un runner. | Corrigé : GDD, C14. |
| C11 | mineur | confirmé | `Docs/GDD.md:102` | Plusieurs critères de calibration ne sont pas assez définis pour un runner. | Corrigé : GDD §9 et ADR-030. |
| C12 | mineur | confirmé | `Docs/BACKLOG.md:5` | Le BACKLOG se contredit avec STATUS et DATA_SCHEMA. | Corrigé : sept types alignés (BACKLOG, STATUS). |
| C13 | mineur | confirmé | `Docs/STATUS.md:33` | La liste des questions de recherche ouvertes, dans STATUS et dans BACKLOG, est incomplète et tirée de façon incohérente. | Corrigé : renvoi au fichier des questions. |
| C14 | mineur | confirmé | `Docs/BACKLOG.md:47` | La dette « toutes les règles datées sont Unverified » oublie les trois écosystèmes, tous `Unverified` eux aussi, y compris `moderne-2025-vrs`, qui est l'écosystème de la v0.1. | Corrigé : BACKLOG (dette) et GDD. |
| C15 | mineur | confirmé | `Docs/JOURNAL.md:10` | Le JOURNAL et STATUS ne donnent pas la même plage d'ADR pour le franchissement de la phase 2. | Corrigé dans STATUS ; le JOURNAL, historique, n'est pas réécrit. |
| C16 | mineur | confirmé | `Docs/memory/ARCHITECTURE.md:11` | Le texte publié d'ARCHITECTURE contient d'autres passages périmés, en plus de C4 et C5 : l'exception des armes et cartes réelles « en attendant » la Q1, déjà tranchée ; la Q3 citée comme en attente ; un projet Unity « qui y sera créé » ; une arborescence incomplète ; un en-tête daté du 2026-11-27. | Corrigé : renvois aux ADR-012 et 014 ; le reste par `5be3fbf`. |
| C17 | mineur | réfuté | `Docs/memory/DECISIONS.md:111` | Plusieurs ADR annoncent un « futur CLAUDE.md » qui existe désormais, sans note de suivi. | — |
| C18 | mineur | confirmé | `Docs/DATA_SCHEMA.md:10` | DATA_SCHEMA est imprécis sur des points qui comptent pour un chargement strict. | Corrigé : `DATA_SCHEMA.md`. |
| C19 | mineur | doublon de A7 | `Docs/TOOLS.md:9` | TOOLS.md, fichier versionné du dépôt public, publie le nom du compte Windows local de l'utilisateur dans des chemins (3 occurrences), plus un dossier personnel du disque D:. | Voir A7. |
| C20 | mineur | confirmé | `QUESTIONS.md:24` | QUESTIONS.md ne garde pas trace de l'arbitrage sur la visibilité du dépôt (ADR-028, réponse « Pousser en public »), alors que CLAUDE.md §3 range les arbitrages dans ce fichier. | Corrigé : `QUESTIONS.md`, Q12. |

## Constats réfutés

- **A9** : La règle invoquée ne s'applique pas : unity.md:13 dit « Code dans Assets/_Project/Scripts/<Module> », et un asset .inputactions n'est pas du code.
- **A10** : Le commentaire de .gitattributes:4 dit honnêtement « si elle est configurée ».
- **B9** : La règle de CLAUDE.md:80 s'adresse à la session principale, qui orchestre (« Pas de chercheurs web en parallèle »).
- **B10** : Ce n'est pas une contradiction.
- **B11** : La l.13 pose une contrainte (« Liquipedia seulement par le script d'ingestion »), pas l'ordre de lancer un outil absent.
- **C17** : Une ADR consigne le contexte et les conséquences à sa date.

## Non vérifié pendant la revue

- Compilation et tests (dotnet test, unity test) : interdits par la consigne de cette revue, une autre session compile et pilote l'éditeur.
- Compatibilité réelle des versions de packages avec 6000.3 (inputsystem 1.20.1, ide.rider 3.1.0, etc.) : packages-lock.json a été résolu par l'éditeur lui-même, mais je n'ai pas pu ouvrir le Package Manager pour vérifier les avertissements.
- Cible de build active (PC de bureau) : elle vit dans Library/ (EditorUserBuildSettings, binaire), non versionnée et non inspectée ; ProjectSettings n'a qu'un indice de qualité par défaut Standalone cohérent.
- Effet exact de `submitAnalytics` et de `m_EngineDiagnosticsEnabled` sous la licence Personal en 6000.3, et possibilité de les désactiver : vérifiable seulement dans l'éditeur.
- Contenu de ProjectSettings/PackageManager.policy : bloc encodé opaque généré par Unity, publié ; je n'ai pas pu établir s'il contient une information liée au compte ou à la licence.
- Réglages de confidentialité du compte GitHub (adresse privée, blocage des push qui l'exposent) et contenu distant au-delà de la tête de main (identique à e569d55 d'après git ls-remote) : pas d'accès à l'API GitHub.
- Sémantique de correspondance des sous-domaines dans les règles `WebFetch(domain:…)` de Claude Code.
- Travail en cours de la session « Fin de la phase 3 » (nouvelles assemblies, scènes, EditorBuildSettings modifié, SceneTemplateSettings.json, Tools/runner) : hors du périmètre, sauf le défaut du .gitignore qui le touche (A2).
- Syntaxe des commandes Unity CLI citées (`unity test D:\JEUX\CLAUDE --mode EditMode` dans CLAUDE.md:68, `unity command test run`, `unity command capture screenshot` dans ui.md:34, `unity run ... -executeMethod` dans simuler-periode:14) : lancer unity est interdit pendant cette revue et la documentation du plugin n'a pas été trouvée sur le disque.
- Correspondance exacte de `WebFetch(domain:...)` avec les sous-domaines (www.liquipedia.net) : comportement de Claude Code non testé (aucun WebFetch lancé).
- Existence de l'outil `get_usage` dans la session principale : invisible depuis un sous-agent.
- Commande `dotnet test` et tests : non relancés (dotnet interdit pendant la revue, une autre session compile).
- Contenu de simuler-periode après l'ajout de Tools/runner/ par l'autre session : seuls les points qui resteraient faux sont signalés (B5, B6).
- Hors périmètre B, vu au passage et à confier aux relecteurs concernés : Packages/manifest.json contient com.unity.collab-proxy et com.unity.multiplayer.center (à confronter à l'ADR-027, « aucun service en ligne ») ; Docs/TOOLS.md publie des chemins locaux qui contiennent le nom du compte Windows.
- dotnet test et les tests Unity n'ont pas été relancés : la consigne l'interdit, une autre session compile et pilote l'éditeur dans le même dossier. Le décompte de 60 tests est statique.
- Activité réseau réelle de collab-proxy, de multiplayer.center et de l'option submitAnalytics : il faudrait lancer l'éditeur ou un build (C6).
- Je ne sais pas si l'adresse des commits est aussi le contact prévu pour le User-Agent Liquipedia, ni si GitHub l'affiche déjà sur le profil (C1).
- Visibilité réelle du dépôt distant et contenu poussé sur origin : je n'ai fait aucune requête réseau.
- Exactitude historique des valeurs de Research/ et des règles datées : c'est hors périmètre, réservé à l'historien.
- Contenu de UserData/packs/noms-reels.json : fichier ignoré, non lu, pour ne pas lire de données réelles locales.
- CLAUDE.md, .claude/rules, les agents, les skills, UI_BENCHMARK et WORLD_MODEL : hors de mon périmètre (C), lus seulement quand un document de mon périmètre y renvoyait.
- Travail en cours de l'autre session (fichiers non suivis sous Assets/_Project) : volontairement ignoré, selon la consigne.

## Suites

- Questions Q18 à Q21 tranchées par l'utilisateur le 2026-11-29 (ADR-031).
- Session de réglages Unity (A3, A4, A8) et provenance imposée au chargement (C2) : faite le 2026-11-29 (ADR-032).
