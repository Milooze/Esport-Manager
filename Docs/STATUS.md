# STATUS

Mise à jour : 2026-11-29, fin de la phase 3.

## Où on en est

- **Phase 0 (outils)** : terminée (`Docs/TOOLS.md`). Unity 6.3 LTS (6000.3.29f1) installé dans `D:\Unity\Editors`, licence Unity Personal active, conditions de l'éditeur acceptées.
- **Phase 1 (recherche)** : en partie. Faits : Football Manager, concurrents, ère 1999-2003, patchs et économie, accès au Major. Manquent : six ères, sources, chronologie, synthèse.
- **Phase 2 (décisions)** : franchie (ADR-012 à 026).
- **Phase 3 (projet et fondations)** : terminée le 2026-11-29 (ADR-027 à 029).
  - Projet Unity à la racine du dépôt : URP, PC de bureau, sans service en ligne ; Newtonsoft 3.2.2 et Test Framework 1.6.0.
  - Huit assemblies qui compilent : `EM.Sim.Core`, `EM.Sim.Games.CounterStrike`, `EM.Data`, `EM.Tests.EditMode`, et, vides, `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` (Editor seulement). Dossiers `Assets/_Project/UI/` (UXML, USS, Themes), `Art/`, `Audio/`, `Data/`, `ThirdParty/`.
  - Scènes vides `Boot`, `MainMenu`, `Game`, dans cet ordre dans les paramètres de build ; scène d'exemple retirée (son profil de volume reste, utilisé par les assets URP).
  - Runner headless `Tools/runner` : charge `Data/`, parcourt le calendrier, écrit `Docs/Calibration/<date>-<sujet>.md` ; aucune saison simulée avant le moteur de la phase 5.
  - 60 tests verts dans Unity (EditMode) et hors Unity.
  - `CLAUDE.md`, `.claude/rules/`, cinq sous-agents, trois skills, hook qui réinjecte ce fichier après une compaction ; `GDD.md`, `DATA_SCHEMA.md`, `BACKLOG.md`, `JOURNAL.md`, `CHANGELOG.md`.
  - Git : LFS, remote `origin`, branche `main`. Le dépôt GitHub `Milooze/Esport-Manager` est **public**, par choix de l'utilisateur : rien de privé ni de tiers n'y va (`UserData/` et « Screen inspiration » restent ignorés).

## Prochaine action

Phase 4 (`Docs/BACKLOG.md`, P0) :
1. Schéma version 1 (`Player`, `Organization`, `Tournament`, `WorldParams`, `TacticalTechnology`), types C#, tests, `DATA_SCHEMA.md`.
2. Validateurs `Tools/validators/`.
3. Ingestion Liquipedia par l'API MediaWiki : l'utilisateur définit `EM_LIQUIPEDIA_CONTACT` et relit les conditions de l'API avant.

## Commandes utiles

- Tests hors Unity : `dotnet test Tools/SimHarness/EM.Sim.Tests`.
- Runner : `dotnet run --project Tools/runner -- --from 2026-01-05 --years 3 --seeds 1-5 --name <sujet>` (aide : `--help`).
- Ouvrir l'éditeur depuis un onglet du Terminal (la licence est liée à la session de l'utilisateur) : `unity open D:\JEUX\CLAUDE --batchmode --until-ready` ; état : `unity status --project-path D:\JEUX\CLAUDE` ; fermer : `unity close D:\JEUX\CLAUDE`.
- Tests dans Unity, éditeur ouvert : `unity command test run --mode editor --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli` (valeurs documentées de `--mode` : editor, playmode, all).
- C# dans l'éditeur ouvert : `unity command script eval --file <fichier.cs> --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli`.

## Pas encore fait

- Contenu des scènes (amorce, `UIDocument`, `PanelSettings`), menu F1 et choix d'inclure `EM.DebugTools` dans les builds publiés (phase 7).
- Moteur de saison, moteur de round (duels, utilitaires), générateur de joueurs, modèle de joueur complet (phase 5).
- Noms neutres par défaut des armes et des cartes (ADR-012) ; provenance par valeur des règles datées (toutes `Unverified`).
- Recherche ouverte : E2, E4, E13, E14, E15, P1, P2 (`Research/questions-ouvertes.md`) ; cibles « à sourcer » des critères de calibration.
