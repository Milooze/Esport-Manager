# DATA_SCHEMA — schéma des données

Version du schéma : **1** (2026-12-01, ADR-033 à ADR-036). Ce document décrit les types C# de `Assets/_Project/Scripts` ; en cas d'écart, le code fait foi et ce document se corrige. Le chargement est strict (`JsonDataLoader`) : un champ inconnu, un champ obligatoire absent ou une autre version de schéma sont des erreurs. Règles d'écriture : `.claude/rules/data.md`.

**Les données décrivent le monde au départ ; ensuite, la sauvegarde seule fait foi** (ADR-036). À la création de partie, chaque entité prend son dernier instantané antérieur ou égal à la date de départ. Une partie qui diverge ne relit plus les données.

## Conventions communes

| Règle | Détail |
| --- | --- |
| Fichiers | un JSON par entité, UTF-8 sans BOM, 2 espaces, fins de ligne LF ; nom du fichier = `id` |
| Noms de champs | camelCase |
| Identifiants | kebab-case ASCII (`^[a-z0-9]+(-[a-z0-9]+)*$`), uniques par type ; préfixe `custom-` réservé aux entités `Custom`, `gen-` aux entités `Generated`. Une entité réelle dont le slug commencerait par `custom-` ou `gen-` reçoit, à l'ingestion, le préfixe de son type (`team-`, `player-`, `staff-`, `event-`) |
| Version | `schemaVersion` (entier, 1) dans chaque fichier ; vérifiée avant le reste. Autre version : refus, renvoi à `Tools/migrations` |
| Lecture | arbre JSON d'abord ; clé en double refusée ; aucune chaîne convertie en date par le lecteur ; contenu après l'objet refusé ; deux clés égales à la casse près refusées ; un entier (`int`, `long`, `short`) exige un jeton entier (11.5 refusé), un nombre décimal accepte un entier, un booléen exige `true` ou `false` ; une liste ne s'écrit jamais `null` ; `schemaVersion` hors de [0, 2147483647] refusée |
| Dates complètes | exactement `AAAA-MM-JJ` (`DateTime`, sans heure ni fuseau, chaîne vide refusée, lue sans dépendre de la machine) : `asOf`, `validFrom` des règles et des écosystèmes, dates de tournoi, `referenceDate`, `stateDate` |
| Dates partielles | `AAAA`, `AAAA-MM` ou `AAAA-MM-JJ` (`PartialDate`), gardées telles quelles, sans jour inventé : bornes des périodes, naissance, fondation, dissolution, fin de contrat, apparition d'une technologie. Résolue au premier jour possible pour la simulation |
| Argent | dollars US entiers (ADR-017) ; un montant inconnu est `null`, jamais 0 |
| Attributs | décimaux de 1 à 20 (10 = neutre) ; les entiers sont admis, l'interface arrondit. Niveaux (`WorldParams`) sur la même échelle |
| Ratios | 0 à 1 ; NaN et infini refusés |
| Énumérations | le nom d'une seule valeur (ni numéro, ni liste). `Unknown` (ou `None` pour `ContractStatus`) ne s'écrit jamais. Les énumérations de règles et de pyramide (`CircuitFormat`, `ProgressionRule`, `LossBonusAfterWin`, `BuyType`, `Side`…) n'ont pas de valeur absente : leur champ s'écrit |
| Pays et langues | ISO 3166-1 alpha-2, ISO 639-1, deux lettres minuscules, sans doublon |
| Noms | `defaultName` : le vrai nom d'une entité réelle `Sourced` de `Data/` (ADR-039), le nom inventé d'une entité fictive. Un `NamePack` de `UserData/` peut en changer l'affichage, mais ses entrées n'ont pas de provenance. Le nom d'un palier ou d'un circuit porte sa propre provenance `nameProvenance` (`Sourced` ou `Design`, ADR-041) ; celui du jeu est sourcé dans le code (`CounterStrikeModule.DefaultDisplayName`, « Counter-Strike » : Steam, « Franchise - Counter-Strike » (© Valve Corporation), https://store.steampowered.com/sale/cs/, consulté le 2026-12-12) |
| Identifiants externes | `externalIds.liquipedia` (titre exact de la page) : l'ingestion retrouve l'entité par lui, jamais par un pseudo ou un nom |

### Champs écrits obligatoirement (`FieldPresence`)

Vérifiés sur l'arbre JSON avant la désérialisation, avec le chemin du champ manquant dans le message.
- Tout nombre, booléen, date ou énumération **non nullable** s'écrit, sauf champ marqué `[MayBeOmitted]` (seul `provenance.uncertain` : faux s'il est omis).
- Les champs `[MustBeWritten]` s'écrivent **même nuls**, parce que `null` y a un sens : `validUntil` des périodes et des écosystèmes (null = ouverte), `dissolvedOn` (null = active), `regionId` d'un tournoi (null = international), `asOf` d'un instantané (null = depuis toujours, premier instantané seulement), `referenceDate` d'un manifeste, `stateDate` d'une date d'état (null = aucun état réel importé), `validFrom` d'un modèle de niveau (null = depuis toujours), `nameProvenance` des paliers et des circuits d'un écosystème (la clé est exigée ; `null` s'écrit mais `Validate()` le refuse, ADR-041).
- Les champs nullables sans cet attribut, les listes et les objets facultatifs peuvent être omis : une liste omise est vide.

## Origine des entités (ADR-033, ADR-034)

`origin` (`EntityOrigin` : `Real`, `Fictional`, `Generated`, `Custom`) : joueurs, staffs, organisations et tournois. Les règles et paramètres du monde (règles datées, écosystèmes, `WorldParams`, modèles de niveau `RatingModel`, technologies, profils) n'en ont pas : leur provenance dit d'où viennent leurs valeurs.

| Emplacement | Origine admise |
| --- | --- |
| `Data/` (dépôt public) | `Fictional` et `Real` (ADR-039) ; `Real` y reste soumise au contrôle « rien de privé dans `Data/` » ci-dessous ; `Generated`, `Custom` et une origine absente sont refusées |
| pack `Real` | `Real` (peut porter personnalité, attributs estimés, finances : jamais versionné) |
| pack `Custom` | `Custom` (gabarits : voir plus bas) |
| sauvegarde (phase 7) | toutes, dont `Generated` |

Provenance de fichier et origine : `Real` n'a jamais `Design` ; `Fictional`, `Generated` et `Custom` ont toujours `Design`.

### Entités réelles (ADR-015, ADR-016, ADR-035)

- Aucun défaut (`flaws` vide) : aucun défaut inventé pour une personne réelle.
- Naissance : l'année seule (`AAAA`), et facultative.
- `personality` et `temperament` : blocs protégés. Absents (la partie tire alors des traits de fiction, rangés dans la sauvegarde, jamais dans le pack), ou présents avec une provenance propre **`Sourced`**, quelles que soient leurs valeurs, qui cite des comportements publics documentés. Jamais `Estimated` ni `Unverified`. Chaque trait est un nombre nullable : `null` = non documenté (tiré par la partie). Pour un réel, `Sourced` ne suffit pas : une liste `evidence` (`trait`, `sources`) porte au moins une source par trait renseigné, aucune entrée pour un trait `null`, et au moins un trait est renseigné ; sinon le bloc est retiré. Une entité non réelle écrit tous ses traits. Traits de fiction (ADR-037) : pour un joueur réel, ils se tirent dans une bande `Design` autour du neutre, avec un plancher sur le fair-play, la maîtrise de soi, la discipline et le professionnalisme, pour ne jamais lui prêter un défaut marqué.
- Attributs d'un joueur ou d'un staff : provenance effective `Estimated` (celle du bloc, sinon celle du fichier), avec la méthode dans `notes`. Un attribut n'est jamais un fait.
- Staff : `manManagement` vaut 10 (gestion humaine neutre faute de source).
- `profile` d'un joueur (rôles), `details` d'un joueur ou d'un staff (occupation, langues) et chaque `contract` : provenance propre `Estimated` ou `Sourced`.
- Instantané d'une structure : provenance propre `Estimated` ou `Sourced`. Le `climate` exige sa propre provenance `Sourced` (champ `provenance` du bloc) ; absent, l'appelant du départ fournit un climat par défaut (BACKLOG P1 n°14). Une autorité d'IGL `Contested` exige la provenance propre `Sourced` de `dna`. La provenance de l'instantané ne suffit plus.
- Les doutes sur une personne réelle et les notes de personnalité restent en local (`UserData/`), jamais dans `Research/`.

### Contrôle « rien de privé dans `Data/` » (ADR-039)

`Data/` est public. Pour toute entité `Real` chargée depuis `Data/`, `PublicDataRules.Check` (`EM.Data.Validation`, appelé par le chargeur à la lecture du fichier) ajoute des erreurs bloquantes à `Errors`, sans nom de personne (le chargeur préfixe l'identifiant de l'entité). Ce n'est une liste blanche que **par type d'entité** (un type inconnu est refusé) ; à l'intérieur d'un type, le code est une liste noire de champs nommés, **figée par un test de classification par réflexion** (voir plus bas) : une propriété lue ou écrite ajoutée plus tard à un de ces types ou à leurs blocs, ou une propriété publique en lecture seule de type référence (liste, objet), fait échouer ce test tant qu'on ne l'a pas rangée comme « admise » ou « interdite ». Le lecteur suit le contrat de l'écrivain : une propriété sans setter public n'est ni écrite ni lue, et une clé JSON qui la vise est refusée comme un champ inconnu.

| Type | Admis (provenance effective `Sourced` avec au moins une source) | Interdit, quel que soit le statut |
| --- | --- | --- |
| `Player` | fichier, `identity`, `birth` (année seule), `profile` (**rôles seuls**), `memberships` (équipes), `externalIds` | `ratings` (attributs de jeu), `personality`, `temperament`, `flaws`, `contract` d'une appartenance, `details` (occupation : études ou emploi hors esport, vie privée ; langues : déduites, jamais affirmées par une source publique) |
| `StaffMember` | fichier, `identity`, `birth` (année seule), `playerId`, `positions`, `externalIds` | `ratings`, `personality`, `contract` d'un poste, `details` (langues) |
| `Organization` | fichier : noms, anciens noms, alias, région, pays, fondation, dissolution, structure mère, `externalIds` | `snapshots` (finances, ADN, climat, attentes, classement : estimés) |
| `Tournament` | tout (dates, circuit, dotation, phases, participants, résultats) | rien de plus que la provenance |
| autre type d'origine | rien : refusé tant qu'on ne l'a pas ajouté à la liste | |

Règles communes : provenance du fichier `Sourced` avec une source ; un bloc qui porte sa provenance propre (identité, naissance, profil, appartenance, poste) la voit contrôlée de même, et un bloc qui n'en a pas hérite de celle du fichier ; `Estimated`, `Unverified` et `Design` sont refusés. Pour une personne (joueur, staff), ni `uncertain` ni `notes` non vides dans une provenance de Data/ : les doutes et notes sur une personne réelle restent dans un pack de `UserData/`. Les dates imprécises s'écrivent en dates partielles. La naissance d'une personne réelle ne garde que l'année (règle de `Birth.Validate`). Conséquence connue : un état de structure (circuit, points de classement à une date) ne peut pas encore se versionner seul, car l'instantané exige finances et ADN, et `Data/` n'admet aucun instantané d'une structure réelle ; aucun mécanisme ne le porte aujourd'hui (le mode B n'a pas de source pour ces états tant qu'on n'a pas conçu un bloc sourcé dédié). Les packs `Real` de `UserData/` gardent leurs règles (personnalité `Sourced` avec preuves, attributs `Estimated`, etc.).

- « `Sourced` sans source » est refusé par le contrôle générique de la provenance (`Provenance.ValidateRequired`), pas par `PublicDataRules`, qui ne contrôle que le statut.
- **Fil de détente** : une entité `Fictional` de `Data/` dont `externalIds` n'est pas vide est une erreur (`PublicDataRules.CheckFictional`) : une fiche fictive n'a ni page Liquipedia ni identifiant externe ; une entité réelle s'écrit `Real`.
- **Classification figée** (`Every_property_of_a_real_entity_is_classified_as_admitted_or_forbidden_in_data`, `DataValidatorTests`) : par réflexion, le test parcourt `Player`, `StaffMember`, `Organization`, `Tournament` et tous les types du projet (classes et struct, y compris les types génériques et les valeurs de dictionnaire ; `PartialDate`, lue par un convertisseur, est une feuille) atteignables par leurs propriétés publiques lisibles et écrivables, leurs propriétés publiques en lecture seule de type référence et leurs champs publics (identité, naissance, profils, appartenances, postes, participants, résultats, provenance, périodes…), en s'arrêtant aux propriétés interdites, dont le sous-arbre entier l'est aussi. Il les compare à une table figée : admise, interdite, ou (`Provenance.notes` et `Provenance.uncertain`) admise pour une structure ou un tournoi mais interdite sur une personne. Il échoue pour une propriété non classée et pour une entrée de la table dont la propriété a disparu. Un second test (`Every_forbidden_property_is_refused_when_it_is_filled_in`) remplit chaque propriété interdite et vérifie que `PublicDataRules` la refuse ; il échoue si une interdite n'a pas de cas. Un troisième (`A_note_or_a_doubt_is_refused_on_every_provenance_of_a_real_person`) énumère par réflexion chaque provenance atteignable depuis `Player` et `StaffMember` et vérifie, par chemin, le refus d'une note et celui d'un doute. Limite : le test prouve que chaque champ est rangé et que les interdits connus sont refusés, pas qu'une propriété classée « admise » ne contient pas de contenu privé : le rangement dans la table est un acte de relecture.
- **Complément de pack** (ADR-040, fait) : les blocs privés d'une entité réelle de `Data/` vivent dans un complément d'un pack `Real` ; voir « Compléments de pack » plus bas. Les noms réels des circuits, paliers et du module sont dans `Data/` avec leur provenance (ADR-041, fait ; BACKLOG P0 n°7).

### Entités personnalisées (`Custom`)

Gabarit : un joueur ou un membre du staff n'a aucune appartenance ni aucun poste, et un seul bloc d'attributs sans `asOf` (valable depuis toujours) ; une structure n'a aucun instantané. L'affectation, le palier, la trésorerie et les attentes se choisissent à la création de partie.

## Provenance

Objet `provenance` : `status` (`Sourced`, `Estimated`, `Unverified`, `Design` ; `Unknown` refusé), `sources` (titre, URL, « consulté le AAAA-MM-JJ » ; de préférence un permalien avec `oldid`), `notes`, `uncertain` (faux s'il est omis).
- Obligatoire dans chaque fichier (sauf `NamePack`, dont la provenance est celle du manifeste) : absente, sans statut ou hors énumération, elle est signalée.
- `Sourced` exige une source ; `Estimated` exige sa méthode dans `notes` ; `uncertain: true` exige la nature du doute dans `notes`.
- Une valeur `Unverified` ne s'affiche jamais comme un fait ; une valeur `uncertain` s'affiche avec un signe de doute.

**Blocs à provenance propre** (liste unique ; elle remplace celle du fichier pour ce bloc, qui hérite de celle du fichier s'il n'en a pas, sauf dans un complément de pack où chaque bloc exige sa provenance propre, jamais héritée (ADR-040), et obéit aux mêmes règles) :
- `Player` et `StaffMember` : `identity`, `birth`, `profile` (joueur), `details`, chaque appartenance (`memberships`) ou poste (`positions`), chaque `contract`, chaque instantané de `ratings`, `personality` ;
- `Player` seul : `temperament` ;
- `Organization` : chaque instantané (`snapshots`).

## Périodes et instantanés

- Période (`DatedPeriod` : appartenances, postes, anciens noms) : `validFrom` (inclus, obligatoire), `validUntil` (exclu, écrit, null = ouverte). La fin est postérieure au début. Les chevauchements d'appartenances et de postes relèvent des validateurs (BACKLOG P0 n°1) ; au chargement, seuls les anciens noms d'une structure sont contrôlés. `Warnings` reçoit les doutes du jeu de base (chevauchements possibles, dates imprécises).
- Instantané (`asOf`, date complète) : valable de sa date jusqu'au suivant. Triés par date strictement croissante ; seul le premier peut valoir « depuis toujours » (`asOf` null). Lecture : dernier instantané antérieur ou égal à la date.
- Les dates d'un tournoi (`startDate`, `endDate`) et de ses phases sont **incluses** toutes les deux, à la différence de `validUntil`.

## Packs de `UserData/packs/` (jamais versionnés)

Un pack est un dossier `UserData/packs/<id>/` :

| Fichier ou dossier | Contenu |
| --- | --- |
| `pack.json` | `PackManifest` : `schemaVersion`, `id` (= nom du dossier), `kind` (`Real`, `Custom`, `Names`), `label`, `gameModuleId`, `referenceDate` (écrite ; obligatoire pour un pack réel : date à laquelle valent ses blocs privés ; elle doit égaler la `stateDate` de `Data/` quand elle existe, sinon un constat, ADR-043), `attribution` (obligatoire pour un pack réel, ex. « Liquipedia, CC-BY-SA 3.0 »), `dependsOn` (packs référencés), `provenance` |
| `players/`, `staff/`, `teams/`, `tournaments/` | entités, au même schéma que dans `Data/` |
| `complements/players/`, `complements/staff/`, `complements/teams/` | compléments d'un pack `Real` (ADR-040) : un fichier par entité réelle de `Data/`, nommé par son identifiant |
| `names/` | `NamePack` |

- **Chargés à la demande** : `GameDataCatalog.Load(racine, packs)`. Les tests et le runner n'en lisent aucun.
- Ordre : `Data/`, puis les packs dans l'ordre demandé ; pour les noms affichés, le dernier l'emporte.
- **Un seul pack réel par partie** ; le second est écarté.
- Un identifiant déjà pris (jeu de base ou autre pack) est refusé : un pack ajoute des entités, il n'en remplace aucune ; il ne complète pas non plus une entité réelle de `Data/` par une fiche : une fiche réelle au même identifiant reste un doublon écarté (le constat renvoie au complément), et les blocs privés d'une entité de `Data/` passent par un complément (ADR-040).
- Un pack `Names` ne contient que `names/`. Un dossier inconnu est signalé et ignoré, comme un `.json` hors d'un dossier lu (racine du pack). `complements/` n'est admis que dans un pack `Real`. Une dépendance non chargée est signalée.
- **`PackIssues` : non bloquants.** Une fiche invalide, ou dont une référence (structure, joueur) est introuvable ou hors de portée, est écartée et signalée ; une date impossible, un chevauchement ou un doute (préfixe « doute : ») la laisse chargée ; un manifeste invalide écarte le pack. Seules les erreurs de `Data/` (`Errors`) sont bloquantes. Le texte des `PackIssues` peut citer des noms réels : il ne se recopie jamais dans un fichier versionné.
- Manifeste : un pack réel n'a pas la provenance `Design` ; un pack personnel a `Design`.
- Départ (ADR-036, amendé par l'ADR-043) : `GameDataCatalog.CareerStartIssue(jeu, date)` rend null ou la raison d'un refus. Avec une `stateDate` de `Data/` pour ce jeu, la carrière part exactement de cette date ; sans `stateDate` mais avec un pack réel chargé pour ce jeu, exactement de sa `referenceDate` ; sinon de toute date que couvrent les données. Un départ avec une heure est refusé (« départ avec une heure : une date seule est attendue »), puis les jours se comparent à égalité ; seuls les packs `Real` comptent (une `referenceDate` écrite d'un pack `Custom` ou `Names` est sans effet) ; la création de partie (phase 7) l'appelle.
- Pack réel d'une autre date (ADR-043) : si la `referenceDate` d'un pack réel diffère de la `stateDate` écrite de son jeu, `PackIssues` reçoit « pack P : date de référence AAAA-MM-JJ différente de la date d'état de Data/ (AAAA-MM-JJ) : ses blocs décrivent un autre moment » ; le pack est gardé.
- État cible : le pack réel ne porte que les blocs privés (personnalité, attributs estimés, contrats, instantanés, occupation, langues) : identité publique, équipes et résultats sourcés viennent de l'ingestion (`Tools/ingestion`, BACKLOG P0 n°2) dans `Data/`. Les blocs privés d'une entité de `Data/` se rattachent par un complément (ADR-040) ; une fiche de pack n'est plus que pour une entité absente de `Data/`. Le pack personnel vient du jeu (menu F1).

## Compléments de pack (ADR-040)

Les blocs privés d'une entité réelle de `Data/` (interdits dans `Data/` par `PublicDataRules`) vivent dans un pack `Real` de `UserData/`, sous `complements/players/`, `complements/staff/` et `complements/teams/`. Un fichier par cible, nommé par son identifiant ; un tournoi n'a pas de complément. Les types `PlayerComplement`, `StaffComplement` et `OrganizationComplement` sont dans `EM.Data` (schéma version 1, lecture stricte) : ils implémentent `IDataEntity` sans origine, ont leur propre index et ne passent jamais par `Register` ni par l'écartement des fiches.

| Type | En-tête | Blocs (exactement les membres interdits de la cible, plus les contrats) |
| --- | --- | --- |
| `PlayerComplement` | `schemaVersion`, `id`, `gameModuleId` (égal à celui de la cible), `externalIds` (clé de secours), `provenance` (du fichier seulement) | `personality`, `temperament`, `ratings` (liste d'instantanés), `details`, `contracts` |
| `StaffComplement` | idem | `personality`, `ratings`, `details`, `contracts` |
| `OrganizationComplement` | idem | `snapshots` |

- **Aucun `flaws`** : un joueur réel n'a jamais de défaut (ADR-015) ; `PlayerComplement` n'a pas la propriété et la clé est refusée comme champ inconnu. Un test par réflexion vérifie que les membres de chaque complément sont ceux que la table de classification interdit dans `Data/` pour la cible, plus l'en-tête et `contracts`.
- **Provenance jamais héritée** : chaque bloc (chaque instantané de `ratings`, `personality`, `temperament`, `details`, chaque `contract`, chaque instantané de `snapshots`) porte sa provenance propre ; sinon le bloc est refusé. La provenance du fichier du complément décrit le fichier ; ses notes et doutes restent dans `UserData/`.
- **Contrats** : une entrée de `contracts` vise une appartenance de joueur par `organizationId`, `validFrom` et, facultativement, `status` (pour lever une ambiguïté) ; un poste de staff par `organizationId`, `position` et `validFrom`. `validFrom` se compare **à précision égale** : `2019` n'égale pas `2019-03`. L'entrée est écartée, avec un constat, si elle ne trouve aucune correspondance (compté comme contrat sans cible), en trouve plusieurs, vise une appartenance ou un poste hors du monde simulé (`organizationName` : contrat sans objet, non compté comme perdu), si l'appartenance porte déjà un contrat, ou si `expires` est certainement antérieur à `validFrom`.
- **Fusion** : une étape privée de `GameDataCatalog.Load`, après les packs et avant `DataValidator.Validate`, une seule fois par chargement, dans l'ordre des fichiers (packs demandés, dossiers `players`, `staff`, `teams`, fichiers par nom ordinal).
  - Complément écarté en entier : en-tête fautif (identifiant, nom de fichier, version, jeu), cible absente de `Data/` (ou renommée, voir plus bas), fictive, d'un autre type, en erreur dans `Data/`, déjà complétée, identifiant externe différent de celui de la cible.
  - Écart bloc par bloc (un constat par bloc) : provenance propre absente ; bloc de la cible non vide (la fusion n'ajoute ni n'écrase jamais).
  - Gardes de défense en profondeur, sans test : par fichier, « bloc de la cible non vide » ne s'atteint que pour un second contrat sur la même appartenance (testé), car une cible dont un bloc privé est rempli est déjà en erreur dans `Data/` ; « cible déjà complétée », l'index des compléments et l'application unique ne s'atteignent pas par fichier.
  - Après la fusion, `Validate()` de la cible et, pour une structure, le contrôle circuit et écosystème de ses instantanés ; une erreur annule **tous** les blocs du complément.
  - Les problèmes vont dans `PackIssues` (« pack P : complément joueur X : … »), jamais dans `Errors`. Leurs messages ne citent que des identifiants et des noms de champ, jamais une valeur d'un bloc privé (`AttributeScale.Check` et `IsoCodes.CheckList` n'écrivent plus la valeur fautive ; un fichier illisible ne cite que le type de l'exception). `DataValidator` route ce qui touche un bloc fusionné vers `PackIssues` (table de sources des compléments).
- **Complément orphelin** : si l'identifiant a disparu de `Data/` mais qu'une entité du même type porte la même page (`externalIds.liquipedia`), le constat est « cible renommée en Y », sans application automatique. Les identifiants de `Data/` sont figés à la première importation et ne suivent pas les renommages de page.
- **Fiche réelle de pack au même identifiant qu'une entité de `Data/`** : reste un doublon écarté ; le constat renvoie au complément.
- **Dossiers** : `complements/` n'est admis que dans un pack `Real` (un autre pack le voit écarté avec un constat) ; un sous-dossier inconnu de `complements/` et un `.json` hors d'un dossier lu (racine du pack, racine de `complements/`) donnent un constat.
- **Garde à l'écriture** (défense en profondeur ; le rempart reste `Tools/validators` sans pack et le hook de commit) : `DataJsonWriter.WriteEntity(racine, entité)` calcule le chemin dans `Data/` (dossier du type, identifiant) et applique tout `CheckEntity` du chargeur avant d'écrire ; une entité qui a reçu un complément est marquée (`ComplementGuard`) et `DataJsonWriter.Serialize` refuse de la sérialiser. La sauvegarde de partie aura son propre format (phase 7).
- **Comptes** : `GameDataCatalog.ComplementReport` (par pack : fusionnés, blocs, écartés, blocs ou contrats refusés, sans cible) ; `Tools/validators --packs` les affiche sans détail.

## Dossiers et types

| `Data/` | Pack | Type C# | Rôle |
| --- | --- | --- | --- |
| `eras/rulesets/` | | `CsRuleset` | règles de Counter-Strike datées |
| `eras/buy-policies/` | | `BuyPolicy` | profil d'achat d'un IGL |
| `eras/tech/` | | `TacticalTechnology` | technologie tactique |
| `world/ecosystems/` | | `EcosystemDefinition` | pyramide compétitive d'une période |
| `world/careers/` | | `ModeAProfile` | paramètres de départ du mode A |
| `world/params/` | | `WorldParams` | paramètres d'une année documentée |
| `world/rating-models/` | | `RatingModel` | modèle de niveau global (ADR-042) |
| `world/data-state/` | | `DataState` | date d'état de `Data/`, un fichier par jeu (ADR-043) |
| `world/import-maps/` | | `ImportMap` | rangement des niveaux et régions d'une source dans nos circuits, un fichier par jeu et par source (ADR-046) |
| `teams/` | `teams/` | `Organization` | structure |
| `players/` | `players/` | `Player` | joueur |
| `staff/` | `staff/` | `StaffMember` | membre du staff |
| `tournaments/` | `tournaments/` | `Tournament` | tournoi |
| | `names/` | `NamePack` | noms affichés |
| | `pack.json` | `PackManifest` | manifeste |

Un dossier absent est un dossier vide. Chaque type porte `schemaVersion` et `provenance` (sauf `NamePack`), non répétés ci-dessous. `EraMeta` est reporté à la version 2, avec le moteur de round.

### `CsRuleset` (`EM.Sim.Games.CounterStrike.Rules`)

- `id`, `label`, `gameVersion` (`Cs1x`, `Cs16`, `CsSource`, `CsGo`, `Cs2`), `validFrom`.
- `economy` : `startMoney`, `maxMoney`, `lossBonusLadder`, `lossBonusAfterWin` (`Reset`, `DecrementOne`), `startingLossCount`, `lossCountCapAfterPayout` (nullable), `winRewards` (`condition` : `Elimination`, `BombDetonated`, `BombDefused`, `TimeExpired`, toutes présentes ; `amount`), `plantBonusOnLoss`, `planterReward`, `defuserReward`, `noLossBonusForTSurvivorsOnTimeExpiry`, `killRewards` (`category`, `amount`), `overtimeStartMoney`.
- `matchFormat` : `roundsPerHalf`, `overtimeEnabled`, `overtimeRoundsPerHalf`, `switchSidesAtOvertimeStart`.
- `utility` : `molotovAvailable`, `volumetricSmokes`, `heClearsSmoke`.
- `items` : `id`, `category` (`Pistol`, `Smg`, `Shotgun`, `Rifle`, `SniperRifle`, `MachineGun`, `Knife`, `Grenade`, `Taser`, `Armor`, `DefuseKit`), `price`, `killRewardOverride` (nullable), `magazineSize`, `buyableBy` (nullable : `Terrorists`, `CounterTerrorists`).
- `buyKits` : `type` (`Pistol`, `Eco`, `HalfBuy`, `ForceBuy`, `HeroBuy`, `FullBuy`), `side`, `itemIds` ; un `FullBuy` par camp.
- `mapPool` : cartes (vide quand l'organisateur fixait le sien).
- Un patch = un fichier `<jeu>-<AAAA-MM-JJ>.json`. Choix à une date : `RulesetTimeline`.

### `BuyPolicy` (`EM.Sim.Games.CounterStrike.Economy`)

`id`, `minPlayersForFullBuy`, `allowHeroBuy`, `buyBonusRoundAfterPistolWin`, `forceWhenOpponentOnMatchPoint`, `forceWhenLossBonusMaxed`, `saveBelowWinChance` (0 à 1), `minEquipmentValueToSave`.

### `TacticalTechnology` (`EM.Sim.Games.CounterStrike.Meta`)

- `id`, `defaultName`, `category` (`Tempo`, `Utility`, `Roles`, `Economy`, `Information`, `Structure`).
- `prerequisites` (sans doublon, sans auto-référence ; sans cycle, vérifié par les validateurs).
- `introducedOn` (date partielle, nullable) ou `yearlyDiscoveryChance` (0 à 1, nullable) : l'un au moins.
- `requiredMechanics` (`MolotovAvailable`, `VolumetricSmokes`, `HeClearsSmoke`).
- `adoption` (obligatoire) : `weeksToLearn` (1 ou plus), `playstyleAffinity` (`Playstyle`).
- **Reportés à la version 2** (avec le moteur de round) : les effets des technologies et leur sensibilité aux patchs.

### `EcosystemDefinition` (`EM.Sim.Core.Competition`)

- `id`, `gameModuleId`, `validFrom`, `validUntil` (écrit, null = ouvert), `regionIds`.
- `tiers` : `id`, `rank` (0 = base), `defaultName`, `nameProvenance`. Les identifiants de paliers restent stables d'un écosystème moderne à l'autre.
- `circuits` : `id`, `tierId`, `defaultName`, `nameProvenance`, `format` (`Ladder`, `LeagueSeason`, `Cup`, `Qualifier`, `Event`), `isOnline`, `seasonsPerYear` (0 = continu), `awardsRankingPoints`, `isMajor` ; au moins un Major.
- `links` : `fromCircuitId`, `toCircuitId`, `rule` (`TopFinishers`, `RankingThreshold`, `RankingPosition`, `Invitation`, `OpenRegistration`), `value` (positif pour les trois premières règles).
- `nameProvenance` (ADR-041, obligatoire, écrit sur chaque palier et circuit) : provenance du seul `defaultName` ; les autres champs gardent celle du fichier. Statuts admis : `Sourced` (nom propre réel, au moins une source) ou `Design` (libellé descriptif d'une abstraction, par exemple « Circuit Tier 1 » ; ses notes disent ce qu'il regroupe). `Estimated`, `Unverified`, statut absent ou hors énumération sont refusés par `Validate()` (messages « palier X : nom : … », « circuit X : nom : … ») ; mêmes règles que toute provenance (source pour `Sourced`, notes pour `uncertain`), plus : un nom `Design` porte des notes (« libellé Design sans notes ») et un `defaultName` vide est refusé (« nom manquant »). `defaultName` est le nom affiché : le vrai nom quand il est sourcé. Un nom qui change au milieu d'une période se traite par un nouvel écosystème daté. Règle des noms `Design` de `Data/` : un nom `Design` de `Data/` porte au moins une source non blanche (la marque qu'il cite, ou le document qui fonde le regroupement) et des notes qui disent ce qu'il regroupe ; `DataValidator` (`EM.Data.Validation`) la contrôle pour les écosystèmes du jeu de base seulement, en erreur (`Errors`, « libellé Design sans source », « libellé Design sans notes »), pas `Validate()`, qui reste compatible avec la migration.
- Fichiers : `moderne-2023`, `moderne-2025-mrq`, `moderne-2025-vrs`.

### `ModeAProfile` (`EM.Sim.Core.Careers`)

`id`, `startingCash`, `monthlyUpkeep`, `entryCircuitId`, `rosterSize`, `rosterSkillMin` et `rosterSkillMax` (entiers), `flawChances` (`flaw`, `chance`), `occupations` (`occupation`, `share` ; somme = 1), `availability.weeklyScrimHours` (`occupation`, `hours`), `poaching` (`baseMonthlyChance`, `noContractMultiplier`, `amateurContractMultiplier`, `semiProContractMultiplier`, `proContractMultiplier`, `visibilityWeight`, `maxMonthlyChance`). Les règles de marché et la génération par palier en sortiront en phase 5.

### `WorldParams` (`EM.Sim.Core.World`)

Une année **documentée** (sourcée ou estimée), jamais projetée : les années suivantes se calculent à la création de partie, à partir de la dernière année documentée (`WorldProjection`, phase 5, ADR-036). Un fichier par jeu et par année.
- `id`, `gameModuleId`, `year` (1999 à 2200).
- `skillFrontier` : `average`, `ceiling` (1 à 20, décimaux, `average` ≤ `ceiling`) : niveau moyen et plafond des pros ; ils fixent la qualité des jeunes et des équipes générées.
- `tacticalSophistication` (0 à 1), `sponsorMarket` (dollars par an).
- `regions` (**par région**, sans doublon) : `regionId`, `tiers` : `tierId`, `teamCount`, `averageLevel` (1 à 20), `medianMonthlySalary`, `annualPrizeMoney`, `averageStaffSize`.

### `RatingModel` (`EM.Sim.Core.Ratings`)

Modèle du niveau global (ADR-042), provenance `Design` (exigée par `DataValidator` : un modèle de niveau est un choix de conception) : le niveau est une moyenne pondérée de neuf attributs, sur l'échelle des attributs (1 à 20, décimal). Un fichier par jeu et par date de début ; une ère antérieure ajoute un fichier daté, et le plus récent en vigueur s'applique (`GameDataCatalog.RatingModelAt(jeu, date)`). Fichier : `cs-moderne`.
- `id`, `gameModuleId`, `validFrom` (date complète, écrite, null = depuis toujours).
- `roles` : un vecteur par rôle de position (`Rifler`, `Entry`, `SecondEntry`, `Support`, `Lurker`, `Sniper`), chacun exactement une fois, jamais `InGameLeader` : `role`, `keyAttribute`, `weights` (`attribute` : `Aim`, `Reflexes`, `RecoilControl`, `Positioning`, `Utility`, `GameSense`, `Communication`, `Awp`, `Leadership` ; `weight`).
- `igl` (couche IGL) : `share` (part, dans ]0, 1[), `defaultPosition` (rôle de position d'un IGL sans autre rôle et d'un joueur sans profil), `keyAttribute`, `weights`. Vecteur d'un IGL : (1 − `share`) × vecteur de sa position + `share` × vecteur de la couche ; sa position est son rôle principal s'il n'est pas IGL, sinon son premier rôle secondaire qui ne l'est pas, sinon `defaultPosition`.
- `familiarity` : `fullFamiliarity` (dans ]1, 20], pénalité nulle à partir de là), `maxPenalty` (pénalité de niveau pour une familiarité de 1, linéaire entre les deux), `heldRoleDefault`, `relatedRoleDefault`, `otherRoleDefault` (1 à 20 : familiarité par défaut d'un rôle tenu, d'un rôle voisin d'un rôle tenu, d'un autre rôle, quand `roleFamiliarity` ne le cite pas), `relatedRoles` (rôles de position voisins, sans doublon ; liste écrite, vide admise). La familiarité n'entre pas dans le niveau global : elle donne le niveau dans un rôle.
  - Rôle tenu : un rôle du profil, ou la position que donne la clé de rôle (`defaultPosition` pour un joueur sans profil : ses rôles voisins valent alors `relatedRoleDefault`).
  - Pénalité : `maxPenalty` × (`fullFamiliarity` − f) / (`fullFamiliarity` − 1), bornée à [0, `maxPenalty`] (une familiarité sous 1 ne coûte pas plus). Pour un IGL : (1 − `share`) × pénalité de la position + `share` × pénalité d'`InGameLeader`.
  - Le niveau dans un rôle ne descend pas sous 1 (bas de l'échelle). `RatingCalculator.ExplainInRole` donne la familiarité lue, son origine (valeur écrite, défaut d'un rôle tenu, voisin ou autre), la pénalité et le plancher éventuel, et l'écrit au `DecisionLog` (catégorie « Niveau »).
- `profile` (budget d'attributs) : `maxSpread` (écart maximal d'un attribut au niveau, dans ]0, 19]), `keyAttributeMaxBelow` (marge de l'attribut clé sous le niveau, dans [0, `maxSpread`]), `typicalTilt` (inclinaison du profil type, fini et positif ou nul). `AttributeBudget.Fit` garde l'attribut clé au-dessus de niveau − marge : un profil ajusté (donc un profil type) n'est jamais un profil impossible, quels que soient les poids d'un modèle valide.
- `Validate()` : chaque vecteur, de rôle ou de couche, liste les neuf attributs une fois, de poids fini et positif ou nul, et somme à 1 (tolérance numérique 1e-9) ; le leadership pèse 0 dans un rôle et plus de 0 dans la couche ; l'attribut clé a un poids positif dans son vecteur ; les six rôles de position sont présents une fois ; `relatedRoles` n'est pas null.
- **Exclus du niveau** : adaptabilité (vitesse d'apprentissage), endurance (fatigue), longévité (déclin), potentiel (plafond caché, que le niveau ne doit pas révéler), tempérament et personnalité (blocs protégés, souvent tirés en fiction : le niveau d'un réel ne dépend jamais d'un tirage de caractère).
- Le moteur de round ne lit jamais le niveau : il lit les attributs. Le niveau résume, génère, estime et compare (`RatingCalculator`, `AttributeBudget` ; aucun niveau n'est écrit dans un fichier).

### `DataState` (`EM.Data`)

Date d'état de `Data/` pour un jeu (ADR-043) : le jour où l'import a lu l'état courant des pages réelles (identités, appartenances, résultats). Un fichier par jeu ; premier fichier : `etat-cs`.
- `id`, `gameModuleId`, `stateDate` (date complète `AAAA-MM-JJ`, écrite, null = aucun état réel importé ; une heure est refusée par `Validate()`), `provenance`.
- Provenance : `Sourced` si la date est écrite, avec une source qui porte cette date au format `AAAA-MM-JJ` (« consulté le AAAA-MM-JJ »), erreur sans valeur privée sinon ; `Design` si elle est null.
- `Validate()` : identifiant et jeu présents, pas d'heure, provenance requise.
- Règles de `DataValidator` (erreurs de `Errors`, entités de `Data/` seulement : une entité de pack n'est pas concernée) : au plus une date d'état par jeu ; provenance selon la date (voir plus haut) ; une entité `Real` de `Data/` (joueur, staff, structure, tournoi) exige une `stateDate` écrite pour son jeu (une erreur par jeu : nombre d'entités et la première) ; un tournoi `Real` de `Data/` qui a des résultats et finit le jour de la `stateDate` ou après est refusé (un import du jour de la finale peut avoir lu un classement partiel). Un tournoi futur sans résultat et une appartenance annoncée restent admis (événements programmés, ADR-036). Un résultat d'un tournoi `Real` du jeu de base pour une structure (par identifiant) dissoute au plus tard le premier jour du tournoi ou avant est refusé (« dissoute … avant le début du tournoi », QA 20) ; une dissolution partielle se lit à sa fin la plus tardive ; les tournois fictifs, les résultats par nom et les entités de pack ne sont pas contrôlés.
- `GameDataCatalog.StateDateOf(jeu)` rend la date ou null ; le rapport du runner affiche une ligne par jeu qui a un fichier de date d'état (« aucune » si null) et un avertissement par jeu si `--from` en diffère, sans le refuser. La règle de départ est celle de la v0.1 (ère moderne) ; la remontée ère par ère demandera un ADR (ADR-043).

### `ImportMap` (`EM.Data`)

Table de rangement de l'import (ADR-046) : comment les niveaux et les régions d'une source externe se rangent dans nos circuits et nos régions. Un fichier par jeu et par source, dans `Data/world/import-maps/` ; premier fichier : `liquipedia-cs`. Le rangement est un choix de jeu : provenance `Design`.
- `id`, `gameModuleId`, `source` (kebab-case, ex. `liquipedia`), `provenance`.
- `tiers` (liste ordonnée, la première correspondance l'emporte) : `sourceTier` (niveau de la source, tel qu'elle l'écrit ; comparé sans casse), `sourcePublisherTier` (niveau de l'éditeur ; écrit, null = n'importe lequel), `sourceTierType` (type de niveau de la source : qualification, exhibition, divers… ; écrit, null = la page ne porte aucun type), `circuitId`, `regionId` (écrit, null = la région vient de la table `regions`). Une page qui porte un type de niveau sans entrée qui le vise n'est pas écrite. Les champs portent le préfixe `source` et non le nom d'une source : une seconde source garde le même schéma (changement sur place du 2026-12-17, une seule fiche existait ; anciens noms `liquipediaTier`, `publisherTier`, `liquipediaRegion`).
- `regions` : `sourceRegion` (valeur de la source, comparée sans casse), `regionId` (région de nos écosystèmes). Une région absente n'a pas de correspondance.
- `Validate()` : identifiant, jeu, source et provenance présents ; au moins un niveau ; niveau de la source et circuit présents ; `sourcePublisherTier` et `sourceTierType` null ou non vides ; identifiants en kebab-case ; pas de doublon de (niveau, niveau d'éditeur, type de niveau) ni de région de la source, **sans tenir compte de la casse** (la lecture de l'import l'ignore aussi) ; une entrée dont un niveau précédent (même niveau de la source et même type, `sourcePublisherTier` null) prend déjà tout est refusée comme jamais atteinte.
- Règles de `DataValidator` (erreurs de `Errors`) : au plus une table par jeu et par source ; provenance `Design` ; chaque `circuitId` existe dans au moins un écosystème du jeu ; chaque `regionId` (niveaux et régions) existe dans la liste de régions d'au moins un écosystème du jeu.
- Un niveau ou une région sans correspondance n'a pas de valeur par défaut : l'outil d'import n'écrit pas le tournoi (ADR-046).

### `Organization` (`EM.Sim.Core.Organizations`)

Une structure. Les rosters ne s'écrivent pas ici : ils se déduisent des appartenances des joueurs et des postes du staff, seule source de vérité.
- `id`, `origin`, `gameModuleId`, `externalIds`.
- `defaultName` (nom courant), `shortName`, `formerNames` (périodes : `defaultName`, `shortName`, `validFrom`, `validUntil` ; sans chevauchement : un renommage, pas un rachat), `aliases` (non datés, pour l'ingestion).
- `regionId`, `countryCode` (facultatif), `foundedOn` (nullable), `dissolvedOn` (écrit, exclu, null = active ; l'import y écrit le lendemain d'un `disbanded` complet de Liquipedia, ADR-046), `parentOrganizationId` (académie).
- `snapshots` (facultatifs ; le mode B en exige un pour la date de départ, avec `expectations`) : `asOf`, `circuitId`, `rankingPoints` (nullable), `cash`, `monthlyUpkeep` (hors salaires), `transferBudget`, `sponsorIds` (références non contrôlées avant le type `Sponsor`, reporté), `hasGamingHouse`, `reputation` (0 à 1), `fanBase`, `dna`, `climate`, `expectations`, `provenance` (bloc). Dans la vie de la structure.
- `dna` (`TeamDna`, obligatoire dans un instantané) : **identité durable** : `playstyle` (`Structured`, `Aggressive`, `Hybrid`, `Reactive`), `iglAuthority` (`Dictatorial`, `Collaborative`, `Contested`), `hierarchy` (`IglCentric`, `StarCentric`, `Flat`), `systemRigidity` (0 à 1).
- `climate` (`TeamClimate`, facultatif) : **état du vestiaire au départ** : `cohesion`, `morale`, `egoTension` (0 à 1), `inCrisis`, `mapBooks` (`mapId`, `maturity`). Porte sa `provenance` de bloc. Absent, le départ utilise un climat par défaut fourni par l'appelant (futur fichier de règles de `Data/`). Évolue ensuite dans la sauvegarde.
- `expectations` : `minimumTierRank`, `patience`, `fanPressure` (0 à 1).

### `Player` (`EM.Sim.Core.People`)

- `id`, `origin`, `gameModuleId`, `externalIds`.
- `identity` : `nickname` (courant), `aliases` (non datés), `givenName`, `familyName`, `nationalities` (au moins une), `provenance` (bloc).
- `birth` : `date` (partielle, obligatoire dans le bloc ; année seule pour un réel), `provenance`. Facultatif pour un réel, obligatoire sinon.
- `profile` (rôles **actuels** : à la `referenceDate` du pack pour une entité de pack, à la `stateDate` de `Data/` pour un réel de `Data/`) : `roles` (`role` : `Rifler`, `Entry`, `SecondEntry`, `Support`, `Lurker`, `Sniper`, `InGameLeader` ; `primary` ; un seul principal), `provenance`. Facultatif pour un réel (rôles exigés sinon).
- `details` (ADR-040) : `occupation` (`FullTimePlayer`, `Student`, `PartTimeJob`, `FullTimeJob`, nullable), `languages`, `provenance` (propre, `Estimated` ou `Sourced` pour un réel). Exigé pour une entité non réelle (occupation et au moins une langue) ; facultatif pour un réel, et alors **interdit dans `Data/`** : il vient d'un complément de pack. Les deux champs sont déduits plus qu'ils ne se lisent, d'où le bloc à part.
- `memberships` : `organizationId` **ou** `organizationName` (équipe hors du monde simulé, jamais simulée ; l'un ou l'autre), `validFrom`, `validUntil`, `status` (`Active`, `Benched`, `StandIn`, `Loan`, `Inactive`), `contract`, `provenance`.
- `contract` (`ContractTerms`) : `status` (`Amateur`, `SemiPro`, `Professional`), `monthlySalary`, `expires` (partielle), `buyout` (nullables), `provenance`.
- `ratings` (instantanés ; au moins un sauf réel) : `asOf` (écrit) ; `technical` : `aim`, `reflexes`, `recoilControl`, `positioning`, `utility`, `gameSense`, `communication`, `awp` ; `mental` : `leadership`, `adaptability` ; `physical` : `stamina`, `longevity` ; `hidden` : `potential` ; `roleFamiliarity` (facultative : `role`, `level`) ; `provenance` (bloc).
- `personality` : `ambition`, `ego`, `discipline`, `professionalism`, `loyalty`, `sportsmanship` (fair-play), `selfControl` (maîtrise de soi), `provocation`, `sociability` (1 à 20, 10 = neutre ; nullables), `evidence`, `provenance` (bloc protégé).
- `temperament` : `composure` (sang-froid), `consistency` (régularité), `bigMatch` (grands matchs) ; même règle.
- `flaws` (`TiltProne`, `InconsistentAim`, `Undisciplined`, `EgoClashes`, sans doublon) : jamais pour un réel.
- Un joueur non réel exige naissance, profil, personnalité, tempérament et attributs.

### `StaffMember` (`EM.Sim.Core.People`)

- `id`, `origin`, `gameModuleId`, `externalIds`, `identity`, `birth` (comme `Player`), `playerId` (même personne).
- `details` (ADR-040, remplace l'ancien `profile` de staff, qui ne portait que les langues) : `languages`, `provenance` (même règle que pour un joueur) ; interdit dans `Data/` pour un réel.
- `positions` : `organizationId` ou `organizationName`, `position` (`Coach`, `AssistantCoach`, `Analyst`, `PerformanceCoach`, `Scout`, `Physio`, `Manager`), `validFrom`, `validUntil`, `contract`, `provenance`.
- `ratings` (instantanés) : `asOf`, `tactics`, `training`, `analysis`, `manManagement`, `mentalPreparation`, `physiotherapy`, `judgingAbility`, `judgingPotential`, `negotiation`, `provenance`.
- `personality` : comme `Player`. Pas de `temperament` ni de `flaws`.
- Les effets du staff se calculent d'après son poste et ses attributs (phase 5) : ils ne s'écrivent pas.

### `Tournament` (`EM.Sim.Core.Competition`)

- `id`, `origin`, `gameModuleId`, `externalIds`, `defaultName`, `circuitId`, `seriesId` (kebab-case : l'édition d'une série), `regionId` (écrit, null = international).
- `venue` (`Online`, `Lan`, `Hybrid`), `startDate`, `endDate` (incluse).
- `prizePool` (nullable), `payouts` : `placeFrom`, `placeTo`, `prize` (par équipe, nullable), `rankingPoints` (nullable) ; places triées sans recouvrement ; somme des montants ≤ dotation.
- `mapPool` (vide = pool des règles datées au premier jour).
- `stages` (facultatives) : `id`, `defaultName`, `format` (`Swiss`, `RoundRobin`, `GslGroups`, `SingleElimination`, `DoubleElimination`), `bestOf` (1, 2, 3 ou 5), `decidersBestOf`, `finalBestOf` (nullables), `teamCount` (≥ 2), `advancingCount` (de 0 à `teamCount` − 1), `startDate`, `endDate` (incluses, dans celles du tournoi).
- `participants` : `organizationId` ou `organizationName`, `entry` (`Invitation`, `Qualifier`, `Ranking`, `OpenRegistration`), `startStageId`, `seed` (nullables). Sans doublon.
- `results` : `organizationId` ou `organizationName`, `placeFrom`, `placeTo` ; une équipe des participants quand il y en a.

### `NamePack` (`EM.Sim.Core.Common`)

`id`, `names` : `id`, `target` (facultatif : `GameModule`, `Tier`, `Circuit`, `Map`, `Item`, `Sponsor`), `name`, `validFrom`, `validUntil` (dates complètes, nullables). Remplace le `defaultName` à l'affichage, sans toucher aux identifiants. Les noms réels du jeu, des paliers et des circuits n'en ont plus besoin (ADR-041) : le pack sert aux noms personnels de l'utilisateur. Pas de doublon `id` + `target` sur une même période. **Reportés** : noms affichés des armes et des cartes (BACKLOG P2 n°8) ; type `Sponsor` (phase 5).

## Migration

`dotnet run --project Tools/migrations -- [--root <dossier>] [--dry-run]` met `Data/` et `UserData/packs/` à la version courante, sur le JSON brut, version par version ; une seconde exécution ne change rien. Un fichier de `UserData/` est copié en `.v0.bak` avant transformation. Version 0 → 1 : `schemaVersion` ajouté en tête ; fiche de joueur ou de staff : `occupation` et `languages` du profil passent dans `details` (provenance du profil recopiée ; le profil d'un staff disparaît) ; `ClubProfile` de `Data/teams/archetypes/` → `Organization` de `Data/teams/` (instantané daté du premier écosystème de son circuit) ; pack de noms isolé → dossier de pack (`pack.json` de nature `Names`, `names/<id>.json`) ; écosystème : chaque palier et circuit reçoit `nameProvenance` en `Design` (« libellé neutre d'avant l'ADR-041 ») ; un écosystème migré de v0 garde donc des libellés `Design` sans source, refusés par le validateur tant qu'ils ne sont pas sourcés.

## Validateurs

Au chargement : `Validate()` de chaque entité, identifiant au bon format et égal au nom du fichier, origine admise à l'emplacement, identifiants uniques par type, provenance obligatoire. Erreurs de `Data/` : `GameDataCatalog.Errors` (bloquantes) ; packs : `PackIssues`. Garde de `Data/` : le dossier est parcouru récursivement (hors `_cache/`) ; un `.json` qui n'est pas au premier niveau d'un dossier connu est une erreur. Chaque fichier de pack est lu, contrôlé et enregistré sous try/catch : un fichier fautif (de n'importe quelle exception sauf manque de mémoire) est écarté et cité dans `PackIssues` avec le type de l'erreur.

Entre fichiers (`EM.Data.Validation.DataValidator`, appelé à la fin de `GameDataCatalog.Load`, ADR-038). Tests : `DataValidatorTests`.

- **Routage** : le problème d'une entité du jeu de base va dans `Errors` (bloquant), un doute dû à des dates imprécises dans `Warnings`. Tout ce qui touche une entité de pack va dans `PackIssues` (non bloquant), les doutes préfixés « doute : » ; le détail (type, identifiant, nom) y est. Visé par les tests : `Errors` et `Warnings` ne citent pas l'identifiant ni le nom d'une structure de pack, même écartée (à la lecture ou par les validateurs), dans les messages de références, d'appartenances et de postes ; aucune autre exception n'est connue au 2026-12-08, mais aucun test ne couvre chaque message de chaque contrôle. Une entité de base qui vise une structure de pack ne fait pas contrôler les dates de cette structure (la référence est déjà une erreur), écartée ou non ; une fiche de pack écartée dès la lecture (`Validate()` en échec, identifiant en double) est traitée comme une fiche écartée par les validateurs.
- **Références** : organisation d'une appartenance, d'un poste, d'un participant ou d'un résultat, et `parentOrganizationId`, visible depuis la source de l'entité (jeu de base, son pack, ou un pack de son `dependsOn`, transitivement ; un cycle ne boucle pas) ; `StaffMember.playerId`, avec la même portée. Une entité du jeu de base qui vise une entité de pack : `Errors` dit seulement « d'un pack, hors de portée du jeu de base », la cible est dans `PackIssues`. Circuit d'un tournoi présent dans un écosystème en vigueur à sa date de début (de sa région, s'il en a une ; aucun écosystème de cette région en vigueur = problème) ; cartes du `mapPool` d'un tournoi présentes dans le pool des règles datées à cette date (contrôle sauté si le pool des règles est vide ; aucune règle en vigueur = problème) ; `EntryCircuitId` d'un profil du mode A présent dans un écosystème ; région d'une organisation présente dans un écosystème ; prérequis de technologie existants et sans cycle.
- **Fiche de pack fautive** : une entité de pack (structure, joueur, staff, tournoi) dont une référence vers une structure ou un joueur est introuvable ou hors de portée est **écartée** (retirée de sa liste et de l'index des identifiants, signalée dans `PackIssues`), puis les références sont recontrôlées jusqu'au point fixe : une structure écartée invalide les fiches qui la visent. Les problèmes de circuit, de carte, de région ou d'instantané, les dates impossibles, les chevauchements et les doutes d'une entité de pack sont signalés dans `PackIssues` ; la fiche reste chargée.
- **Instantanés** : le circuit d'un instantané d'organisation figure dans chaque écosystème de sa région en vigueur pendant l'instantané, borné par la vie certaine de la structure (du dernier jour possible de la fondation au premier jour possible de la dissolution) ; pour le dernier, jusqu'à la fin des écosystèmes connus (aucune horloge système). Un instantané qu'aucun écosystème de la région ne recouvre est un problème, comme une région d'organisation absente de tous les écosystèmes.
- **Dates impossibles** (certaines seulement, quelle que soit la lecture des dates partielles) : appartenance ou poste qui commence avant la naissance, avant la fondation de la structure ou après sa dissolution, ou qui reste ouvert ou se prolonge après la dissolution.
- **Chevauchements** : une seule appartenance `Active` par joueur et par date, et pas deux postes du même type dans la même structure (identifiant, ou nom de structure hors du monde) ; chevauchement certain = problème, seulement possible (dates partielles) = doute.
- **RatingModel** : un seul modèle par jeu et par `validFrom` (null compris), sinon une erreur de `Errors` (« modèle de niveau X : le jeu J a déjà un modèle en vigueur à la même date (Y) »).
- **WorldParams** : une année par jeu ; régions présentes dans les écosystèmes, paliers présents dans les seuls écosystèmes de la région en vigueur pendant l'année (un palier disparu est refusé ; aucun écosystème en vigueur cette année-là est une erreur).
- **Contenu des entités réelles de `Data/`** : voir « Contrôle « rien de privé dans `Data/` » » plus haut (ADR-039). L'ancienne garde des noms réels (ADR-038) est retirée : `Data/` reçoit les vrais noms. Elle ne se contrôle plus par comparaison de noms avec un pack ; ce qui doit rester privé est contrôlé par `PublicDataRules` (liste blanche par type, champs figés par le test de classification).
- **Outil** : `dotnet run --project Tools/validators -- [--root <dossier>] [--packs a,b] [--details]` (sortie : `ValidatorReport`). Avec `--packs`, seuls des comptes par pack et par catégorie sortent ; le détail des problèmes de packs ne sort qu'avec `--details`, sous l'en-tête « privé : ne pas recopier ». Codes : 0 propre ; 1 erreurs du jeu de base (références, dates, contrôle « rien de privé »), pack demandé introuvable ou écarté, complément ou contrat de complément qui a perdu sa cible (ADR-040 : l'import se termine par ce contrôle), ou données illisibles ; 2 arguments invalides (option inconnue, identifiant de pack vide ou blanc, `--root` vide ou invalide). Les packs de `UserData/` ne se chargent que sur demande (`--packs`) : leurs problèmes restent des `PackIssues`, sans effet sur le code de sortie, hormis l'orphelin de complément. Le résumé (erreurs du jeu de base, packs demandés non chargés, problèmes de pack, avertissements) est la dernière ligne. À lancer avant tout commit qui touche `Data/` : hook `.claude/hooks/garde-commit.sh` (projet : `Tools/validators/garde-commit.projet.sh`, essai : `Tools/validators/garde-commit.essai.sh`) : il ne lit que `tool_input.command`, se déclenche dès que la commande contient le mot git puis plus loin le mot commit si `git status --porcelain -- Data/` n'est pas vide (faux positifs acceptés, refus par défaut), exclut `commit-tree` et `commit` valeur de `--grep`. Limites du hook : un alias de git et un script qui lance git échappent au hook ; `git status` est lu avant la commande (une même commande qui écrit dans `Data/` puis commite passe quand `Data/` était propre ; merge, cherry-pick, `commit-tree` puis `update-ref` passent aussi). Un hook git `pre-commit` versionné qui lit l'index au moment du commit fermerait ces trous (à faire).

Reste (BACKLOG P0 n°1) : effectif actif maximal par structure, doublons de noms entre entités d'un pack, références d'objets des tournois et des règles au-delà de `CsRuleset.Validate`, champs non sourcés d'un pack au-delà de la provenance obligatoire ; et `mapPool` d'un tournoi réel resté sur l'ancien pool après un changement de pool (les cartes doivent figurer dans le pool des règles au premier jour : à sourcer un cas réel avant de relâcher la règle).

## Sauvegardes (phase 7)

JSON compressé, versionné (`saveVersion`) : graine, date, `CareerState` et état du monde, avec les entités générées et personnalisées au même schéma que `Data/`, et les traits de fiction tirés pour les joueurs réels sans bloc documenté. Jamais de données d'un pack réel recopiées dans une sauvegarde partagée.
