# CHANGELOG

Format : une section par jalon, du plus récent au plus ancien.

## Non publié — fin de la phase 3 (2026-11-29)

### Ajouté
- Assemblies `EM.Game`, `EM.UI`, `EM.DebugTools` et `EM.Editor` (plateforme Editor), vides avec un fichier repère chacune ; références conformes à `Docs/memory/ARCHITECTURE.md` (ADR-029).
- Dossiers `Assets/_Project/UI/` (`UXML`, `USS`, `Themes`), `Art/`, `Audio/`, `Data/`, `ThirdParty/`, chacun avec un README qui dit ce qu'il accueille.
- Scènes vides `Boot`, `MainMenu`, `Game`, créées dans l'éditeur et inscrites dans cet ordre aux paramètres de build ; `ProjectSettings/SceneTemplateSettings.json` créé par Unity.
- Runner headless `Tools/runner` (`EM.Runner`, net10.0 sur `EM.Sim`) : options `--from`, `--years`, `--seeds`, `--out`, `--name`, `--date` ; charge `Data/`, parcourt le calendrier, écrit `Docs/Calibration/<date>-<sujet>.md` ; premier rapport `Docs/Calibration/2026-11-29-runner.md`.

### Modifié
- Skill `simuler-periode` : commande réelle du runner, options, codes de sortie et contenu actuel du rapport.
- `Docs/memory/ARCHITECTURE.md` : assemblies, scènes, runner, arborescence ; décompte des règles datées corrigé (22, dont douze patchs de CS:GO) et plafond du compteur de défaites noté comme fait (ADR-025).
- `.gitignore` : projet du runner versionné, ses sorties ignorées.

### Retiré
- Scène d'exemple `SampleScene` du modèle URP. `SampleSceneProfile` reste : c'est le profil de volume des deux assets URP.

### Vérifié
- `dotnet test Tools/SimHarness/EM.Sim.Tests` : 60 tests verts. Unity : compilation sans erreur ni avertissement, 60 tests EditMode verts dans l'éditeur, chaque fichier de `Assets/` a son `.meta`.
- Runner : arguments invalides (code 2), données invalides (rapport et code 1), données illisibles (aucun rapport, code 1), période antérieure aux données, rapports identiques d'une exécution à l'autre hors durée, Markdown contrôlé (tableaux, UTF-8 sans BOM, fins de ligne LF).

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
