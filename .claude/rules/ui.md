---
paths:
  - "Assets/_Project/Scripts/UI/**"
  - "Assets/_Project/UI/**"
  - "ArtDirection/**"
---

# Règles de l'interface

Référence obligatoire avant tout écran : `Docs/memory/UI_BENCHMARK.md` (checklist fonctionnelle et direction « Régie »), puis la bible `ArtDirection/bible.md` dès la phase 6.

## Technique

- UI Toolkit seulement (UXML, USS, C# dans `EM.UI`) ; jamais `OnGUI`, jamais uGUI pour les écrans de gestion. Skills : `unity:ui-uitk`, `unity:ui`.
- `EM.UI` ne contient aucune règle et ne lit jamais l'état mutable : il reçoit des instantanés immuables du noyau, agit par commandes, affiche les motifs d'un refus.
- Liaison de données d'exécution d'Unity 6 (`INotifyBindablePropertyChanged`) pour ne rafraîchir que ce qui change ; listes virtualisées (`ListView`, `MultiColumnListView`), aucune pagination.
- Couleurs, tailles et durées en variables USS `--em-*` définies une fois (thème) et redéfinies par mode daltonien. Aucune couleur en dur dans un UXML.
- Animations par transitions USS sur `translate`, `scale` et `opacity` seulement ; éléments animés en `UsageHints.DynamicTransform` ; option « mouvements réduits ».
- Radar de match en vecteurs (`Painter2D`) : fond tracé une fois, jetons déplacés par transformation, aucune allocation par image.

## Contenu

- Les captures de « Screen inspiration » sont une checklist fonctionnelle : ne jamais reprendre une mise en page, une palette, une icône, un libellé ou une charte (ADR-009). Le `critique-qa` compare chaque maquette à la capture la plus proche.
- Monde réel (ADR-039, ADR-041) : le jeu affiche les vraies structures, joueurs, tournois et circuits de `Data/`, sous leur `defaultName` (structures, tournois, circuits : vrai nom sourcé, ou libellé `Design` d'un regroupement) ou leur pseudo (`identity.nickname`, joueurs) ; un `NamePack` personnel de l'utilisateur peut remplacer un `defaultName`. Sans logo de pack (`UserData/`), une structure se lit par son nom, son sigle et un emblème procédural qui n'imite jamais son logo (CLAUDE.md §9). Un identifiant technique ne s'affiche jamais comme nom.
- Une donnée estimée ou non vérifiée porte sa puce de provenance (Estimé, Non vérifié). Niveau et attributs d'un joueur réel : « estimé », avec l'intervalle et sans décimale (ADR-042) ; traits tirés faute de source : « traits de fiction de cette partie » (ADR-035), jamais présentés comme son caractère.
- Aucun sens porté par la seule couleur : icône, forme ou texte en plus. Contraste ≥ 4,5:1 pour le texte, ≥ 3:1 pour les éléments d'interface.
- Formats fr-FR uniques : `1 350 000 $`, `13,5 k$`, `58 %`, `dim. 15 févr. 2026` ; chiffres tabulaires dans les colonnes.
- Textes en français d'abord, prévus pour la localisation (package Localization, skill `unity:localization`) : un libellé français est 20 à 30 % plus long qu'en anglais, rien n'est tronqué sans info-bulle.
- Images : aucune image générée (ADR-021) ; emblèmes et avatars vectoriels procéduraux ; polices OFL consignées avec leur licence.

## Performance et vérification

- 60 fps à 1080p ; aucune action au-delà de 200 ms hors avance du temps (qui affiche sa progression et reste interruptible).
- Chaque écran est vérifié par une capture (`unity command capture screenshot`) relue, à 1920×1080 et à 1280×720, console sans erreur.
