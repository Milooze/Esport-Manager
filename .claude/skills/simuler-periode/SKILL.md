---
name: simuler-periode
description: Lancer le runner headless sur une période et plusieurs graines, puis produire le rapport de calibration dans Docs/Calibration/. À utiliser pour vérifier l'équilibrage, après un réglage de la simulation ou avant une revue de réalisme.
---

# Simuler une période

Le runner headless arrive en phase 5 (`Docs/BACKLOG.md`). Tant qu'il n'existe pas, dis-le et arrête-toi : ne fabrique pas de rapport.

1. **Paramètres** : date de départ et de fin (v0.1 : départ le 2026-01-05, 2 à 3 saisons), mode (Histoire ou Libre), graines (5 au moins, ex. 1 à 5), jeu de données (base neutre, ou pack local si l'utilisateur le demande).
2. **Préparer** : `dotnet test Tools/SimHarness/EM.Sim.Tests` vert ; aucun fichier de `Data/` modifié sans test.
3. **Lancer**, au choix :
   - hors Unity (prévu) : `dotnet run --project Tools/runner -- --from 2026-01-05 --years 3 --seeds 1-5 --out Docs/Calibration` ;
   - dans Unity en batch (prévu) : `unity run D:\JEUX\CLAUDE -- -executeMethod EM.Editor.HeadlessRunner.Run -from 2026-01-05 -years 3 -seeds 1-5` (éditeur fermé sur ce projet).
   Lance-le en arrière-plan s'il dépasse 2 minutes.
4. **Rapport** `Docs/Calibration/<AAAA-MM-JJ>-<sujet>.md` : paramètres et graines, durée, puis chaque critère chiffré de `Docs/GDD.md` (section Calibration) avec la valeur simulée (moyenne et dispersion entre graines), la cible et le verdict (atteint, proche, raté). Ajoute dominations par saison, distribution des carrières, salaires par palier, nombre d'organisations, transferts (volume, cascades, crédibilité), et les anomalies du `DecisionLog`.
5. **Conclure** : trois écarts principaux et une hypothèse de réglage pour chacun ; enchaîner avec le skill `revue-realisme` si la période a un équivalent réel.
6. **Consigner** : une ligne dans `Docs/JOURNAL.md` avec le lien du rapport.
