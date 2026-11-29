# JOURNAL

Horodaté, honnête : ce qui ne marche pas y est écrit. Le plus récent en bas.

## 2026-11-27
- Phase 0 : outils installés et vérifiés (`Docs/TOOLS.md`). Recherche de la phase 1 interrompue deux fois par la limite d'usage (ADR-011) ; trois fichiers conservés.
- Directive « game design et direction artistique » : deux modes de carrière, pyramide, économie round par round, 58 tests verts hors Unity.

## 2026-11-28
- Phase 2 franchie (ADR-012 à 024). Recherche bornée « patchs et économie » (61 requêtes pour un plafond de 60). ADR-025 (plafond du compteur de défaites), 60 tests verts.
- Phase 3, session dédiée :
  - `unity install-path` réglé sur `D:\Unity\Editors` dans un onglet du Terminal et vérifié dans le même onglet ; Unity 6.3 LTS (6000.3.29f1) installé (3,9 Go téléchargés dans le cache sur C:).
  - Problème : `unity license activate --personal` a d'abord échoué (« connectez-vous ») alors que `unity auth status` disait connecté ; la première création a échoué (code 198, licence). Corrigé par une nouvelle connexion de l'utilisateur (`unity auth login`), puis licence Personal active.
  - Problème : la CLI refuse un dossier non vide, et un premier essai avait laissé `Logs/` et `Temp/` : création dans un dossier temporaire, puis fusion à la racine (ADR-027). `--path` est obsolète, remplacé par `--output-dir`.
  - Newtonsoft 3.2.2 ajouté par `package add` dans l'éditeur ; les quatre assemblies `EM.*` compilent dans Unity ; 60 tests EditMode verts dans Unity et 60 hors Unity.
  - Git : dépôt local, LFS (`.gitattributes`), remote `origin`. Le dépôt GitHub répond sans authentification, donc il est **public** : push suspendu à l'accord de l'utilisateur. Un passage en privé n'a pas abouti (l'API GitHub indiquait toujours `visibility: public`) ; l'utilisateur a finalement choisi de pousser en public. Premier commit `0cf1a90` poussé sur `main` (connexion par Git Credential Manager dans un onglet du Terminal).
  - `CLAUDE.md`, `.claude/rules/` (data, sim, ui, unity), cinq sous-agents, trois skills, hook de réinjection de `STATUS.md` après compaction, `GDD.md`, `DATA_SCHEMA.md`, `BACKLOG.md`.
  - Non fait faute de budget d'usage (fenêtre de 5 h à plus de 70 %) : scènes `Boot`, `MainMenu`, `Game`, assemblies `EM.Game` et `EM.UI`, runner headless (backlog P0).

## 2026-11-29
- Fin de la phase 3 (backlog P0, points 1 à 3), session lancée par la session principale ; ADR-029.
  - Éditeur ouvert en mode batch depuis un onglet du Terminal (`unity open D:\JEUX\CLAUDE --batchmode --until-ready`), prêt en 21 s, sans problème de licence ; fermé à la fin par `unity close` (fermeture propre).
  - Assemblies `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` : Unity ne compile pas une Assembly Definition sans script, d'où un fichier repère par assembly. Vérifié par `CompilationPipeline` : les quatre DLL existent, `EM.Editor` est absente des assemblies du player, console sans erreur ni avertissement.
  - Scènes `Boot`, `MainMenu`, `Game` créées vides par `script eval` (`EditorSceneManager`), puis inscrites dans cet ordre aux paramètres de build. `SampleScene` supprimée par `AssetDatabase` ; `SampleSceneProfile` gardé, car `PC_RPAsset` et `Mobile_RPAsset` l'utilisent comme profil de volume (vérifié par le GUID et par `AssetDatabase.GetDependencies`). Unity a créé `ProjectSettings/SceneTemplateSettings.json` à la première scène.
  - Runner `Tools/runner` : la première compilation a échoué, car un commentaire XML du `.csproj` contenait `--` ; corrigé. Rapport `Docs/Calibration/2026-11-29-runner.md` produit par la commande du skill : 22 règles, 3 écosystèmes, aucune saison simulée. Les accents s'affichent mal quand la sortie passe par Git Bash, correctement dans PowerShell.
  - En relisant `ARCHITECTURE.md`, deux informations périmées corrigées : 22 règles datées (et non 21) et le plafond du compteur de défaites, déjà codé par ADR-025.
  - Vérifications : 60 tests verts hors Unity et 60 tests EditMode verts dans l'éditeur ; chaque fichier de `Assets/` a son `.meta`. Fenêtre de 5 h à 47 % avant la mise à jour des documents.
