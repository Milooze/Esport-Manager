# STATUS

Mise à jour : 2026-11-28 (nuit), fin de la session « phase 3 ».

## Où on en est

- **Phase 0 (outils)** : terminée (`Docs/TOOLS.md`). Unity 6.3 LTS (6000.3.29f1) installé dans `D:\Unity\Editors`, licence Unity Personal active, conditions de l'éditeur acceptées.
- **Phase 1 (recherche)** : en partie. Faits : Football Manager, concurrents, ère 1999-2003, patchs et économie, accès au Major. Manquent : six ères, sources, chronologie, synthèse.
- **Phase 2 (décisions)** : franchie (ADR-012 à 026).
- **Phase 3 (projet et fondations)** : faite pour l'essentiel le 2026-11-28 (ADR-027).
  - Projet Unity à la racine du dépôt : URP, PC de bureau, sans service en ligne ; Newtonsoft 3.2.2 et Test Framework 1.6.0 ; les quatre assemblies `EM.*` compilent ; 60 tests EditMode verts dans Unity et hors Unity.
  - `CLAUDE.md`, `.claude/rules/` (data, sim, ui, unity), cinq sous-agents, trois skills, hook qui réinjecte ce fichier après une compaction.
  - `Docs/GDD.md` (piliers, boucles, écrans, systèmes, périmètre v0.1, 21 critères de calibration), `DATA_SCHEMA.md`, `BACKLOG.md`, `JOURNAL.md`, `CHANGELOG.md`.
  - Git : LFS, remote `origin`, premier commit `0cf1a90` poussé sur `main` le 2026-11-28. Le dépôt GitHub `Milooze/Esport-Manager` est **public**, par choix de l'utilisateur : rien de privé ni de tiers n'y va (`UserData/` et « Screen inspiration » restent ignorés).

## Prochaine action

1. Relancer Claude Code depuis `D:\JEUX\CLAUDE` pour charger `CLAUDE.md`, les règles, les agents, les skills et le hook.
2. Fin de la phase 3 (backlog P0, points 1 à 3) : scènes `Boot`, `MainMenu`, `Game` ; assemblies `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` ; runner headless minimal.
3. Phase 4 : schéma version 1 (`Player`, `Organization`, `Tournament`, `WorldParams`), validateurs, ingestion Liquipedia (l'utilisateur définit `EM_LIQUIPEDIA_CONTACT` et relit les conditions de l'API avant).

## Commandes utiles

- Tests hors Unity : `dotnet test Tools/SimHarness/EM.Sim.Tests`.
- Ouvrir l'éditeur : `unity open D:\JEUX\CLAUDE` (depuis un onglet du Terminal : la licence est liée à la session de l'utilisateur) ; état : `unity status --project-path D:\JEUX\CLAUDE`.
- Tests dans Unity, éditeur ouvert : `unity command test run --mode EditMode --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli`.

## Pas encore fait

- Scènes du jeu, assemblies `EM.Game` et `EM.UI`, runner headless, menu F1.
- Moteur de round (duels, utilitaires), générateur de joueurs, modèle de joueur complet.
- Noms neutres par défaut des armes et des cartes (ADR-012) ; provenance par valeur des règles datées (toutes `Unverified`).
- Recherche ouverte : E2, E4, E13, E14, E15, P1, P2 (`Research/questions-ouvertes.md`) ; cibles « à sourcer » des critères de calibration.
