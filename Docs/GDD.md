# GDD — Esport Manager

Version 0.1 du document, 2026-11-28 (phase 3). Sources : `PROMPT_MAITRE.md`, `Docs/memory/` (ARCHITECTURE, DECISIONS, UI_BENCHMARK, WORLD_MODEL), `Research/`. Les valeurs chiffrées marquées *(à sourcer)* sont des cibles de design, pas des faits : la phase 4 les confronte à la recherche.

## 1. Vision et piliers

Un jeu PC solo de management esport centré sur Counter-Strike, dans la lignée de Football Manager : on dirige une structure, on construit un effectif, on prépare et on influence des matchs, dans un monde qui vit sans nous et réagit à nos actes.

1. **Une simulation profonde et explicable.** Chaque résultat a des causes lisibles (`DecisionLog`) : pourquoi une eco, pourquoi un refus de consigne, pourquoi une baisse de cohésion.
2. **Un monde vivant qui diverge.** Clubs, joueurs et organisateurs agissent seuls ; un transfert déclenche une cascade ; en mode Histoire, le monde suit le réel jusqu'à la première divergence.
3. **Des personnes, pas des fiches.** Ambitions, ego, discipline, relations, moral et vestiaire pèsent autant que la visée.
4. **Le jeu tel qu'il est joué, daté.** Économie round par round, formats, armes et pool de cartes changent avec chaque version et chaque patch (`CsRuleset` daté).
5. **Une régie lisible.** Interface dense et nette (« Régie », UI_BENCHMARK §4), le chiffre en héros, les conséquences visibles avant chaque décision.

Non-objectifs : multijoueur, services en ligne, monétisation, rendu réaliste des matchs, marques réelles dans le jeu de base.

## 2. Modes de jeu

- **Mode de carrière** (ADR-003) : **A « From Zero to Major »** (structure créée de zéro, trésorerie quasi nulle, aucun sponsor, joueurs semi-pros générés avec défauts et occupations, bas de la pyramide) ; **B « Équipe établie »** (club existant avec son ADN, sa direction, ses fans et son budget).
- **Mode de monde** : **Histoire** (état réel de départ et calendrier annoncé, puis divergence) ou **Libre** (procédural dès le départ). En v0.1, l'avenir n'étant pas connu, le mode Histoire se limite à l'état réel de départ et au calendrier déjà annoncé (WORLD_MODEL §5).
- **Données** (ADR-012, ADR-033) : jeu personnel ; l'identité publique, les équipes et les résultats sourcés du monde réel (joueurs, équipes, staffs, tournois) vivent dans `Data/` (ADR-039) ; personnalités, attributs estimés et images viennent d'un pack local de `UserData/`, chargé d'office quand il est présent ; sans pack, les entités réelles de `Data/` et le générateur peuplent le monde. On peut fonder sa propre équipe (mode A, ou équipe personnalisée à n'importe quel palier) et créer des joueurs personnalisés depuis le menu de triche F1.

## 3. Boucles de jeu

**Jour** (unité de temps de la simulation)
- Le joueur lit la boîte de réception (« À décider », « À savoir »), règle les décisions bloquantes, puis avance : d'un jour, jusqu'au prochain événement ou jusqu'à une date. Le bouton d'avance annonce ses arrêts et liste les blocages.
- Le jour J : avant-match → veto → plan de jeu → match en direct (ou résultat immédiat, même score) → bilan de carte → mise à jour du tournoi.
- Chaque jour, le monde avance : entraînement, forme, fatigue, moral, négociations des autres clubs, événements.

**Semaine**
- Semainier d'entraînement (scrims, travail individuel, revue de démos, tactique, cartes, repos) ; en mode A, créneau commun limité par les occupations (`AvailabilityRules`).
- Briefing du lundi : résultats, forme, finances, semaine à venir. Coupes en ligne et ladders (mode A). Classement mis à jour après chaque événement.

**Saison**
- Calendrier des circuits par palier ; fenêtres de transferts ; objectifs de la direction (mode B) et des sponsors ; montées dans la pyramide (mode A).
- Fin de saison : bilan, progression et déclin selon l'âge, fins de contrat, mercato, créations et disparitions d'organisations, nouveaux paramètres annuels du monde (`WorldParams`).

