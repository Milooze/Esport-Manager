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
- Revue de la phase 3, faite par la session principale de la phase 3 après « Continuer ici » : la carte « Fin de la phase 3 » avait déjà démarré sa session, qui traitait les points P0 1 à 3 dans le même dossier. Pour ne pas mettre deux sessions sur les mêmes fichiers, celle-ci a fait la revue.
  - Workflow de quatre agents en lecture seule (trois critiques QA, un sceptique), sans dotnet ni Unity : 45 constats, 31 confirmés, 8 doublons, 6 réfutés (`Docs/QA/2026-11-29-revue-phase-3.md`, ADR-030).
  - Le hook SessionStart « compact » a fonctionné en réel : la compaction de cette nuit a réinjecté `STATUS.md`.
  - Constat le plus grave : les commits publiés portent l'adresse e-mail personnelle de l'utilisateur (Q18). Autres questions : noms réels publiés (Q19), guide de mise en place publié (Q20), licence du dépôt (Q21).
  - L'autre session avait déjà corrigé le `.gitignore` qui aurait ignoré le projet du runner ; exceptions rendues génériques pour tout `Tools/`.
  - Vérifié après son commit `5be3fbf` : 60 tests verts hors Unity, runner sur 3 ans et 5 graines (code 0).
  - Coût : la fenêtre de 5 h est passée de 5 % à 59 % pendant la revue et le travail de l'autre session. Les réglages Unity (packages, Player Settings, télémétrie) et la provenance imposée au chargement sont reportés à une session neuve, moins coûteuse.
  - C: n'a plus que 4,3 Go libres (8,9 Go le 2026-11-27).
  - Arbitrages de l'utilisateur (ADR-031) : adresse noreply pour la suite, sans réécriture de l'historique ; le dépôt public n'est pas une publication du jeu ; guide de mise en place retiré du dépôt ; tous droits réservés. Identifiant public lu sur l'API GitHub avec son accord.
- Réglages Unity et provenance imposée (revue A3, A4, A8, C2), session lancée par la session principale ; ADR-032.
  - Arrêtée une première fois à 81 % de la fenêtre de 5 h, après A3, A4 et A8, avec `STATUS.md` à jour et l'éditeur fermé ; reprise après la remise à zéro de la fenêtre.
  - Problème : chaque `package remove --wait true` a répondu « the Editor closed the connection without answering ». Le rechargement du domaine coupe la réponse, mais le retrait avait eu lieu (`package status`, manifeste). Le journal de l'éditeur garde trois « Dispatcher is shutting down » du package Pipeline ; la console comptait une erreur, effacée ensuite.
  - A4 : `PlayerSettings.submitAnalytics` n'est pas dans l'API publique de 6000.3 (le premier script d'inspection ne compilait pas). La réflexion et la lecture de l'IL montrent que l'inspecteur ne l'affiche pas, et que la page Diagnostics coupe les diagnostics du moteur par un setter public, sans contrôle de licence. La revue a montré ensuite que cette page n'affiche son menu que pour un projet lié à Unity Cloud, ce que ce projet n'est pas : la valeur 0 est gardée, et l'ADR-032 dit l'écart.
  - C2 : `EcosystemDefinition` n'avait pas de `Validate()` (sa validation vivait dans `PyramidNavigator`), `BuyPolicy` non plus, et `GameDataCatalog` ne validait pas les profils d'achat. Les fixtures sans provenance auraient fait échouer `CareerFactory` et `PyramidNavigator` : elles portent une provenance `Design`.
  - Premières vérifications : 73 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement, runner sur 3 ans et 5 graines (code 0).
  - Revue adversariale (workflow : quatre critiques `critique-qa`, quatre sceptiques) : 27 constats, 22 confirmés, 5 réfutés (`Docs/QA/2026-11-29-revue-reglages-provenance.md`). Le plus grave : une liste de noms (« Sourced, Estimated ») passait la validation, car Newtonsoft la combine en une autre valeur. Corrigés : convertisseur d'énumérations strict, tests de chargement pour les cinq dossiers de `Data/`, NaN refusé dans les autres `Validate()`, textes de l'ADR-032 (licence, diagnostics, chargement).
  - Problème : la revue a consommé environ 2,5 millions de jetons et atteint la limite de la fenêtre de 5 h ; le workflow s'est mis en pause jusqu'à la remise à zéro, puis a relancé trois agents. Un sceptique a fait planter l'éditeur (assertion Mono pendant une réflexion) et l'a rouvert dans l'onglet du Terminal, sans fichier modifié.
  - Après corrections : 87 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement, runner (code 0).
