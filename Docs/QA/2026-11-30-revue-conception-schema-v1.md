# Relecture de la conception du schéma version 1 — 2026-11-30

Relecture du brouillon de `Docs/DATA_SCHEMA.md` (version 1) et des ADR-033 et ADR-034, faite avant l'implémentation.

## Méthode

- Workflow de trois agents en lecture seule, un par angle : `designer-simulation` (besoins de la phase 5), `ingenieur-donnees` (ingestion Liquipedia par l'API MediaWiki), `critique-qa` (conformité, cohérence, risques silencieux). Au plus douze constats chacun.
- Coût : environ 300 000 jetons, 31 minutes.

## Constats et suite

36 constats, dont 8 bloquants. « Fait » : intégré au code non commité du 2026-11-30. « À faire » : retenu, pas encore codé. « Reporté » : documenté, pour une phase suivante.

| Angle | Constat | Suite |
| --- | --- | --- |
| Ingestion | Champs exigés que Liquipedia ne donne pas (naissance, langues, occupation, rôles, contrats, finances, attributs) | Fait : facultatifs pour une entité réelle ; `Rifler` et `Coach` ajoutés |
| Ingestion | Dates connues au mois ou à l'année | Fait : `PartialDate` (« 2019 », « 2019-05 »), chevauchement certain contre possible |
| Ingestion | Équipes hors du monde simulé dans les historiques | Fait : `organizationName` exclusif d'`organizationId` (appartenances, postes, participants, résultats) |
| Ingestion | Aucun identifiant externe | Fait : `externalIds.liquipedia` |
| Ingestion | Dépendances et collisions entre packs | Fait : `dependsOn`, préfixes `custom-` et `gen-` ; visibilité des références : validateurs (P0 n°1) |
| Ingestion | Prêts, remplaçants, chevauchements dus à des dates floues | Fait : statut `Loan` ; gravité « avertissement » : validateurs |
| Ingestion | Pseudos et noms non datés | Fait : pseudo courant et `aliases` ; anciens noms datés des structures |
| Ingestion | Dotations inconnues ou partielles, lieu mixte | Fait : montants nullables, somme ≤ dotation, `venue` (`Online`, `Lan`, `Hybrid`) ; table niveau Liquipedia → circuit : P0 n°2 (import) |
| Ingestion | Lecture stricte (version vérifiée trop tard, clés en double, dates) | Fait : arbre JSON d'abord, version, clés en double refusées, aucune chaîne convertie en date |
| Ingestion | Migration | Fait : sur JSON brut, copie `.v0.bak` dans `UserData/`, idempotente |
| Ingestion | Le wikitext peut ne pas contenir les historiques | Reporté à P0 n°2 : essai borné de trois pages avant d'écrire l'ingestion |
| Ingestion | Sources reproductibles | À faire : forme « permalien `oldid` + date » dans `.claude/rules/data.md` |
| Conformité | Fuite de données réelles vers le dépôt public | Fait : packs chargés seulement à la demande ; tests et runner sans pack. À faire : doutes sur une entité réelle jamais dans `Research/` (CLAUDE.md §4, data.md) ; contrôle « noms du pack réel dans Data/ » (P0 n°1) |
| Conformité | Défauts prêtés par les attributs et l'ADN | Fait : blocs protégés `personality` et `temperament` (sang-froid, régularité, grands matchs), ADN réel estimé sans crise ni conflit, gestion humaine neutre |
| Conformité | Pack réel contre départ en janvier 2026 | Question à l'utilisateur ; `referenceDate` obligatoire pour un pack réel (fait) |
| Conformité | Identifiants instables, une erreur de pack bloque le jeu | Fait : clé externe, préfixes réservés ; une fiche fautive est écartée (`PackIssues`, non bloquant) |
| Conformité | Joueurs et équipes personnalisés non réutilisables | Fait : gabarits (sans équipe, attributs « depuis toujours ») |
| Conformité | Monde réel : union ou repli | Fait : `GameDataCatalog.Load(racine, packs)` ; le choix de la source à la création de partie : phase 7 |
| Conformité | Valeurs par défaut silencieuses | Fait : tout nombre, booléen, date ou énumération non nullable doit être écrit (`FieldPresence`), `[MustBeWritten]` pour les nulls porteurs de sens. À faire : `Unknown = 0` dans `Occupation`, `Flaw`, `Playstyle`, `IglAuthority`, `HierarchyType` |
| Conformité | Provenance héritée par des valeurs estimées | Fait : bloc `profile` (rôles, occupation, langues) avec sa provenance ; personnalité réelle absente = non documentée |
| Conformité | Référentiel du jeu de base | Fait : noms affichés typés et datés. À faire : circuit d'un instantané valide d'un écosystème à l'autre (P0 n°1). Reporté : noms affichés des armes et des cartes (P2 n°8) |
| Conformité | Personnalités neutres contre le pilier 3 et C20 | Question à l'utilisateur (traits de fiction par partie) |
| Conformité | Migration ClubProfile → Organization | Fait : instantané daté du premier écosystème de son circuit, `dissolvedOn` exclu, dossiers connus seulement |
| Conformité | Sur-conception | À faire : `EraMeta` en version 2 avec le moteur de round ; `organizerId` retiré (fait), `peakViewers` à retirer |
| Simulation | Instantanés, date de départ, sauvegarde | À faire (document) : les données décrivent le monde au départ, la sauvegarde fait foi ensuite. À faire (code) : ADN scindé en identité durable et climat (cohésion, moral, tensions, crise, livres), le climat d'une structure réelle neutre sauf source |
| Simulation | Attributs entiers face à la progression | À faire : attributs décimaux de 1 à 20 dans les types et la sauvegarde |
| Simulation | Niveau global non défini | Reporté à P0 n°2 : `RatingModel` avec la méthode d'estimation |
| Simulation | `ModeAProfile` contient des règles du monde | Reporté à la phase 5 (règles de marché datées, profil de génération par palier) |
| Simulation | Contrats des joueurs réels, frais mensuels | À faire (document) : `monthlyUpkeep` hors salaires ; contrat dérivé au départ (phase 5) |
| Simulation | `WorldParams` d'une v0.1 projetée | À faire : années documentées seulement (`projected` retiré), paliers par région ; `WorldProjection` en phase 5 |
| Simulation | Calendrier et classement de départ | À faire : `seriesId` sur `Tournament`, `rankingPoints` dans l'instantané d'`Organization` |
| Simulation | Règle des personnes réelles et C20 | À faire : aucun trait du côté défavorable même sourcé ; C20 mesuré sur les joueurs non réels (GDD) |
| Simulation | Rôles sans adéquation, aucun attribut de sniper | À faire : attribut `awp` et `roleFamiliarity` facultative |
| Simulation | Identifiants générés et personnalisés | Fait : préfixes. À faire : `player-org` → identifiant `custom-` |
| Simulation | Énumérations sans `Unknown` | Voir la ligne « Valeurs par défaut silencieuses » |
| Simulation | Champs sans consommateur | À faire : `effects` et `patchSensitivity` des technologies en version 2 ; cible du kiné écrite ; `ctSideBias` (`Design`) à la place d'un taux observé |

## Questions à l'utilisateur

1. Date de départ avec le pack réel : partir de l'état le plus récent (date du pack, recommandé) ou garder janvier 2026 (lecture de chaque page à cette date).
2. Personnalités des vrais joueurs : traits de fiction tirés pour chaque partie (rangés dans la sauvegarde, jamais dans le pack, signalés comme fiction, recommandé) ou personnalités neutres pour tous.

## Suite au 2026-12-01

Réponses de l'utilisateur : personnalités des vrais joueurs tirées de sources publiques, sinon traits de fiction par partie (ADR-035) ; départ depuis l'état le plus récent (ADR-036) ; note de collectif à la manière de FIFA (BACKLOG P0 n°4, recherche `Research/genre/chimie-collective.md`).

Appliqués : ADN scindé en identité (`TeamDna`) et climat (`TeamClimate`), climat d'une structure réelle exigeant une source ; attributs décimaux, attribut `awp` et `roleFamiliarity` ; neuf traits de personnalité (ajout du fair-play, de la maîtrise de soi, de la provocation et de la sociabilité) ; `WorldParams` par région et par palier, sans `projected` ni `peakViewers` ; `seriesId` des tournois et `rankingPoints` des instantanés ; `Unknown = 0` dans `Occupation`, `Flaw`, `Playstyle`, `IglAuthority`, `HierarchyType` ; `EraMeta` et effets des technologies reportés à la version 2 ; structure du mode A `custom-org` ; frais mensuels définis hors salaires ; règle des traits défavorables remplacée par l'ADR-035 (traits documentés, favorables ou non).

Reportés au BACKLOG : `RatingModel` (P0 n°2, import, avant les attributs estimés), règles de marché hors du mode A, `WorldProjection`, séries de tournois, contrats dérivés au départ, choix de la source du monde (P1 n°9 et 14 à 17), validateurs entre fichiers (P0 n°1).
