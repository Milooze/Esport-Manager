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
| Dates complètes | exactement `AAAA-MM-JJ` (`DateTime`, sans heure ni fuseau, chaîne vide refusée, lue sans dépendre de la machine) : `asOf`, `validFrom` des règles et des écosystèmes, dates de tournoi, `referenceDate` |
| Dates partielles | `AAAA`, `AAAA-MM` ou `AAAA-MM-JJ` (`PartialDate`), gardées telles quelles, sans jour inventé : bornes des périodes, naissance, fondation, dissolution, fin de contrat, apparition d'une technologie. Résolue au premier jour possible pour la simulation |
| Argent | dollars US entiers (ADR-017) ; un montant inconnu est `null`, jamais 0 |
| Attributs | décimaux de 1 à 20 (10 = neutre) ; les entiers sont admis, l'interface arrondit. Niveaux (`WorldParams`) sur la même échelle |
| Ratios | 0 à 1 ; NaN et infini refusés |
| Énumérations | le nom d'une seule valeur (ni numéro, ni liste). `Unknown` (ou `None` pour `ContractStatus`) ne s'écrit jamais. Les énumérations de règles et de pyramide (`CircuitFormat`, `ProgressionRule`, `LossBonusAfterWin`, `BuyType`, `Side`…) n'ont pas de valeur absente : leur champ s'écrit |
| Pays et langues | ISO 3166-1 alpha-2, ISO 639-1, deux lettres minuscules, sans doublon |
| Noms | `defaultName` neutre dans `Data/` ; vrai nom dans l'entité d'un pack réel, ou par un `NamePack` pour une entité du jeu de base |
| Identifiants externes | `externalIds.liquipedia` (titre exact de la page) : l'ingestion retrouve l'entité par lui, jamais par un pseudo ou un nom |

### Champs écrits obligatoirement (`FieldPresence`)

Vérifiés sur l'arbre JSON avant la désérialisation, avec le chemin du champ manquant dans le message.
- Tout nombre, booléen, date ou énumération **non nullable** s'écrit, sauf champ marqué `[MayBeOmitted]` (seul `provenance.uncertain` : faux s'il est omis).
- Les champs `[MustBeWritten]` s'écrivent **même nuls**, parce que `null` y a un sens : `validUntil` des périodes et des écosystèmes (null = ouverte), `dissolvedOn` (null = active), `regionId` d'un tournoi (null = international), `asOf` d'un instantané (null = depuis toujours, premier instantané seulement), `referenceDate` d'un manifeste.
- Les champs nullables sans cet attribut, les listes et les objets facultatifs peuvent être omis : une liste omise est vide.

## Origine des entités (ADR-033, ADR-034)

`origin` (`EntityOrigin` : `Real`, `Fictional`, `Generated`, `Custom`) : joueurs, staffs, organisations et tournois. Les règles et paramètres du monde (règles datées, écosystèmes, `WorldParams`, technologies, profils) n'en ont pas : leur provenance dit d'où viennent leurs valeurs.

| Emplacement | Origine admise |
| --- | --- |
| `Data/` (dépôt public) | `Fictional` seulement ; une entité réelle y est une erreur de chargement |
| pack `Real` | `Real` |
| pack `Custom` | `Custom` (gabarits : voir plus bas) |
| sauvegarde (phase 7) | toutes, dont `Generated` |

Provenance de fichier et origine : `Real` n'a jamais `Design` ; `Fictional`, `Generated` et `Custom` ont toujours `Design`.

### Entités réelles (ADR-015, ADR-016, ADR-035)

