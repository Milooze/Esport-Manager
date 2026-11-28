# BACKLOG

Priorités : **P0** prochain travail, **P1** nécessaire à la v0.1, **P2** utile à la v0.1, **P3** après la v0.1. Mise à jour : 2026-11-28 (fin de la phase 3). Chaque élément fini passe dans `CHANGELOG.md`.

## P0 — Fondations restantes et données (phase 4)

1. Scènes `Boot`, `MainMenu`, `Game` dans `Assets/_Project/Scenes/`, créées dans l'éditeur, ajoutées aux paramètres de build ; scène d'exemple du modèle retirée.
2. Assemblies `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` (vides, compilées) ; dossiers `UI/` (UXML, USS, thèmes), `Art/`, `Audio/`, `Data/`, `ThirdParty/`.
3. Runner headless minimal (`Tools/runner/`, net10.0 sur `EM.Sim`) : charge `Data/`, avance le calendrier, écrit un rapport vide mais valide dans `Docs/Calibration/` ; utilisé par le skill `simuler-periode`.
4. Schéma version 1 : `Player`, `Organization`, `Tournament`, `WorldParams`, `TacticalTechnology` avec leurs types C#, tests et `Docs/DATA_SCHEMA.md` ; champ `schemaVersion`.
5. Validateurs `Tools/validators/` (références, chevauchements de rosters, dates, champs non sourcés, doublons) et leurs tests.
6. Script d'ingestion Liquipedia (`Tools/ingestion/`, API MediaWiki, ADR-024 et ADR-026) ; préalable : l'utilisateur définit `EM_LIQUIPEDIA_CONTACT` et relit les conditions de l'API. Sortie : pack local de `UserData/`.
7. Noms neutres par défaut des armes et des cartes (ADR-012) ; l'interface n'affiche jamais un identifiant.
8. Provenance par valeur ou par changement pour les règles datées (aujourd'hui par fichier, donc toutes `Unverified`).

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
10. Runner de calibration complet, rapports, critères C1 à C21 du GDD ; revue de réalisme.
11. `EconomyTransaction` enrichie (type de ligne, arme), `Estimate<T>`.

## P2 — Direction artistique et interface (phases 6 et 7)

1. `ArtDirection/bible.md` à partir de la direction « Régie » ; trois directions d'interface, porte de la phase 6 (validation de l'utilisateur).
2. Thème USS `--em-*`, polices OFL, composants (carte, tableau virtualisé, barre de statistique, frises, puces, jauge d'estimation, info-bulle de glossaire).
3. Coque, boîte de réception, création de partie, effectif, profil joueur, négociation, scouting, entraînement, staff, finances, tournois, pyramide, veto, radar 2D et HUD, fin de round, mi-temps, tableau des scores, histoire du monde, options.
4. Sauvegarde automatique et manuelle (JSON compressé, versionné) ; menu debug F1.
5. Mesures de performance (60 fps, 200 ms) ; contraste automatique des tokens ; modes daltoniens.

## P3 — Après la v0.1

- Ères 2020-2023, puis CS:GO, puis 1.6 et les débuts ; écosystèmes par ère ; transfert partiel des compétences entre versions.
- Compteur de défaites sans plafond du 13 mars au 14 mai 2019 ; bonus commun aux deux camps en 1.6 (ADR-025).
- Recherche restante : six ères, `Research/sources.md`, chronologie, synthèse ; questions E2, E4, E13, E14, E15, P1, P2.
- Vue 3D optionnelle (URP, Cinemachine) ; autres régions ; localisation anglaise ; phase multi-jeux.

## Dette connue

- Toutes les règles datées sont `Unverified` (provenance par fichier).
- `UserData/packs/noms-reels.json` nomme encore « major-qualifier » « RMR et qualifications du Major ».
- Les cibles de calibration « à sourcer » du GDD attendent la recherche de la phase 4.
