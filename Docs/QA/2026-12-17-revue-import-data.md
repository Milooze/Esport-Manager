# QA 19 : ADR-046, première écriture dans `Data/` (relecture du 2026-12-17)

Changement relu : non commité (git diff HEAD et fichiers non suivis). `ImportMap` et `Data/world/import-maps/liquipedia-cs.json`, `LicenseList`, `--teams`, `--import`, `--apply` (`Tools/ingestion`), `Tools/validators`. Toutes les vérifications ont tourné sur une copie, (copie de travail locale, hors dépôt). Aucune requête réseau. Le dépôt et le cache réel n'ont pas changé : `git status --porcelain` est identique avant et après, et les empreintes SHA-256 de `Data/` et de `Data/_cache/` sont identiques.

## Vérifications relancées

| Vérification | Résultat |
|---|---|
| `dotnet build` ingestion, validators | 0 avertissement, 0 erreur |
| `dotnet test Tools/ingestion/EM.Ingestion.Tests` | 469 verts |
| `dotnet test Tools/SimHarness/EM.Sim.Tests` | 645 verts |
| `Tools/validators` sur le `Data/` réel (binaire de la copie, `--root D:/JEUX/CLAUDE`) | code 0 |
| `--import "BLAST/Major/2025/Austin" --out <hors dépôt>` sur une copie du cache réel | code 1, 31 refus « page d'équipe absente du cache », rien d'écrit (le rapport de l'implémenteur dit 32 lignes : il y en a 31, la page de Vitality est en cache) |
| Validators sur une racine avec un fichier sourcé de liquipedia.net hors de la liste | code 1 |
| GUID des 5 nouveaux `.meta` | chacun unique dans le dépôt ; même format court que `DataState.cs.meta` |
| Tests EditMode dans Unity, console | **non vérifiés** (ni par l'implémenteur ni ici : l'éditeur écrirait dans `Library/` du dépôt) |

Sondes : `qa19i/Tools/ingestion/EM.Ingestion.Tests/Qa19Probes.cs`. Chaque sonde affirme le comportement attendu, donc une sonde en échec confirme un constat. Journaux : `qa19i-probes.log`, `qa19i-probe-p1d.log`, `qa19i-probe-p4.log`, `qa19i-probe-p10.log`, `qa19i-probe-p11.log`, `qa19i-couplage-*.txt`, `qa19i-mutations.log` (même dossier).

## Bloquants

### B1. Un `--apply` interrompu laisse des entités réelles sans date d'état valide, et l'outil affirme le contraire
- Fichiers : `Tools/ingestion/Importer.cs:96-101` (promotion, puis `finally` qui efface le dossier de travail), `:537-546` (`Promote` : `File.Copy(…, true)` fichier par fichier, ni journal, ni retour arrière, ni écriture atomique) et `Tools/ingestion/ImportCommands.cs:217-221` (toute exception donne « Rien n'a été écrit dans Data/ »).
- Preuve (sondes P1, P1b, P1c, P1d). Le fichier `etat-cs.json` de destination est ouvert en lecture par un autre programme (antivirus, éditeur), ce qui donne une `IOException` pendant la promotion :
  - premier import : 4 structures réelles et 1 tournoi réel sont écrits, la date d'état reste null, et `GameDataCatalog` signale « 5 entité(s) réelle(s) de Data/ sans date d'état écrite » ;
  - par la ligne de commande : code 1 et « Arrêt : erreur inattendue (IOException). Rien n'a été écrit dans Data/. », alors que le tournoi est écrit ;
  - réimport le lendemain d'un tournoi désormais fini : les résultats sont écrits, la date d'état reste à la veille, et le validateur signale « des résultats pour un tournoi qui finit le 2026-12-14, le jour de la date d'état ou après » ;
  - relancer `--apply` ne répare rien : refus « Data/ ne se charge pas sans erreur » (`Importer.cs:123-127`). Il faut nettoyer à la main.
- Écrire la date d'état en dernier n'empêche que la date d'état mensongère. Cela n'empêche pas les entités réelles orphelines.
- Correction :
  1. Avant la promotion, sauvegarder chaque fichier visé (ou noter son absence) dans le dossier de travail, plus un journal `Data/.import-en-cours`.
  2. Promouvoir par fichier temporaire, puis `File.Move`/`File.Replace` dans le même dossier.
  3. Sur exception : restaurer les sauvegardes, supprimer les fichiers créés, puis seulement retirer le journal.
  4. `Tools/validators` et `--import` refusent tant que le journal existe, et `--apply` sait reprendre ou annuler.
  5. Le message de `ImportCommands.cs:219` distingue l'échec avant promotion de l'échec pendant, et liste ce qui a été écrit.
  6. Tests : verrou sur le fichier d'état, puis sur un fichier de structure, avec `Data/` identique après (empreinte).

### B2. Les tests de l'import dépendent du contenu réel de `Data/` : le premier `--apply` réel met 42 tests au rouge
- Fichiers : `Tools/ingestion/EM.Ingestion.Tests/ImportTests.cs:36` (`ImportWorld` copie le `Data/` du dépôt, futures entités réelles et `etat-cs.json` compris). S'y ajoutent les assertions `Tournaments.Single()`, `Count == 4`, `Created.Count == 5` et `Unchanged.Count == 7` (`:272`, `:305`, `:524`, `:613`…), `TeamsCommandTests.cs:33`, et `Assets/_Project/Tests/EditMode/DataFiles/DataValidatorTests.cs:1598` (test antérieur, qui casse dès qu'une date d'état est écrite).
- Preuve : dans la copie, `Data/` a reçu ce qu'un import réel y laisse, soit une structure réelle indexée (« Equipe Hors Fixture », avec sa ligne dans `LICENSES.md`) et `stateDate` 2026-12-17. Les validateurs sortent avec 0. Ingestion : **42 échecs sur 468** (« fiche de Data/ « Equipe Hors Fixture » absente du cache », « date d'état plus récente »…). SimHarness : `A_real_pack_on_a_copy_of_the_real_data_does_not_block_the_base_game` échoue (date de référence du pack différente de la date d'état). Le second échec de SimHarness vient du style de mon propre fichier JSON et n'est pas compté.
- Les tests ne contiennent aucune donnée réelle, mais dès le premier import ils tourneront sur les fiches réelles copiées.
- Correction : `ImportWorld` copie seulement ce qui ne dépend pas de l'import (`eras/`, `world/` sans `data-state`, structures fictives). Il écrit un `etat-cs.json` neutre (null, `Design`) et un bloc `LICENSES.md` vide, et ne copie aucun fichier `origin: Real`. Faire de même pour le test de `DataValidatorTests.cs:1598`, ou le rendre indépendant de la date d'état du dépôt. À corriger **avant** le premier `--apply` réel.

## Importants

### I1. Un réimport avance la date d'état sans relire les entités réelles hors de l'index
- Fichiers : `Tools/ingestion/ImportIds.cs:87-93`. L'index ne contient que les structures et tournois réels qui portent un `externalIds.liquipedia` : ni joueurs, ni staff (ADR-047 à venir), ni entité réelle sourcée ailleurs. Voir aussi `Importer.cs:153-166`.
- Preuve (P5) : une structure réelle valide, sans identifiant Liquipedia et sourcée hors de Liquipedia, est ajoutée à `Data/`. Le réimport du lendemain sort sans refus et la date d'état passe à 2026-12-15 (validateurs à 0) : la fiche « décrit » désormais le 2026-12-15 sans avoir été relue. Cela contredit l'ADR-046 (DECISIONS.md:446, « relit … toutes les fiches réelles présentes »).
- Correction : avant de changer la date, refuser toute entité `Real` du jeu (structures, tournois, joueurs, staff) qui n'est pas dans l'index ou dont une source n'est pas revérifiée. Test : P5.

### I2. Les tournois de l'index sont mal revérifiés au réimport
- Fichier : `Importer.cs:198-205`. Seule la page principale d'un autre tournoi de l'index est comparée, par sous-chaîne (`s.Contains(record.Permalink)`).
- Preuve :
  - P6 : alpha, écrit sans résultats parce qu'il finissait le jour de l'import, n'a toujours aucun résultat après l'import d'un tournoi beta le lendemain, alors que la date d'état passe au 2026-12-15, après sa fin. Aucune erreur des validateurs. `Data/` affirme donc au 2026-12-15 un tournoi fini sans classement, et la page principale d'un tournoi moderne ne change pas forcément quand ses matchs se terminent (ADR-044 : classement calculé depuis les sous-pages).
  - P7 : la sous-page d'alpha, source de ses résultats, est restée consultée le 2026-12-14. La date d'état passe quand même au 2026-12-15.
- Correction :
  1. Tout tournoi de l'index dont `endDate < nouvelle stateDate` et sans résultats est refusé (« relance --import pour ce tournoi »).
  2. Chaque page citée par les sources d'un tournoi de l'index (sous-pages comprises) entre dans les pages à revérifier par `--teams` et dans le jour commun.
  3. Comparer les révisions par l'`oldid` analysé, pas par sous-chaîne.

### I3. `liquipediatiertype` est ignoré : qualifications, exhibitions et « divers » sont écrits dans un circuit
- Fichiers : `Tools/ingestion/ImportReaders.cs:245-249`. La correspondance ne lit que `liquipediatier` et `publishertier`. Pourtant `Data/world/import-maps/liquipedia-cs.json:43` affirme qu'« un autre niveau (D-Tier, qualification, exhibition, divers) n'a pas de correspondance : le tournoi n'est pas écrit ».
- Preuve (P3) : B-Tier avec `liquipediatiertype=Qualifier` va dans `tier2-circuit`, S-Tier avec `Showmatch` dans `tier1-circuit`, A-Tier avec `Misc` dans `tier1-circuit`, tous écrits avec le statut `Sourced`.
- Correction : lire `liquipediatiertype`. Une valeur non vide refuse le tournoi, sauf entrée explicite de la table (ajouter `liquipediaTierType`, écrit, null = absent exigé). Tests : les trois cas de P3.

### I4. `disbanded=?` (dissoute, date inconnue) est écrite « active »
- Fichier : `Tools/ingestion/ImportReaders.cs:152`, condition `disbanded != "?"`, puis `DissolvedOn = null`.
- Preuve (P2) : import accepté, `"dissolvedOn": null`. Un fait faux (structure active) est donc écrit comme `Sourced`, contre « Aucune valeur n'est devinée » (ligne 14) et le test `UnreadableDissolutionRefusesRatherThanGuessingActive`.
- Correction : `?`, ou toute valeur non vide illisible, donne un `Problem` (structure non écrite et refus si la fiche est dans l'index). Test : P2.

### I5. Rangement contraire à l'ADR-041 : le circuit RMR/MRQ (`major-qualifier`) est inatteignable
- Fichiers : `Data/world/import-maps/liquipedia-cs.json:6-31`. Aucune entrée ne vise `major-qualifier` (nom `Sourced` « Regional Major Rankings (RMR) » dans `moderne-2023.json`, « Major Regional Qualifiers (MRQ) » dans `moderne-2025-mrq.json`). Un RMR ou un MRQ est rangé selon son seul niveau (A-Tier, ou S-Tier sans éditeur Major, vers `tier1-circuit`), ou bien sur sa qualification si I3 est corrigé. Il n'arrive jamais dans le circuit qui porte son nom.
- `DataValidator.ImportMapRules` (`Assets/_Project/Scripts/Data/Validation/DataValidator.cs:774-823`) vérifie l'existence d'un circuit dans *au moins un* écosystème, sans tenir compte de la date. `Importer.EcosystemProblem` (`Importer.cs:400-415`) rattrape le contrôle de date à l'exécution.
- Correction : relever sur une page réelle (essai borné) la valeur de `publishertier` ou de `liquipediatiertype` d'un RMR, ajouter une entrée vers `major-qualifier`, et la noter dans `Research/questions-ouvertes.md` (I1). D'ici là, refuser explicitement un tournoi de qualification au Major au lieu de le ranger en Tier 1.

### I6. Six mutations survivantes sur les nouvelles gardes (tableau plus bas)
Le détail suit le tableau ; il manque à chaque fois un test.

## Mineurs

- **m1. Contournement de `--out` dans le dépôt** (`Importer.cs:68-75`, sonde P4). Avec `\\?\<racine>\essai-a`, `IsInsideProject` rend faux : une copie de `Data/` et le marqueur sont écrits dans le projet, puis une `ArgumentException` survient (« Aucune règle fournie »). Une jonction hors du dépôt vers le dépôt donne un essai complet écrit dans le projet (`refus=False`). Correction : comparer les chemins résolus (`FileSystemInfo.ResolveLinkTarget` et `GetFinalPathNameByHandle`, préfixe `\\?\` retiré), ou exiger que `--out` soit sous `Path.GetTempPath()`.
- **m2. La table d'import se valide en tenant compte de la casse mais se lit sans** : `ImportMap.cs:47-48`, `:67-70` et `:76` (`StringComparer.Ordinal`) contre `ImportReaders.cs:165`, `:248-249` et `:263` (`OrdinalIgnoreCase`). Preuve (P10) : `S-Tier`/null puis `s-tier`/`Major`, `eu` et `EU` : `Validate()` ne rend aucune erreur, alors que la seconde entrée n'est jamais atteinte (S-Tier/Major lu vers `tier1-circuit`). Correction : utiliser `OrdinalIgnoreCase` dans `Validate`, ou une comparaison exacte des deux côtés.
- **m3. Liste des licences** :
  - `LicenseList.cs:47` ne lit que la provenance de premier niveau : une source Liquipedia dans la provenance d'un bloc (joueurs de l'ADR-047) n'est pas repérée ;
  - `:141-148` ne signale pas une ligne qui vise un fichier supprimé (P9 : 0 erreur) ;
  - `Tools/validators/Program.cs:107-118` imprime « 0 erreur(s) du jeu de base… » puis sort avec 1 (le résumé ne compte pas les licences, contrairement à l'aide).
- **m4.** `--import` ne prend pas le verrou `RunLock` (`ImportCommands.cs:196-221`) : un `--teams` ou un `--refresh` lancé en même temps peut changer le cache pendant la lecture.
- **m5. L'ADR-046 (« ce texte fait foi ») n'est pas amendé pour les écarts du rapport** :
  - DECISIONS.md:442 dit « page d'équipe manquante ou code non vérifié : le classement n'est pas écrit », alors que le code refuse tout ;
  - DECISIONS.md:451 dit « 5 à 6 requêtes … et un `--refresh` final », alors que `Docs/TOOLS.md` le juge inutile ;
  - `LICENSES.md` change à chaque réimport d'un autre jour.
- **m6. Des noms de tests promettent plus qu'ils ne testent** :
  - `ImportTests.cs:637` `TierSTierWithAnotherPublisherGoesToTier1AndATierToTier2` : A-Tier vers Tier 2 n'est pas testé, et c'est faux d'après la table, qui range A-Tier en Tier 1 ;
  - `:593` `ARealFicheOfAnotherTitleAtTheSamePathIsNotOverwritten` passe par `usedIds`, pas par la garde de fichier, avec une assertion `Refused || Notes`.
- **m7.** Aucune trace d'un passage dans Unity (compilation d'`EM.Data`, tests EditMode, console) pour `ImportMap`, `LicenseList`, les nouveaux tests et les `.meta` écrits à la main (CLAUDE.md §8).
- **m8.** `ImportMap` se veut « une table par jeu et par source », mais ses champs sont propres à Liquipedia (`liquipediaTier`, `liquipediaRegion`). Une seconde source devrait renommer le schéma : `sourceTier` et `sourceRegion` seraient plus justes (changement sur place, une seule fiche existe).

## Conformité à l'ADR-046, point par point

| Point | État | Preuve |
|---|---|---|
| Pas de joueurs | conforme | `Importer.Build` n'écrit que structures, tournoi et état |
| Identifiant : slug mécanique, préfixe `team-`/`event-`, slug vide ou collision refusés avec constat, index par `externalIds`, identifiant figé | conforme | `ImportIds.cs`, tests `ImportSlugTests`, `SlugCollision…`, P11 |
| Titre devenu redirection ou renommé : blocage | conforme | `CheckedPage`, tests `ARenamedTitle…`, `ARedirectText…` |
| Organisation : nom, région, dissolution, `externalIds`, `Sourced` avec `oldid` et jour ; pays, fondation et noms vides ; aucune personne | conforme, sauf I4 | P8 : fondateurs, PDG, manager, pays et création de l'infobox ne sont pas repris |
| Région absente : pas de fiche, résultat par nom | conforme | `UnmappedRegion…` |
| Page d'équipe manquante ou code non vérifié | plus strict (refus total), ADR non amendé | m5 |
| `--teams` par lots de 50, seulement les pages absentes ou périmées | conforme | `TeamsCommandTests` |
| Tournoi : champs, aucune série ni phase, fini à la date d'état ou après : sans résultats | conforme, sauf I3 | P8, `TournamentEnding…` |
| `ImportMap` : type, fichier, `Design`, `DataValidator`, niveau sans correspondance refusé | conforme, sauf I3, I5, m2 | |
| Date d'état : jour commun (pages, sous-pages, codes rendus et vérifiés, équipes, index) | conforme | tests `AnotherDayOnAnyPageOrCode…` ; M1 tuée |
| `etat-cs` écrit en dernier | conforme dans l'ordre, mais une interruption laisse un `Data/` invalide | B1 |
| Réimport : relecture de toutes les fiches réelles | **non conforme** | I1, I2 |
| `--import` hors dépôt | conforme pour les chemins ordinaires | M12 tuée ; contournement m1 |
| `--apply` après validation complète, cache seul, `WriteEntity` | conforme | `ImportNeverTouchesTheCache` |
| Idempotent | conforme | `SecondApplyOnTheSameDay…`, `DryRunTwice…`, `AnotherDaySameRevisions…` |
| Jamais d'écrasement d'une fiche non possédée | conforme | fiche fictive (M3 tuée), fiche réelle saisie à la main (P11) ; garde du titre non testée (M2) |
| Licences : bloc généré, validators à 1 | conforme | essai code 1 ; validateurs non testés automatiquement (M7) |
| Rien de privé ni `Unverified` pour un réel dans `Data/` | conforme | P8, rechargement par `GameDataCatalog`, donc `PublicDataRules` |
| Aucun nom de personne dans les notes | conforme | notes constantes (`ImportReaders.cs:134`, `:205-209`, `Importer.cs:64`), notes de la table |
| GUID des `.meta` uniques | conforme | 5 GUID, chacun une seule occurrence |
| Tests sans donnée réelle | conforme aujourd'hui, mais couplés au `Data/` réel | B2 |

## Mutations (12, copie hors dépôt, sources restaurées et empreintes vérifiées)

Les mutations M1 à M6 et M9 à M12 visent `Tools/ingestion/Importer.cs`, M7 vise `Tools/validators/Program.cs` et M8 vise `LicenseList.cs`. Le filtre des sondes écarte aussi un test sans rapport, `NonAsciiOrControlContactIsRefusedWithoutEcho("qz\u007f9k")`, ce qui explique 468 tests au lieu de 469 ; aucune verdict n'en dépend.

| N° | Mutation | Verdict | Test qui tue, ou test qui manque |
|---|---|---|---|
| M1 | jour commun : deux jours admis (`> 2`) | tuée | `AnIndexedFicheLeftOnAnotherDay…`, `AnotherDayOnAnyPageOrCode…("team")` |
| M2 | garde de propriété : titre de la fiche réelle non comparé | **survivante** | manque : une fiche réelle saisie à la main (sans `externalIds.liquipedia`) au chemin du slug n'est jamais écrasée (sonde P11, verte sans mutation) |
| M3 | tout fichier existant réputé libre | tuée | `AnExistingFileThatIsNotOurImportIsNeverOverwritten` |
| M4 | date d'état promue en premier | tuée | `StateFileIsWrittenLastAndLicensesBeforeIt` |
| M5 | page notée manquante le jour de consultation acceptée (`>=` devient `>`) | tuée | `TeamPageNotedMissingRefuses` |
| M6 | tournoi de l'index d'une autre révision : constat retiré | **survivante** | manque : un réimport refuse quand la page d'un autre tournoi de l'index a changé de révision |
| M7 | validators : erreurs de licences sans effet sur le code | **survivante** | manque : test automatique du code de sortie des validateurs (code 0 sous mutation, contre 1 à la base) ; sortir la logique dans `ValidatorReport` et la tester |
| M8 | licences : chemin cherché dans tout le fichier | tuée | `A_path_mentioned_outside_the_block_does_not_count` |
| M9 | structure de l'index sans correspondance de région : constat au lieu de refus | **survivante** | manque : une fiche de l'index dont la région a disparu de la table refuse tout l'import, `Data/` inchangé |
| M10 | titre d'équipe égal au titre d'un tournoi de `Data/` : garde retirée | **survivante** | manque : une équipe classée dont le titre est celui d'un tournoi de l'index est refusée |
| M11 | `Data/` en erreur avant l'import : garde retirée | **survivante**, presque équivalente (le rechargement du dossier de travail refuse aussi) | manque : un `Data/` en erreur refuse avec « ne se charge pas sans erreur » et sans créer de dossier de travail ; l'assertion actuelle (`ImportTests.cs:757`, `…Or.Contain(…)`) accepte les deux messages |
| M12 | `--out` : la racine elle-même admise | tuée | `OutInsideTheProjectIsRefusedAndNothingIsWritten` |

Bilan : 6 tuées, 6 survivantes.