- Aucun défaut (`flaws` vide) : aucun défaut inventé pour une personne réelle.
- Naissance : l'année seule (`AAAA`), et facultative.
- `personality` et `temperament` : blocs protégés. Absents (la partie tire alors des traits de fiction, rangés dans la sauvegarde, jamais dans le pack), ou présents avec une provenance propre **`Sourced`**, quelles que soient leurs valeurs, qui cite des comportements publics documentés. Jamais `Estimated` ni `Unverified`. Chaque trait est un nombre nullable : `null` = non documenté (tiré par la partie). Pour un réel, `Sourced` ne suffit pas : une liste `evidence` (`trait`, `sources`) porte au moins une source par trait renseigné, aucune entrée pour un trait `null`, et au moins un trait est renseigné ; sinon le bloc est retiré. Une entité non réelle écrit tous ses traits. Traits de fiction (ADR-037) : pour un joueur réel, ils se tirent dans une bande `Design` autour du neutre, avec un plancher sur le fair-play, la maîtrise de soi, la discipline et le professionnalisme, pour ne jamais lui prêter un défaut marqué.
- Attributs d'un joueur ou d'un staff : provenance effective `Estimated` (celle du bloc, sinon celle du fichier), avec la méthode dans `notes`. Un attribut n'est jamais un fait.
- Staff : `manManagement` vaut 10 (gestion humaine neutre faute de source).
- `profile` d'un joueur ou d'un staff (rôles, occupation, langues) et chaque `contract` : provenance propre `Estimated` ou `Sourced`.
- Instantané d'une structure : provenance propre `Estimated` ou `Sourced`. Le `climate` exige sa propre provenance `Sourced` (champ `provenance` du bloc) ; absent, l'appelant du départ fournit un climat par défaut (BACKLOG P1 n°14). Une autorité d'IGL `Contested` exige la provenance propre `Sourced` de `dna`. La provenance de l'instantané ne suffit plus.
- Les doutes sur une personne réelle et les notes de personnalité restent en local (`UserData/`), jamais dans `Research/`.

### Entités personnalisées (`Custom`)

Gabarit : un joueur ou un membre du staff n'a aucune appartenance ni aucun poste, et un seul bloc d'attributs sans `asOf` (valable depuis toujours) ; une structure n'a aucun instantané. L'affectation, le palier, la trésorerie et les attentes se choisissent à la création de partie.

## Provenance

