---
paths:
  - "Data/**"
  - "UserData/**"
  - "Tools/ingestion/**"
  - "Tools/validators/**"
  - "Tools/migrations/**"
---

# Règles des données

Schéma de référence : `Docs/DATA_SCHEMA.md` (version 1, ADR-034). Chargement : `EM.Data` (`GameDataCatalog`, `JsonDataLoader`).

## Fichiers

- Un fichier JSON par entité, UTF-8 sans BOM, indentation de 2 espaces, fins de ligne LF ; `DataJsonWriter` écrit dans ce style. Nom du fichier = `id` (kebab-case ASCII, ex. `club-crown-static.json`).
- `schemaVersion` en tête de chaque fichier ; une autre version est refusée au chargement. Mise à jour : `dotnet run --project Tools/migrations` (une copie `.v0.bak` protège chaque fichier de `UserData/` modifié).
- Lecture stricte : un champ inconnu ou une clé en double est une erreur ; tout nombre, booléen, date ou énumération non nullable s'écrit, comme tout champ `[MustBeWritten]` (null compris : période ouverte, structure active, tournoi international). Tout nouveau champ passe d'abord par le type C# et par `Docs/DATA_SCHEMA.md`.
- Dates ISO 8601 ; une date de source imprécise reste partielle (`"2019"`, `"2019-05"`), jamais complétée par un jour inventé. Périodes : `validFrom` inclus, `validUntil` exclu ; tournois et phases : `startDate` et `endDate` inclus.
- Montants en dollars US entiers (ADR-017), inconnus = `null`, jamais 0. Attributs décimaux de 1 à 20 (10 = neutre).
- Identifiants techniques neutres. Aucun nom réel de club, de joueur, de staff, de tournoi, de circuit ou de marque dans `Data/`, qui n'admet que des entités `Fictional` : les entités réelles vivent dans un pack de `UserData/packs/`, et les noms réels d'entités du jeu de base passent par un `NamePack` (ADR-012, ADR-033). Armes et cartes : identifiants et libellés réels admis (`ak47`, `de_inferno`), le jeu n'étant pas distribué (ADR-031, ADR-033). Préfixes réservés : `custom-` (créations de l'utilisateur), `gen-` (entités générées).

## Provenance (obligatoire)

- Chaque fichier porte `provenance` : `status` (`Sourced`, `Estimated`, `Unverified`, `Design`), `sources` (une chaîne par source : titre, URL, « consulté le AAAA-MM-JJ »), `notes`, `uncertain` (facultatif).
- `Sourced` exige une source ; `Estimated` exige sa méthode dans `notes` ; `uncertain: true` exige la nature du doute dans `notes`. `Unverified` ne s'affiche jamais comme un fait ; `Design` est un choix de jeu.
- Provenance de bloc : un bloc (identité, naissance, profil, appartenance, contrat, instantané, personnalité, tempérament, poste) peut porter la sienne ; absente, il hérite de celle du fichier.
- Source d'une page Liquipedia : permalien `index.php?title=<page>&oldid=<révision>` et date de consultation ; le script garde la révision dans `Data/_cache/` pour sauter les pages inchangées.

## Personnes et structures réelles (ADR-015, ADR-033, ADR-035)

- Seulement dans un pack de `UserData/packs/`, jamais dans `Data/`, les tests, les fixtures ni un rapport versionné. `Research/` n'accueille ni fiche, ni trait, ni note de personnalité, ni doute sur une personne réelle (ils vont dans les `notes` du bloc du pack, pas dans `Research/questions-ouvertes.md`) ; la recherche historique sourcée sur des faits publics y reste.
- Personnalité et tempérament : à partir de comportements publics documentés et sourcés (bloc `Sourced` avec une preuve par trait renseigné), favorables ou non ; sinon bloc absent, et chaque partie tire des traits de fiction. Jamais de triche, de crime, d'addiction, de santé, de vie privée ni d'accusation ; aucun `Flaw`.
- Attributs de jeu : toujours `Estimated`, avec la méthode. Naissance : l'année seule. Contrat, finances, ADN : provenance propre ; climat du vestiaire et autorité d'IGL contestée : seulement avec une source.

## Collecte

- **Liquipedia** (ADR-024, ADR-026) : API seulement, jamais de page HTML.
  - Sans `LPDB_API_KEY` : API MediaWiki (`action=query` et wikitext) ; 1 requête toutes les 2 s au plus ; `action=parse` évité, 1 toutes les 30 s au plus.
  - gzip, un seul client HTTP réutilisé, une seule IP, aucune parallélisation.
  - Cache local systématique dans `Data/_cache/` (ignoré par git) : une page déjà en cache n'est pas redemandée.
  - User-Agent `EsportManager/0.1 (<contact>)`, contact lu dans `EM_LIQUIPEDIA_CONTACT`, que l'utilisateur définit lui-même ; le script refuse de démarrer si la variable manque. L'adresse n'est écrite dans aucun fichier. Le script se lance depuis un onglet du Terminal (l'outil PowerShell de Claude ne voit pas les variables de l'utilisateur).
  - L'utilisateur a relu `liquipedia.net/api-terms-of-use` le 2026-12-01 (page bloquée pour l'agent).
  - Attribution CC-BY-SA 3.0 dans `Data/LICENSES.md`, dans le manifeste du pack et dans les crédits ; les données réelles vont dans un pack de `UserData/`, pas dans `Data/`.
- **HLTV** : aucune extraction automatisée ; lecture ponctuelle seulement.
- Recherche web : bornée, un sujet à la fois, plafond de requêtes annoncé, résultats écrits au fil de l'eau dans `Research/`, ou dans `UserData/` quand ils portent sur une personne réelle.

## Validation

- `dotnet test Tools/SimHarness/EM.Sim.Tests` charge tout `Data/` (`DataFilesTests`), sans aucun pack : il doit rester vert après chaque ajout.
- Les packs ne se chargent qu'à la demande (`GameDataCatalog.Load(racine, packs)`). Une fiche de pack qui vise une structure ou un joueur introuvable ou hors de portée est écartée (retirée des listes et de l'index des identifiants) et signalée dans `PackIssues` ; une date impossible, un chevauchement, un circuit, une carte ou une région en défaut, ou un doute (préfixe « doute : »), est signalé et la fiche est gardée (ADR-038).
- Validateurs entre fichiers : `DataValidator` (`Assets/_Project/Scripts/Data/Validation/`) et l'outil `Tools/validators/`. `dotnet run --project Tools/validators` doit sortir avec 0 avant tout commit qui touche `Data/` (le hook `.claude/hooks/garde-commit.sh` refuse sinon le commit) ; sans `--packs`, il contrôle aussi les packs locaux `Real` et `Names` de `UserData/`.
- Garde des noms réels : aucun nom d'un pack local dans `Data/`. Ses constats vont dans `GameDataCatalog.LeakGuardIssues` (non bloquants pour jouer, bloquants pour l'outil) ; ni eux, ni `Errors`, ni `Warnings` ne citent de nom réel ou d'identifiant d'une structure de pack. Détail et limites connues : ADR-038 et `Docs/DATA_SCHEMA.md`.
- `UserData/` n'est jamais versionné ni copié dans `Data/`.
