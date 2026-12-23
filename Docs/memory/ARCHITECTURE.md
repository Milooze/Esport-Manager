# Architecture — Esport Manager

Mise à jour : 2026-12-01, schéma de données version 1 (ADR-033 à 036), après la fin de la phase 3 (ADR-029) et les réglages Unity (ADR-032). Décisions argumentées : [DECISIONS.md](DECISIONS.md). Interface : [UI_BENCHMARK.md](UI_BENCHMARK.md). Arbitrages en attente : [QUESTIONS.md](../../QUESTIONS.md).

## Principes

- **Simulation en C# pur**, sans Unity, déterministe : une graine par sauvegarde (`DeterministicRng`), aucune horloge système. L'interface Unity 6 (UI Toolkit) affiche l'état et envoie des ordres ; elle ne contient aucune règle.
- **Données d'abord** : aucun paramètre de gameplay dans le code. Tout vient de `Data/`, lu en mode strict (un champ JSON inconnu est une erreur).
- **Provenance obligatoire** : chaque fichier de données porte `provenance.status` (`Sourced`, `Estimated`, `Unverified`, `Design`). Une valeur `Unverified` ne s'affiche jamais comme un fait. Chaque `Validate()` signale une provenance absente ou sans statut (`ProvenanceStatus.Unknown`), et `GameDataCatalog.Errors` le rapporte au chargement (ADR-032).
- **Explicable** : chaque mécanique peut écrire dans un `DecisionLog` (« pourquoi une eco ? », « pourquoi cette perte de cohésion ? »).
- **`Data/` public (entités fictives et réelles sourcées) + packs locaux privés** (ADR-033, ADR-034) : `Data/` (dépôt public) admet les entités fictives et les entités réelles `Sourced` (identité publique, équipes, résultats, année de naissance seule ; contrôle `PublicDataRules`, ADR-039). Ce qui est privé ou estimé (personnalités, attributs, finances, notes, images) vit dans un pack de `UserData/packs/` (jamais versionné), chargé seulement à la demande par `GameDataCatalog.Load(racine, packs)` ; ni les tests ni le runner n'en lisent. Armes et cartes : identifiants et libellés réels admis dans `Data/eras/`, le jeu n'étant pas distribué (ADR-031, ADR-033).
- **Lecture stricte** (ADR-034) : `schemaVersion` vérifiée avant tout, clés en double refusées, champs obligatoirement écrits (`FieldPresence`), dates partielles (`PartialDate`) ; `Tools/migrations` met les fichiers à la version courante.
- **Toujours compilable** : `dotnet test Tools/SimHarness/EM.Sim.Tests` compile le code avec les contraintes d'Unity 6 (netstandard2.1, C# 9) et lance les tests.

## Assemblies