Objet `provenance` : `status` (`Sourced`, `Estimated`, `Unverified`, `Design` ; `Unknown` refusé), `sources` (titre, URL, « consulté le AAAA-MM-JJ » ; de préférence un permalien avec `oldid`), `notes`, `uncertain` (faux s'il est omis).
- Obligatoire dans chaque fichier (sauf `NamePack`, dont la provenance est celle du manifeste) : absente, sans statut ou hors énumération, elle est signalée.
- `Sourced` exige une source ; `Estimated` exige sa méthode dans `notes` ; `uncertain: true` exige la nature du doute dans `notes`.
- Une valeur `Unverified` ne s'affiche jamais comme un fait ; une valeur `uncertain` s'affiche avec un signe de doute.

**Blocs à provenance propre** (liste unique ; elle remplace celle du fichier pour ce bloc, qui hérite de celle du fichier s'il n'en a pas, et obéit aux mêmes règles) :
- `Player` et `StaffMember` : `identity`, `birth`, `profile`, chaque appartenance (`memberships`) ou poste (`positions`), chaque `contract`, chaque instantané de `ratings`, `personality` ;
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
| `pack.json` | `PackManifest` : `schemaVersion`, `id` (= nom du dossier), `kind` (`Real`, `Custom`, `Names`), `label`, `gameModuleId`, `referenceDate` (écrite ; obligatoire pour un pack réel : date de l'état décrit), `attribution` (obligatoire pour un pack réel, ex. « Liquipedia, CC-BY-SA 3.0 »), `dependsOn` (packs référencés), `provenance` |
| `players/`, `staff/`, `teams/`, `tournaments/` | entités, au même schéma que dans `Data/` |
| `names/` | `NamePack` |

- **Chargés à la demande** : `GameDataCatalog.Load(racine, packs)`. Les tests et le runner n'en lisent aucun.
- Ordre : `Data/`, puis les packs dans l'ordre demandé ; pour les noms affichés, le dernier l'emporte.
- **Un seul pack réel par partie** ; le second est écarté.
- Un identifiant déjà pris (jeu de base ou autre pack) est refusé : un pack ajoute des entités, il n'en remplace aucune.
- Un pack `Names` ne contient que `names/`. Un dossier inconnu est signalé et ignoré. Une dépendance non chargée est signalée.
- **`PackIssues` : non bloquants.** Une fiche invalide, ou dont une référence (structure, joueur) est introuvable ou hors de portée, est écartée et signalée ; une date impossible, un chevauchement ou un doute (préfixe « doute : ») la laisse chargée ; un manifeste invalide écarte le pack. Seules les erreurs de `Data/` (`Errors`) sont bloquantes. Le texte des `PackIssues` peut citer des noms réels : il ne se recopie jamais dans un fichier versionné.
- Manifeste : un pack réel n'a pas la provenance `Design` ; un pack personnel a `Design`.
- Départ (ADR-036) : une carrière avec le pack réel commence à sa `referenceDate`, avec les effectifs actuels ; un départ antérieur est refusé. Sans pack, le jeu de base part de toute date que couvrent ses données.
- Le pack réel vient de l'ingestion (`Tools/ingestion`, BACKLOG P0 n°2) ; le pack personnel, du jeu (menu F1).

## Dossiers et types

| `Data/` | Pack | Type C# | Rôle |
| --- | --- | --- | --- |
| `eras/rulesets/` | | `CsRuleset` | règles de Counter-Strike datées |
| `eras/buy-policies/` | | `BuyPolicy` | profil d'achat d'un IGL |
| `eras/tech/` | | `TacticalTechnology` | technologie tactique |
| `world/ecosystems/` | | `EcosystemDefinition` | pyramide compétitive d'une période |
| `world/careers/` | | `ModeAProfile` | paramètres de départ du mode A |
| `world/params/` | | `WorldParams` | paramètres d'une année documentée |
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
- `tiers` : `id`, `rank` (0 = base), `defaultName`. Les identifiants de paliers restent stables d'un écosystème moderne à l'autre.
- `circuits` : `id`, `tierId`, `defaultName`, `format` (`Ladder`, `LeagueSeason`, `Cup`, `Qualifier`, `Event`), `isOnline`, `seasonsPerYear` (0 = continu), `awardsRankingPoints`, `isMajor` ; au moins un Major.
- `links` : `fromCircuitId`, `toCircuitId`, `rule` (`TopFinishers`, `RankingThreshold`, `RankingPosition`, `Invitation`, `OpenRegistration`), `value` (positif pour les trois premières règles).
- Fichiers : `moderne-2023`, `moderne-2025-mrq`, `moderne-2025-vrs`.

### `ModeAProfile` (`EM.Sim.Core.Careers`)

`id`, `startingCash`, `monthlyUpkeep`, `entryCircuitId`, `rosterSize`, `rosterSkillMin` et `rosterSkillMax` (entiers), `flawChances` (`flaw`, `chance`), `occupations` (`occupation`, `share` ; somme = 1), `availability.weeklyScrimHours` (`occupation`, `hours`), `poaching` (`baseMonthlyChance`, `noContractMultiplier`, `amateurContractMultiplier`, `semiProContractMultiplier`, `proContractMultiplier`, `visibilityWeight`, `maxMonthlyChance`). Les règles de marché et la génération par palier en sortiront en phase 5.

### `WorldParams` (`EM.Sim.Core.World`)

Une année **documentée** (sourcée ou estimée), jamais projetée : les années suivantes se calculent à la création de partie, à partir de la dernière année documentée (`WorldProjection`, phase 5, ADR-036). Un fichier par jeu et par année.
- `id`, `gameModuleId`, `year` (1999 à 2200).
- `skillFrontier` : `average`, `ceiling` (1 à 20, décimaux, `average` ≤ `ceiling`) : niveau moyen et plafond des pros ; ils fixent la qualité des jeunes et des équipes générées.
- `tacticalSophistication` (0 à 1), `sponsorMarket` (dollars par an).
- `regions` (**par région**, sans doublon) : `regionId`, `tiers` : `tierId`, `teamCount`, `averageLevel` (1 à 20), `medianMonthlySalary`, `annualPrizeMoney`, `averageStaffSize`.

### `Organization` (`EM.Sim.Core.Organizations`)

Une structure. Les rosters ne s'écrivent pas ici : ils se déduisent des appartenances des joueurs et des postes du staff, seule source de vérité.
- `id`, `origin`, `gameModuleId`, `externalIds`.
- `defaultName` (nom courant), `shortName`, `formerNames` (périodes : `defaultName`, `shortName`, `validFrom`, `validUntil` ; sans chevauchement : un renommage, pas un rachat), `aliases` (non datés, pour l'ingestion).
- `regionId`, `countryCode` (facultatif), `foundedOn` (nullable), `dissolvedOn` (écrit, exclu, null = active), `parentOrganizationId` (académie).
- `snapshots` (facultatifs ; le mode B en exige un pour la date de départ, avec `expectations`) : `asOf`, `circuitId`, `rankingPoints` (nullable), `cash`, `monthlyUpkeep` (hors salaires), `transferBudget`, `sponsorIds` (références non contrôlées avant le type `Sponsor`, reporté), `hasGamingHouse`, `reputation` (0 à 1), `fanBase`, `dna`, `climate`, `expectations`, `provenance` (bloc). Dans la vie de la structure.
- `dna` (`TeamDna`, obligatoire dans un instantané) : **identité durable** : `playstyle` (`Structured`, `Aggressive`, `Hybrid`, `Reactive`), `iglAuthority` (`Dictatorial`, `Collaborative`, `Contested`), `hierarchy` (`IglCentric`, `StarCentric`, `Flat`), `systemRigidity` (0 à 1).
- `climate` (`TeamClimate`, facultatif) : **état du vestiaire au départ** : `cohesion`, `morale`, `egoTension` (0 à 1), `inCrisis`, `mapBooks` (`mapId`, `maturity`). Porte sa `provenance` de bloc. Absent, le départ utilise un climat par défaut fourni par l'appelant (futur fichier de règles de `Data/`). Évolue ensuite dans la sauvegarde.
- `expectations` : `minimumTierRank`, `patience`, `fanPressure` (0 à 1).

### `Player` (`EM.Sim.Core.People`)

- `id`, `origin`, `gameModuleId`, `externalIds`.
- `identity` : `nickname` (courant), `aliases` (non datés), `givenName`, `familyName`, `nationalities` (au moins une), `provenance` (bloc).
- `birth` : `date` (partielle, obligatoire dans le bloc ; année seule pour un réel), `provenance`. Facultatif pour un réel, obligatoire sinon.
- `profile` (rôles, occupation, langues **actuels**, à la `referenceDate`) : `roles` (`role` : `Rifler`, `Entry`, `SecondEntry`, `Support`, `Lurker`, `Sniper`, `InGameLeader` ; `primary` ; un seul principal), `occupation` (`FullTimePlayer`, `Student`, `PartTimeJob`, `FullTimeJob`, nullable), `languages`, `provenance`. Facultatif pour un réel (rôles et langues exigés sinon).
- `memberships` : `organizationId` **ou** `organizationName` (équipe hors du monde simulé, jamais simulée ; l'un ou l'autre), `validFrom`, `validUntil`, `status` (`Active`, `Benched`, `StandIn`, `Loan`, `Inactive`), `contract`, `provenance`.
- `contract` (`ContractTerms`) : `status` (`Amateur`, `SemiPro`, `Professional`), `monthlySalary`, `expires` (partielle), `buyout` (nullables), `provenance`.
- `ratings` (instantanés ; au moins un sauf réel) : `asOf` (écrit) ; `technical` : `aim`, `reflexes`, `recoilControl`, `positioning`, `utility`, `gameSense`, `communication`, `awp` ; `mental` : `leadership`, `adaptability` ; `physical` : `stamina`, `longevity` ; `hidden` : `potential` ; `roleFamiliarity` (facultative : `role`, `level`) ; `provenance` (bloc).
- `personality` : `ambition`, `ego`, `discipline`, `professionalism`, `loyalty`, `sportsmanship` (fair-play), `selfControl` (maîtrise de soi), `provocation`, `sociability` (1 à 20, 10 = neutre ; nullables), `evidence`, `provenance` (bloc protégé).
- `temperament` : `composure` (sang-froid), `consistency` (régularité), `bigMatch` (grands matchs) ; même règle.
- `flaws` (`TiltProne`, `InconsistentAim`, `Undisciplined`, `EgoClashes`, sans doublon) : jamais pour un réel.
- Un joueur non réel exige naissance, profil, personnalité, tempérament et attributs.

### `StaffMember` (`EM.Sim.Core.People`)

- `id`, `origin`, `gameModuleId`, `externalIds`, `identity`, `birth` (comme `Player`), `playerId` (même personne).
- `profile` : `languages`, `provenance` (même règle).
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

`id`, `names` : `id`, `target` (facultatif : `GameModule`, `Tier`, `Circuit`, `Map`, `Item`, `Sponsor`), `name`, `validFrom`, `validUntil` (dates complètes, nullables). Remplace le `defaultName` à l'affichage, sans toucher aux identifiants. Pas de doublon `id` + `target` sur une même période. **Reportés** : noms affichés des armes et des cartes (BACKLOG P2 n°8) ; type `Sponsor` (phase 5).

## Migration

`dotnet run --project Tools/migrations -- [--root <dossier>] [--dry-run]` met `Data/` et `UserData/packs/` à la version courante, sur le JSON brut, version par version ; une seconde exécution ne change rien. Un fichier de `UserData/` est copié en `.v0.bak` avant transformation. Version 0 → 1 : `schemaVersion` ajouté en tête ; `ClubProfile` de `Data/teams/archetypes/` → `Organization` de `Data/teams/` (instantané daté du premier écosystème de son circuit) ; pack de noms isolé → dossier de pack (`pack.json` de nature `Names`, `names/<id>.json`).

## Validateurs

Au chargement : `Validate()` de chaque entité, identifiant au bon format et égal au nom du fichier, origine admise à l'emplacement, identifiants uniques par type, provenance obligatoire. Erreurs de `Data/` : `GameDataCatalog.Errors` (bloquantes) ; packs : `PackIssues`. Garde de `Data/` : le dossier est parcouru récursivement (hors `_cache/`) ; un `.json` qui n'est pas au premier niveau d'un dossier connu est une erreur. Chaque fichier de pack est lu, contrôlé et enregistré sous try/catch : un fichier fautif (de n'importe quelle exception sauf manque de mémoire) est écarté et cité dans `PackIssues` avec le type de l'erreur.

Entre fichiers (`EM.Data.Validation.DataValidator`, appelé à la fin de `GameDataCatalog.Load`, ADR-038). Tests : `DataValidatorTests`.

- **Routage** : le problème d'une entité du jeu de base va dans `Errors` (bloquant), un doute dû à des dates imprécises dans `Warnings`. Tout ce qui touche une entité de pack va dans `PackIssues` (non bloquant), les doutes préfixés « doute : » ; le détail (type, identifiant, nom) y est. Visé par les tests : `Errors`, `Warnings` et `LeakGuardIssues` ne citent pas l'identifiant ni le nom d'une structure de pack, même écartée (à la lecture ou par les validateurs), dans les messages de références, d'appartenances et de postes ; aucune autre exception n'est connue au 2026-12-08, mais aucun test ne couvre chaque message de chaque contrôle. Une entité de base qui vise une structure de pack ne fait pas contrôler les dates de cette structure (la référence est déjà une erreur), écartée ou non ; une fiche de pack écartée dès la lecture (`Validate()` en échec, identifiant en double) est traitée comme une fiche écartée par les validateurs. Les constats de la garde des noms réels sont dans une liste à part, `LeakGuardIssues`, ci-dessous.
- **Références** : organisation d'une appartenance, d'un poste, d'un participant ou d'un résultat, et `parentOrganizationId`, visible depuis la source de l'entité (jeu de base, son pack, ou un pack de son `dependsOn`, transitivement ; un cycle ne boucle pas) ; `StaffMember.playerId`, avec la même portée. Une entité du jeu de base qui vise une entité de pack : `Errors` dit seulement « d'un pack, hors de portée du jeu de base », la cible est dans `PackIssues`. Circuit d'un tournoi présent dans un écosystème en vigueur à sa date de début (de sa région, s'il en a une ; aucun écosystème de cette région en vigueur = problème) ; cartes du `mapPool` d'un tournoi présentes dans le pool des règles datées à cette date (contrôle sauté si le pool des règles est vide ; aucune règle en vigueur = problème) ; `EntryCircuitId` d'un profil du mode A présent dans un écosystème ; région d'une organisation présente dans un écosystème ; prérequis de technologie existants et sans cycle.
- **Fiche de pack fautive** : une entité de pack (structure, joueur, staff, tournoi) dont une référence vers une structure ou un joueur est introuvable ou hors de portée est **écartée** (retirée de sa liste et de l'index des identifiants, signalée dans `PackIssues`), puis les références sont recontrôlées jusqu'au point fixe : une structure écartée invalide les fiches qui la visent. Les problèmes de circuit, de carte, de région ou d'instantané, les dates impossibles, les chevauchements et les doutes d'une entité de pack sont signalés dans `PackIssues` ; la fiche reste chargée. Une fiche écartée par les validateurs reste lue par la garde ci-dessous.
- **Instantanés** : le circuit d'un instantané d'organisation figure dans chaque écosystème de sa région en vigueur pendant l'instantané, borné par la vie certaine de la structure (du dernier jour possible de la fondation au premier jour possible de la dissolution) ; pour le dernier, jusqu'à la fin des écosystèmes connus (aucune horloge système). Un instantané qu'aucun écosystème de la région ne recouvre est un problème, comme une région d'organisation absente de tous les écosystèmes.
- **Dates impossibles** (certaines seulement, quelle que soit la lecture des dates partielles) : appartenance ou poste qui commence avant la naissance, avant la fondation de la structure ou après sa dissolution, ou qui reste ouvert ou se prolonge après la dissolution.
- **Chevauchements** : une seule appartenance `Active` par joueur et par date, et pas deux postes du même type dans la même structure (identifiant, ou nom de structure hors du monde) ; chevauchement certain = problème, seulement possible (dates partielles) = doute.
- **WorldParams** : une année par jeu ; régions présentes dans les écosystèmes, paliers présents dans les seuls écosystèmes de la région en vigueur pendant l'année (un palier disparu est refusé ; aucun écosystème en vigueur cette année-là est une erreur).
- **Garde contre la fuite des noms réels** : dès qu'un pack `Real` ou `Names` est chargé, chaque `.json` de `Data/` (hors `_cache/`) est lu en arbre ; seules les valeurs de chaîne des champs de nom (`defaultName`, `shortName`, `aliases`, `nickname`, `givenName`, `familyName`, `organizationName`, à tout niveau, donc anciens noms, circuits, paliers, phases) sont comparées, décodées et normalisées en NFC, sans la provenance, les clés ni les identifiants. `label` n'est pas comparé : un libellé de règles cite des cartes et des armes admises (ADR-031). Un objet qui porte `givenName` et `familyName` ajoute aussi la valeur « givenName familyName ». Termes (cherchés comme mots entiers) : pseudos, alias et nom complet « prénom nom » (jamais le prénom ni le nom seuls) des personnes d'un pack `Real`, noms, abréviations, alias et anciens noms de ses structures, noms de ses tournois, `organizationName` de ses appartenances, postes, participants et résultats, et les noms de circuits, de paliers et de sponsors des packs de noms (pack `Names` ou dossier `names/` d'un pack `Real`). Un terme de moins de 4 caractères, de toute source, se garde en égalité exacte (casse ignorée, NFC) avec la valeur entière d'un champ `nickname`, `aliases`, `shortName`, `defaultName` ou `organizationName`, jamais comme mot d'un autre champ. Un terme égal au nom affiché d'une carte, d'un objet ou d'un module de jeu du jeu de base (identifiant lu comme un nom, préfixe de carte retiré, « _ » et « - » lus comme des espaces) n'est jamais gardé (ADR-031) : c'est une limite assumée (un pseudo réel égal à une carte n'est pas protégé). Les fiches réelles écartées (dès la lecture ou par les validateurs) alimentent aussi la garde ; un fichier d'un pack `Real` ou `Names` refusé par la lecture stricte (champ inconnu, JSON incomplet, `Validate()` en échec, identifiant en double) est compté par pack, sans nom, dans `LeakGuardIssues` (« pack P : N fichier(s) illisible(s) ou écarté(s) à la lecture ») ; si son JSON se lit en souple, ses champs de nom (pseudo, alias, abréviation, noms de structure, « prénom nom », `name` d'une entrée de noms hors carte, objet et module) sont gardés quand même ; un JSON illisible même en souple ne l'est pas. Entrée d'un pack de noms, par son identifiant dans le jeu de base chargé : cible écrite, sinon identifiant de circuit, de palier ou de sponsor (instantanés d'organisation) = gardée ; identifiant de carte (pool des règles), d'objet (règles) ou de module de jeu = ignorée (ADR-031) ; identifiant inconnu = gardée. Aucune exclusion « nom égal au nom de base » : elle se calculait sur l'arbre de travail et se contournait en recopiant le vrai nom dans le `defaultName` du même identifiant. Une entrée dont le nom est égal (NFC, casse ignorée) à la valeur d'un champ de nom de `Data/` produit un constat distinct, une fois par entrée : « pack P : entrée <id> : nom identique à un nom du jeu de base, à retirer du pack local » (sans le nom), en plus du constat de fichier ; il ne dit pas si c'est l'entrée qui est redondante ou `Data/` qui fuit : lire `Data/` avant de retirer l'entrée. Comparaison sans tenir compte de la casse, la limite de mot n'étant testée que du côté où le terme commence ou finit par une lettre ou un chiffre ; itération en ordre ordinal. Les constats vont dans `GameDataCatalog.LeakGuardIssues`, liste séparée de `Errors` : « fichier Data/x.json : contient un nom d'une entité du pack P (détail dans PackIssues) », sans nom ni identifiant d'entité (le type et l'identifiant sont dans `PackIssues`). Cette liste ne bloque pas la partie (une coïncidence, par exemple un pseudo réel égal à un mot d'un nom de club fictif, ne doit pas empêcher de charger) ; `Tools/validators` et le hook de commit la comptent comme des erreurs. `GameDataCatalog.GuardedNameCounts` donne, par pack `Real` ou `Names` chargé, le nombre de noms distincts gardés. Les entités `Custom` ne sont pas gardées.
- **Outil** : `dotnet run --project Tools/validators -- [--root <dossier>] [--packs a,b] [--no-local-packs]`. Codes : 0 propre ; 1 erreurs du jeu de base, constat de la garde (nom retrouvé dans `Data/`, entrée de noms identique à un nom du jeu de base, fichier de pack `Real` ou `Names` illisible ou écarté à la lecture), pack `Real` ou `Names` qui ne fournit aucun nom à garder, pack local illisible (tout problème de `ListPacks`, même si la nature du pack est inconnue : choix prudent, une erreur par pack), pack demandé introuvable ou écarté (la garde n'a pas tourné), ou données illisibles ; 2 arguments invalides (option inconnue, identifiant de pack vide ou blanc, `--root` vide ou invalide). Sans `--packs`, il charge en plus chaque pack local `Real` ou `Names` de `UserData/packs/` (un chargement par pack) pour la seule garde, affiche « garde : pack P : N nom(s) gardé(s) » puis « garde : N pack(s) local(aux) contrôlé(s) » ; `--no-local-packs` s'en passe. Le résumé (erreurs du jeu de base, erreurs de la garde, packs demandés non chargés, problèmes de pack, avertissements) est la dernière ligne, garde comprise. À lancer avant tout commit qui touche `Data/` : hook `.claude/hooks/garde-commit.sh` prévu, pas encore installé (projet : `Tools/validators/garde-commit.projet.sh`, essai : `Tools/validators/garde-commit.essai.sh`) : il ne lit que `tool_input.command`, se déclenche dès que la commande contient le mot git (git, git.exe, un chemin vers git, entre guillemets ou non, casse ignorée) puis plus loin le mot commit si `git status --porcelain -- Data/` n'est pas vide (faux positifs acceptés, refus par défaut), exclut `commit-tree` et `commit` valeur de `--grep`.
- **Limites connues (2026-12-08)** : la garde ne protège que ce que le pack contient (un pack local d'entrées toutes retirées ou ignorées compte 0 nom et fait échouer l'outil) ; une entrée de noms redondante et une fuite dans `Data/` donnent le même constat (à trancher en lisant `Data/`) ; les formes tirées des identifiants de carte, d'objet et de module (68 formes, dont des mots courants comme flash, smoke, scout, elite, nova, cache, knife, decoy, he, tmp) ne sont jamais gardées (ADR-031), donc un pseudo réel égal à l'une d'elles n'est protégé nulle part dans `Data/`, alors que le filtre n'évite aucun faux positif sur le `Data/` actuel depuis que `label` n'est plus lu (à retirer ou restreindre) ; un fichier `.json` d'un pack `Real` ou `Names` que le chargeur ne lit pas (racine du pack, dossier inconnu, sous-dossier) n'est ni gardé ni compté, et en mode par défaut l'outil n'affiche pas les `PackIssues` des packs locaux (premier piège de l'import) ; le constat « nom identique » cite l'identifiant de l'entrée, qui peut être un identifiant réel quand il est inconnu du jeu de base ; une coïncidence (nom fictif égal à un nom réel) bloque l'outil et donc tout commit qui touche `Data/`, sans acquittement possible : il faut renommer le nom fictif ; un fichier de pack refusé dont le JSON n'est pas lisible même en souple ne garde aucun nom (seul son compte est signalé) ; le lecteur souple ne lit que les champs de nom connus, un nom écrit sous une autre clé dans un fichier refusé n'est pas vu ; l'outil n'a pas de test automatique (vérifié à la main sur des racines jetables) ; un nom réel recopié dans un champ hors de la liste (`notes`, `label`, clés, identifiants, provenance) n'est pas vu, par choix (faux positifs), et la garde ne couvre que `Data/`, ni `Docs/`, ni `Research/`, ni les messages de commit ; un terme réel de 4 caractères ou plus qui est un mot courant donne un constat à vérifier à la main (non bloquant pour jouer) et n'a pas de liste d'exceptions acquittées ; le prénom ou le nom seuls ne sont pas gardés ; l'extrait d'un pack local illisible n'est jamais affiché ; le hook n'est pas installé, ignore un alias de git (« git ci ») et un script qui lance git lui-même, lit `git status` avant la commande (une même commande qui écrit dans `Data/` puis commite passe quand `Data/` était propre ; merge, cherry-pick, `commit-tree` puis `update-ref` passent aussi) et lit `tool_input.command` par python (python3, python ou `py -3`), sinon par sed. Un hook git `pre-commit` versionné qui lit l'index au moment du commit fermerait ces trous (à faire).

Reste (BACKLOG P0 n°1) : effectif actif maximal par structure, doublons de noms entre entités d'un pack, références d'objets des tournois et des règles au-delà de `CsRuleset.Validate`, champs non sourcés d'un pack au-delà de la provenance obligatoire ; et `mapPool` d'un tournoi réel resté sur l'ancien pool après un changement de pool (les cartes doivent figurer dans le pool des règles au premier jour : à sourcer un cas réel avant de relâcher la règle).

## Sauvegardes (phase 7)

JSON compressé, versionné (`saveVersion`) : graine, date, `CareerState` et état du monde, avec les entités générées et personnalisées au même schéma que `Data/`, et les traits de fiction tirés pour les joueurs réels sans bloc documenté. Jamais de données d'un pack réel recopiées dans une sauvegarde partagée.
