# STATUS

Mise à jour : 2026-12-08, règles du projet alignées sur l'ADR-039 (vrais noms dans `Data/`) ; code encore à adapter.

## Où on en est

- **Phase 0 (outils)** : terminée (`Docs/TOOLS.md`). Unity 6.3 LTS (6000.3.29f1) installé dans `D:\Unity\Editors`, licence Unity Personal active, conditions de l'éditeur acceptées.
- **Phase 1 (recherche)** : en partie. Faits : Football Manager, concurrents, ère 1999-2003, patchs et économie, accès au Major. Manquent : six ères, sources, chronologie, synthèse.
- **Phase 2 (décisions)** : franchie (porte : ADR-023 ; décisions de la phase : ADR-012 à 026).
- **Phase 3 (projet et fondations)** : terminée le 2026-11-29 (ADR-027 à 029).
  - Projet Unity à la racine du dépôt : URP, PC de bureau, sans service lié au projet ; Newtonsoft 3.2.2 et Test Framework 1.6.0.
  - Huit assemblies qui compilent : `EM.Sim.Core`, `EM.Sim.Games.CounterStrike`, `EM.Data`, `EM.Tests.EditMode`, et, vides, `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` (Editor seulement). Dossiers `Assets/_Project/UI/` (UXML, USS, Themes), `Art/`, `Audio/`, `Data/`, `ThirdParty/`.
  - Scènes vides `Boot`, `MainMenu`, `Game`, dans cet ordre dans les paramètres de build ; scène d'exemple retirée (son profil de volume reste, utilisé par les assets URP).
  - Runner headless `Tools/runner` : charge `Data/`, parcourt le calendrier, écrit `Docs/Calibration/<date>-<sujet>.md` ; aucune saison simulée avant le moteur de la phase 5.
  - 60 tests verts dans Unity (EditMode) et hors Unity à la fin de la phase ; 87 depuis l'ADR-032.
  - `CLAUDE.md`, `.claude/rules/`, cinq sous-agents, trois skills, hook qui réinjecte ce fichier après une compaction ; `GDD.md`, `DATA_SCHEMA.md`, `BACKLOG.md`, `JOURNAL.md`, `CHANGELOG.md`.
  - Git : LFS, remote `origin`, branche `main`. Le dépôt GitHub `Milooze/Esport-Manager` est **public**, par choix de l'utilisateur : rien de privé ni de tiers n'y va (`UserData/` et « Screen inspiration » restent ignorés). Depuis la revue, les commits de ce dépôt utilisent l'adresse noreply de GitHub ; les trois premiers commits publiés gardent l'adresse personnelle (ADR-031).
