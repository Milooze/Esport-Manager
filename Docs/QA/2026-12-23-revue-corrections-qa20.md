# QA 21 : relecture des corrections de QA 20 (commit 6d8f043, import vers `Data/`)

Relecture adversariale du 2026-12-23. Deux relecteurs, un par dimension, et un vérificateur par relecteur, qui a tenté de réfuter chaque constat (agents `critique-qa`). Tout a tourné sur des copies (`git archive 6d8f043`) dans le dossier temporaire de la session, sans réseau et avec des données fictives seulement. Le dépôt n'a pas changé.

Le même jour, avant la relecture, le passage dans Unity a été fait. Les nouveaux `.cs` compilent dans l'éditeur, la console est sans erreur ni avertissement, et les 663 tests EditMode passent. Unity a accepté tels quels les `.meta` écrits à la main.

## Résultat

**13 constats, tous confirmés. Aucun bloquant** pour la première écriture réelle : elle ne met qu'un seul tournoi dans `Data/`.

| Constat | Sévérité après vérification | Objet |
|---|---|---|
| A-I1 | important | Blocage croisé dès que deux tournois de `Data/` sont en défaut |
| A-m3 | important (mutation survivante) | Règle de `CitedTitlesExcept` non testée |
| A-I2 | mineur | `--out` par `\\?\Volume{…}` ou `\\?\GLOBALROOT\…` |
| A-m1 | mineur | Journal sans contrôle de cohérence entre ses lignes |
| A-m2 | mineur | Dossiers réservés suivis d'un point ou d'une espace |
| A-m4 | mineur | `--teams` contrôle les anciennes sous-pages du tournoi qu'il prépare |
| A-m5 | mineur | Import inachevé vérifié avant la prise du verrou |
| B21-1 | mineur | Lecture permissive du bloc de licences |
| B21-2 | mineur | Marqueur en double accepté par le validateur, refusé par l'import |
| B21-3 | mineur | Deux gardes de pack de la règle de dissolution non testées |
| B21-4 | mineur | Résultat antérieur à la fondation accepté |
| B21-5 | mineur | Sens de `disbanded` à l'import |
| B21-6 | mineur | Libellé du résumé des validateurs faux pendant un import interrompu |

## Ce qui a tenu

Dimension A (écriture dans `Data/`) : 9 mutations tuées sur 10.

- **I-A, un seul tournoi en défaut :** le réimport passe, que la sous-page soit renommée ou supprimée. L'identifiant reste figé, aucune fiche n'est perdue ni dupliquée, et `LICENSES.md` est régénéré sans l'ancien titre.
- **Journal, formes refusées comme prévu :**
  - chemins `..`, absolus, `C:/` et avec antislash ;
  - `data/` en minuscules ;
  - `_cache` et `.import-en-cours` écrits exactement ;
  - une jonction qui sort de `Data/` ;
  - un nom de sauvegarde inattendu.
