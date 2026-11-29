# STATUS

Mise à jour : 2026-11-29, réglages Unity et provenance imposée au chargement (ADR-032).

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

1. Utilisateur : activer « Keep my email private » dans GitHub > Settings > Emails (ADR-031).
2. Phase 4 (`Docs/BACKLOG.md`, P0) : schéma version 1 (les sept types de `DATA_SCHEMA.md`), types C#, tests ; validateurs `Tools/validators/` ; ingestion Liquipedia par l'API MediaWiki : l'utilisateur définit `EM_LIQUIPEDIA_CONTACT` et relit les conditions de l'API avant.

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