## 4. Écrans

Détail fonctionnel par domaine : UI_BENCHMARK §3 et §5. La v0.1 contient :

| Groupe | Écrans |
| --- | --- |
| Démarrage | menu, nouvelle partie (manager, mode, date, monde, club ou fondation), chargement, options (audio, résolution, plein écran, échelle, langue) |
| Coque | barre d'état (date, prochain événement, frise des 14 jours, trésorerie, alertes), rail de navigation, palette de commandes, boîte de réception, briefing |
| Équipe | effectif, profil joueur, comparaison, ADN du club (mode B), entraînement et semainier, staff, installations |
| Marché | scouting (brouillard de recrutement), négociation de contrat, transferts, prêts |
| Compétition | calendrier, tournois (fiche, phase suisse, playoffs, coupes en ligne), classements, pyramide et chemin vers le Major (mode A) |
| Match | avant-match, veto, radar 2D en direct avec HUD économique et carnet de l'IGL, fin de round, mi-temps, tableau des scores, bilan de série |
| Club | finances, sponsors, boutique de matériel |
| Monde | actualités, histoire du monde, statistiques des joueurs et des équipes |
| Triche et debug | menu F1, gardé dans les builds de l'utilisateur (ADR-033) : création de joueurs et d'équipes personnalisés, argent, moral, saut dans le temps, simuler N jours, attributs cachés, journal des consignes, capture HD |

## 5. Systèmes

- **Temps et calendrier** : jour par jour, saisons, événements datés, interruptions de l'avance.
- **Joueurs** (schéma version 1, ADR-034) : attributs absolus et décimaux sur 1 à 20 — techniques (visée, réflexes, contrôle du recul, positionnement, utilitaires, lecture du jeu, communication, AWP), mentaux (leadership, adaptabilité), physiques (endurance, longévité), caché (potentiel), familiarité par rôle ; tempérament en match (sang-froid, régularité, grands matchs) ; personnalité (ambition, ego, discipline, professionnalisme, loyauté, fair-play, maîtrise de soi, provocation, sociabilité) ; rôles (fusilier, entry, second entry, support, lurker, sniper, IGL) ; forme, fatigue, moral, relations ; progression, pic et déclin selon l'âge, l'entraînement et le temps de jeu ; défauts (`Flaw`) pour les joueurs générés et personnalisés. Joueurs réels : personnalité et tempérament tirés de comportements publics documentés, sinon traits de fiction tirés pour chaque partie (ADR-035).
- **Équipe** : ADN (`TeamDna` : style, autorité de l'IGL, hiérarchie, rigidité) et climat du vestiaire (`TeamClimate` : cohésion, moral, tensions d'ego, crise, livres tactiques par carte) ; note de collectif à la manière de FIFA (liens entre joueurs : nationalité, langue, temps joué ensemble, anciens coéquipiers, rôles, personnalités ; recherche `Research/genre/chimie-collective.md`) ; intégration des recrues (`RecruitIntegration`) ; vestiaire.
- **Match** (module CS) : veto, puis round par round : économie exacte de la version (`MatchEconomy`, `BuyPlanner`, `LossBonusTracker`), appel de l'IGL, duels pondérés par attributs, rôles, forme et pression, utilitaires selon la méta, clutchs, statistiques (K, D, A, ADR, KAST). Un match complet se simule en quelques millisecondes.
- **Consignes du manager** : avant le match et entre les rounds (achat, tactique, rôle, mentalité, temps mort, discours). Probabilité d'adhésion décomposée (discipline, ego, autorité, relation avec le coach et l'IGL, moral, ambiance, pression du score, pertinence) ; suivie, partielle ou refusée, avec conséquences (moral, relations, presse) et explication.
- **Compétitions** : pyramide datée (`EcosystemDefinition` : ladders et coupes ouvertes → ligues Open à Advanced → circuit à points → Tier 1 → Major), formats (suisse, playoffs, ligues), classement à points, invitations.
- **Marché** : contrats (amateur, semi-pro, pro ; salaire, durée, primes, clauses, part des gains), négociation en plusieurs tours, transferts et cascades, débauchage (`PoachingModel`), scouting avec fourchettes qui se resserrent avec le niveau du staff (`Estimate<T>`).
- **Staff** : coach, analyste, recruteur, préparateur mental, kiné, pôle business ; effets chiffrés ; postes vacants visibles.
- **IA des clubs** : budgets, besoins par rôle, scouting, offres, remplacement en cascade, recrutement de staff, création et disparition d'organisations selon l'économie.
- **Événements** : réels documentés (mode Histoire) ; fictifs neutres (conflit de rôle, contrat, mal du pays, désaccord avec l'IGL, offre d'un autre club, presse). Jamais de triche, de crime, d'addiction ou d'accusation inventés pour une personne réelle.
- **Sauvegardes** : JSON compressé et versionné, graine incluse ; sauvegarde automatique et manuelle.

