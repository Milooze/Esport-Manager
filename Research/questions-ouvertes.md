# Questions ouvertes (recherche)

Mise à jour : 2026-11-28, après la recherche bornée « patchs et économie » (ADR-019). Faits à vérifier avant de les présenter comme historiques. Chaque fichier de `Research/` garde aussi sa propre section « Questions ouvertes ».

Détail et sources : `Research/economie/patchs-et-economie.md` (E1 à E13) et `Research/ecosysteme/acces-au-major.md` (P1 à P4).

## Économie et règles par version (`Data/eras/rulesets`)

| # | Question | Statut au 2026-11-28 | Reste à trouver |
| --- | --- | --- | --- |
| E1 | Date de la première bêta et des versions 1.0 à 1.5 | En partie : dates des versions dans `Research/histoire/1999-2003.md` ; bêta 1 le 18 juin 1999 (Wikipédia en) ou le 19 (ru, pl) | trancher le 18 ou le 19 juin |
| E2 | Barème des versions 1.x (bonus de défaite fixe ou par paliers, primes de pose et de désamorçage) | Ouverte : rien de daté avant la 1.6 | notes de version 1.0 à 1.5 |
| E3 | Date de sortie de CS 1.6 et barème complet | **Résolue** : 12 septembre 2003 ; barème lu dans le code (victoires 3 250 / 3 500 / 3 250 / 3 250 $, bonus de défaite 1 400 à 3 400 $, 800 $ aux T sur un désamorçage, aucune prime au poseur, prix et chargeurs) | prime du désamorceur (probablement nulle) |
| E4 | Format des matchs 1999-2012 | En partie : MR15 adopté à la CPL Winter 2004 selon une seule source (non appliqué) ; prolongations MR3 à 10 000 $ dans les règlements des années 2010 | seconde source sur MR12 puis MR15 |
| E5 | CS:GO à la sortie : primes d'élimination, prix | En partie : prime de l'AWP à 50 $ (confirmé), incendiaire à 850 $ (probable) | autres primes et prix d'août 2012 |
| E6 | Refus du bonus aux T survivants au temps écoulé : date | **Résolue** : présent dans le code de la 1.6, toujours en vigueur dans CS:GO et CS2 | existence avant la 1.6 |
| E7 | Bonus de défaite décrémenté et défaite comptée en début de mi-temps : dates | **Résolue** : défaite comptée le 9 octobre 2018, décrément le 13 mars 2019, plafond du compteur le 14 mai 2019 | — (voir la limite du moteur ci-dessous) |
| E8 | Argent de départ des prolongations en CS2 (12 500 $ ?) | **Réfutée** : 10 000 $ par défaut et aux Majors ; 12 500 $ chez certains organisateurs | — |
| E9 | M4A1-S : chargeur et prix | En partie : ajout le 14 août 2013 ; 20 → 25 balles le 13 mars 2019 ; 25 → 20 le 15 juin 2022 ; 2 900 $ à la sortie de CS2 (probable) | date du passage de 3 100 à 2 900 $ |
| E10 | CZ75-Auto, ère AUG et SG 553 | En partie : CZ75-Auto le 12 février, le 2 septembre et le 10 décembre 2014 (probable) ; AUG et SG 553 moins chers le 9 octobre 2018, AUG à 3 300 $ le 13 mars 2019, SG 553 à 3 000 $ mi-mars 2019 | montants confirmés par Valve, date exacte du SG 553 |
| E11 | AWP à 5 balles : réalité et date | **Résolue** : 18 novembre 2022 (CS:GO), conservé dans CS2 | — |
| E12 | Plafond « 10 000 $ » de la directive | **Résolue** : c'est l'argent de départ des prolongations, pas un plafond (plafond : 16 000 $) | — |
| E13 | Pool de cartes officiel et rotations | En partie : chaque rotation datée du 29 mars 2019 au 8 juillet 2026 | création du groupe Active Duty et rotations de 2013 à 2018 |

Nouvelles pistes ouvertes par la recherche :
- **E14** — Prix de CS:GO modifiés entre 2012 et 2023 à des dates non trouvées (Galil AR, FAMAS, SSG 08, chargeur du Tec-9, M4A1-S) : les règles datées de CS:GO gardent les prix de la sortie.
- **E15** — CS2 en 2026 : valeurs de la baisse du coût des achats forcés (avril 2026 ; seule source, le blog Swap.gg, peu fiable) et effets de la mise à jour « Guns, Guides, and Games » du 19 mars 2026 (recharger fait perdre les balles du chargeur).
- **Limite du moteur** — plafond du compteur de défaites depuis le 14 mai 2019 : **corrigé le 2026-11-28** (ADR-025, règle `csgo-2019-05-14`). Restent non reproduits : le compteur sans plafond entre le 13 mars et le 14 mai 2019 (longues séries), et, en 1.6, la variable du bonus commune aux deux camps qui repasse à 1 500 $ après une série.

