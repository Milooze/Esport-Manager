---
paths:
  - "Data/**"
  - "UserData/**"
  - "Tools/ingestion/**"
  - "Tools/validators/**"
---

# Règles des données

Schéma de référence : `Docs/DATA_SCHEMA.md`. Chargement : `EM.Data` (`GameDataCatalog`, `JsonDataLoader`).

## Fichiers

- Un fichier JSON par entité, UTF-8 sans BOM, indentation de 2 espaces. Nom du fichier = `id` (kebab-case ASCII, ex. `club-crown-static.json`, `cs2-2025-07-16.json`).
- Lecture stricte : un champ inconnu est une erreur (`MissingMemberHandling.Error`). Tout nouveau champ passe d'abord par le type C# et par `Docs/DATA_SCHEMA.md`.
- Dates au format ISO 8601 (`2026-01-15`) ; une règle ou un écosystème daté porte `validFrom` (et `validUntil` si la période est close).
- Montants en dollars US entiers (ADR-017). Attributs de joueurs sur l'échelle 1 à 20 (WORLD_MODEL).
- Identifiants techniques neutres. Aucun nom réel de club, de joueur, de circuit ou de marque dans `Data/` : ils passent par un `NamePack` de `UserData/packs/` (ADR-008, ADR-012). Exception temporaire : identifiants et libellés réels d'armes et de cartes (`ak47`, `de_inferno`), à neutraliser avant le premier build distribué ; le dépôt source public n'est pas une publication du jeu (ADR-031).

## Provenance (obligatoire)

- Chaque fichier de `Data/` porte `provenance` : `status` (`Sourced`, `Estimated`, `Unverified`, `Design`), `sources` (une chaîne par source : titre, URL, « consulté le AAAA-MM-JJ »), `notes`. Un fichier sans provenance ou sans statut est signalé au chargement (`GameDataCatalog.Errors`) ; les packs de `UserData/` n'en ont pas encore (phase 4).
- `Sourced` : chaque valeur factuelle a sa source. `Estimated` : la méthode est écrite dans `notes` (ou dans `Docs/memory/DECISIONS.md`). `Unverified` : valeur héritée ou de mémoire, à vérifier, jamais affichée comme un fait. `Design` : choix de jeu, pas un fait.
- Un champ estimé dans une entité réelle porte `"estimated": true` et sa méthode ; un doute porte `"uncertain": true` et une entrée dans `Research/questions-ouvertes.md`.
- Personnalité d'une personne réelle : seulement à partir de comportements publics documentés ; à défaut, valeurs neutres. Jamais de défaut inventé (ADR-015, ADR-016).

## Collecte

- **Liquipedia** (ADR-024, ADR-026) : API seulement, jamais de page HTML.
  - Sans `LPDB_API_KEY` : API MediaWiki (`action=query` et wikitext) ; 1 requête toutes les 2 s au plus ; `action=parse` évité, 1 toutes les 30 s au plus.
  - gzip, un seul client HTTP réutilisé, une seule IP, aucune parallélisation.
  - Cache local systématique dans `Data/_cache/` (ignoré par git) : une page déjà en cache n'est pas redemandée.
  - User-Agent `EsportManager/0.1 (<contact>)`, contact lu dans `EM_LIQUIPEDIA_CONTACT` ; le script refuse de démarrer si la variable manque. L'adresse n'est écrite dans aucun fichier.
  - Avant la première ingestion, l'utilisateur relit lui-même `liquipedia.net/api-terms-of-use` (page bloquée pour l'agent par `.claude/settings.json`).
  - Attribution CC-BY-SA 3.0 dans `Data/LICENSES.md` et dans les crédits ; les données réelles vont dans un pack de `UserData/`, pas dans `Data/`.
- **HLTV** : aucune extraction automatisée ; lecture ponctuelle seulement.
- Recherche web : bornée, un sujet à la fois, plafond de requêtes annoncé, résultats écrits au fil de l'eau dans `Research/`.

## Validation

- `dotnet test Tools/SimHarness/EM.Sim.Tests` charge tout `Data/` (`DataFilesTests`) : il doit rester vert après chaque ajout.
- Validateurs à venir (phase 4, `Tools/validators/`) : références cassées, rosters qui se chevauchent, dates impossibles, champs non sourcés, doublons.
- `UserData/` n'est jamais versionné ni copié dans `Data/`.
