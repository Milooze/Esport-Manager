# Architecture — Esport Manager

Mise à jour : 2026-11-27, après la directive « game design et direction artistique ». Décisions argumentées : [DECISIONS.md](DECISIONS.md). Interface : [UI_BENCHMARK.md](UI_BENCHMARK.md). Arbitrages en attente : [QUESTIONS.md](../../QUESTIONS.md).

## Principes

- **Simulation en C# pur**, sans Unity, déterministe : une graine par sauvegarde (`DeterministicRng`), aucune horloge système. L'interface Unity 6 (UI Toolkit) affiche l'état et envoie des ordres ; elle ne contient aucune règle.
- **Données d'abord** : aucun paramètre de gameplay dans le code. Tout vient de `Data/`, lu en mode strict (un champ JSON inconnu est une erreur).
- **Provenance obligatoire** : chaque fichier de données porte `provenance.status` (`Sourced`, `Estimated`, `Unverified`, `Design`). Une valeur `Unverified` ne s'affiche jamais comme un fait.
- **Explicable** : chaque mécanique peut écrire dans un `DecisionLog` (« pourquoi une eco ? », « pourquoi cette perte de cohésion ? »).
- **Jeu de base neutre + packs** : identifiants et noms neutres dans `Data/` ; noms réels (circuits, clubs, jeu) par `NamePack` dans `UserData/packs/`, jamais versionné. Exception provisoire : armes et cartes réelles dans `Data/eras/`, en attendant la décision sur l'usage du projet (QUESTIONS.md, Q1).
- **Toujours compilable** : `dotnet test Tools/SimHarness/EM.Sim.Tests` compile le code avec les contraintes d'Unity 6 (netstandard2.1, C# 9) et lance les tests.

## Assemblies

