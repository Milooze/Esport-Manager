# DATA_SCHEMA — schéma des données

Version du schéma : **0** (2026-11-28). Le chargement est strict (`JsonDataLoader`, `MissingMemberHandling.Error`) : ce document suit les types C# ; en cas d'écart, le code fait foi et ce document se corrige. Règles d'écriture : `.claude/rules/data.md`.

## Conventions communes

| Règle | Détail |
| --- | --- |
| Fichiers | un JSON par entité, UTF-8, nom = `id` (kebab-case ASCII) |
| Dates | ISO 8601 `AAAA-MM-JJ` ; `validFrom` (inclus) / `validUntil` (exclu ; null = période ouverte) |
| Argent | dollars US entiers (ADR-017) |
| Échelles | attributs 1 à 20 ; ratios et probabilités entre 0 et 1 |
| Énumérations | écrites par le nom d'une seule valeur (`"Aggressive"`), jamais par leur numéro ni par une liste de noms : le chargement refuse les deux |
| Noms | `defaultName` neutre ; nom réel seulement par un `NamePack` de `UserData/packs/` |
| Provenance | objet `provenance` obligatoire dans chaque fichier de `Data/` : `status` (`Sourced`, `Estimated`, `Unverified`, `Design`), `sources` (chaînes : titre, URL, « consulté le AAAA-MM-JJ »), `notes` (méthode d'estimation, points à vérifier). Chaque `Validate()` signale un fichier sans `provenance` ou sans `status` (`Unknown`, la valeur par défaut, qui ne s'écrit pas), et `GameDataCatalog.Errors` le rapporte au chargement. Les packs de noms (`NamePack`) n'en portent pas encore (phase 4) |

## Dossiers et types existants

| Dossier | Type C# | Rôle |
| --- | --- | --- |
| `Data/eras/rulesets/` | `CsRuleset` | règles de Counter-Strike datées par version et par patch |
| `Data/eras/buy-policies/` | `BuyPolicy` | profil d'achat d'un IGL |
| `Data/world/ecosystems/` | `EcosystemDefinition` | pyramide compétitive d'une période |
| `Data/world/careers/` | `ModeAProfile` | paramètres de départ du mode A |
| `Data/teams/archetypes/` | `ClubProfile` | clubs fictifs du mode B |
| `UserData/packs/` | `NamePack` | noms réels, local, jamais versionné |

### `CsRuleset` (`EM.Sim.Games.CounterStrike.Rules`)