- **Revue de la phase 3** (2026-11-29, `Docs/QA/2026-11-29-revue-phase-3.md`, ADR-030) : 45 constats, 31 confirmés. Corrigés : documents, règles, agents, skills, `.gitignore`, garde-fou `.claude/hooks/garde-sources.sh`. Reportés : réglages Unity (packages, Player Settings, télémétrie) et provenance imposée au chargement. Questions Q18 à Q21 tranchées (ADR-031).
- **Réglages Unity et provenance imposée** (2026-11-29, ADR-032) : points A3, A4, A8 et C2 de la revue faits.
  - Packages : cinq retirés (Unity Version Control, Multiplayer Center, module Unity Analytics, Visual Scripting, AI Navigation) ; restent 43 dépendances directes, 10 packages et 33 modules, à élaguer avant le premier build (BACKLOG P1 n°13).
  - Collecte vers Unity : valeur par défaut des diagnostics du moteur à 0 (sans projet Unity Cloud lié, l'éditeur les tenait déjà pour coupés) ; statistiques matérielles (`submitAnalytics`) laissées, faute d'interface dans l'éditeur 6000.3, quelle que soit la licence ; ce qu'un build envoie réellement n'est pas mesuré (BACKLOG P1 n°13).
  - Player Settings : `companyName` `EsportManager` (avec `productName`, dossier des sauvegardes), identifiant `com.esportmanager.game`, fenêtre redimensionnable de 1920 × 1080 en mode fenêtré ; le jeu démarre toujours en plein écran fenêtré à la résolution native (BACKLOG P2 n°7).
  - Provenance : `ProvenanceStatus.Unknown = 0` ; chaque `Validate()` signale une provenance absente ou sans statut, et `GameDataCatalog.Errors` le rapporte ; une énumération ne se lit que par le nom d'une seule valeur ; 87 tests verts dans Unity et hors Unity.
  - Revue adversariale du changement : 27 constats, 22 confirmés et corrigés, 5 réfutés (`Docs/QA/2026-11-29-revue-reglages-provenance.md`).
  - Pièges : `package remove --wait true` répond « the Editor closed the connection » alors que le retrait a eu lieu (vérifier par `package status` et le manifeste). Une revue de huit agents a épuisé la fenêtre de 5 h du plan Pro : pas plus de quatre agents par workflow.

## Prochaine action

### Phase 4 : schéma de données version 1 (2026-12-01, commité)

- Décisions de l'utilisateur : jeu personnel aux vrais noms par pack local, équipe à soi, menu de triche F1 (ADR-033) ; personnalités des vrais joueurs d'après les sources publiques, trait par trait, sinon tirées au hasard dans une bande autour du neutre (ADR-035, ADR-037) ; départ depuis les effectifs actuels (ADR-036) ; note de collectif à la manière de FIFA (ADR-037, conception, recherche `Research/genre/chimie-collective.md`).
- Schéma version 1 (ADR-034, `Docs/DATA_SCHEMA.md`) : lecture stricte (version, clés en double, entiers et dates exacts, champs obligatoirement écrits), dates partielles, origine et préfixes réservés, provenance par bloc et preuve par trait, `Player`, `StaffMember`, `Organization`, `Tournament`, `WorldParams`, `TacticalTechnology`, packs chargés à la demande (fiche fautive écartée sans bloquer), `Tools/migrations`. Relu avant et après le code (`Docs/QA/2026-11-30-revue-conception-schema-v1.md`, relecture du 2026-12-01 corrigée).
- Vérifié : 277 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement, runner sur 3 ans et 5 graines (code 0).
- Validateurs entre fichiers (ADR-038, commité le 2026-12-05) : relus (28 constats, 21 confirmés), corrigés, puis revérifiés ; 366 tests verts hors Unity et dans l'éditeur, console propre, `Tools/validators` code 0 sur `Data/`. Rapport : `Docs/QA/2026-12-05-revue-validateurs.md`. La garde des noms réels reste incomplète (prochaine action n°1).
- `.claude/` aligné sur l'ADR-038 par la session principale le 2026-12-08 : `.claude/rules/data.md` (fiches de pack écartées ou gardées, outil à 0 avant tout commit qui touche `Data/`, garde des noms réels), étape 5 du skill `ajouter-entite`, agent `ingenieur-donnees`. Hook de commit installé le même jour : `.claude/hooks/garde-commit.sh`, déclaré dans `.claude/settings.json` (essai 45 sur 45) ; il ne s'applique qu'aux sessions lancées après l'installation.
- `EM_LIQUIPEDIA_CONTACT` : l'utilisateur ne peut pas la définir ; à l'import, l'agent la définit dans la seule session de l'onglet du Terminal qui lance le script, avec l'adresse que l'utilisateur a donnée, sans l'écrire dans aucun fichier ni dans sa configuration.

## Prochaine action

0. **ADR-039, décidé par l'utilisateur le 2026-12-08, application en attente** : vrais noms dans `Data/`, dépôt public. L'agent n'a pas pu modifier `CLAUDE.md` (refus du contrôle automatique des permissions : assouplissement des règles sur les données réelles). L'utilisateur ou la session principale doit d'abord modifier `CLAUDE.md` (§1, §4, §5, carte du dépôt) et `.claude/rules/data.md` selon l'ADR-039 ; d'ici là, aucun nom réel dans `Data/`. Ensuite : adapter le chargeur et le test des entités fictives, verser le pack `noms-reels` dans `Data/`, créer `Data/LICENSES.md`, et décider avec l'utilisateur du sort du code de la garde. Le cinquième tour ci-dessous est suspendu, puisque l'ADR-039 lui retire son objet.
   - Règles appliquées le 2026-12-08 par la session principale, à la demande de l'utilisateur : `CLAUDE.md` (§1, §4, §5, carte), `.claude/rules/data.md`, agents `critique-qa` et `ingenieur-donnees`, skill `ajouter-entite`. Reste le code : chargeur (règle de l'ADR-034), test `The_public_base_game_holds_only_fictional_entities`, garde des noms réels (l'utilisateur a choisi le 2026-12-08 de la retirer et de la remplacer par un contrôle « rien de privé dans `Data/` » : une entité réelle de `Data/` doit être `Sourced` et ne porter ni personnalité, ni tempérament, ni attributs estimés ; à faire avant de verser le pack, car la garde bloquerait l'outil et le hook), versement du pack `noms-reels`.
