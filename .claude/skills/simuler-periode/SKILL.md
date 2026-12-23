---
name: simuler-periode
description: Lancer le runner headless sur une période et plusieurs graines, puis produire le rapport de calibration dans Docs/Calibration/. À utiliser pour vérifier l'équilibrage, après un réglage de la simulation ou avant une revue de réalisme.
---

# Simuler une période

Le runner headless est `Tools/runner` (net10.0, sur `EM.Sim`). Depuis la phase 3, il charge `Data/`, parcourt le calendrier de la période jour par jour et écrit le rapport, mais il ne simule encore aucune saison : le moteur de saison arrive en phase 5 (`Docs/BACKLOG.md`, P1). Tant qu'il manque, le rapport le dit en tête : ne conclus rien sur l'équilibrage et n'ajoute aucun chiffre à la main.

1. **Paramètres** : date de départ (v0.1 : la date d'état de `Data/`, `Data/world/data-state/etat-cs.json`, ADR-043 ; tant qu'elle est nulle, toute date que couvrent les données, par exemple 2026-01-05 ; une autre date reste possible pour une calibration, le rapport la signale), nombre d'années (v0.1 : 2 à 3 saisons), graines (5 au moins, ex. `1-5`), sujet du rapport en kebab-case. Le mode (Histoire ou Libre) et le choix d'un pack local viendront avec le moteur de saison ; un rapport fait avec un pack, ou qui donne par joueur le niveau ou les traits d'un joueur réel, ira dans `UserData/reports/`, jamais dans `Docs/` (ADR-040, ADR-042).
2. **Préparer** : `dotnet test Tools/SimHarness/EM.Sim.Tests` vert ; aucun fichier de `Data/` modifié sans test.
3. **Lancer** depuis la racine du dépôt :
   ```
   dotnet run --project Tools/runner -- --from 2026-01-05 --years 3 --seeds 1-5 --name <sujet>
   ```
   - `--seeds` accepte `1-5`, `1,2,7` ou `1-3,10` ; `--out <dossier>` change le dossier (défaut : `Docs/Calibration` à la racine ; un chemin relatif part du dossier courant) ; `--date AAAA-MM-JJ` fixe la date du rapport (défaut : aujourd'hui) ; `--help` affiche l'aide.
   - Le rapport s'appelle `<AAAA-MM-JJ>-<sujet>.md` : le même sujet le même jour écrase le précédent.
   - Codes de sortie : 0 rapport écrit ; 1 données invalides (rapport écrit, erreurs listées) ou illisibles (aucun rapport) ; 2 arguments invalides.
   - Lance-le en arrière-plan s'il dépasse 2 minutes. Il n'existe pas encore de lancement dans Unity (`EM.Editor` ne contient pas de runner).
4. **Rapport**, aujourd'hui : exécution (date, commande, durée), paramètres, graines avec l'empreinte du générateur (une empreinte qui change d'un rapport à l'autre signale un générateur modifié), contenu chargé avec sa provenance, erreurs de validation, règles datées et écosystèmes en vigueur sur la période.
   À partir de la phase 5, il ajoutera chaque critère chiffré de `Docs/GDD.md` (section Calibration) avec la valeur simulée (moyenne et dispersion entre graines), la cible et le verdict (atteint, proche, raté), puis les dominations par saison, la distribution des carrières, les salaires par palier, le nombre d'organisations, les transferts (volume, cascades, crédibilité) et les anomalies du `DecisionLog`.
5. **Conclure** (dès que des saisons sont simulées) : trois écarts principaux et une hypothèse de réglage pour chacun ; enchaîner avec le skill `revue-realisme` si la période a un équivalent réel.
6. **Consigner** : une ligne dans `Docs/JOURNAL.md` avec le lien du rapport.
