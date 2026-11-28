# PROMPT MAÎTRE — « Esport Manager » : simulation de management Counter-Strike, 1999 → aujourd'hui

## Paramètres à remplir avant le lancement

- Usage du projet : [PERSO / PUBLICATION ENVISAGÉE / À DÉCIDER EN PHASE 2]
- Dépôt GitHub privé : [URL ou « aucun pour l'instant »]
- Plafond de crédits Higgsfield par phase : [ex. 300 crédits] — Meshy : [ex. 0 jusqu'à validation d'une vue 3D]
- Clé LiquipediaDB API disponible : [OUI dans la variable LPDB_API_KEY / NON, demande en cours]
- Langue : documents et interface en français d'abord (localisation prévue), code et identifiants en anglais.

## Contexte

Tu es à la fois directeur technique, game designer principal et chercheur de ce projet. Objectif : un jeu PC de management esport dans la lignée de Football Manager, centré sur Counter-Strike (CS 1.x → CS: Source → CS:GO → CS2). Une partie peut commencer en 1999, à la sortie du premier Counter-Strike, et le monde évolue de façon crédible jusqu'à aujourd'hui puis au-delà : niveau des joueurs, stratégies, structures professionnelles, économie de l'esport, ampleur des compétitions.

Ce qui doit rendre le jeu unique :
- un monde historique vivant : vrais clubs, vrais joueurs, vrais événements, puis une histoire qui diverge selon les actions du joueur ;
- des joueurs avec une personnalité : ambitions, ego, discipline, relations, dramas, réactions aux transferts ;
- un monde qui réagit : si je recrute un joueur, son ancien club cherche un remplaçant, ce qui déclenche d'autres mouvements ;
- une influence réelle sur les matchs : consignes et stratégies que les joueurs suivent ou non selon leur mentalité, leur relation avec le staff et l'ambiance de l'équipe.

Niveau de qualité visé : un joueur doit croire à un jeu sorti d'un studio indé sérieux. Profondeur de simulation d'abord, interface aboutie ensuite, jamais l'inverse.

Périmètre : solo, hors ligne, sauvegardes locales, pas de monétisation, pas de Steamworks pour l'instant. Phase 2 du projet (plus tard) : une structure esport multi-jeux (Rocket League, League of Legends, VALORANT, Dota 2). L'architecture doit la permettre dès maintenant, mais tu n'implémentes que Counter-Strike.

## Équipe et outils

- **Toi (Claude Code)** : architecture, code, données, recherche, coordination.
- **Sous-agents** (créés en phase 3 dans `.claude/agents/`) : `historien` (recherche et sourcing), `ingenieur-donnees` (schéma, ingestion, validateurs), `designer-simulation` (systèmes et équilibrage), `designer-ui` (écrans, UI Toolkit), `critique-qa` (relit et teste sans avoir participé à la production ; son rôle est de trouver ce qui ne va pas).
- **Unity 6** (URP, UI Toolkit), piloté par le plugin officiel Unity pour Claude Code (skills `/unity:*`) et la Unity CLI.
- **Higgsfield** (CLI + skills, ou MCP) : direction artistique, maquettes UI, icônes, logos d'équipes fictives, portraits de joueurs fictifs, musique, sons, plus tard trailer. Crédits payants : voir les règles de budget.
- **Meshy** (MCP) : uniquement si une vue 3D est validée en phase 2 ou 6.
- **WebSearch / WebFetch** pour la recherche. **Claude in Chrome** uniquement avec mon accord explicite, pour lire une page que WebFetch ne sait pas lire ; jamais pour extraire des données en masse.

## Phase 0 — Outils et découverte (autonome)

1. Vérifie git, git-lfs, Node.js, Python 3, Unity CLI (`unity --version`, `unity doctor`), plugin Unity (liste des skills `/unity:`), Higgsfield, Meshy, Chrome (`/chrome`). Installe ce qui manque avec winget, npm ou pip sans me demander. Création de compte, paiement ou clé API : regroupe tout dans un seul message.
2. Découvre les capacités réelles : skills Unity disponibles, modèles Higgsfield par type (image, vidéo, audio, voix), soldes de crédits Higgsfield et Meshy, présence de `LPDB_API_KEY`.
3. Consigne tout dans `Docs/TOOLS.md`. Ne me signale que les vrais blocages.

## Phase 1 — Recherche (autonome, persistante, sourcée)

Chaque fait noté porte sa source (URL + date de consultation). Tout va dans `Research/`. Ce qui reste incertain va dans `Research/questions-ouvertes.md`.

1.1 **Le genre.** Décortique Football Manager : boucles de jeu, écrans, attributs visibles et cachés, personnalité, moral, dynamique de vestiaire, promesses, transferts en chaîne, scouting, staff, presse, finances, moteur de match et consignes → `Research/genre/football-manager.md`. Étudie les managers esport existants, en priorité Esports Manager 2026 et ShotCaller 26 : mécaniques, vue de match, ce que tests et avis Steam louent et reprochent → `Research/genre/concurrents.md`. Termine par trois listes : ce qu'on reprend, ce qu'on fait mieux, ce qu'on évite.

1.2 **L'histoire de Counter-Strike, 1999 → aujourd'hui, par ère.** Découpage proposé, à affiner : 1999-2003 (bêtas, 1.x, scène LAN), 2003-2008, 2008-2012 (1.6 et Source, crise de la scène), 2012-2015 (CS:GO, premiers Majors), 2015-2020 (ligues et partenariats), 2020-2023, 2023 → aujourd'hui (CS2). Pour chaque ère : versions du jeu et changements de gameplay, tournois majeurs et calendrier type, cashprizes et salaires (ordres de grandeur), structures (clans → organisations, coachs, analystes, préparateurs mentaux, académies), méta (exécutions, utilitaires, apparition des rôles AWPer, IGL, entry, support, lurker), équipes et joueurs dominants, transferts marquants, audiences, sponsors, règles de Valve et des organisateurs → `Research/histoire/<ère>.md` et `Research/histoire/chronologie.md`.

1.3 **Les sources de données.** Liste et évalue chaque source (couverture, fiabilité, licence, conditions d'accès) en respectant la section « Collecte » du CLAUDE.md ci-dessous → `Research/sources.md`.

1.4 **Synthèse** `Research/SYNTHESE.md` : les 15 mécaniques qui feront la profondeur du jeu et les 10 principaux risques (techniques, données, légaux, périmètre).

## Phase 2 — Décisions structurantes, puis STOP

Présente-moi en un seul message court et structuré, avec ta recommandation pour chaque point :

A. **Cadre d'usage et légal.** Rappelle que « Counter-Strike », les noms et logos d'équipes et les cartes officielles sont des marques ou des œuvres de tiers. Propose l'architecture « jeu de base neutre + base de données chargeable » : le jeu de base ne contient aucune marque (cartes originales, équipes fictives) ; un pack de données réelles s'importe depuis `UserData/` dans un format ouvert, comme les bases et packs de logos de Football Manager. Demande-moi l'usage du projet si le paramètre n'est pas rempli.

B. **Piliers de design et périmètre de la première version jouable.** Proposition de départ : début en 1999-2000, une ère jouable sur 2 à 3 saisons, environ 40 équipes et 250 joueurs historiques, Europe + Amérique du Nord, moteur de match round par round.

C. **Représentation des matchs** : trois options (ex. texte commenté + tableau des scores ; radar 2D vu de dessus animé ; hybride avec moments clés), avec coût, risques et recommandation.

D. **Modèle d'évolution du monde** en une page : comment progressent le niveau, la méta, l'économie et les structures.

Attends ma réponse. Si je réponds « choisis », tu tranches, tu documentes dans `Docs/DECISIONS.md` et tu continues.

## Phase 3 — Projet et fondations

3.1 Crée le projet avec le skill `new-unity-project` du plugin Unity (réponses : desktop PC, URP, interface d'abord, pas de monétisation, pas de services en ligne). Vérifie le manifest, laisse-le finir git, packages et premier commit. La racine du dépôt est le projet Unity ; `Research/`, `Docs/`, `Data/` et `Tools/` restent hors de `Assets/`.

3.2 Git LFS pour les binaires (png, psd, wav, ogg, fbx, glb), sérialisation texte, fichiers meta visibles, espace colorimétrique linéaire. Packages uniquement via le skill de gestion de packages. Pas d'Asset Store. Remote GitHub si le paramètre est rempli.

3.3 **Architecture** (Assembly Definitions, espaces de noms `EM.<Module>`) :
- `EM.Sim.Core` (`noEngineReferences: true`) : monde, calendrier, joueurs, équipes, économie, transferts, IA des clubs, interface `IGameModule`. Aucune dépendance Unity. Déterministe : un RNG seedé par sauvegarde.
- `EM.Sim.Games.CounterStrike` : le module CS (règles, économie de round, rôles, cartes, méta par version du jeu). Les futurs jeux seront d'autres modules.
- `EM.Data` : schéma, chargement, validation, compilation de la base.
- `EM.Game` : bootstrap, sauvegarde, services Unity.
- `EM.UI` : écrans en UI Toolkit (UXML/USS).
- `EM.Tests` (EditMode) et un **runner en ligne de commande** (batchmode) qui simule N années sans interface et écrit un rapport.

3.4 Crée l'arborescence (annexe) et le `CLAUDE.md` selon la spécification ci-dessous, en moins de 200 lignes. Le détail va dans `.claude/rules/*.md` (règles ciblées par chemin, ex. `data.md` pour `Data/**`, `sim.md` pour les scripts de simulation) et dans `Docs/`.

3.5 Crée les sous-agents dans `.claude/agents/` et trois skills projet dans `.claude/skills/` :
- `ajouter-entite` : rechercher, sourcer, écrire et valider un joueur, une équipe ou un tournoi ;
- `simuler-periode` : lancer le runner headless et produire le rapport de calibration ;
- `revue-realisme` : le critique compare une période simulée à l'histoire réelle.
Configure un hook qui réinjecte `Docs/STATUS.md` après une compaction du contexte.

3.6 Écris `Docs/GDD.md` (piliers, boucles jour / semaine / saison, écrans, systèmes, évolution du monde, économie, périmètre), `Docs/DATA_SCHEMA.md`, `Docs/BACKLOG.md` (priorisé) et `Docs/STATUS.md` (où on en est, prochaine action). Définis les critères de réussite chiffrés de la calibration (phase 5) dans `Docs/GDD.md`.

## Phase 4 — Base de données historique v0

1. **Schéma versionné** : Player (identité, pseudos successifs, nationalité, date de naissance si publique, rôles, historique d'équipes daté, attributs par date, personnalité, sources) ; Team/Organization (noms successifs, région, rosters datés, staff, finances estimées) ; Tournament/Event (organisateur, dates, format, cashprize, participants, résultats) ; Era/Meta (version du jeu, paramètres de méta) ; WorldParams (courbes d'évolution par année).
2. **Un fichier JSON par entité** dans `Data/`. Chaque champ factuel porte sa source ; chaque estimation est marquée `"estimated": true` avec sa méthode. Rien d'inventé n'est présenté comme un fait.
3. **Validateurs** (script + tests) : références cassées, rosters qui se chevauchent, dates impossibles, champs non sourcés, doublons.
4. Remplis d'abord la période de la première version de façon exhaustive, puis les joueurs et équipes clés de toutes les ères.
5. **Attributs** sur une grille inspirée de Football Manager : techniques (visée, réflexes, contrôle du recul, positionnement, utilitaires, lecture du jeu, communication), mentaux (sang-froid, leadership, discipline, ambition, ego, professionnalisme, adaptabilité), physiques et longévité. Estime-les à partir de faits documentés (palmarès, distinctions, rôles, classements publics) avec une méthode écrite dans `Docs/DECISIONS.md`. Personnalité : seulement à partir de comportements publics documentés ; à défaut, valeurs neutres.

## Phase 5 — Moteur de simulation v0 (headless, avant toute interface)

1. **Monde** : calendrier jour par jour, saisons, tournois historiques planifiés selon l'ère, invitations et qualifications, classements.
2. **Joueurs** : progression, pic de carrière, déclin, adaptation aux changements de version (1.6 → Source → GO → CS2 : transfert partiel des compétences), moral, forme, fatigue, relations, ambitions, envies de départ.
3. **Équipe** : alchimie, hiérarchie (IGL, star, recrue), rôles, ambiance, dynamique de vestiaire.
4. **Match** (module CS) : veto des cartes puis round par round : économie (pistol, eco, force buy, full buy), choix tactiques, duels pondérés par attributs, rôles, forme et pression, utilitaires selon la méta de l'ère, clutchs, moments clés, statistiques. Un match complet se simule en quelques millisecondes en headless.
5. **Consignes du manager**, avant le match et entre les rounds (tactique, économie, rôle, mentalité, timeout, discours). Chaque consigne a une probabilité d'être suivie qui dépend de la discipline et de l'ego du joueur, de son autorité et de sa relation avec le coach et l'IGL, du moral, de l'ambiance, de la pression du score et de la pertinence de la consigne. Refus et applications partielles sont visibles et ont des conséquences (moral, relations, presse). Chaque décision est explicable dans un log lisible.
6. **IA des clubs** : budgets, besoins par rôle, scouting, offres, négociations, remplacement en cascade, recrutement de staff, création et disparition d'organisations selon l'économie de l'ère.
7. **Évolution du monde** : paramètres par année (niveau moyen et plafond, sophistication tactique, cashprizes, salaires, sponsors, audiences, nombre d'organisations pro, taille des staffs), courbes calées sur la recherche. Une méta qui se découvre : un arbre de « technologies tactiques » que les équipes adoptent au fil du temps, plus vite si elles ont analystes et coachs.
8. **Dramas et événements** : événements réels documentés (calendrier historique, changements de version, affaires documentées présentées factuellement) + générateur d'événements fictifs neutres (conflit de rôle, contrat, mal du pays, désaccord avec l'IGL, offre d'un autre club, presse). Jamais de triche, de crime, d'addiction ou d'accusation inventés pour une personne réelle.
9. **Deux modes** : « Histoire » (le monde suit l'histoire réelle tant que le joueur n'intervient pas, puis diverge) et « Libre ».
10. **Calibration** : le runner simule 1999 → aujourd'hui sans intervention, sur plusieurs seeds. Rapport `Docs/Calibration/<date>.md` : dominations par ère comparées à l'histoire, distribution des carrières, inflation des salaires, nombre d'organisations, crédibilité des transferts. Le `critique-qa` relit et liste les écarts. Itère jusqu'à atteindre les critères fixés en phase 3.

## Phase 6 — Direction artistique et interface, puis STOP

1. `ArtDirection/bible.md` : palette, typographie, densité d'information, iconographie, composants, animations, interdits, bloc de style réutilisable pour les prompts Higgsfield.
2. Trois directions d'interface nettement différentes (ex. Football Manager moderne et sombre ; habillage broadcast esport ; poste d'analyste). Pour chacune : trois écrans clés maquettés (accueil et boîte de réception, profil joueur, match live) et six images d'ambiance. Prototype UI Toolkit de l'écran profil joueur dans la direction recommandée.
3. Présente les trois directions avec ta recommandation et l'état de la simulation. Attends. « Choisis » : tu tranches et tu continues.

## Phase 7 — Première version jouable

- **Démarrage** : menu, nouvelle partie (date de départ, mode Histoire ou Libre, reprise d'un club ou création d'une structure), chargement.
- **Écrans** : boîte de réception et actualités, calendrier, effectif, profil joueur (attributs, historique, personnalité, relations, statistiques), tactiques et stratégies par carte, préparation de match, match live (vue choisie en phase 2) avec consignes et timeouts, transferts, scouting et négociation, staff, finances et sponsors, compétitions et classements, histoire du monde.
- **Temps** : continuer, avancer jusqu'au prochain match, notifications ; sauvegarde automatique et manuelle (JSON compressé, versionné).
- **Options** : audio, résolution, plein écran, échelle de l'interface, langue.
- **Menu debug F1** : argent, moral, saut dans le temps, simuler N jours, révéler les attributs cachés, log des décisions de consignes, capture HD.
- **Performance** : 60 fps sur les écrans, aucune action de l'interface au-delà de 200 ms hors avance du temps.

## Phase 8 — Vérification et livraison v0.1

- Tests verts, validateurs de données verts, console sans erreur.
- Une partie complète : départ en 1999 ou 2000, deux saisons jouées, au moins un transfert en cascade et une consigne refusée observés.
- Le `critique-qa` joue et relit, puis écrit `Docs/QA/v0.1.md`.
- Captures dans `Docs/Screenshots/`, comparées à la bible. `CHANGELOG`, `JOURNAL` et `STATUS` à jour, commit, tag `v0.1`.
- Rapport final : état, comment lancer, captures, cinq priorités suivantes, et rappel de relancer Claude Code depuis le dossier du projet pour charger `CLAUDE.md`.

Après la v0.1 : élargir ère par ère jusqu'à aujourd'hui, puis préparer la phase multi-jeux.

## Spécification du CLAUDE.md (à créer en phase 3.4, moins de 200 lignes)

1. **Projet** : pitch, piliers, cible, niveau de qualité, périmètre actuel. Phase en cours : voir `@Docs/STATUS.md`.
2. **Rôles** : toi, chaque sous-agent, Higgsfield, Meshy, Unity.
3. **Autonomie.**
   - Tu agis seul sur : code, scènes via skills et CLI, packages, données, recherche, génération d'assets dans le budget, organisation des fichiers, commits et push sur le dépôt du projet.
   - Tu me demandes : choix créatifs majeurs (portes des phases 2 et 6), usage de Chrome, création de compte, toute dépense hors du budget de crédits, suppression de travail significatif, push forcé, toute question légale.
   - Questions groupées en un seul message, avec ta recommandation et une option « choisis ».
4. **Vérité et sources** : sépare strictement « historique » (sourcé) et « simulé ou estimé » (marqué). N'invente jamais un fait réel. En cas de doute : `"uncertain": true` et une entrée dans `Research/questions-ouvertes.md`.
5. **Collecte de données.**
   - Liquipedia : API uniquement (LiquipediaDB si `LPDB_API_KEY` existe ; sinon API MediaWiki, 1 requête toutes les 2 s au plus, `action=parse` 1 toutes les 30 s au plus). User-Agent identifiant le projet avec un contact, gzip, client HTTP réutilisé, une seule IP, cache local systématique (`Data/_cache/`, ignoré par git), jamais de scraping HTML. Attribution CC-BY-SA 3.0 dans `Data/LICENSES.md` et dans les crédits du jeu.
   - HLTV : aucune extraction automatisée ; lecture ponctuelle seulement.
   - Toute source : URL + date dans le fichier de l'entité.
6. **Règles Unity** : skills du plugin d'abord ; éditeur piloté par la CLI ; packages via le skill de packages ; jamais d'édition manuelle du YAML de scènes ou de prefabs ; interface en UI Toolkit (UXML/USS) ; valeurs de gameplay en ScriptableObjects ou JSON ; Assembly Definitions et espaces de noms `EM.<Module>` ; pas d'Asset Store.
7. **Règles de simulation** : noyau sans Unity, déterministe ; tout paramètre réglable dans des fichiers de configuration, aucun nombre magique ; chaque mécanique a un test et une sortie de log lisible (« pourquoi ce joueur a refusé la consigne »).
8. **Boucle de travail** : plan court → une fonctionnalité à la fois → implémentation → vérification (tests, runner headless, console propre, capture d'écran relue) → commit → `STATUS`, `JOURNAL`, `CHANGELOG`, `BACKLOG` à jour. Le jeu reste toujours compilable et lançable.
9. **Assets** : Higgsfield, puis solution procédurale, puis source libre CC0 ou OFL (demande groupée avec source et licence, stockage dans `Assets/_Project/ThirdParty/`, licence dans `LICENSES.md`). Jamais de logo réel, de visage réel ni de marque générés. Les logos et photos réels ne viennent que de packs importés par l'utilisateur dans `UserData/`. Suivi dans `ArtDirection/assets.md`.
10. **Budget de crédits** : plafond par phase dans `Docs/TOOLS.md` ; chaque génération journalisée (outil, modèle, crédits) ; 2 à 4 variantes au plus, la meilleure gardée ; demande avant de dépasser.
11. **Qualité de l'interface** : lisibilité d'abord (densité Football Manager sans surcharge), cohérence avec la bible, hiérarchie claire, infobulles explicatives, raccourcis clavier, comparaison de joueurs, animations sobres, compteurs animés, 60 fps.
12. **Debug** : menu F1 (voir phase 7).
13. **Journal** : `Docs/JOURNAL.md` horodaté (jalons, problèmes, corrections, générations), honnête : ce qui ne marche pas y est écrit. Décisions au format ADR court dans `Docs/DECISIONS.md`.
14. **Contexte** : en début de session, lis `Docs/STATUS.md` ; en fin de session ou avant une compaction, mets-le à jour. Garde ce fichier sous 200 lignes ; le détail vit dans `.claude/rules/` et `Docs/`.
15. **Conflits** : quand deux règles se contredisent, la plus stricte s'applique.

## Annexe — Arborescence

```
EsportManager/                 racine = projet Unity + dépôt git
├─ CLAUDE.md
├─ PROMPT_MAITRE.md
├─ .claude/        settings.json · agents/ · skills/ · rules/
├─ Docs/           GDD.md · BACKLOG.md · STATUS.md · DECISIONS.md · JOURNAL.md · CHANGELOG.md
│                  TOOLS.md · DATA_SCHEMA.md · Calibration/ · QA/ · Screenshots/
├─ Research/       SYNTHESE.md · sources.md · questions-ouvertes.md · genre/ · histoire/
├─ Data/           players/ · teams/ · tournaments/ · eras/ · world/ · LICENSES.md · _cache/ (ignoré)
├─ Tools/          ingestion/ · validators/ · runner/
├─ ArtDirection/   bible.md · assets.md · moodboard/ · ui-directions/ · logo/
├─ UserData/       packs réels importés par l'utilisateur (ignoré par git)
└─ Assets/_Project/
   ├─ Scripts/     Sim/Core · Sim/Games/CounterStrike · Data · Game · UI · DebugTools · Editor
   ├─ UI/          UXML · USS · thèmes
   ├─ Art/ · Audio/ · Data/ · Settings/ · ThirdParty/
   ├─ Scenes/      Boot · MainMenu · Game
   └─ Tests/       EditMode/
```
