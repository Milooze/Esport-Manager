---
paths:
  - "Assets/_Project/Scripts/Sim/**"
  - "Assets/_Project/Scripts/Data/**"
  - "Assets/_Project/Tests/**"
  - "Tools/SimHarness/**"
  - "Tools/runner/**"
---

# Règles de la simulation

Architecture : `Docs/memory/ARCHITECTURE.md`. Modèle du monde : `Docs/memory/WORLD_MODEL.md`.

## Contraintes de compilation

- `EM.Sim.Core`, `EM.Sim.Games.CounterStrike` et `EM.Data` ont `noEngineReferences: true` : aucun `using UnityEngine`.
- netstandard2.1 et C# 9 (contraintes d'Unity 6) : pas de `record` sans déclarer `IsExternalInit`, pas de `required`, pas de types de .NET 5+ absents de netstandard2.1.
- `Tools/SimHarness/EM.Sim` compile les mêmes fichiers que Unity ; un fichier ajouté sous `Assets/_Project/Scripts/Sim` ou `Data` y est repris automatiquement (vérifier le csproj si un dossier nouveau n'apparaît pas).
- Dépendances : Core ne dépend de rien ; le module CS dépend de Core ; `EM.Data` dépend des deux et de Newtonsoft.Json. Jamais l'inverse.

## Déterminisme

- Un `DeterministicRng` seedé par sauvegarde ; un flux séparé et seedé pour les aides de calcul (probabilités, banc d'essai) afin de ne pas perturber la partie.
- Aucune horloge système, aucun `Guid.NewGuid()`, aucun `Random` du framework, aucune itération sur un `Dictionary` ou un `HashSet` dont l'ordre influe sur le résultat.
- Même graine et mêmes ordres → même partie, au round près. Le match regardé et le résultat immédiat donnent le même score (la vue met en scène une trace, elle ne simule rien).

## Paramètres et explications

- Aucun nombre magique : tout seuil, poids ou probabilité vient de `Data/` (règles datées, profils, `WorldParams`). Les constantes de test vivent dans `Tests/EditMode/Fixtures`.
- Chaque décision notable écrit une `DecisionEntry` dans le `DecisionLog` : catégorie, message, et bientôt clé stable, paramètres et facteurs pondérés (UI_BENCHMARK, §6.3). Le noyau ne rédige pas les phrases du joueur : `EM.UI` les formule en fr-FR.
- Toute valeur incertaine exposée à l'interface sera une `Estimate<T>` (valeur, bornes, confiance, auteur).

## Joueurs réels (ADR-035, ADR-037, ADR-042)

- Niveau global : `RatingModel` (`Data/world/rating-models/`, `Design`) le calcule depuis les attributs et l'explique au `DecisionLog` ; le moteur de round ne lit jamais le niveau, seulement les attributs.
- Estimation d'un joueur réel : recalculée à la création de partie depuis les seules données sourcées de `Data/`, toujours présentée comme une estimation ; elle ne vit que dans la sauvegarde, jamais dans un fichier versionné. Jamais parmi ses entrées : statistique individuelle (HLTV ou autre), nationalité, langue, renommée, audience, âge comme niveau, caractère (personnalité, tempérament, traits de fiction compris) (ADR-042). Les ratings d'un complément de pack (ADR-040), jugement de l'utilisateur, l'emportent sur l'estimation.
- Traits d'un joueur réel sans bloc documenté : tirés par `DeterministicRng` dans une bande `Design` autour du neutre, avec un plancher sur le fair-play, la maîtrise de soi, la discipline et le professionnalisme ; rangés dans la sauvegarde et signalés comme traits de fiction ; jamais de `Flaw`.

## Règles datées

- Une règle de jeu change par un nouveau fichier daté (`CsRuleset`, `EcosystemDefinition`), jamais par un `if (année)` dans le code.
- `RulesetTimeline.GetAt(date)` donne les règles d'un match ; l'interface en déduit 24 ou 30 rounds, les prolongations et le plafond.

## Tests

- Chaque mécanique a ses tests EditMode (NUnit) dans `Assets/_Project/Tests/EditMode`, avec des valeurs de test (`TestRules`, `TestWorld`) et non des valeurs historiques non vérifiées. Aucun test n'attend une fiche `Real` précise de `Data/` : les tests de l'import et de ses voisins n'utilisent que la structure du dépôt (règles, écosystèmes, table d'import, entités fictives) ou une racine fictive, si bien qu'un import réel ne change aucun de leurs résultats (ADR-046). Exception voulue : `DataFilesTests` charge tout `Data/` et exige que chaque fiche, réelle comprise, reste valide et sans contenu privé.
- Avant tout commit : `dotnet test Tools/SimHarness/EM.Sim.Tests` vert ; dans Unity, les mêmes tests passent dans le Test Runner (EditMode).
- Le runner headless (`Tools/runner`, skill `simuler-periode`) écrit `Docs/Calibration/<AAAA-MM-JJ>-<sujet>.md`. Depuis la phase 3, il charge `Data/` et parcourt le calendrier sans simuler de saison ; avec le moteur de saison (phase 5), il simulera N années sur plusieurs graines et évaluera les critères chiffrés du GDD. Il ne charge aucun pack : s'il en charge un, ou s'il donne par joueur le niveau, les attributs estimés ou les traits d'un joueur réel, son rapport va dans `UserData/reports/`, jamais dans `Docs/` (ADR-040, ADR-042).
