# CHANGELOG

Format : une section par jalon, du plus récent au plus ancien.

## Non publié — phase 3 « Projet et fondations » (2026-11-28)

### Ajouté
- Projet Unity 6.3 LTS (6000.3.29f1) à la racine du dépôt : URP, PC de bureau, espace linéaire, sérialisation texte, meta visibles, sans service en ligne.
- Packages : `com.unity.nuget.newtonsoft-json` 3.2.2, `com.unity.test-framework` 1.6.0, `com.unity.pipeline` 1.0.1, Cinemachine 3.1.8 (modèle et échafaudage de la CLI).
- Git avec Git LFS (png, psd, wav, ogg, fbx, glb et autres binaires), remote `origin`.
- `CLAUDE.md`, règles ciblées `.claude/rules/` (data, sim, ui, unity), sous-agents `historien`, `ingenieur-donnees`, `designer-simulation`, `designer-ui`, `critique-qa`, skills `ajouter-entite`, `simuler-periode`, `revue-realisme`, hook `SessionStart` (compaction) qui réinjecte `Docs/STATUS.md`.
- `Docs/GDD.md` (avec 21 critères de calibration), `Docs/DATA_SCHEMA.md`, `Docs/BACKLOG.md`, `Docs/JOURNAL.md`, ce fichier.

### Vérifié
- 60 tests EditMode verts dans Unity et hors Unity (`dotnet test Tools/SimHarness/EM.Sim.Tests`).

## Phases 0 à 2 (2026-11-27 et 2026-11-28)
- Noyau de simulation en C# pur : deux modes de carrière, pyramide compétitive, économie round par round datée par version (22 règles), trois écosystèmes datés, IGL virtuel, format MR15 ou MR12 et prolongations ; ADR-001 à 026.