## Écosystème compétitif (`Data/world/ecosystems`)

| # | Question | Statut au 2026-11-28 | Reste à trouver |
| --- | --- | --- | --- |
| P1 | Divisions des ligues amateur, saisons par an, places de promotion | En partie : Open → Intermediate → Main → Advanced → ESL Challenger League ; réforme « classée VRS » en groupes (dont Entry et Open10) | saisons par an, places de promotion, dates des réformes (pages FACEIT refusées) |
| P2 | Ladder en ligne : niveaux 1 à 10 et accès aux ligues | En partie : dix niveaux d'Elo, niveau 10 dès 2 001, statut Challenger pour les 1 000 premiers | accès à la FACEIT Pro League et aux coupes |
| P3 | Circuits Tier 2-3 récents | En partie : CCT (août 2022), ESL Challenger League, exigences de Valve depuis 2025 (invitations par le VRS) | format et points de chaque circuit |
| P4 | Qualifications du Major par année et classement régional de Valve | **Résolue** : Minors (2016-2019), RMR (2020-2024), MRQ (début 2025), invitations par le seul VRS depuis le 11 juin 2025 ; `moderne-2023` découpé en trois écosystèmes datés | quotas par région de chaque Major |
| P5 | Écosystèmes de 1999 à 2022 pour le mode A | Ouverte (hors périmètre de l'ADR-019) | `Research/histoire/` (ères à compléter) |
| P6 | Noms réels des circuits (ADR-041, `Research/ecosysteme/noms-des-circuits.md`, revérification du 2026-12-12) | Tous nommés : 55 entrées et le module, 47 confirmés, 9 corrigés, aucun refusé. « Counter-Strike Major » levé : sourcé par le règlement de Valve (« CS Major ») et la page Wikipédia des Majors. Pages FACEIT et ESEA lues par l'API du centre d'aide. CCT non sourcé : retiré du palier Tier 2 faute d'une page lue en Counter-Strike (la seule trouvée parle de Dota 2) ; open-cups et Tier 2 restent en Design | rouvrir le CCT quand une page en Counter-Strike aura été lue ; date exacte de la division Entry et du groupe Open10 (saison 56, janvier 2026), division Entry à modéliser par un écosystème daté ; bornes d'Elo FACEIT (deux articles divergent) ; autres organisateurs Tier 2 (seule l'ESL Challenger League est sourcée) |

## Recherche de la phase 1 à reprendre

- Ères manquantes : 2003-2008, 2008-2012, 2012-2015, 2015-2020, 2020-2023, 2023 à aujourd'hui.
- Encore à écrire : `Research/sources.md`, `Research/histoire/chronologie.md`, `Research/SYNTHESE.md`.
- Déjà écrits, avec leurs propres questions ouvertes : `Research/genre/football-manager.md`, `Research/genre/concurrents.md`, `Research/histoire/1999-2003.md`, `Research/economie/patchs-et-economie.md`, `Research/ecosysteme/acces-au-major.md`.

## Note de collectif (recherche du 2026-12-01, `Research/genre/chimie-collective.md`)

- C1 : EA FC 26, seuils et effets de la chimie sur les attributs (page refusée) ; chercher la page officielle d'EA.
- C2 : EA FC 25, seuils exacts par club, championnat et nation (deux guides divergent).
- C3 : Football Manager, poids de la langue et de la nationalité dans la cohésion (manuel officiel ou présentation des « Dynamics »).
- C4 : Esports Manager 2026 et ShotCaller, mécanismes officiels de chimie (aucun chiffre fiable).
- C5 : Counter-Strike, mesure de l'effet de la langue et du temps passé ensemble sur les résultats.

## Table d'import (`Data/world/import-maps/liquipedia-cs.json`, ADR-046)
- I1 : valeurs de `liquipediatier` (A-Tier, B-Tier, C-Tier) et de `region` (« na ») non observées dans le cache, déduites de la convention de la source ; à vérifier sur une page de tournoi et une page d'équipe réelles avant le premier import. Le type de niveau (`liquipediatiertype`) est maintenant lu aussi : ses valeurs absentes du cache sont aux entrées I2 et I3.
- I2 : valeur du type de niveau (`liquipediatiertype`) d'un Regional Major Rankings (RMR) et d'un Major Regional Qualifiers (MRQ), et valeur de `publishertier` de ces pages : non relues dans le cache. La table range S-Tier, éditeur Major et type « Qualifier » dans `major-qualifier` ; hypothèse à vérifier sur une page de RMR et une de MRQ (essai borné) avant de compter sur ce circuit.
- I3 : types de niveau (`liquipediatiertype`) en général : seules les valeurs observées dans le cache sont sûres (aucune valeur de type sur la page du Major d'Austin). Un tournoi qui porte un type sans entrée dans la table n'est pas écrit.