- **Journal, autres cas :** un journal vide ou sans `START` garde les sauvegardes, et un journal verrouillé est refusé.
- **Promotion :** sans `journal.txt`, rien n'a été remplacé. La restauration se rejoue sans dommage et retire le `.tmp`.
- **`--out` :** les formes `\\.\`, `\\localhost\D$`, `\\127.0.0.1\D$`, `\\?\UNC\` et `\\?\D:\` sont refusées, ainsi qu'un lecteur `subst`.
- **Verrou :** il est tenu pendant toute la durée de `--apply`.

Dimension B (validateurs) : 5 mutations tuées sur 10. Les survivantes sont reprises par B21-1 et B21-3.

- **Bloc de licences :** sont refusés une autre révision, un autre jour, un autre titre, une casse différente et une ligne fausse placée avant la juste. Une source qui contient un saut de ligne est refusée après écriture, donc rien n'est promu.
- **Journal inachevé :** un dossier vide, un dossier avec un seul fichier et le nom en majuscules sont refusés par le catalogue et par les validateurs.
- **Règle de dissolution :** une dissolution partielle (`2025`, `2025-03`), ou survenue pendant le tournoi, est acceptée.
- **Exception de `LicenseList.Check` :** le processus sort avec un code non nul, donc le refus est fermé.

Incident de sonde : une sonde `--out` par `\\?\Volume{…}` vers un sous-dossier de `Data/` a lancé une copie sans fin (A-I2), dans un projet de test du dossier temporaire. Le relecteur a arrêté ses processus, supprimé ce dossier et marqué la sonde `[Explicit]`. Le dépôt n'a pas été touché.

## Constats et corrections décidées

### A-I1 (important) : blocage croisé de deux tournois en défaut

Constat : les gardes sur les « autres » tournois de l'index s'appliquent aussi au réimport d'un tournoi de l'index :

- page citée renommée ou manquante (`Importer.cs` l. 319-326) ;
- révision différente (l. 367-376) ;
- tournoi fini sans résultats (l. 378-379).

Avec deux tournois en défaut, chaque refus renvoie à l'autre et aucun réimport ne passe. Le cas le plus courant : deux pages de tournoi ont changé de révision entre deux sessions. `Docs/TOOLS.md` l. 78 affirme pourtant que la commande donnée « réussit ». L'échec est fermé : rien de faux n'est écrit.

Correction décidée :
- `--import` accepte plusieurs titres séparés par `|` (un titre MediaWiki ne peut pas contenir ce caractère). Tous sont régénérés dans le même passage et le même dossier de travail.
- Les gardes sur les autres tournois ignorent tous les titres de l'ensemble.
- Le refus rassemble tous les tournois de l'index en défaut, puis donne **une seule** commande, `--import "<A>|<B>|…" --apply`, précédée de leur préparation le même jour (`--refresh`, `--teamcodes --refresh-codes`, `--teams`, un titre à la fois). Le cache des codes d'équipe se cumule d'un tournoi à l'autre.
- Les sondes P1, P2 et P8 du relecteur deviennent des tests verts, et `Docs/TOOLS.md` est corrigé.
- La règle s'écrit en précision de l'ADR-046.

### A-m3 (important) : `CitedTitlesExcept` sans test

La mutation `Any` → `All` (`ImportIds.cs` l. 124) survit. Une page citée à la fois par le tournoi réimporté et par une autre fiche n'est alors plus contrôlée, et la date d'état avance sur une source périmée. Le code est juste. Correction : ajouter un test (sonde V1 du vérificateur). Deux tournois citent la même page, sa révision change, et le réimport de l'un est refusé à cause de la source de l'autre.

### A-I2 (mineur) : `--out` par un chemin de volume

`StripExtendedPrefix` laisse un chemin relatif (`Volume{…}\…`), `IsInsideProject` vaut faux, puis `Run` reprend le chemin d'origine. L'essai à blanc peut alors écrire dans le dépôt, ou, vers un sous-dossier de `Data/`, copier `Data/` en lui-même sans fin. Il faut taper soi-même un identifiant de volume ; `--apply` n'est pas concerné.

Corrections :
- après résolution, exiger un chemin `X:\` pleinement qualifié ;
- refuser `\\?\Volume{`, `\\?\GLOBALROOT` et tout `\\?\` qui n'est pas suivi d'une lettre de lecteur ;
- en défense de profondeur, faire refuser par `CopyData` une cible placée sous la source ;
- ajouter ces formes aux tests.

### A-m1 (mineur) : cohérence du journal

Deux lignes pour le même fichier, même sous une autre casse ou avec un point final, ou deux lignes qui partagent une sauvegarde, sont acceptées. La reprise peut alors supprimer `LICENSES.md`, ou écrire dans `etat-cs.json` le contenu d'un autre fichier. Il faut un journal modifié à la main.

Corrections : refuser
- deux entrées de même chemin résolu, sans tenir compte de la casse ;
- deux entrées de même sauvegarde ;
- une sauvegarde citée mais absente ;
- un `bN.bak` que le journal ne cite pas ;
- un `N` qui n'est pas le rang de la ligne.

### A-m2 (mineur) : dossiers réservés suivis d'un point

Les formes `_cache.` et `.import-en-cours.` passent le contrôle, puis Windows retire le point final. Corrections : contrôler les dossiers réservés sur le chemin résolu, et refuser tout segment qui finit par un point ou une espace. `Docs/TOOLS.md` l. 77 est à revoir.

### A-m4 (mineur) : `--teams` et les anciennes sous-pages

`--teams` ajoute `index.CitedTitles` en entier (`ImportCommands.cs` l. 101). Pour un tournoi dont une sous-page a été supprimée, il sort donc avec 1, alors que `--import --apply` passe. Corrections :
- utiliser `CitedTitlesExcept` sur le ou les titres préparés ;
- pour la sous-page cassée d'un autre tournoi, donner la commande de réimport ;
- ajouter un test.

### A-m5 (mineur) : ordre de la vérification et du verrou

`PendingImportRefusal` est appelé avant `RunLock.Acquire`, dans `--teams` (l. 44 et 52) comme dans `--refresh` (`Cli.cs` l. 534 et 537). De plus, `--teams` ne lit pas `catalog.Errors` après `GameDataCatalog.Load`. Corrections : vérifier juste après la prise du verrou, et refuser si le catalogue porte des erreurs.

### B21-1 (mineur) : lecture stricte du bloc de licences

Une ligne d'une autre forme est ignorée (`continue`, `LicenseList.cs` l. 177), et la présence se juge sur une simple sous-chaîne (l. 161). Passent donc, avec 0 erreur :
- une ligne indentée ;
- une puce `* ` ;
- deux espaces avant le deux-points ;
- un texte libre qui cite le chemin ;
- une seconde ligne fausse pour le même chemin.

Les mutations M6, M7 et M8 survivent. Corrections :
- chaque ligne non vide entre les marqueurs est soit la phrase « Aucun fichier… », soit ``- `chemin` : …`` ; toute autre ligne est une erreur ;
- la présence se juge sur les chemins de ces lignes ;
- un chemin listé deux fois est une erreur ;
- ajouter des tests pour la casse, le doublon et les espaces finaux.

### B21-2 (mineur) : marqueurs en double

`Check` accepte un marqueur de début en double, que `TryUpdate` refuse. Le validateur sort donc avec 0 sur un fichier que l'import suivant refusera. Correction : une seule fonction de repérage des marqueurs, partagée par les deux ; un marqueur en double est une erreur du validateur.

### B21-3 (mineur) : gardes de pack non testées

Retirer l'une des deux gardes de pack de `ResultsAfterDissolution` (`DataValidator.cs` l. 779 et 783 : mutations M2 et M3) ne casse aucun test. Sans elles, l'identifiant d'un tournoi de pack, ou la date de dissolution d'une structure de pack, sortirait dans `Errors`, la liste publique. Correction : deux tests (sondes `V_kill_m2` et `V_kill_m3` du vérificateur).

### B21-4 (mineur) : résultat antérieur à la fondation

Un résultat dont le tournoi finit avant la fondation certaine de la structure est accepté. `CheckLife` refuse pourtant le même cas pour une appartenance. Correction : la règle symétrique, `EndDate < FoundedOn.Earliest`, avec un test pour une fondation partielle. L'import n'écrit pas `foundedOn` : seule une fiche écrite à la main est concernée.

### B21-5 (mineur) : sens de `disbanded`

Le schéma définit `dissolvedOn` comme le premier jour sans la structure, exclu. L'import y recopie pourtant le champ `disbanded` de l'infobox tel quel (`ImportReaders.cs` l. 164). Une équipe qui joue le jour de sa dissolution fait donc refuser tout l'import.

Décision : quand la date est complète, l'import écrit `disbanded + 1 jour`. Une équipe existe le jour où elle est dissoute, et un résultat réel n'est jamais refusé à tort. Une date partielle reste telle quelle. La règle s'écrit en précision de l'ADR-046.

### B21-6 (mineur) : libellé du résumé

Depuis le dédoublonnage (`ValidatorReport.cs` l. 51), un import interrompu compte parmi les erreurs du jeu de base. Le résumé affiche alors « 0 erreur(s) de licences ou d'import en cours » alors que l'outil sort avec 1. Correction : donner à l'import interrompu sa propre mention dans le résumé, et adapter le test (`LicenseListTests.cs` l. 305).

## Suite

- Ces corrections se font avant le deuxième import. Seule A-I1 touche un enchaînement courant.
- Aucun constat ne rend dangereuse la première écriture réelle (un seul tournoi) : au pire, B21-5 la ferait refuser si une équipe classée était dissoute le jour même du début. Elle reste soumise à l'accord de l'utilisateur et à la question Q22 de `QUESTIONS.md`.
