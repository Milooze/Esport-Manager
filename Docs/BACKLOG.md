# BACKLOG

Priorités : **P0** prochain travail, **P1** nécessaire à la v0.1, **P2** utile à la v0.1, **P3** après la v0.1. Mise à jour : 2026-11-29 (phase 3 terminée, revue `Docs/QA/2026-11-29-revue-phase-3.md`, puis réglages Unity et provenance imposée : ADR-032). Chaque élément fini passe dans `CHANGELOG.md`.

## P0 — Données (phase 4)

1. Schéma version 1 : les sept types prévus par `Docs/DATA_SCHEMA.md` (`Player`, `Organization`, `Tournament`, `EraMeta`, `TacticalTechnology`, `WorldParams`, `StaffMember`) avec leurs types C#, tests et `Docs/DATA_SCHEMA.md` ; champ `schemaVersion`.
2. Validateurs `Tools/validators/` (références, chevauchements de rosters, dates, champs non sourcés, doublons) et leurs tests.
3. Script d'ingestion Liquipedia (`Tools/ingestion/`, API MediaWiki, ADR-024 et ADR-026) ; préalable : l'utilisateur définit `EM_LIQUIPEDIA_CONTACT` et relit les conditions de l'API. Sortie : pack local de `UserData/` ; créer `Data/LICENSES.md` (attribution CC-BY-SA 3.0) dès la première donnée tirée de Liquipedia. Les packs (`NamePack`) reçoivent alors une provenance, qu'ils n'ont pas aujourd'hui (ADR-032).
4. Noms neutres par défaut des armes et des cartes (ADR-012 ; obligatoires avant le premier build distribué, ADR-031) ; l'interface n'affiche jamais un identifiant.
5. Provenance par valeur ou par changement pour les règles datées (aujourd'hui par fichier, donc toutes `Unverified`).

## P1 — Moteur de simulation v0 (phase 5)

1. Générateur de joueurs et d'équipes fictifs lisant la frontière de niveau (ADR-015).
2. Calendrier jour par jour, saisons, circuits de `moderne-2025-vrs`, inscriptions, invitations, classement à points.
3. Modèle de joueur : progression, pic, déclin, forme, fatigue, moral, relations, envies de départ.
4. Moteur de round : duels pondérés, utilitaires selon la méta, pose et désamorçage, clutchs ; `RoundTrace`, `KillEvent`, `IglCall` ; statistiques (K, D, A, ADR, KAST).
5. Veto, formats BO1, BO3, BO5, phase suisse et playoffs.
6. Consignes du manager et adhésion expliquée (`DecisionEntry` à clé stable et facteurs pondérés).
7. Marché : contrats, négociation, transferts, cascades, IA des clubs, staff.
8. Finances mensuelles, sponsors, créations et disparitions d'organisations.
9. `WorldParams` 2026-2028 (projection) et arbre de technologies tactiques v0.
10. Runner de calibration complet à partir de `Tools/runner` (aujourd'hui sans saison simulée) : saisons par graine, critères C1 à C21 du GDD ; revue de réalisme.
11. `EconomyTransaction` enrichie (type de ligne, arme), `Estimate<T>`.
12. Données dans un build : `ProjectPaths` retrouve la racine par `PROMPT_MAITRE.md`, absent d'un build, qui lèverait donc `DirectoryNotFoundException`. En éditeur et pour le runner, la racine du dépôt ; dans un build, `StreamingAssets/Data` copié par un `IPreprocessBuildWithReport` de `EM.Editor` (sans `_cache/`), et `UserData/` à côté de l'exécutable ou dans `persistentDataPath` (revue A5).
13. Avant le premier build distribué (revue A3 et A4, ADR-032) : élaguer les modules moteur sans usage (`vr`, `xr`, `vehicles`, `cloth`, `wind`, `umbra`, `androidjni`…), en gardant ceux dont dépendent les packages conservés (`packages-lock.json` : `terrain` et `physics` pour URP, par exemple) ; mesurer ce que le build envoie à Unity, statistiques matérielles (`submitAnalytics`) comprises, qu'aucune interface de l'éditeur 6000.3 ne permet de couper.

## P2 — Direction artistique et interface (phases 6 et 7)

1. `ArtDirection/bible.md` à partir de la direction « Régie » ; trois directions d'interface, porte de la phase 6 (validation de l'utilisateur).
2. Thème USS `--em-*`, polices OFL (créer `LICENSES.md` à la racine avec la première police ou le premier asset tiers), composants (carte, tableau virtualisé, barre de statistique, frises, puces, jauge d'estimation, info-bulle de glossaire).
3. Coque, boîte de réception, création de partie, effectif, profil joueur, négociation, scouting, entraînement, staff, finances, tournois, pyramide, veto, radar 2D et HUD, fin de round, mi-temps, tableau des scores, histoire du monde, options.
4. Sauvegarde automatique et manuelle (JSON compressé, versionné) ; menu debug F1, avec la décision d'exclure ou non `EM.DebugTools` des builds publiés (ADR-029).
5. Contenu des scènes `Boot`, `MainMenu`, `Game` (vides aujourd'hui) : amorce qui charge `Data/` puis ouvre le menu, et refuse un catalogue dont `GameDataCatalog.Errors` n'est pas vide (ADR-032) ; `UIDocument` et `PanelSettings`, caméra si besoin.
6. Mesures de performance (60 fps, 200 ms) ; contraste automatique des tokens ; modes daltoniens.
7. Mode d'affichage par défaut et son réglage dans l'écran d'options : aujourd'hui « Fullscreen Window » à la résolution native, et 1920 × 1080 redimensionnable en fenêtré (ADR-032).

## P3 — Après la v0.1

- Ères 2020-2023, puis CS:GO, puis 1.6 et les débuts ; écosystèmes par ère ; transfert partiel des compétences entre versions.
- Compteur de défaites sans plafond du 13 mars au 14 mai 2019 ; bonus commun aux deux camps en 1.6 (ADR-025).
- Recherche restante : six ères, `Research/sources.md`, chronologie, synthèse ; questions non résolues de `Research/questions-ouvertes.md`.
- Vue 3D optionnelle (URP, Cinemachine) ; autres régions ; localisation anglaise ; phase multi-jeux.

## Dette connue

- Toutes les règles datées et les trois écosystèmes (dont `moderne-2025-vrs`, celui de la v0.1) sont `Unverified` (provenance par fichier) ; les paliers sous le Tier 2 sont des estimations de game design.
- `UserData/packs/noms-reels.json` nomme encore « major-qualifier » « RMR et qualifications du Major ».
- Les cibles de calibration « à sourcer » du GDD attendent la recherche de la phase 4.
- `SampleSceneProfile` (post-traitements du modèle URP : bloom, vignette, tonemapping, flou de mouvement) reste le profil de volume de `PC_RPAsset` et `Mobile_RPAsset` ; à remplacer ou à renommer avec la direction artistique (phase 6).
- Le niveau de qualité Mobile du modèle URP reste : exclu de la cible Standalone, dont le niveau par défaut est PC (ADR-032).
- `templateDefaultScene` (Player Settings) pointe encore vers la scène d'exemple supprimée du modèle URP ; sans effet tant que le projet ne sert pas de modèle (revue `Docs/QA/2026-11-29-revue-reglages-provenance.md`).