- `id`, `label`, `gameVersion` (`Cs1x`, `Cs16`, `CsSource`, `CsGo`, `Cs2`), `validFrom`, `provenance`.
- `economy` (`EconomyRules`) : `startMoney`, `maxMoney`, `lossBonusLadder` (paliers), `lossBonusAfterWin` (`Reset`, `DecrementOne`), `startingLossCount`, `lossCountCapAfterPayout` (absent avant le 2019-05-14), `winRewards` (par condition : `Elimination`, `BombDetonated`, `BombDefused`, `TimeExpired`), `plantBonusOnLoss`, `planterReward`, `defuserReward`, `noLossBonusForTSurvivorsOnTimeExpiry`, `killRewards` (par catégorie d'arme : `category`, `amount`), `overtimeStartMoney`.
- `matchFormat` (`MatchFormatRules`) : `roundsPerHalf` (15 ou 12), `overtimeEnabled`, `overtimeRoundsPerHalf`, `switchSidesAtOvertimeStart`.
- `utility` (`UtilityMechanics`) : `molotovAvailable`, `volumetricSmokes`, `heClearsSmoke`.
- `items` (`ItemDefinition`) : `id`, `category` (`Pistol`, `Smg`, `Shotgun`, `Rifle`, `SniperRifle`, `MachineGun`, `Knife`, `Grenade`, `Taser`, `Armor`, `DefuseKit`…), `price`, `killRewardOverride` (prime propre à l'arme ; null = celle de sa catégorie), `magazineSize`, `buyableBy`.
- `buyKits` (`BuyKit`) : `type` (`Pistol`, `Eco`, `HalfBuy`, `ForceBuy`, `HeroBuy`, `FullBuy`), `side` (`Terrorists`, `CounterTerrorists`), `itemIds`.
- `mapPool` : identifiants de cartes.
- Choix à la date d'un match : `RulesetTimeline.GetAt(date)`. Un patch = un nouveau fichier `<jeu>-<AAAA-MM-JJ>.json`.

### `BuyPolicy`

`id`, `minPlayersForFullBuy`, `allowHeroBuy`, `buyBonusRoundAfterPistolWin`, `forceWhenOpponentOnMatchPoint`, `forceWhenLossBonusMaxed`, `saveBelowWinChance` (0 à 1), `minEquipmentValueToSave`, `provenance`.

### `EcosystemDefinition` (`EM.Sim.Core.Competition`)

- `id`, `gameModuleId` (`cs`), `validFrom`, `validUntil`, `regionIds`, `provenance`.
- `tiers` (`TierDefinition`) : `id`, `rank` (0 = base de la pyramide), `defaultName`.
- `circuits` (`CircuitDefinition`) : `id`, `tierId`, `defaultName`, `format` (`Ladder`, `LeagueSeason`, `Cup`, `Qualifier`, `Event`), `isOnline`, `seasonsPerYear`, `awardsRankingPoints`, `isMajor`.
- `links` (`ProgressionLink`) : `fromCircuitId`, `toCircuitId`, `rule` (`TopFinishers`, `RankingThreshold`, `RankingPosition`, `Invitation`, `OpenRegistration`), `value`.
- Fichiers : `moderne-2023` (jusqu'au 2025-01-01), `moderne-2025-mrq` (jusqu'au 2025-06-11), `moderne-2025-vrs` (depuis).

### `ModeAProfile` (`EM.Sim.Core.Careers`)

`id`, `startingCash`, `monthlyUpkeep`, `entryCircuitId`, `rosterSize`, `rosterSkillMin`, `rosterSkillMax`, `flawChances` (`flaw` : `TiltProne`, `InconsistentAim`, `Undisciplined`, `EgoClashes` ; `chance`), `occupations` (`occupation` : `FullTimePlayer`, `Student`, `PartTimeJob`, `FullTimeJob` ; `share`), `availability.weeklyScrimHours`, `poaching` (`baseMonthlyChance`, `noContractMultiplier`, `amateurContractMultiplier`, `semiProContractMultiplier`, `proContractMultiplier`, `visibilityWeight`, `maxMonthlyChance`), `provenance`.

### `ClubProfile`

- `id`, `defaultName`, `regionId`, `activeFromYear`, `activeUntilYear`, `startingCash`, `monthlyUpkeep`, `transferBudget`, `sponsorIds`, `hasGamingHouse`, `reputation` (0 à 1), `fanBase`, `currentCircuitId`, `provenance`.
- `dna` (`TeamDna`) : `playstyle` (`Structured`, `Aggressive`, `Hybrid`, `Reactive`), `iglAuthority` (`Dictatorial`, `Collaborative`, `Contested`), `hierarchy` (`IglCentric`, `StarCentric`, `Flat`), `systemRigidity`, `cohesion`, `morale`, `egoTension` (0 à 1), `inCrisis`, `mapBooks` (`MapBook` : `mapId`, `maturity`).
- `expectations` (`BoardExpectations`) : `minimumTierRank`, `patience`, `fanPressure`.
- Un club réel (pack) suit l'ADR-016 : ADN documenté par des sources datées, sinon `Estimated` avec sa méthode.

### `NamePack` (`EM.Sim.Core.Common`)

`id`, `names` : liste de `{ id, name }` qui remplacent le `defaultName` des entités au moment de l'affichage. Seulement dans `UserData/packs/`.

## Types prévus (phase 4, schéma version 1)

Ils seront ajoutés avec leur type C#, leurs tests et un champ `schemaVersion` sur chaque fichier ; les fichiers de la version 0 seront migrés par un script.

| Type | Dossier prévu | Champs principaux |
| --- | --- | --- |
| `Player` | `Data/players/` (fictifs) ou pack | identité, pseudos successifs datés, nationalité, langues, date de naissance si publique, rôles, historique d'équipes daté, attributs datés (techniques, mentaux, physiques, cachés), personnalité, défauts (joueurs générés seulement), occupation, contrat, sources |
| `Organization` | `Data/teams/` | noms successifs datés, région, rosters datés, staff, finances estimées, ADN, sponsors |
| `Tournament` | `Data/tournaments/` | organisateur, dates, palier, format par phase, dotation et points par place, pool de cartes, participants, résultats |
| `EraMeta` | `Data/eras/meta/` | version du jeu, paramètres de méta, technologies tactiques disponibles |
| `TacticalTechnology` | `Data/eras/tech/` | id, prérequis, date d'apparition historique ou probabilité de découverte, effets, sensibilité aux patchs |
| `WorldParams` | `Data/world/params/` | par année : niveau moyen et plafond, sophistication tactique, cashprizes et salaires par palier, sponsors, audiences, nombre d'organisations, taille des staffs ; `projected: true` au-delà de la dernière année documentée |
| `StaffMember` | `Data/staff/` ou pack | poste, attributs, effets, contrat |

Règles transverses de ces types : chaque champ factuel d'une entité réelle porte sa source ; chaque estimation `"estimated": true` et sa méthode ; un doute `"uncertain": true`. Validateurs (`Tools/validators/`) : références cassées, rosters qui se chevauchent, dates impossibles, champs non sourcés, doublons.

## Sauvegardes (phase 7)

JSON compressé, versionné (`saveVersion`), contenant la graine, la date, le `CareerState` et l'état du monde ; jamais de données du pack réel recopiées dans une sauvegarde partagée.
