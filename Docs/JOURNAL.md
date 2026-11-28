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
