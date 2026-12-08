# BACKLOG

Priorités : **P0** prochain travail, **P1** nécessaire à la v0.1, **P2** utile à la v0.1, **P3** après la v0.1. Mise à jour : 2026-12-01 (schéma version 1 : ADR-033 à 036, relecture `Docs/QA/2026-11-30-revue-conception-schema-v1.md`). Chaque élément fini passe dans `CHANGELOG.md`.

## P0 — Données (phase 4)

1. **Fait le 2026-12-01 (non commité)** : `DataValidator` (références, dates impossibles, chevauchements, instantanés, année de `WorldParams`, garde contre la fuite de noms réels), `Tools/validators/`, `DataValidatorTests` ; détail dans `Docs/DATA_SCHEMA.md`. **Reste** : effectif actif maximal par structure, doublons de noms d'un pack, références d'objets au-delà de `CsRuleset.Validate`, champs non sourcés d'un pack, et (QA-11) `mapPool` d'un tournoi réel resté sur l'ancien pool après un changement : à sourcer avant de relâcher la règle. Revue corrigée le 2026-12-05 (ADR-038). **Garde des noms réels, troisième et quatrième tours de corrections le 2026-12-08, commités avec des restes** (ADR-038, complément) : limites connues dans `Docs/DATA_SCHEMA.md` ; restes du quatrième tour dans `Docs/QA/2026-12-05-revue-validateurs.md` et `Docs/STATUS.md` (fichiers de pack hors des dossiers lus, hook git `pre-commit` versionné, filtre des formes de carte et d'objet, constat qui cite l'identifiant, tests des mutations survivantes) ; hook Claude à installer et `.claude/` à mettre à jour (session principale). Énoncé d'origine : validateurs (`EM.Data` et `Tools/validators/`) et leurs tests : références cassées (organisation, circuit, palier, région, carte, objet, technologie, joueur, pack déclaré dans `dependsOn`) ; dates impossibles (appartenance avant la naissance ou hors de la vie de la structure) ; une seule appartenance `Active` par joueur et par date, en avertissement quand les dates sont imprécises ; effectif actif maximal par structure ; identifiants en double ; circuit d'un instantané présent dans chaque écosystème de sa région en vigueur jusqu'à l'instantané suivant ; noms d'un pack réel local présents dans `Data/` (garde-fou contre une fuite vers le dépôt public).
2. Import Liquipedia (`Tools/ingestion/`, API MediaWiki, ADR-024, ADR-026, ADR-036) : l'utilisateur a relu les conditions de l'API ; il définit lui-même `EM_LIQUIPEDIA_CONTACT`, et le script se lance depuis un onglet du Terminal. D'abord un essai borné de trois pages (joueur, équipe, tournoi) pour voir ce que contient le wikitext ; table des niveaux Liquipedia vers les circuits ; état courant des pages (départ à la date du pack). Règle d'identifiant : un slug réel qui commencerait par `custom-` ou `gen-` est préfixé par son type (`team-`, `player-`, `staff-`, `event-`). Sortie : pack réel de `UserData/packs/` (`referenceDate`, `attribution`) ; `Data/LICENSES.md` dès la première donnée tirée de Liquipedia. Préalable des attributs estimés : un modèle de niveau global (`RatingModel`, poids des attributs par rôle) et sa méthode d'estimation, écrits en ADR.
3. Personnalités des joueurs réels (ADR-035) : recherche bornée sur les comportements publics documentés des joueurs les plus connus du pack, notes locales dans `UserData/`, blocs `Sourced` dans le pack.
4. Note de collectif (demande de l'utilisateur, à la manière de FIFA) : conception à partir de `Research/genre/chimie-collective.md` (liens par nationalité, langue, temps joué ensemble, anciens coéquipiers, rôles, personnalités), paramètres `Design` dans `Data/`, calcul dans `EM.Sim.Core` et tests ; tirage des traits de fiction des joueurs réels non documentés (graine de la sauvegarde, sans stéréotype de nationalité).
5. Provenance par bloc pour les règles datées (aujourd'hui par fichier, donc toutes `Unverified`), avec le mécanisme du schéma version 1 (ADR-034).

## P1 — Moteur de simulation v0 (phase 5)

1. Générateur de joueurs et d'équipes fictifs lisant la frontière de niveau (ADR-015).
2. Calendrier jour par jour, saisons, circuits de `moderne-2025-vrs`, inscriptions, invitations, classement à points.
3. Modèle de joueur : progression, pic, déclin, forme, fatigue, moral, relations, envies de départ.
4. Moteur de round : duels pondérés, utilitaires selon la méta, pose et désamorçage, clutchs ; `RoundTrace`, `KillEvent`, `IglCall` ; statistiques (K, D, A, ADR, KAST).
5. Veto, formats BO1, BO3, BO5, phase suisse et playoffs.
6. Consignes du manager et adhésion expliquée (`DecisionEntry` à clé stable et facteurs pondérés).
7. Marché : contrats, négociation, transferts, cascades, IA des clubs, staff.
8. Finances mensuelles, sponsors, créations et disparitions d'organisations.
9. `WorldParams` des années documentées (2023 à la dernière année complète) ; projection des années suivantes à la création de partie (`WorldProjection` : tendance par scénario, volatilité, bornes relatives à la dernière année documentée) ; arbre de technologies tactiques v0, puis leurs effets sur le round et la méta par période (`EraMeta`, biais de camp `Design` par carte) dans le schéma version 2.
10. Runner de calibration complet à partir de `Tools/runner` (aujourd'hui sans saison simulée) : saisons par graine, critères C1 à C21 du GDD ; revue de réalisme.
11. `EconomyTransaction` enrichie (type de ligne, arme), `Estimate<T>`.
12. Données dans un build : `ProjectPaths` retrouve la racine par `PROMPT_MAITRE.md`, absent d'un build, qui lèverait donc `DirectoryNotFoundException`. En éditeur et pour le runner, la racine du dépôt ; dans un build, `StreamingAssets/Data` copié par un `IPreprocessBuildWithReport` de `EM.Editor` (sans `_cache/`), et `UserData/` à côté de l'exécutable ou dans `persistentDataPath` (revue A5).
13. Avant le premier build, même personnel (revue A3 et A4, ADR-032, ADR-033) : élaguer les modules moteur sans usage (`vr`, `xr`, `vehicles`, `cloth`, `wind`, `umbra`, `androidjni`…), en gardant ceux dont dépendent les packages conservés (`packages-lock.json` : `terrain` et `physics` pour URP, par exemple) ; mesurer ce que le build envoie à Unity, statistiques matérielles (`submitAnalytics`) comprises, qu'aucune interface de l'éditeur 6000.3 ne permet de couper.
14. Création de partie : choix de la source du monde (monde de base, ou un pack réel avec les packs personnels) ; départ à la `referenceDate` du pack réel, refusé avant (ADR-036) ; entités `Fictional` jamais instanciées dans un monde réel ; contrat dérivé (statut selon le palier, salaire autour de la médiane, échéance tirée) pour une appartenance active sans contrat ; état d'une structure réelle sans instantané déduit de `WorldParams` ; climat par défaut du mode B (`CareerFactory.CreateEstablished` le reçoit de l'appelant) lu dans un fichier de règles de `Data/`, aujourd'hui sans valeur.
15. Règles du monde hors du mode A : débauchage et disponibilités dans des règles de marché datées, défauts et occupations dans un profil de génération par palier ; `ModeAProfile` réduit aux conditions de départ, avec un palier de fondation au choix (ADR-033, équipe à soi).
16. Séries de tournois (`TournamentSeries`) pour prolonger le calendrier au-delà de l'annoncé ; classement de départ (`rankingPoints` des instantanés).
17. Runner : option `--packs`, rapport écrit dans `UserData/Calibration/` (jamais dans `Docs/`, versionné) dès qu'un pack réel est chargé.

## P2 — Direction artistique et interface (phases 6 et 7)

1. `ArtDirection/bible.md` à partir de la direction « Régie » ; trois directions d'interface, porte de la phase 6 (validation de l'utilisateur).
2. Thème USS `--em-*`, polices OFL (créer `LICENSES.md` à la racine avec la première police ou le premier asset tiers), composants (carte, tableau virtualisé, barre de statistique, frises, puces, jauge d'estimation, info-bulle de glossaire).
3. Coque, boîte de réception, création de partie, effectif, profil joueur, négociation, scouting, entraînement, staff, finances, tournois, pyramide, veto, radar 2D et HUD, fin de round, mi-temps, tableau des scores, histoire du monde, options.
4. Sauvegarde automatique et manuelle (JSON compressé, versionné) ; menu de triche F1, gardé dans les builds de l'utilisateur (ADR-033) : créer des joueurs et des équipes personnalisés (enregistrés dans la sauvegarde, exportables vers le pack personnel de `UserData/packs/`), argent, moral, saut dans le temps, simuler N jours, attributs cachés, journal des consignes, capture HD. Demande explicite de l'utilisateur : à placer tôt dans la phase 7.
5. Contenu des scènes `Boot`, `MainMenu`, `Game` (vides aujourd'hui) : amorce qui charge `Data/` puis ouvre le menu, et refuse un catalogue dont `GameDataCatalog.Errors` n'est pas vide (ADR-032) ; `UIDocument` et `PanelSettings`, caméra si besoin.
6. Mesures de performance (60 fps, 200 ms) ; contraste automatique des tokens ; modes daltoniens.
7. Mode d'affichage par défaut et son réglage dans l'écran d'options : aujourd'hui « Fullscreen Window » à la résolution native, et 1920 × 1080 redimensionnable en fenêtré (ADR-032).
8. Nom affiché des armes et des cartes : l'interface n'affiche jamais un identifiant ; les libellés réels restent admis (ADR-031, ADR-033).

## P3 — Après la v0.1

- Ères 2020-2023, puis CS:GO, puis 1.6 et les débuts ; écosystèmes par ère ; transfert partiel des compétences entre versions.
- Compteur de défaites sans plafond du 13 mars au 14 mai 2019 ; bonus commun aux deux camps en 1.6 (ADR-025).
- Recherche restante : six ères, `Research/sources.md`, chronologie, synthèse ; questions non résolues de `Research/questions-ouvertes.md`.
- Vue 3D optionnelle (URP, Cinemachine) ; autres régions ; localisation anglaise ; phase multi-jeux.
- Seulement si le jeu devait un jour être distribué (ADR-012, ADR-031, ADR-033) : noms d'armes neutres et cartes originales.

## Dette connue

- Toutes les règles datées et les trois écosystèmes (dont `moderne-2025-vrs`, celui de la v0.1) sont `Unverified` (provenance par fichier) ; les paliers sous le Tier 2 sont des estimations de game design.
- Le pack de noms local (`UserData/packs/noms-reels/`) nomme encore l'entrée `major-qualifier` d'un nom qui recouvre les deux formats de qualification ; les noms datés du schéma version 1 permettent de distinguer RMR puis MRQ.
- Sauvegardes et packs : migration en mémoire au chargement par le jeu (phase 7) ; export d'une entité personnalisée avec un numéro libre (`custom-…-<n>`) et des références réécrites.
- Les cibles de calibration « à sourcer » du GDD attendent la recherche de la phase 4.
- `SampleSceneProfile` (post-traitements du modèle URP : bloom, vignette, tonemapping, flou de mouvement) reste le profil de volume de `PC_RPAsset` et `Mobile_RPAsset` ; à remplacer ou à renommer avec la direction artistique (phase 6).
- Le niveau de qualité Mobile du modèle URP reste : exclu de la cible Standalone, dont le niveau par défaut est PC (ADR-032).
- `templateDefaultScene` (Player Settings) pointe encore vers la scène d'exemple supprimée du modèle URP ; sans effet tant que le projet ne sert pas de modèle (revue `Docs/QA/2026-11-29-revue-reglages-provenance.md`).