## 6. Évolution du monde (WORLD_MODEL, validé par l'ADR-023)

- **Paramètres annuels** (`WorldParams`, interpolés au jour) : niveau moyen et plafond de la scène, sophistication tactique, cashprizes, salaires, sponsors, audiences, nombre d'organisations, taille des staffs. Sourcés pour le passé, projetés au-delà.
- **Niveau** : une frontière de niveau monte avec le temps et fixe la qualité des jeunes et des équipes générées ; carrière individuelle modulée par l'entraînement, le staff, le temps de jeu, l'adversité. Changement de version : transfert partiel des compétences (hors v0.1).
- **Méta** : arbre de technologies tactiques ; adoption plus rapide avec coach et analystes ; chaque patch revalorise les technologies.
- **Économie du monde** : futur en trois scénarios bornés (croissance, stagnation, contraction) avec marche aléatoire seedée autour de la tendance, sans emballement.
- **Structures** : organisations créées ou dissoutes selon l'économie ; écosystème compétitif daté, reconduit pour le futur avec des événements rares.

## 7. Économie

- **En match** : règles exactes de la version (argent de départ, plafond de 16 000 $, primes par arme et par condition de victoire, bonus de défaite par paliers et son plafond depuis 2019, bonus de pose, argent des prolongations), toutes datées dans `Data/eras/rulesets` (ADR-005, ADR-018, ADR-025).
- **Du club** : revenus (sponsors selon le palier, les résultats et les fans ; cashprizes ; ventes de joueurs ; part des gains reversée) moins dépenses (salaires, staff, gaming house, bootcamps, déplacements, matériel). Trésorerie mensuelle, prévision sur 12 semaines.
- **Mode A** : quasi aucune trésorerie, aucun sponsor ; l'argent vient des coupes et des premières places, les joueurs ont un emploi ou des études. **Mode B** : budget de transferts, attentes de la direction, pression des fans.
- Toutes les sommes en dollars US (ADR-017).

## 8. Périmètre de la v0.1 (ADR-022)

