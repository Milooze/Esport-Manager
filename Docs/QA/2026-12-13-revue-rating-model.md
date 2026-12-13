# QA9 : relecture adversariale du RatingModel (ADR-042), 2026-12-13

Objet : changement non commité de `D:/JEUX/CLAUDE` (`git diff HEAD` et fichiers non suivis), comparé à la spec `rating-synthese.md` §2b et au rapport `rating-impl.md`. Le dépôt n'a pas été modifié (`git status --porcelain` identique avant et après). Les mutations et les sondes ont tourné sur la copie `D:/Temp/claude/s/156122588929/scratchpad/qa9` (Scripts, Tests, SimHarness, validators, Data, PROMPT_MAITRE.md), restaurée et revérifiée par `diff -rq` à la fin.

## Vérifications relancées

| Vérification | Résultat |
| --- | --- |
| `dotnet test Tools/SimHarness/EM.Sim.Tests` (dépôt réel) | 567 réussis, 0 échec |
| `dotnet run --project Tools/validators` (dépôt réel) | code 0 ; 0 erreur, 0 avertissement |
| `dotnet build` de `Tools/runner`, `Tools/migrations`, `Tools/validators` | 0 erreur, 0 avertissement |
| Tests EditMode compilés contre la DLL NUnit d'Unity (`Library/PackageCache/com.unity.ext.nunit@d8c07649098d/net40/unity-custom/nunit.framework.dll`, md5 ba6b721c…, NUnit 3.5) | compilation réussie, 0 avertissement |
| Sonde négative (`Is.AnyOf` contre cette DLL) | CS0117 : le contrôle est probant |
| Compilation en assemblies séparées comme les asmdef (Core, CS, Data, Tests) | réussie : aucun accès `internal` d'une assembly à l'autre, que le harnais (Core et Data fusionnés) masquerait |
| Recherche de contraintes absentes de NUnit 3.5 dans le code neuf | seulement `Has.Member` (présent en 3.5) et `StringAssert.Contains` sur des chaînes ; aucun `Is.AnyOf`, aucun `Does.Contain` |
| Profils types de `cs-moderne` balayés au pas de 0,01 (12 clés, R de 1 à 20, Python qui reprend l'algorithme) | 0 profil impossible ; marge la plus faible de l'attribut clé : 0,75 (Sniper+IGL, R = 1,25) ; `Fit` s'arrête en 4 tours au plus |
| Valeurs de contrôle de la spec (R = 15) | AWP du sniper 17,02, leadership 13 ; leadership IGL+support 15,30 ; IGL+sniper 15,35 et AWP 16,02 : conformes |

Conformité à la spec : formules, résolution IGL, `Fit` (terminaison : le signe de l'écart ne change pas et chaque tour coupé fige au moins un attribut, cible atteignable puisque les bornes des attributs pondérés encadrent R), `Typical` (w̄ = moyenne des poids positifs, comme la proposition A), `CheckProfile` sans chiffre, `RoleKey.From`, `LevelInRole` d'un IGL, `RatingModelAt`, message du validateur des doublons, lecture stricte (`validFrom` `[MustBeWritten]`, `Unknown` refusé, liste écrite `null` refusée par `FieldPresence`), écrivain et migrateur : conformes. Aucun `using UnityEngine`, aucune horloge, aucun tirage ; `HashSet` et `Dictionary` ne servent qu'à des recherches. Seules constantes : les tolérances 1e-9. `Data/world/rating-models/cs-moderne.json` est identique à la spec, en `Design` avec source et notes ; la section citée (`Research/genre/football-manager.md`, « Pour le jeu », l. 427-434) et la question ouverte (l. 468) existent.

## Constats

### Bloquant

Aucun.

### Important

**1. `Typical` ne garantit pas un profil que `CheckProfile` accepte, et un seul modèle est contrôlé.**
- Fichiers : `Assets/_Project/Scripts/Sim/Core/Ratings/AttributeBudget.cs:94-118` ; `Assets/_Project/Tests/EditMode/DataFiles/DataFilesTests.cs:132-146`.
- Le respect de la marge de l'attribut clé dépend des poids du modèle. `Validate()` ne l'exige pas, `DataValidator` non plus.
- Preuve : avec la couche IGL de la spec (0,5 / 0,25 / 0,25), le modèle est valide (`Validate()` vide), mais `Typical(Sniper+IGL, 15)` donne Leadership = 13,797 et `CheckProfile` renvoie « attribut clé Leadership trop bas » (sonde P4). Le balayage Python trouve 305 profils impossibles sur 4 560. C'est pour cela que l'implémenteur a dû changer la fixture (écart 1).
- Le seul garde-fou, `Every_typical_profile_of_the_base_game_is_possible`, ne teste que `RatingModelAt("cs", 2026-01-05)`, aux niveaux entiers. Or l'ADR-042 prévoit qu'« une ère antérieure ajoute un fichier daté ». Un tel fichier, avec ce défaut, passerait les tests, les validateurs et le hook de commit. Le profil type d'un joueur réel estimé serait alors déclaré impossible par le contrôle même qui doit le juger.
- Correction :
  - (a) faire parcourir `_catalog.RatingModels` à ce test (et à `Every_resolved_weight_vector…`) ;
  - (b) faire respecter la marge par construction : poser l'attribut clé à au moins R − marge, le figer, puis lancer `Fit` sur les autres ;
  - ou, à défaut de (b), ajouter à `DataValidator` une erreur sans valeur, « modèle de niveau X : profil type impossible pour <clé> », calculée sur une grille de niveaux.

**2. La correspondance entre `LevelAttribute` et les champs de `PlayerRatings` n'est pas testée.**
- Fichier : `Assets/_Project/Scripts/Sim/Core/Ratings/LevelAttribute.cs:60-91`.
- Preuve : la mutation M25 (Aim et Reflexes échangés dans `Get`) survit. Les tests ne lisent que `Awp` et `Leadership` (`An_attribute_vector_copies_only_the_nine_level_attributes`). Les autres passent par `AttributeVector`, par des profils plats ou par une comparaison avant/après qui emploie la même correspondance.
- La fixture `TestPeople.Ratings` a deux paires de valeurs égales (Positioning = Communication = 12, RecoilControl = GameSense = 13 ; sonde P7) : un échange entre elles resterait invisible, même avec un test qui lirait tout.
- Un échange fausserait en silence le niveau de chaque joueur.
- Correction : un test avec neuf valeurs distinctes, qui contrôle `Get`, `Set`, `AttributeVector.From` et `ApplyTo` champ par champ.

**3. Les valeurs du profil type ne sont figées par aucun test.**
- Fichier : `AttributeBudget.cs:110-114`.
- Preuve : la mutation M19 (w̄ calculé sur les neuf attributs au lieu des seuls poids positifs) survit. Sur `cs-moderne`, l'AWP du sniper à R = 15 passe de 17,02 à 17,28.
- Les tests ne vérifient que la forme (AWP du sniper au-dessus de R, AWP du fusilier en dessous, leadership plus haut chez l'IGL) et l'absence de profil impossible. Les valeurs de contrôle de la spec (17,0 ; 13 ; 15,3 ; 16,0) ne sont écrites dans aucun test.
- Correction : figer 2 ou 3 profils types de la fixture `Within(1e-9)`, et les valeurs de contrôle de `cs-moderne` `Within(0.01)`.

### Mineur

**4. Bornes de `Validate()` sans test.**
- Fichier : `Assets/_Project/Scripts/Sim/Core/Ratings/RatingModel.cs:189-190`, 219, 218 et 228.
- Preuves, toutes des mutations survivantes :
  - M12 : marge de l'attribut clé négative admise ;
  - M13 : écart maximal sans borne haute ;
  - M14 : défaut d'un rôle tenu non contrôlé (le défaut d'un rôle voisin n'est pas testé non plus ; seul celui d'un autre rôle l'est) ;
  - M10 : tolérance de somme portée à 1e-3.
- Le code actuel refuse bien tous ces cas : marge −2, écart 19,5 et somme 1 + 1e-6 (sondes P3 et P5).
- Correction : ajouter à `InvalidModels` les cas suivants : marge −1, écart 19,5, `heldRoleDefault` 0, `relatedRoleDefault` 21, somme 1 + 1e-6.

**5. Plancher de `LevelInRole` sans test.**
- Fichier : `Assets/_Project/Scripts/Sim/Core/Ratings/RatingCalculator.cs:160` (écart 3 de l'implémenteur).
- Preuve : la mutation M03 (plancher retiré) survit. Sonde P2 : un profil plat à 2, placé en sniper sans familiarité, vaut 1, et non −1.
- Correction : un cas dans `Familiarity_defaults_follow_the_profile`.

**6. `RatingModelAt` n'est pas testé avec deux modèles datés.**
- Fichier : `Assets/_Project/Scripts/Data/GameDataCatalog.cs:212-213`.
- Preuve : la mutation M23 (`StartsLater` renvoie le plus ancien) survit. Le test ne combine qu'un modèle `null` et un seul modèle daté, et la branche `null` masque l'inversion.
- Le code actuel est juste, mais c'est le cas que l'ADR prévoit : une ère de plus, puis `cs-moderne` qui prend une date.
- Correction : trois modèles (null, 2012, 2023), avec un contrôle en 2015 et en 2024.

**7. `relatedRoles` à `null` passe `Validate()` mais fait planter le calculateur.**
- Fichiers : `RatingModel.cs:193` et `RatingCalculator.cs:47`.
- Preuve (sonde P1) : `Validate()` ne renvoie aucune erreur, puis le constructeur lève `ArgumentNullException` (« Parameter 'collection' ») au lieu de l'`ArgumentException` qui joint les erreurs.
- Ce cas est inaccessible depuis un fichier (`FieldPresence` refuse une liste écrite `null`), mais accessible depuis le code (générateur de la phase 5, tests).
- Correction : « familiarité : rôles voisins manquants » dans `Validate()`, ou `?? new List<PlayerRole>()` dans le constructeur.

**8. Les écarts de comportement ne sont documentés ni dans l'ADR ni dans le schéma.**
- Fichiers : `Docs/memory/DECISIONS.md:364` et `Docs/DATA_SCHEMA.md:215`.
- Trois écarts n'y figurent pas :
  - « rôle tenu » inclut la position que donne la clé, de sorte qu'un joueur sans profil a ses rôles voisins à 8, alors que la spec dit « autre rôle » sans profil ;
  - `LevelInRole` est borné à 1 ;
  - `FamiliarityPenalty` est plafonné à `MaxPenalty` pour f < 1 (`RatingCalculator.cs:141`). Ce dernier écart n'est même pas signalé dans `rating-impl.md`, même s'il reste inaccessible avec des données valides.
- Correction : une phrase dans l'ADR-042 (familiarité) et dans la section `RatingModel` du schéma.

**9. La familiarité n'apparaît ni au journal ni dans une explication.**
- Fichier : `RatingCalculator.cs:107-161`.
- CLAUDE.md §7 demande une sortie lisible au `DecisionLog` pour chaque mécanique. Or ni le défaut retenu (tenu, voisin, autre) ni la pénalité de `LevelInRole` n'apparaissent au journal ou dans un `Explain` : « pourquoi 12 en sniper ? » reste sans réponse. La spec ne le demandait pas pour cette session.
- Correction : un `ExplainInRole` (familiarité lue ou par défaut, origine, pénalité, part IGL), journalisé dans la catégorie « Niveau ».

**10. L'ajout du dossier au migrateur n'est couvert par aucun test.**
- Fichier : `Assets/_Project/Scripts/Data/Migrations/DataMigrator.cs:38`.
- Aucun test ne compare `DataMigrator.DataFolders` à `GameDataCatalog.BaseFolders` (vérifié par recherche ; non muté, plafond de 25 atteint).
- Correction : un test qui exige que chaque dossier de base soit connu du migrateur et de l'écrivain.

**11. Rien n'impose la provenance `Design` d'un modèle de niveau.**
- L'ADR-042 dit « toutes les valeurs sont `Design` ». Pourtant, un `RatingModel` en `Unverified` ou en `Sourced` se charge sans erreur ni avertissement.
- Correction : un contrôle dans `DataValidator` (avertissement ou erreur), ou une phrase dans l'ADR qui l'admet.

**12. Reste à faire avant le commit (pas un défaut du code).**
- `.meta` du dossier `Sim/Core/Ratings/`, de ses 6 fichiers et des 3 nouveaux fichiers de test : à générer par l'éditeur et à commiter.
- Tests EditMode dans Unity : pas encore lancés.
- `STATUS`, `JOURNAL`, `CHANGELOG` et `BACKLOG` : pas encore à jour.
- `Tools/runner/CalibrationReport.cs` ne liste pas encore les modèles de niveau.

## Mutations (25, une à la fois, `dotnet test` complet sur la copie)

| N° | Fichier | Mutation | Verdict | Tests qui échouent, ou test manquant |
| --- | --- | --- | --- | --- |
| M01 | RatingCalculator.cs:59 | attribut clé d'un IGL = celui de sa position | tuée | CheckProfile_flags_each_impossible_profile, The_igl_layer_mixes_position_and_calling |
| M02 | RatingCalculator.cs:139 | dénominateur T au lieu de T − 1 | tuée | Familiarity_defaults_follow_the_profile, The_familiarity_penalty_is_linear_and_capped |
| M03 | RatingCalculator.cs:160 | plancher à 1 de LevelInRole retiré | **survivante** | aucun cas avec niveau − pénalité < 1 (constat 5) |
| M04 | RatingCalculator.cs:156 | pénalité d'appel lue sur la position | tuée | Familiarity_defaults_follow_the_profile |
| M05 | RatingCalculator.cs:188 | position de la clé exclue des rôles tenus | tuée | Familiarity_defaults_follow_the_profile |
| M06 | RatingCalculator.cs:128 | rôle voisin sans rôle voisin tenu | tuée | Familiarity_defaults_follow_the_profile |
| M07 | RatingCalculator.cs:169 | Overall sous la clé par défaut | tuée | Overall_reads_the_snapshot_in_force |
| M08 | RoleKey.cs:44 | principal IGL accepté, sans chercher de secondaire | tuée | The_role_key_follows_the_profile |
| M09 | RoleKey.cs:45-48 | dernier secondaire au lieu du premier | tuée | The_role_key_follows_the_profile |
| M10 | RatingModel.cs:228 | tolérance de somme 1e-9 → 1e-3 | **survivante** | somme 1 + 1e-6 refusée (constat 4) |
| M11 | RatingModel.cs:157 | part IGL = 1 admise | tuée | A_calculator_refuses_an_invalid_model, An_invalid_model_is_refused |
| M12 | RatingModel.cs:219 | marge de l'attribut clé négative admise | **survivante** | cas « marge −1 » (constat 4) |
| M13 | RatingModel.cs:218 | écart maximal sans borne haute | **survivante** | cas « écart 19,5 » (constat 4) |
| M14 | RatingModel.cs:189 | défaut d'un rôle tenu non contrôlé | **survivante** | cas « heldRoleDefault 0 » (constat 4) |
| M15 | RatingModel.cs:284 | attribut clé de poids ≥ 0 admis | tuée | An_invalid_model_is_refused |
| M16 | AttributeBudget.cs:166 | attributs de poids nul décalés | tuée | Fit_never_shifts_a_zero_weight_attribute |
| M17 | AttributeBudget.cs:160 | plancher R − D pour un poids nul | tuée | Fit_never_shifts_a_zero_weight_attribute |
| M18 | AttributeBudget.cs:156 | plafond R + D sans min(20) | tuée | Every_typical_profile…, Fit_reaches_the_target_within_bounds, The_typical_profile… |
| M19 | AttributeBudget.cs:110 | w̄ sur les neuf attributs | **survivante** | valeurs figées du profil type (constat 3) |
| M20 | AttributeBudget.cs:114 | poids nul part de R au lieu de R − tilt | tuée | The_typical_profile_has_the_target_level_and_the_role_shape |
| M21 | AttributeBudget.cs:148 | attribut clé d'un IGL = celui de sa position (CheckProfile) | tuée | CheckProfile_flags_each_impossible_profile |
| M22 | AttributeBudget.cs:61 | Fit limité à deux tours | tuée | 4 tests (Fit_reaches…, Fit_is_deterministic…, The_typical_profile…, Every_typical_profile…) |
| M23 | GameDataCatalog.cs:213 | le modèle le plus ancien en vigueur | **survivante** | deux modèles datés (constat 6) |
| M24 | DataValidator.cs:691 | clé du doublon sans le jeu | tuée | Rating_models_of_different_dates_or_games_are_accepted… |
| M25 | LevelAttribute.cs:62-63 | Aim et Reflexes échangés dans Get | **survivante** | correspondance champ par champ (constat 2) |

Bilan : 25 mutations, 17 tuées, 8 survivantes (M03, M10, M12, M13, M14, M19, M23, M25). Aucune survivante n'est équivalente : chacune change un résultat observable, et le code actuel donne la bonne réponse (sondes P2, P3, P5). Les trois mutations de l'implémenteur (un seul tour de `Fit`, part IGL inversée, `RatingModelPeriods` retiré) n'ont pas été rejouées ; M22 (deux tours) en couvre la première.

Scripts et sorties :
- `D:/Temp/claude/s/156122588929/scratchpad/qa9/mutate.py`
- `D:/Temp/claude/s/156122588929/scratchpad/qa9/mutations.json`
- `D:/Temp/claude/s/156122588929/scratchpad/qa9/probes/QaRatingProbes.cs`
- `D:/Temp/claude/s/156122588929/scratchpad/qa9/probes-out.txt`
- `D:/Temp/claude/s/156122588929/scratchpad/qa9/typical_scan.py`
