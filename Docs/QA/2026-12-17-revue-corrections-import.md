# QA 20 : relecture des corrections QA 19 (import vers `Data/`, ADR-046 et sa précision du 2026-12-17)

Changement relu : non commité (base 14a21c2), `git diff HEAD` et les trois fichiers non suivis. Tout a tourné sur des copies : `scratchpad/qa20r` (copie de relecture, mutations, sondes) et `scratchpad/qa20r-sim` (simulation d'un import réel). Aucune requête réseau. Le dépôt, `Data/` et le cache réel n'ont pas changé : `git status --porcelain`, les empreintes SHA-256 de `Data/` (35 fichiers) et celles de `Data/_cache/` (12 fichiers) sont identiques avant et après.

## Vérifications relancées

| Vérification | Résultat |
|---|---|
| `dotnet build --no-incremental` ingestion (tests) et SimHarness (tests) ; build validators, ingestion, runner, migrations | 0 avertissement, 0 erreur |
| `dotnet test Tools/ingestion/EM.Ingestion.Tests` | 506 verts |
| `dotnet test Tools/SimHarness/EM.Sim.Tests` | 658 verts |
| `Tools/validators` sur la copie et sur le `Data/` réel (`--root D:/JEUX/CLAUDE`, lecture seule) | code 0, résumé « 0 erreur(s) de licences ou d'import en cours » |
| `--import "BLAST/Major/2025/Austin" --out <hors dépôt>` sur la copie du cache réel | code 1, 31 refus « page d'équipe absente du cache », dossier non créé |
| Tests EditMode dans Unity, console | **non vérifiés** (lancer l'éditeur écrirait dans `Library/` du dépôt) |

## Simulation du premier import réel (copie `qa20r-sim`, cache réel remplacé par des pages fictives)

Tournoi « Coupe Fictive Alpha » (S-Tier, Major, 2025-03-03 au 2025-03-09) ; quatre équipes : « eu », « na », « eu » dissoute le 2026-01-01, « asia » (sans correspondance). Puis « Coupe Fictive Beta » (2026-12-14 au 2026-12-16). Après chaque étape : `Tools/validators`, les 506 tests d'ingestion et les 658 de SimHarness, **sur ce `Data/` qui contient des entités réelles**.

| Étape | Résultat de l'import | validators | ingestion | SimHarness |
|---|---|---|---|---|
| s1 : premier import, jour 2026-12-15 | 3 structures, 1 tournoi (Equipe Quatre par nom), licences, date d'état | 0 | 506/506 | 658/658 |
| s2 : réimport d'Alpha le 2026-12-16 (révisions identiques) | seuls licences et date d'état modifiées ; fiches gardées (« consulté le 2026-12-15 ») | 0 | 506/506 | 658/658 |
| s3 : Beta le 2026-12-16, fin le jour même | écrit sans résultats | 0 | 506/506 | 658/658 |
| s4 : le 2026-12-18, Alpha puis Beta | Alpha refusé (« Beta fini le 2026-12-16 et écrit sans résultats ; relance --import … ») ; Beta écrit avec résultats | 0 | 506/506 | 658/658 |
| s6 : arrêt brutal simulé au 2e remplacement (licences écrites, date d'état non) | journal laissé | **1** (« un import a été interrompu ») | `--import --out` refusé (code 1) | 658/658 (le chargement ne voit pas le journal) |
| s6 bis : `--import "Coupe Fictive Beta" --apply` en ligne de commande | « Reprise : … Data/ restauré (1 fichier(s) remis en l'état) », puis import, code 0, journal retiré | 0 | 506/506 | 658/658 |
| s7 : verrou réel tenu par un autre processus (PowerShell, `FileShare.Read`) sur `etat-cs.json`, `--apply` en ligne de commande | code 1, « Échec pendant l'écriture … UnauthorizedAccessException à l'étape « remplacement:Data/world/data-state/etat-cs.json » », écrits, restaurés, « Data/ est comme avant » ; empreinte de `Data/` identique, aucun `.tmp`, validators 0 | 0 | | |
| runner `--from 2026-01-05 --years 1` | code 0, signale la date d'état sans refuser | | | |

Conclusion : `Data/` reste valide à chaque étape terminée ; l'état intermédiaire d'une promotion interrompue est refusé par les validateurs et défait par la relance de `--apply`. Les tests ne dépendent plus du contenu réel de `Data/`.

## État de chaque constat de la QA 19

| Constat | Verdict | Preuve |
|---|---|---|
| B1 | **corrigé** | s6, s6 bis et s7 ci-dessus ; tests `ImportPromotionTests` (échec et arrêt à chaque étape). Restes : mineurs m-b, m-c, m-f, m-h, m-k ; mutations Q1, Q6, Q10 survivantes |
| B2 | **corrigé** | simulation complète : 506 et 658 verts sur un `Data/` réel simulé |
| I1 | **corrigé** | test `ARealFicheWithoutALiquipediaIdentifier…` ; joueurs et staff non testés (mutation Q4 survivante) |
| I2 | **corrigé en partie** | s4 (tournoi fini sans résultats), révision comparée par l'`oldid` (tests main, sub, préfixe 7/71). Nouveau constat important I-A (blocage sans issue) ; mutations Q2, Q3, Q8, Q9 survivantes |
| I3 | corrigé | tests Qualifier, Showmatch, Misc refusés ; S-Tier, Major, Qualifier rangé dans `major-qualifier` |
| I4 | corrigé | tests « ? » et « bientot » (pas de fiche, résultat par nom) ; refus total si la fiche est dans l'index |
| I5 | corrigé en partie | entrée `major-qualifier` ajoutée, mais c'est une hypothèse (`uncertain`, `Research/questions-ouvertes.md` I2) ; reste m-e |
| I6 | corrigé d'après le journal de l'implémenteur (non rejoué ici, plafond de 10 mutations) | tests nommés lus : M2 `AFileOfARealFicheOfAnotherTitle…`, M6 `AnIndexedTournamentWhosePageChangedRevision…`, M7 tests `ValidatorCli`, M9, M10, M11 (assertion exacte et « aucun dossier de travail ») |
| m1 | **corrigé en partie** | `\\?\` et jonction refusés ; contournements restants (m-a) |
| m2 | corrigé | `ImportMap.Validate` en `OrdinalIgnoreCase`, test |
| m3 | corrigé | provenances de bloc, ligne vers fichier supprimé, résumé ; reste m-d |
| m4 | corrigé | `RunLock` dans `RunImport`, test |
| m5 | corrigé | paragraphe « Précision du 2026-12-17 » de l'ADR-046 |
| m6 | corrigé | `TiersAreRangedByTheImportMap` (A-Tier vers Tier 1), `ASecondTitleWithTheSameSlug…` ; nouveau test mort (m-g) |
| m7 | **non fait** | Unity non lancé ; `.meta` écrit à la main |
| m8 | corrigé | `sourceTier`, `sourcePublisherTier`, `sourceTierType`, `sourceRegion` ; plus aucun ancien nom dans `Assets/`, `Tools/`, `Data/` |

## Bloquants

Aucun.

## Importants

### I-A. Une sous-page citée par un tournoi de l'index qui est renommée ou supprimée bloque tous les imports, y compris le réimport de ce tournoi
- Fichier : `Tools/ingestion/Importer.cs:252-258`. Chaque page citée par les sources des fiches de l'index passe par `CheckedPage`, y compris les sous-pages du tournoi qu'on réimporte, alors que ce tournoi est régénéré depuis ses pages actuelles (la comparaison des révisions, `:299-301`, l'exclut, elle).
- Preuve : sonde `P_D1_ReimportingATournamentWhoseSubPageWasRenamedIsPossible` (`qa20r/Tools/ingestion/EM.Ingestion.Tests/Qa20rProbes.cs`) et étape S5 de la simulation. La page d'Alpha cite désormais `#Grande Finale`, et l'ancienne sous-page « …/Finale » est suivie par `--refresh` vers sa cible (alias). Le réimport d'Alpha et l'import de Beta sont refusés : « page citée par une fiche de Data/ « Coupe Fictive Alpha/Finale » renommée en « Coupe Fictive Alpha/Grande Finale » : aucun renommage automatique (ADR-046) ». Aucune commande de l'outil ne débloque : il faut éditer `Data/` à la main. Une sous-page supprimée donne le même blocage.
- L'échec est fermé (rien de faux n'est écrit), mais l'outil reste coincé.
- Correction :
  1. dans la boucle des pages citées, ignorer les sources du tournoi importé (`mainTitle`), qui sont remplacées par `results.PagesRead` ;
  2. pour un autre tournoi de l'index, garder le refus avec la commande « relance --import "<tournoi>" --apply », qui doit alors passer ;
  3. test : la sonde P_D1, et sa variante « sous-page notée manquante ».

### I-B. Neuf mutations sur dix des nouvelles gardes survivent à la suite de tests
Détail dans le tableau des mutations. Chaque survivante sauf Q9 est tuée par une sonde de `Qa20rProbes.cs` : ce sont les tests qui manquent. Les gardes touchées sont la reprise d'un journal terminé, les bornes et les sources de l'I2, les joueurs et le staff de l'I1, les chemins illisibles, et les messages et le code de sortie de la reprise. Correction : reprendre les sondes P_Q1 à P_Q10 dans `ImportQa19Tests.cs`, et ajouter un test de `--teams` qui vérifie que la requête légère porte les sous-pages des tournois de l'index (Q9).

## Mineurs

- **m-a. `--out` contourne encore la garde du dépôt** (`Importer.cs:109-152`). Les trois chemins ci-dessous visent tous `qa20r-sim\Assets\…` :
  - `\\.\D:\…` : code 0, essai à blanc complet écrit dans le projet (`Data/`, marqueur) ;
  - `\\localhost\D$\…` : code 0, même effet ;
  - `\\?\UNC\localhost\D$\…` : copie partielle de `Data/` écrite dans le projet, puis `ArgumentException`.

  Correction : exiger que `--out` résolu soit sous `Path.GetTempPath()`, ou refuser tout chemin qui ne commence pas par `<lettre>:\` après résolution. Ajouter les deux formes aux tests.
- **m-b. Chemins du journal non contrôlés** (`Importer.cs:801-806`, `PathOf` `:657`). Preuve : un journal `F|../qa20r-victime.txt|-` puis `START`, et la relance de `--apply` supprime un fichier hors de `Data/` (« supprimé (créé par l'import interrompu) : ../qa20r-victime.txt »). Le journal est écrit par l'outil lui-même, d'où le classement en mineur. Correction : refuser une ligne dont le chemin ne commence pas par `Data/`, contient `..`, ou dont la sauvegarde n'est pas un nom simple `bN.bak` ; journal illisible : refus, sans suppression.
- **m-c. Durabilité** (`Importer.cs:683`, `:726-727`, `:735-736`, `:703`). Aucune écriture n'est vidée sur disque (`Flush(true)` ou `WriteThrough`). Après une coupure de courant, un `journal.txt` vide (renommage journalisé avant les données) est lu comme « interrompu avant la première écriture » : sauvegardes supprimées (`:786-790`) alors que des fichiers ont pu être remplacés. Correction : vider sauvegardes et journal avant `START` ; un dossier qui contient des `.bak` sans journal lisible est signalé, pas supprimé.
- **m-d. La liste des licences ne contrôle pas le contenu des lignes** (`LicenseList.cs:155-173`). Preuve : la ligne d'`equipe-un.json` passée à « révision 99, consulté le 2001-01-01 » laisse `Tools/validators` à 0. Correction : comparer le bloc à celui que produit `TryUpdate(text, Scan(root))` (erreur « bloc périmé »).
- **m-e. Rangement des qualifications (reste de l'I5)** (`Data/world/import-maps/liquipedia-cs.json:7-20`). L'entrée S-Tier, Major, Qualifier est une hypothèse ; une page de RMR ou de MRQ en S-Tier, éditeur Major et **sans** type irait dans `major` (« Counter-Strike Major », nom `Sourced`). C'est sans effet sur le premier import (Austin, S-Tier, Major, sans type, vérifié dans le cache). Correction : faire l'essai borné de `Research/questions-ouvertes.md` I2 avant d'importer toute autre page S-Tier à éditeur Major.
- **m-f. Seul `--apply` et `--out` voient le journal.** `--teams` (`ImportCommands.cs:92-100`) construit l'index depuis un `Data/` à moitié promu et enverrait des requêtes pour des fiches qui seront défaites. `GameDataCatalog.Load` (jeu, `DataFilesTests`) ne le signale pas : 658 verts pendant l'étape s6. Correction : `--teams` refuse tant que `Data/.import-en-cours` existe.
- **m-g. Assertion morte** : `ImportQa19Tests.cs:118` et `:135`, `steps` n'est jamais rempli. À retirer, ou à remplir par le crochet.
- **m-h. La restauration laisse les dossiers créés** (`Importer.cs:733` crée `Data/tournaments/` ; `Restore` ne supprime que des fichiers). « Data/ est comme avant » est vrai fichier par fichier, mais pas dossier par dossier. Sans effet sur git ni sur le chargement.
- **m-i. m7 toujours ouvert.**
  - `EM.Data` (assembly d'exécution du jeu) n'a été compilé ni testé dans Unity.
  - `ValidatorCli.cs.meta` est écrit à la main (GUID unique vérifié, format court).
  - `ValidatorCli`, outil en ligne de commande, entre dans l'assembly d'exécution : on peut l'accepter, mais il faut le noter dans `ARCHITECTURE.md`.
- **m-j. `.gitignore`** ne contient pas `Data/.import-en-cours/` : à ajouter par la session principale. Le hook de commit refuse déjà, par `Tools/validators`.
- **m-k. Messages de reprise** (`Importer.cs:786-797`). « journal supprimé » s'affiche même si `TryDelete` échoue en silence ; la relance suivante le retrouve, sans dommage.
- Hors périmètre, à noter : les validateurs acceptent un résultat d'une structure dissoute **après** sa date de dissolution (simulation : « Equipe Trois », dissoute le 2026-01-01, classée dans Beta en décembre 2026).

## Rangement de `ImportMap` et ADR-041

Le rangement est cohérent avec l'ADR-041 :
- S-Tier, Major et sans type vont dans `major` (« Counter-Strike Major », `Sourced`) ;
- S-Tier hors Major et A-Tier vont dans `tier1-circuit` (« Circuit Tier 1 », `Design`) ;
- B-Tier et C-Tier vont dans `tier2-circuit` (« ESL Challenger League et autres circuits Tier 2-3 », `Design`, qui dit regrouper d'autres organisateurs) ;
- `major-qualifier` porte « Regional Major Rankings (RMR) » dans `moderne-2023` et « Major Regional Qualifiers (MRQ) » dans `moderne-2025-mrq`, et il est absent de `moderne-2025-vrs` : après le 2026-06-11, `EcosystemProblem` refuse un tournoi rangé là, ce qui est juste ;
- le nom vient de l'écosystème en vigueur à la date du tournoi, jamais d'un `if (année)`.

Seule réserve : l'entrée Qualifier repose sur une hypothèse (m-e). Les noms de champs génériques (m8) et la casse ignorée des deux côtés (m2) sont alignés. `Docs/DATA_SCHEMA.md` et `Docs/TOOLS.md` suivent.

## Mutations (10, copie `qa20r`, sources restaurées, empreintes vérifiées)

| N° | Mutation | Suite complète | Test qui manque (sonde qui tue) |
|---|---|---|---|
| Q1 | `Importer.cs:793` : journal terminé (`DONE`) traité comme inachevé (import complet défait) | **survivante** | journal `DONE` laissé en place : la relance le retire sans rien restaurer (P_Q1, tuée) |
| Q2 | `:310` : `EndDate < stateDate` devient `<=` | **survivante** | un tournoi de l'index qui finit le jour du nouvel état, sans résultats, ne bloque pas un autre import (P_Q2, tuée) |
| Q3 | `:305` : source illisible d'un tournoi de l'index, constat au lieu de refus | **survivante** | source sans `oldid` analysable : refus (P_Q3, tuée) |
| Q4 | `ImportIds.cs:136-137` : joueurs et staff réels absents de `UnindexedReal` | **survivante** | `ImportIndex.Build` liste « joueur … » et « staff … » (P_Q4, tuée) |
| Q5 | `Importer.cs:120` : chemin illisible compté hors du projet | **survivante** | `IsInsideProject(root, "a\0b")` vaut vrai (P_Q5, tuée) |
| Q6 | `ImportCommands.cs:229` : message d'erreur inattendue sans regarder le journal | **survivante** | journal verrouillé à la relance : le message dit « interrompue », jamais « rien écrit » (P_Q6, tuée) |
| Q7 | `Importer.cs:750` : `.tmp` non supprimé à la restauration | tuée | `ALockedStateFileGivesTheExactMessageWhatWasWrittenAndRestored` |
| Q8 | `Importer.cs:256` : page citée seulement présente (redirection, renommage et page manquante admis) | **survivante** | sous-page citée devenue redirection : refus (P_Q8, tuée) |
| Q9 | `ImportCommands.cs:100` : `--teams` sans les pages citées | **survivante** | test de `--teams` (faux serveur) : la requête légère porte « <tournoi>/Finale » ; pas de sonde écrite |
| Q10 | `ImportCommands.cs:238` : branche « restauration incomplète » retirée (code 0 au lieu de 1) | **survivante** | relance en ligne de commande avec un fichier toujours tenu : code 1 et « Restauration incomplète » (P_Q10, tuée) |

Bilan : 1 tuée, 9 survivantes avec la suite actuelle ; 8 sur 9 sont tuées par les sondes `Qa20rProbes.cs`. Journaux : `qa20r-mutations.log` (suite complète) et `qa20r-mutations-sondes.log` (sondes).

## Fichiers de la relecture (scratchpad)

- `qa20r/Tools/ingestion/EM.Ingestion.Tests/Qa20rProbes.cs` : sondes, dont P_D1, qui échoue sur la base et confirme I-A.
- `qa20r-sim/Tools/ingestion/EM.Ingestion.Tests/Qa20rSim.cs` : étapes de la simulation ; journal `qa20r-sim-steps.log`.
- `qa20r-sim-val-*.txt`, `qa20r-sim-ing-*.txt`, `qa20r-sim-simh-*.txt` : validators et tests à chaque étape.
- `qa20r-mutate.py` : script des mutations.
- Note : au début de cette relecture, `scratchpad/qa20-status-avant.txt` (fichier de travail de l'implémenteur) a été réécrit par mon propre relevé de `git status`. Son contenu est le même état du dépôt.