| Élément | v0.1 |
| --- | --- |
| Ère | CS2 moderne, départ à la date d'état de `Data/`, avec les effectifs actuels (ADR-036, ADR-043 ; sans date d'état ni pack réel, à toute date couverte par les données ; remontée ère par ère : ADR à venir), 2 à 3 saisons jouables |
| Règles | CS2 datées (MR12, prolongations MR3, économie et pool de la date) |
| Écosystème | `moderne-2025-vrs` (invitations au Major par le classement régional, depuis le 2025-06-11) ; `Unverified`, paliers sous le Tier 2 estimés (questions P1 et P2) |
| Régions | Europe et Amérique du Nord |
| Monde | environ 40 équipes établies et 250 joueurs réels (identité publique, équipes et résultats sourcés dans `Data/`, ADR-039 ; personnalités et attributs estimés dans un pack local de `UserData/`, ADR-033) ; sans eux, monde fictif ou généré ; paliers inférieurs peuplés d'équipes générées |
| Modes | A et B ; Histoire (limité à l'état de départ et au calendrier annoncé) et Libre |
| Vue de match | radar tactique 2D vectoriel (ADR-020), 3D plus tard |
| Assets | vectoriels et procéduraux, polices OFL, aucune image générée (ADR-021) |
| Langue | français d'abord, localisation prévue |
| Hors v0.1 | ères 1999-2022 et changement de version, autres régions, autres jeux, vue 3D, presse avancée |

Critère de fin de la v0.1 (phase 8) : une partie complète de deux saisons, au moins un transfert en cascade et une consigne refusée observés, tests et validateurs verts, console sans erreur.

## 9. Critères de calibration (phase 5)

Mesurés par le runner headless (skill `simuler-periode`) sur 5 graines au moins, sur la période de la v0.1 (3 saisons depuis la date de départ ; calibration locale du monde réel par une option du runner, BACKLOG P1 n°17), sans intervention du joueur. Un critère est atteint quand la moyenne des graines est dans la cible et qu'aucune graine n'en sort de plus de 50 % de la largeur de la cible ; pour une cible à une seule borne (C1, C2, C3, C18, C19, C21), chaque graine doit la respecter. Définitions (design) : une saison est une année civile ; l'intersaison est la pause de fin d'année (décembre et janvier) ; les paliers sont ceux de l'écosystème en vigueur.

| # | Domaine | Mesure | Cible | Statut de la cible |
| --- | --- | --- | --- | --- |
| C1 | Technique | même graine et mêmes ordres → résultats identiques | 100 % des runs | design |
| C2 | Technique | durée d'une carte simulée en headless | < 5 ms en moyenne | design (brief) |
| C3 | Technique | 3 saisons du monde de la v0.1 (Europe et Amérique du Nord, tous paliers), une graine | < 120 s | design |
| C4 | Match | rounds par carte en MR12 (hors prolongations) | moyenne 19 à 23 | à sourcer |
| C5 | Match | cartes allant en prolongation | 6 à 15 % | à sourcer |
| C6 | Match | taux de victoire du camp CT par carte du pool | 44 à 58 % pour chaque carte | à sourcer |
| C7 | Match | round 2 gagné par le vainqueur du pistol | 65 à 85 % | à sourcer |
| C8 | Match | rounds d'eco gagnés contre un full buy | 5 à 20 % | à sourcer |
| C9 | Hiérarchie | vainqueurs différents des événements Tier 1 par saison | 4 à 8 | à sourcer |
| C10 | Hiérarchie | victoires en BO3 d'une équipe classée 10 places ou plus en dessous | 15 à 30 % | à sourcer |
| C11 | Hiérarchie | renouvellement du top 5 du classement d'une saison à l'autre | 1 à 3 équipes | à sourcer |
| C12 | Carrières | âge médian des joueurs Tier 1 | 21 à 25 ans | à sourcer |
| C13 | Carrières | âge médian au dernier match Tier 1 des joueurs absents du Tier 1 toute la saison suivante (évalué à partir de 20 cas) | 26 à 31 ans | à sourcer |
| C14 | Économie | rapport des salaires mensuels médians (USD, fin de saison) entre paliers voisins : Tier 1, circuit Tier 2-3, palier inférieur | ≥ 3 entre paliers voisins | à sourcer |
| C15 | Économie | variation annuelle de la masse salariale du Tier 1 | −10 % à +10 % (scénario stagnation) | design |
| C16 | Structures | organisations pro par région, d'une saison à l'autre | ±15 % au plus ; par région et par saison, de 1 à 4 créations et de 1 à 4 disparitions | à sourcer |
| C17 | Transferts | équipes Tier 1 qui changent au moins un titulaire par intersaison | 40 à 75 % | à sourcer |
| C18 | Transferts | intersaisons avec au moins une cascade (A recrute chez B, qui recrute chez C) | 100 % | design |
| C19 | Transferts | transferts dont la raison est écrite (contrat, ambition, conflit, argent, temps de jeu) | 100 %, et 0 transfert vers un palier inférieur sans raison | design |
| C20 | Consignes | consignes refusées ou partielles, toutes équipes (traits documentés ou de fiction, ADR-035) | 5 à 20 % ; corrélation de rang (Spearman) du taux de refus avec l'ego > 0 et avec la discipline < 0 | design |
| C21 | Consignes | refus expliqués dans le `DecisionLog` | 100 % | design |

Les cibles « à sourcer » sont remplacées par des valeurs de `Research/` (avec source) avant la première revue de réalisme ; un écart persistant se documente en ADR.