1. (Suspendu par l'ADR-039) Garde des noms réels, cinquième tour, avant l'import Liquipedia (restes du quatrième tour : `Docs/QA/2026-12-05-revue-validateurs.md`, dernière section ; 403 tests, outil code 0 avec 8 noms gardés) :
   - parcourir tout l'arbre d'un pack `Real` ou `Names` : un `.json` à la racine, dans un dossier inconnu ou dans un sous-dossier n'est aujourd'hui ni gardé ni compté (premier piège de l'import) ; afficher le nombre de `PackIssues` de chaque pack local ;
   - hook git `pre-commit` versionné (`core.hooksPath`) qui lit l'index au moment du commit : le hook Claude projet lit `git status` avant la commande et laisse passer « écrire dans `Data/` puis commiter » dans une même commande, merge et cherry-pick ;
   - retirer le filtre des formes de carte, d'objet et de module (68 formes tirées des identifiants, dont flash, smoke, scout : jamais gardées), ou le limiter aux cartes ;
   - constat « nom identique » : citer le fichier et le rang de l'entrée quand son id est inconnu du jeu de base (il peut être réel) ;
   - tests des 16 mutations survivantes (champs souples, filtres d'entrée, comptes, pack Custom avec un pack de noms, joueur lié de base vers un joueur de pack écarté, deux packs au même id d'entrée), formes NFD échappées, pseudo hors liste dans le test du vrai `Data/` ;
   - Historique : le nom réel cité autrefois par `Docs/BACKLOG.md` reste dans l'historique publié (depuis 0cf1a90) ; l'utilisateur a choisi de ne pas réécrire l'historique (2026-12-08).
2. Import Liquipedia (P0 n°2) : essai borné de trois pages, puis pack réel daté ; `RatingModel` et méthode d'estimation des attributs avant.
3. Personnalités sourcées des joueurs les plus connus (P0 n°3) ; note de collectif et tirage des traits de fiction (P0 n°4, ADR-037).
4. Utilisateur : activer « Keep my email private » dans GitHub (ADR-031).

## Commandes utiles

- Tests hors Unity : `dotnet test Tools/SimHarness/EM.Sim.Tests`.
- Runner : `dotnet run --project Tools/runner -- --from 2026-01-05 --years 3 --seeds 1-5 --name <sujet>` (aide : `--help`).
- Ouvrir l'éditeur depuis un onglet du Terminal (la licence est liée à la session de l'utilisateur) : `unity open D:\JEUX\CLAUDE --batchmode --until-ready` ; état : `unity status --project-path D:\JEUX\CLAUDE` ; fermer : `unity close D:\JEUX\CLAUDE`.
- Tests dans Unity, éditeur ouvert : `unity command test run --mode editor --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli` (valeurs documentées de `--mode` : editor, playmode, all).
- C# dans l'éditeur ouvert : `unity command script eval --file <fichier.cs> --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli`.

## Pas encore fait

- Contenu des scènes (amorce, `UIDocument`, `PanelSettings`), menu F1 et choix d'inclure `EM.DebugTools` dans les builds publiés (phase 7).
- Moteur de saison, moteur de round (duels, utilitaires), générateur de joueurs, modèle de joueur complet (phase 5).
- Noms neutres par défaut des armes et des cartes (ADR-012 ; avant le premier build distribué, ADR-031) ; provenance par valeur des règles datées (toutes `Unverified`).
- Données non embarquées dans un build (`Docs/BACKLOG.md`, P1 n°12).
- Recherche ouverte : questions non résolues de `Research/questions-ouvertes.md` ; cibles « à sourcer » des critères de calibration.
