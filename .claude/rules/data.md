---
paths:
  - "Data/**"
  - "UserData/**"
  - "Tools/ingestion/**"
  - "Tools/validators/**"
  - "Tools/migrations/**"
  - "Assets/_Project/Scripts/Data/**"
---

# Règles des données

Schéma de référence : `Docs/DATA_SCHEMA.md` (version 1, ADR-034). Chargement : `EM.Data` (`GameDataCatalog`, `JsonDataLoader`).

## Fichiers

- Un fichier JSON par entité, UTF-8 sans BOM, indentation de 2 espaces, fins de ligne LF ; `DataJsonWriter` écrit dans ce style. Nom du fichier = `id` (kebab-case ASCII, ex. `club-crown-static.json`).
- `schemaVersion` en tête de chaque fichier ; une autre version est refusée au chargement. Mise à jour : `dotnet run --project Tools/migrations` (une copie `.v0.bak` protège chaque fichier de `UserData/` modifié).
- Lecture stricte : un champ inconnu ou une clé en double est une erreur ; tout nombre, booléen, date ou énumération non nullable s'écrit, comme tout champ `[MustBeWritten]` (null compris : période ouverte, structure active, tournoi international). Tout nouveau champ passe d'abord par le type C# et par `Docs/DATA_SCHEMA.md`.
- Dates ISO 8601 ; une date de source imprécise reste partielle (`"2019"`, `"2019-05"`), jamais complétée par un jour inventé. Périodes : `validFrom` inclus, `validUntil` exclu ; tournois et phases : `startDate` et `endDate` inclus.
- Montants en dollars US entiers (ADR-017), inconnus = `null`, jamais 0. Attributs décimaux de 1 à 20 (10 = neutre).
- Identifiants techniques en kebab-case. Les entités réelles (joueurs, équipes, staffs, tournois, circuits) s'écrivent dans `Data/` avec une provenance `Sourced` : identité publique, équipes et résultats sourcés seulement, année de naissance seule (ADR-039). Le chargeur admet dans `Data/` les entités `Fictional` et `Real`, et refuse `Generated`, `Custom` et `Unknown` ; `PublicDataRules` refuse tout contenu privé d'une entité réelle (voir Validation). Armes et cartes : identifiants et libellés réels (`ak47`, `de_inferno`, ADR-031). Préfixes réservés : `custom-` (créations de l'utilisateur), `gen-` (entités générées, dont les joueurs du mode A, ADR-015).
- Date d'état (ADR-043) : `Data/world/data-state/etat-cs.json` (un fichier par jeu) dit quel jour les entités réelles de `Data/` décrivent le monde : le jour de consultation commun à toutes les pages et à tous les codes de l'import. Écrite, elle est `Sourced` (source « consulté le AAAA-MM-JJ » à cette date) ; nulle, `Design`. Seul `--import --apply` l'écrit, en dernier ; jamais à la main. Une entité `Real` de `Data/` exige une date d'état écrite pour son jeu ; un tournoi réel qui porte des résultats et finit le jour de la date d'état ou après est refusé.
- Départ de carrière (ADR-036 amendé par l'ADR-043, `GameDataCatalog.CareerStartIssue`) : exactement la date d'état ; sans elle, exactement la `referenceDate` du pack réel chargé ; sinon toute date que couvrent les données. Un pack réel d'une autre `referenceDate` que la date d'état reçoit un constat dans `PackIssues` et reste chargé.

## Provenance (obligatoire)

- Chaque fichier porte `provenance` : `status` (`Sourced`, `Estimated`, `Unverified`, `Design`), `sources` (une chaîne par source : titre, URL, « consulté le AAAA-MM-JJ »), `notes`, `uncertain` (facultatif).
- `Sourced` exige une source ; `Estimated` exige sa méthode dans `notes` ; `uncertain: true` exige la nature du doute dans `notes`. `Unverified` ne s'affiche jamais comme un fait ; `Design` est un choix de jeu.
- Provenance de bloc : un bloc (identité, naissance, profil, appartenance, contrat, instantané, personnalité, tempérament, poste) peut porter la sienne ; absente, il hérite de celle du fichier, sauf dans un complément de pack, où chaque bloc exige sa provenance propre (ADR-040).
- Un nom de palier ou de circuit porte sa propre provenance (`nameProvenance`, `Sourced` ou `Design`) ; un nom `Design` de `Data/` a au moins une source et des notes (ADR-041).
- Source d'une page Liquipedia : permalien `index.php?title=<page>&oldid=<révision>` et date de consultation ; le script garde la révision dans `Data/_cache/` pour sauter les pages inchangées.

## Personnes et structures réelles (ADR-015, ADR-033, ADR-035, ADR-039, ADR-040)

- Personnalités, traits, attributs estimés, notes et doutes sur une personne réelle : seulement dans un pack de `UserData/packs/`, jamais dans `Data/`, les tests, les fixtures ni un rapport versionné ; son identité publique, ses équipes et ses résultats sourcés vont dans `Data/` (ADR-039). `Research/` n'accueille ni fiche, ni trait, ni note de personnalité, ni doute sur une personne réelle (ils vont dans les `notes` du bloc du pack, pas dans `Research/questions-ouvertes.md`) ; la recherche historique sourcée sur des faits publics y reste.
- Complément de pack (ADR-040) : les blocs privés d'une entité réelle de `Data/` s'écrivent dans les dossiers `complements/` d'un pack `Real` de `UserData/packs/`, chaque bloc avec sa provenance propre ; le bloc `details` (occupation, langues) en fait partie et reste interdit dans `Data/` pour un réel.
- Les `notes` d'une structure ou d'un tournoi réels de `Data/` ne parlent d'aucune personne.
- Personnalité et tempérament : à partir de comportements publics documentés et sourcés (bloc `Sourced` avec une preuve par trait renseigné), favorables ou non ; sinon bloc absent, et chaque partie tire des traits de fiction. Jamais de triche, de crime, d'addiction, de santé, de vie privée ni d'accusation ; aucun `Flaw`.
- Attributs de jeu : toujours `Estimated`, avec la méthode. Naissance : l'année seule. Contrat, finances, ADN : provenance propre ; climat du vestiaire et autorité d'IGL contestée : seulement avec une source.

## Collecte

- **Liquipedia** (ADR-024, ADR-026, ADR-048) : API seulement, jamais de page HTML.
  - Sans `LPDB_API_KEY` : API MediaWiki (`action=query` : wikitext, révisions sans contenu, `prop=info`, `prop=templates`) ; 1 requête toutes les 2 s au plus, même d'une exécution à l'autre ; `action=parse` évité, 1 toutes les 30 s au plus ; `action=expandtemplates` réservé aux codes d'équipe (`--teamcodes`, 50 codes au plus par requête), 1 toutes les 30 s au plus en plus des 2 s, jamais pour lire des résultats (ADR-045). Les résultats se lisent dans le wikitext des sous-pages ; pas de clé LiquipediaDB pour la v0.1 (ADR-044).
  - gzip, un seul client HTTP réutilisé, une seule IP, aucune parallélisation.
  - Cache local systématique dans `Data/_cache/liquipedia/` (ignoré par git). `--pages` ne redemande jamais une page en cache ni une page notée manquante le jour même ; seul `--refresh --retry-missing` redemande ces dernières. `--refresh` et `--teams` revérifient une page lue un autre jour par une requête légère de révision (`prop=revisions`, sans contenu, 50 titres par lot) et ne relisent son contenu que si la révision a changé ; la page compte alors comme consultée ce jour-là (ADR-043, précision du 2026-12-17 ; ADR-046).
  - User-Agent `EsportManager/0.1 (<contact>)`, contact lu dans `EM_LIQUIPEDIA_CONTACT` ; le script refuse de démarrer si la variable manque (ADR-026). L'agent compile d'abord l'outil sans la variable (`dotnet build Tools/ingestion`), puis la passe en préfixe d'une seule commande lancée par l'outil Bash (`EM_LIQUIPEDIA_CONTACT='<adresse>' dotnet run --no-build --project Tools/ingestion -- …`), avec l'adresse que l'utilisateur a donnée (ADR-048) : sans compilation, ni le serveur de compilation ni les nœuds MSBuild réutilisables ne démarrent avec la variable. Seule une session en dialogue avec l'utilisateur lance une telle commande, jamais un sous-agent ni un agent de workflow, et l'adresse n'est jamais écrite dans un prompt. Jamais `export`, jamais tapée dans un onglet du Terminal ni dans un autre shell interactif (leur historique peut s'écrire dans un fichier), jamais écrite par l'agent dans un fichier, un script, une configuration ni un rapport ; seule trace connue : la transcription locale de la session Claude Code, hors du dépôt, que l'agent ne recopie jamais.
  - Seules les commandes réseau (`--pages`, `--templates`, `--teamcodes`, `--refresh`, `--teams`) lisent la variable et reçoivent le préfixe ; `--results` et `--import` (`--out` ou `--apply`) lisent le cache seul, sans contact ni requête. Chaque exécution réseau transmet le contact à Liquipedia : accord explicite de l'utilisateur, demandé sans option « choisis », avant chacune, avec les commandes et le nombre de requêtes prévus ; il ne vaut que pour elle (ADR-048).
  - L'utilisateur a relu `liquipedia.net/api-terms-of-use` le 2026-12-01 (page bloquée pour l'agent).
  - Attribution CC-BY-SA 3.0 dans `Data/LICENSES.md`, dans le manifeste d'un pack et dans les crédits ; identités, équipes, tournois et résultats réels vont dans `Data/`, personnalités, attributs estimés et images dans `UserData/` (ADR-039). La liste des fichiers tirés de Liquipedia (bloc entre les marqueurs `liste-liquipedia`) est écrite par `--import --apply`, jamais à la main ; `Tools/validators` sort avec 1 si une fiche sourcée de Liquipedia n'y figure pas, si sa ligne diffère de sa provenance (page, révision, jour) ou si une ligne vise un fichier supprimé ; remède : relancer l'import (ADR-046).
- **HLTV** : aucune extraction automatisée ; lecture ponctuelle seulement.
- Recherche web : bornée, un sujet à la fois, plafond de requêtes annoncé, résultats écrits au fil de l'eau dans `Research/`, ou dans `UserData/` quand ils portent sur la personnalité ou les attributs d'une personne réelle, ou sur des doutes à son sujet.

## Import vers `Data/` (ADR-043 à ADR-046)

- Structures, tournois et résultats réels n'entrent dans `Data/` que par l'import d'un tournoi (`Tools/ingestion`, détail dans `Docs/TOOLS.md`), jamais écrits ni corrigés à la main. Joueurs et staff réels attendent l'ADR-047 : une fiche réelle de joueur ou de staff dans `Data/` bloque tout import.
- Identifiant tiré du titre canonique de la page, figé à la première écriture et jamais renommé ; un titre devenu redirection ou manquant bloque l'import.
- Classement calculé par l'import depuis le wikitext des sous-pages et contrôlé par la dotation ; un format inconnu ou un contrôle raté n'écrit rien. Jamais de classement deviné ni complété à la main (ADR-044).
- Enchaînement, le même jour local : `--refresh "<page>"`, `--teamcodes "<page>" --refresh-codes` (codes d'un autre jour), `--teams "<page>"`, `--import "<page>" --out <dossier hors du dépôt>` (essai à blanc), relecture du rapport et des fichiers écrits, `--import "<page>" --apply`, puis `dotnet run --project Tools/validators` à 0 et le commit, chacun dans sa propre commande. Des pages ou des codes d'un autre jour font tout refuser : on relit tout le même jour.
- La première écriture réelle dans `Data/` attend l'accord de l'utilisateur (ADR-046). L'import écrit seul la date d'état (en dernier) et la liste des licences ; la table d'import `Data/world/import-maps/liquipedia-cs.json` (`Design`) range niveaux et régions.
- Import interrompu : tant que `Data/.import-en-cours/` existe (ignoré par git, donc absent de `git status`), le jeu, `Tools/validators`, `--import --out`, `--teams` et `--refresh` refusent `Data/`. Remède : relancer `--import "<page>" --apply`, qui défait d'abord l'import interrompu d'après son journal. Jamais de suppression à la main de ce dossier : si l'outil refuse le journal, le montrer à l'utilisateur (CLAUDE.md §3).

## Validation

- `dotnet test Tools/SimHarness/EM.Sim.Tests` charge tout `Data/` (`DataFilesTests`), sans aucun pack : il doit rester vert après chaque ajout.
- Les packs ne se chargent qu'à la demande (`GameDataCatalog.Load(racine, packs)`). Une fiche de pack qui vise une structure ou un joueur introuvable ou hors de portée est écartée (retirée des listes et de l'index des identifiants) et signalée dans `PackIssues` ; une date impossible, un chevauchement, un circuit, une carte ou une région en défaut, ou un doute (préfixe « doute : »), est signalé et la fiche est gardée (ADR-038).
- Validateurs entre fichiers : `DataValidator` (`Assets/_Project/Scripts/Data/Validation/`) et l'outil `Tools/validators/`. `dotnet run --project Tools/validators` doit sortir avec 0 avant tout commit qui touche `Data/`, lancé dans sa propre commande ; il ne lit un pack que par `--packs`, et sort aussi avec 1 pour la liste des licences ou un import interrompu (ADR-046). Le hook `.claude/hooks/garde-commit.sh` lit `git status` avant la commande : une même commande qui écrit dans `Data/` (dont `--import --apply`) puis commite passe sans validation. Le commit se fait donc toujours dans une commande à part.
- Rien de privé dans `Data/` (ADR-039) : `PublicDataRules` refuse, pour une entité réelle, la personnalité, le tempérament, les défauts, les attributs, les contrats, les instantanés de structure, l'occupation et les langues du profil, les notes et les doutes sur une personne, les blocs non `Sourced` et la date de naissance complète ; une fiche fictive qui porte un identifiant externe est aussi refusée. La garde des noms réels de l'ADR-038 est retirée.
- `UserData/` n'est jamais versionné. Aucune fiche ne se recopie d'un pack vers `Data/` : une entité réelle n'y entre que par l'import (section Import ; ADR-039, ADR-046).