| Assembly | Dossier | Dépend de | Contenu |
| --- | --- | --- | --- |
| `EM.Sim.Core` | `Assets/_Project/Scripts/Sim/Core` | rien (`noEngineReferences`) | RNG, journal de décisions, provenance, dates partielles et périodes, packs de noms, carrières (deux modes), pyramide compétitive et tournois, structures (`Organization`), joueurs et staffs (`Player`, `StaffMember`), paramètres du monde (`WorldParams`), ADN et climat d'équipe, intégration des recrues |
| `EM.Sim.Games.CounterStrike` | `Assets/_Project/Scripts/Sim/Games/CounterStrike` | `EM.Sim.Core` | règles datées par version, économie round par round, décisions d'achat, format des matchs, arbre des technologies tactiques |
| `EM.Data` | `Assets/_Project/Scripts/Data` | Core, CounterStrike, Newtonsoft.Json | chargement strict et validation de `Data/` et des packs de `UserData/`, écriture (`DataJsonWriter`), migration (`DataMigrator`) ; validation entre fichiers dans `Validation/` (`DataValidator`, `PublicDataRules`, `LicenseList` pour la liste de `Data/LICENSES.md`, et `ValidatorCli`, la logique de `Tools/validators`, placée ici pour que SimHarness teste ses codes de sortie) |
| `EM.Game` | `Assets/_Project/Scripts/Game` | Core, CounterStrike, Data | démarrage, sauvegarde, services Unity (phase 7) ; vide aujourd'hui |
| `EM.UI` | `Assets/_Project/Scripts/UI` | Game, Core, CounterStrike | présentateurs des écrans UI Toolkit (phases 6 et 7) ; vide aujourd'hui |
| `EM.DebugTools` | `Assets/_Project/Scripts/DebugTools` | Game, UI, Core, CounterStrike | menu F1 (phase 7) ; vide aujourd'hui |
| `EM.Editor` | `Assets/_Project/Scripts/Editor` | toutes les assemblies du jeu ; plateforme Editor seulement | outils de l'éditeur ; vide aujourd'hui |
| `EM.Tests.EditMode` | `Assets/_Project/Tests/EditMode` | Core, CounterStrike, Data + NUnit, Newtonsoft.Json | 663 tests (2026-12-23), exécutés aussi hors Unity |
| Harnais | `Tools/SimHarness` | | `EM.Sim` (netstandard2.1, C# 9) compile Sim et Data ; `EM.Sim.Tests` (net10.0) lance les tests |
| Runner | `Tools/runner` | `EM.Sim` (harnais) | `EM.Runner` (net10.0) : rapport de calibration dans `Docs/Calibration/` (skill `simuler-periode`) |
| Validateurs | `Tools/validators` | `EM.Sim` (harnais) | exécutable (net10.0) qui appelle `ValidatorCli` ; à 0 avant tout commit qui touche `Data/` (ADR-038) |
| Ingestion | `Tools/ingestion` | `EM.Sim` (harnais) | `EM.Ingestion` (net10.0) : API MediaWiki de Liquipedia, cache, résultats de tournoi, import vers `Data/` (ADR-024, ADR-044 à ADR-046) ; tests dans `EM.Ingestion.Tests` (faux serveur, aucun réseau) |

Le « noyau » désigne `EM.Sim.Core` et `EM.Sim.Games.CounterStrike`. Les dépendances vont toujours vers lui : le noyau et `EM.Data` ne référencent jamais `EM.Game`, `EM.UI`, `EM.DebugTools` ni `EM.Editor`, et `EM.UI` passe par `EM.Game` (instantanés et commandes) au lieu de lire `EM.Data`. Les quatre assemblies vides contiennent chacune un fichier repère `internal`, car Unity ne compile pas une Assembly Definition sans script.

Espaces de noms : `EM.Sim.Core.*`, `EM.Sim.Games.CounterStrike.*`, `EM.Data.*`, `EM.Game.*`, `EM.UI.*`, `EM.DebugTools.*`, `EM.Editor.*`, `EM.Tests.*`, `EM.Runner`. Dans `EM.Editor`, le nom `Editor` désigne l'espace de noms : écrire `UnityEditor.Editor` en entier pour un inspecteur.

## Deux modes de carrière (`EM.Sim.Core.Careers`)

`CareerFactory` crée un `CareerState`, racine de la sauvegarde côté simulation, à partir d'un `CareerStartConfig`.

| | Mode A « From Zero to Major » | Mode B « Équipe établie » |
| --- | --- | --- |
| Données d'entrée | `ModeAProfile` (`Data/world/careers`) | `Organization` (`Data/teams` ; clubs réels sourcés de `Data/` (ADR-039), fictifs, ou personnalisés par pack) et son instantané au départ |
| Structure | créée de zéro ou mix amateur repris ; trésorerie quasi nulle ; aucun sponsor ; pas de gaming house | club existant : trésorerie, sponsors, gaming house, budget de transferts |
| Équipe | recrues générées avec défauts (`Flaw`) et occupations (`Occupation`) | ADN hérité (`TeamDna` : style, autorité de l'IGL, hiérarchie, rigidité du système) et climat du vestiaire (`TeamClimate` : cohésion, moral, tensions d'ego, crise, livres tactiques par carte ; neutre s'il n'est pas documenté) |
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
- `EcosystemDefinition.Validate()` vérifie l'écosystème ; `PyramidNavigator` refuse un écosystème invalide, puis donne les prochaines étapes et le chemin le plus court vers le Major.
- À faire : écosystèmes des ères 1999-2022, à tirer de `Research/histoire/` (ADR-014 ; question de recherche P5).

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

- Règles datées (22, un fichier par date) : `cs-1999-beta`, `cs16-2003`, `csgo-2012`, douze patchs de CS:GO (`csgo-2013-01-23` à `csgo-2022-11-18` : prime de l'AWP, M4A1-S, CZ75-Auto, défaite comptée en début de mi-temps, décrément du bonus, plafond du compteur de défaites, AWP à 5 balles, rotations du pool), `cs2-2023` et six patchs de CS2 (`cs2-2024-04-25` à `cs2-2026-07-08`). Toutes `Unverified`, car la provenance est par fichier et chaque fichier hérite de valeurs non vérifiées ; les notes de chacune disent ce qui est sourcé. Synthèse : `Research/economie/patchs-et-economie.md`.
- Plafond du compteur de défaites après versement (4 depuis le 14 mai 2019) : `EconomyRules.LossCountCapAfterPayout`, appliqué par `LossBonusTracker` (ADR-025). Non reproduits : le compteur sans plafond du 13 mars au 14 mai 2019 et le bonus de la 1.6 commun aux deux camps (`Docs/BACKLOG.md`, P3).
- `BuyPolicy` (`Data/eras/buy-policies`) : profil d'achat d'un IGL. Les consignes du manager pourront le remplacer round par round (phase 5).

## Interface (`EM.UI`)

UI Toolkit, thème sombre de haute précision, esprit broadcast, animations sobres et fluides. La checklist fonctionnelle et la direction visuelle sont dans [UI_BENCHMARK.md](UI_BENCHMARK.md). L'interface lit l'état de la simulation et n'en contient aucune règle. L'assembly existe, vide ; les gabarits vont dans `Assets/_Project/UI/UXML`, les feuilles de style dans `UI/USS`, les thèmes et variables `--em-*` dans `UI/Themes`.

## Scènes

`Assets/_Project/Scenes/` : `Boot`, `MainMenu`, `Game`, dans cet ordre dans les paramètres de build. Elles sont vides (ni caméra ni lumière) : l'amorce (chargement de `Data/`, passage au menu), les `UIDocument` et leurs `PanelSettings` arrivent avec la coque de la phase 7.

## Runner headless (`Tools/runner`)

```
dotnet run --project Tools/runner -- --from 2026-01-05 --years 3 --seeds 1-5 --name <sujet>
  RunnerOptions.Parse   options obligatoires --from, --years, --seeds ; --out, --name, --date ; codes de sortie 0, 1, 2
  GameDataCatalog.Load  Data/ (et les packs de noms de UserData/) ; erreurs de validation listées
  CalendarSurvey.Run    jour par jour : règles datées et écosystème en vigueur par région
  CalibrationReport     Docs/Calibration/<AAAA-MM-JJ>-<sujet>.md : exécution, paramètres, graines (empreinte du générateur),
                        contenu chargé et provenance, calendrier ; « aucune saison simulée » jusqu'au moteur de la phase 5
```

L'horloge du système ne sert qu'aux métadonnées du rapport (date, durée) et n'entre jamais dans la simulation.

## Arborescence actuelle

```
D:\JEUX\CLAUDE\                       racine du dépôt et du projet Unity
├─ Assets/_Project/
│  ├─ Scripts/Sim/Core/                  EM.Sim.Core
│  ├─ Scripts/Sim/Games/CounterStrike/   EM.Sim.Games.CounterStrike
│  ├─ Scripts/Data/                      EM.Data
│  ├─ Scripts/Game/                      EM.Game
│  ├─ Scripts/UI/                        EM.UI
│  ├─ Scripts/DebugTools/                EM.DebugTools
│  ├─ Scripts/Editor/                    EM.Editor (Editor seulement)
│  ├─ UI/                                UXML/, USS/, Themes/
│  ├─ Art/ · Audio/ · Data/ · ThirdParty/  assets du jeu de base (README dans chaque dossier)
│  ├─ Scenes/                            Boot, MainMenu, Game
│  ├─ Settings/                          réglages URP
│  └─ Tests/EditMode/                    EM.Tests.EditMode
├─ Data/
│  ├─ eras/rulesets/                     règles datées par version
│  ├─ eras/buy-policies/                 profils d'achat d'IGL
│  ├─ world/ecosystems/                  pyramides par période
│  ├─ world/careers/                     profils du mode A
│  ├─ world/params/                      paramètres annuels du monde (à remplir)
│  └─ teams/                             clubs fictifs (Organization)
├─ UserData/packs/                       packs locaux (pack réel, pack personnel, noms), non versionnés
├─ Tools/SimHarness/                     compilation et tests hors Unity
├─ Tools/runner/                         runner headless de calibration (EM.Runner)
├─ Tools/migrations/                     migration des données vers la version courante du schéma
├─ Tools/validators/                     validation entre fichiers de Data/ (ValidatorCli)
├─ Tools/ingestion/                      import Liquipedia (API MediaWiki) vers Data/
├─ Docs/                                 TOOLS.md, STATUS.md, Calibration/, memory/ (ARCHITECTURE, DECISIONS, UI_BENCHMARK)
├─ Research/                             recherche sourcée (phase 1, en partie)
└─ QUESTIONS.md                          arbitrages demandés à l'utilisateur
```

## Points d'attention

- Phase 3 terminée (ADR-027, ADR-029) : projet Unity 6.3 LTS à la racine (URP, sans service lié au projet), huit assemblies qui compilent, scènes `Boot`, `MainMenu`, `Game`, runner headless. Depuis l'ADR-032 : packages et collecte vers Unity revus, provenance signalée au chargement, 87 tests verts dans Unity et hors Unity.
- `submitAnalytics: 1` (statistiques matérielles) reste dans les réglages : l'éditeur 6000.3 n'offre aucune interface pour le couper, quelle que soit la licence, et son effet sur un build n'est pas mesuré (ADR-032, BACKLOG P1 n°13).
- `EM.DebugTools` est compilé dans tous les builds : son exclusion des builds publiés (`defineConstraints`) se tranche avec le menu F1 (phase 7).
- `SampleSceneProfile` (bloom, vignette, tonemapping, flou de mouvement du modèle URP) reste le profil de volume de `PC_RPAsset` et `Mobile_RPAsset` : à remplacer ou à renommer en phase 6.
- Les tests de données retrouvent la racine du projet grâce à `PROMPT_MAITRE.md` : ne pas déplacer ce fichier sans mettre à jour `ProjectPaths.RootMarker`.
- Un build n'embarque ni `Data/` ni `PROMPT_MAITRE.md` : `ProjectPaths` y lèverait `DirectoryNotFoundException`. Les chemins à deux modes (dépôt en éditeur, `StreamingAssets` dans un build) sont au BACKLOG (P1 n°12).
