# STATUS

Mise à jour : 2026-11-29, fin de la phase 3, puis revue de la phase 3.

## Où on en est

- **Phase 0 (outils)** : terminée (`Docs/TOOLS.md`). Unity 6.3 LTS (6000.3.29f1) installé dans `D:\Unity\Editors`, licence Unity Personal active, conditions de l'éditeur acceptées.
- **Phase 1 (recherche)** : en partie. Faits : Football Manager, concurrents, ère 1999-2003, patchs et économie, accès au Major. Manquent : six ères, sources, chronologie, synthèse.
- **Phase 2 (décisions)** : franchie (porte : ADR-023 ; décisions de la phase : ADR-012 à 026).
- **Phase 3 (projet et fondations)** : terminée le 2026-11-29 (ADR-027 à 029).
  - Projet Unity à la racine du dépôt : URP, PC de bureau, sans service en ligne du projet (packages et télémétrie du modèle URP à revoir : revue A3, A4) ; Newtonsoft 3.2.2 et Test Framework 1.6.0.
  - Huit assemblies qui compilent : `EM.Sim.Core`, `EM.Sim.Games.CounterStrike`, `EM.Data`, `EM.Tests.EditMode`, et, vides, `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` (Editor seulement). Dossiers `Assets/_Project/UI/` (UXML, USS, Themes), `Art/`, `Audio/`, `Data/`, `ThirdParty/`.
  - Scènes vides `Boot`, `MainMenu`, `Game`, dans cet ordre dans les paramètres de build ; scène d'exemple retirée (son profil de volume reste, utilisé par les assets URP).
  - Runner headless `Tools/runner` : charge `Data/`, parcourt le calendrier, écrit `Docs/Calibration/<date>-<sujet>.md` ; aucune saison simulée avant le moteur de la phase 5.
  - 60 tests verts dans Unity (EditMode) et hors Unity.
  - `CLAUDE.md`, `.claude/rules/`, cinq sous-agents, trois skills, hook qui réinjecte ce fichier après une compaction ; `GDD.md`, `DATA_SCHEMA.md`, `BACKLOG.md`, `JOURNAL.md`, `CHANGELOG.md`.
  - Git : LFS, remote `origin`, branche `main`. Le dépôt GitHub `Milooze/Esport-Manager` est **public**, par choix de l'utilisateur : rien de privé ni de tiers n'y va (`UserData/` et « Screen inspiration » restent ignorés). Depuis la revue, les commits de ce dépôt utilisent l'adresse noreply de GitHub ; les trois premiers commits publiés gardent l'adresse personnelle (ADR-031).
- **Revue de la phase 3** (2026-11-29, `Docs/QA/2026-11-29-revue-phase-3.md`, ADR-030) : 45 constats, 31 confirmés. Corrigés : documents, règles, agents, skills, `.gitignore`, garde-fou `.claude/hooks/garde-sources.sh`. Reportés : réglages Unity (packages, Player Settings, télémétrie) et provenance imposée au chargement. Questions Q18 à Q21 tranchées (ADR-031).

## Prochaine action

1. Utilisateur : activer « Keep my email private » dans GitHub > Settings > Emails (ADR-031).
2. Session de réglages Unity et de provenance (revue A3, A4, A8, C2 ; ADR-030).
3. Phase 4 (`Docs/BACKLOG.md`, P0) : schéma version 1 (les sept types de `DATA_SCHEMA.md`), types C#, tests ; validateurs `Tools/validators/`, provenance imposée comprise ; ingestion Liquipedia par l'API MediaWiki : l'utilisateur définit `EM_LIQUIPEDIA_CONTACT` et relit les conditions de l'API avant.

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