| Assembly | Dossier | Dépend de | Contenu |
| --- | --- | --- | --- |
| `EM.Sim.Core` | `Assets/_Project/Scripts/Sim/Core` | rien (`noEngineReferences`) | RNG, journal de décisions, provenance, packs de noms, carrières (deux modes), pyramide compétitive, structures, joueurs (occupation, disponibilité, débauchage), ADN d'équipe et intégration des recrues |
| `EM.Sim.Games.CounterStrike` | `Assets/_Project/Scripts/Sim/Games/CounterStrike` | `EM.Sim.Core` | règles datées par version, économie round par round, décisions d'achat, format des matchs |
| `EM.Data` | `Assets/_Project/Scripts/Data` | Core, CounterStrike, Newtonsoft.Json | chargement strict et validation de `Data/` et des packs de `UserData/` |
| `EM.Game` | à créer (phase 3) | | démarrage, sauvegarde, services Unity |
| `EM.UI` | à créer | | écrans UI Toolkit |
| `EM.Tests.EditMode` | `Assets/_Project/Tests/EditMode` | les trois premières + NUnit | 58 tests, exécutés aussi hors Unity |
| Harnais | `Tools/SimHarness` | | `EM.Sim` (netstandard2.1, C# 9) compile Sim et Data ; `EM.Sim.Tests` (net10.0) lance les tests |

Espaces de noms : `EM.Sim.Core.*`, `EM.Sim.Games.CounterStrike.*`, `EM.Data.*`, `EM.Tests.*`.

## Deux modes de carrière (`EM.Sim.Core.Careers`)

`CareerFactory` crée un `CareerState`, racine de la sauvegarde côté simulation, à partir d'un `CareerStartConfig`.

| | Mode A « From Zero to Major » | Mode B « Équipe établie » |
| --- | --- | --- |
| Données d'entrée | `ModeAProfile` (`Data/world/careers`) | `ClubProfile` (`Data/teams/archetypes` ; clubs réels par pack) |
| Structure | créée de zéro ou mix amateur repris ; trésorerie quasi nulle ; aucun sponsor ; pas de gaming house | club existant : trésorerie, sponsors, gaming house, budget de transferts |
| Équipe | recrues générées avec défauts (`Flaw`) et occupations (`Occupation`) | ADN hérité (`TeamDna`) : style, autorité de l'IGL, hiérarchie, rigidité du système, cohésion, moral, tensions d'ego, crise, livres tactiques par carte |
| Direction | aucune (`Expectations` = null) | `BoardExpectations` : palier minimal, patience, pression des fans |
| Point de départ | circuit d'entrée de la pyramide | circuit actuel du club |
| Objectif affiché | `PathToMajor` | idem, plus le maintien au sommet |

Mécaniques déjà codées :
- `AvailabilityRules` : heures de scrim selon l'occupation ; l'équipe ne scrime que sur le créneau du joueur le moins disponible.
- `PoachingModel` : chance mensuelle qu'un club mieux placé approche un joueur ; le contrat protège.
- `RecruitIntegration` : perte de cohésion et semaines d'adaptation d'une recrue, selon la rigidité du système, son adéquation et les egos.

À venir : génération des recrues (identité, attributs, défauts), avancée du temps, finances mensuelles, IA des clubs.

## Pyramide compétitive (`EM.Sim.Core.Competition`)

- `EcosystemDefinition` : paliers (`TierDefinition`, rang 0 = base), circuits (`CircuitDefinition` : ladder, ligue, coupe, qualification, événement), passages (`ProgressionLink` : `TopFinishers`, `RankingThreshold`, `RankingPosition`, `Invitation`, `OpenRegistration`). Un écosystème par période et par région.
- Définis aujourd'hui (ADR-013, recherche du 2026-11-28) : `moderne-2023` (RMR, jusqu'au 1er janvier 2025), `moderne-2025-mrq` (Major Regional Qualifiers, jusqu'au 11 juin 2025) et `moderne-2025-vrs` (invitations au Major par le classement régional de Valve, sans qualification). Ladder et coupes ouvertes → ligue Open → Intermédiaire → Main → Advanced → circuit Tier 2-3 à points de classement → Tier 1 → qualifications du Major (avant juin 2025) → Major. Les noms réels (FACEIT, ESEA, ESL Challenger, CCT, RMR) sont dans le pack.
- `PyramidNavigator` : valide l'écosystème, donne les prochaines étapes et le chemin le plus court vers le Major.
- À faire : écosystèmes des ères 1999-2022, à tirer de `Research/histoire/` (QUESTIONS.md, Q3).

## Économie round par round (`EM.Sim.Games.CounterStrike`)

```
RulesetTimeline.GetAt(date du match) → CsRuleset
    économie (EconomyRules), format (MatchFormatRules), armes et équipements (ItemDefinition),
    paniers d'achat (BuyKit), pool de cartes, utilitaires (UtilityMechanics)

MatchEconomy (un match)
  début : TeamEconomy.StartHalf(camp, argent de départ), compteur de défaites à sa valeur initiale
  pour chaque round :
    BuyPlanner.Decide(équipe, match, règles, BuyPolicy) → BuyPlan et sa raison
        Pistol | Eco | HalfBuy | ForceBuy | HeroBuy | FullBuy
    BuyExecutor.Execute → achats par joueur (repli : full → force → demi → eco)
    [moteur de round, phase 5 : duels, utilitaires, pose ou désamorçage ; SaveAdvisor pour les saves] → RoundResult
    MatchEconomy.CompleteRound → RoundEconomyResolver :
        primes d'élimination par catégorie d'arme ou par arme (AWP),
        prime de victoire selon la condition (élimination, explosion, désamorçage, temps),
        bonus de défaite par paliers (remise à zéro ou décrément après une victoire, compteur initial par mi-temps),
        bonus de pose pour les T même en cas de défaite, primes du poseur et du désamorceur,
        bonus refusé aux T survivants au temps écoulé, plafond d'argent
      → MatchState.RegisterRoundWin : MR15 ou MR12, mi-temps, balle de match, prolongations MR3 par périodes
      → changement de camp et argent remis à zéro (argent de départ, puis argent de prolongation)
```

- Règles datées (21, un fichier par date) : `cs-1999-beta`, `cs16-2003`, `csgo-2012`, onze patchs de CS:GO (`csgo-2013-01-23` à `csgo-2022-11-18` : prime de l'AWP, M4A1-S, CZ75-Auto, défaite comptée en début de mi-temps, décrément du bonus, AWP à 5 balles, rotations du pool), `cs2-2023` et six patchs de CS2 (`cs2-2024-04-25` à `cs2-2026-07-08`). Toutes `Unverified`, car la provenance est par fichier et chaque fichier hérite de valeurs non vérifiées ; les notes de chacune disent ce qui est sourcé. Synthèse : `Research/economie/patchs-et-economie.md`.
- Limite connue : depuis le 14 mai 2019, Valve plafonne le compteur de défaites à 4 après versement ; `LossBonusTracker` le plafonne à la longueur du barème (5). Une équipe au maximum qui gagne touche donc 3 400 $ au lieu de 2 900 $ à sa défaite suivante. Correction de code à faire avant la phase 5.
- `BuyPolicy` (`Data/eras/buy-policies`) : profil d'achat d'un IGL. Les consignes du manager pourront le remplacer round par round (phase 5).

## Interface (`EM.UI`, à venir)

UI Toolkit, thème sombre de haute précision, esprit broadcast, animations sobres et fluides. La checklist fonctionnelle et la direction visuelle sont dans [UI_BENCHMARK.md](UI_BENCHMARK.md). L'interface lit l'état de la simulation et n'en contient aucune règle.

## Arborescence actuelle

```
D:\JEUX\CLAUDE\                       racine du dépôt ; le projet Unity y sera créé en phase 3
├─ Assets/_Project/
│  ├─ Scripts/Sim/Core/                  EM.Sim.Core
│  ├─ Scripts/Sim/Games/CounterStrike/   EM.Sim.Games.CounterStrike
│  ├─ Scripts/Data/                      EM.Data
│  └─ Tests/EditMode/                    EM.Tests.EditMode
├─ Data/
│  ├─ eras/rulesets/                     règles datées par version
│  ├─ eras/buy-policies/                 profils d'achat d'IGL
│  ├─ world/ecosystems/                  pyramides par période
│  ├─ world/careers/                     profils du mode A
│  └─ teams/archetypes/                  clubs fictifs du mode B
├─ UserData/packs/                       packs locaux (noms réels), non versionné
├─ Tools/SimHarness/                     compilation et tests hors Unity
├─ Docs/                                 TOOLS.md, STATUS.md, memory/ (ARCHITECTURE, DECISIONS, UI_BENCHMARK)
├─ Research/                             recherche sourcée (phase 1, en partie)
└─ QUESTIONS.md                          arbitrages demandés à l'utilisateur
```

## Points d'attention

- Phase 3 (2026-11-28, ADR-027) : projet Unity 6.3 LTS créé à la racine (URP, sans service en ligne), Newtonsoft 3.2.2 ajouté, réglages URP et scène d'exemple sous `Assets/_Project/` ; les quatre assemblies compilent dans Unity et les 60 tests y passent. Restent `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` et les scènes du jeu (`Docs/BACKLOG.md`, P0).
- Les tests de données retrouvent la racine du projet grâce à `PROMPT_MAITRE.md` : ne pas déplacer ce fichier sans mettre à jour `ProjectPaths.RootMarker`.
