# Accès au Major : ligues amateur, ladder, Tier 2 et qualifications

Recherche bornée de l'ADR-019 (questions P1 à P4 de `Research/questions-ouvertes.md`). Écrit le 2026-11-28 ; toutes les sources ont été consultées ce jour-là. Contenu reformulé. Niveaux de confiance : voir `Research/economie/patchs-et-economie.md`.

Limites de la collecte : les pages d'aide de FACEIT (opérateur d'ESEA) refusent les lectures automatisées (erreur 403), le blog d'ESEA était injoignable et l'article de bo3.gg sur ESEA renvoie une page vide. Les points P1 et P2 reposent donc sur des résumés de recherche et des guides de presse, pas sur les règlements eux-mêmes.

## Sources

- [R1] Valve, « The CS Major Supplemental Rulebook » (dépôt officiel, tableau d'invitations « Winter 2025 », sans numéro de version) — https://github.com/ValveSoftware/counter-strike_rules_and_regs/blob/main/major-supplemental-rulebook.md
- [R2] Valve, « Tournament Operation Requirements » (même dépôt) — https://github.com/ValveSoftware/counter-strike_rules_and_regs/blob/main/tournament-operation-requirements.md
- [R3] StarLadder, annonce du 11 juin 2025 : annulation des MRQ du Major de Budapest — https://starladder.com/en/news/important-update-mrqs-cancelled-for-starladder-budapest-major ; concordants : Bo3.gg (11 juin 2025) — https://bo3.gg/news/valve-cancelled-mrq-starladder-budapest-major-2025 et Dust2.us — https://dust2.us/news/62473/breaking-valve-cancel-all-mrqs-majors-to-invite-only-system
- [R4] Esports.gg, « Major Regional Qualifiers, 32 Team Majors outlined in Major Rulebook update » — https://esports.gg/news/counter-strike-2/major-regional-qualifiers-32-team-majors-outlined-in-major-rulebook-update/ ; Hotspawn, « Valve new Major format has MRQ replacing RMRs » — https://www.hotspawn.com/counter-strike/news/valve-new-major-format-mrq-rmr ; Esports.net, « CS2 Majors Explained » — https://www.esports.net/wiki/tournaments/cs2-majors-explained/
- [R5] Dot Esports, nouveau système d'invitation par classement pour les RMR à partir du BLAST Paris Major 2023 (titre de l'article) — https://dotesports.com/counter-strike/news/new-csgo-ranking-invite-system-for-major-rmr-events-starting-with-blast-paris-2023
- [R6] Qualifiés du Major de Shanghai 2024 par les RMR : GosuGamers — https://www.gosugamers.net/counterstrike/news/73839-big-3dmax-lead-final-seven-teams-qualified-for-cs2-shanghai-major-out-of-european-rmr-b ; EarlyGame — https://earlygame.com/news/counter-strike-2/cs2-perfect-world-shanghai-major-team-list-finalized-as-rmrs-conclude ; Wikipédia, « Counter-Strike Major Championships » — https://en.wikipedia.org/wiki/Counter-Strike_Major_Championships (résumés de recherche)
- [R7] Bo3.gg, « Full ESEA Leagues System Explained » — https://bo3.gg/articles/full-esea-leagues-system-explained ; FACEIT, « How has ESEA League changed to become VRS-Ranked? » — https://support.faceit.com/hc/en-us/articles/23853635989020 (titre et résumé de recherche, page refusée)
- [R8] FACEIT, « FACEIT CS2 Elo and skill level » — https://support.faceit.com/hc/en-us/articles/10525200579740 (résumé de recherche, page refusée) ; guides concordants : Bo3.gg — https://bo3.gg/articles/faceit-ranks-in-counter-strike-2-everything-you-need-to-know et csdb.gg — https://csdb.gg/faceit-ranks/
- [R9] Champion of Champions Tour : blog officiel — https://medium.com/champion-of-champions-tour/about ; Esports Earnings — https://www.esportsearnings.com/leagues/1000-champion-of-champions-tour/events ; Strafe (événement « B-Tier » de 2026) — https://www.strafe.com/event/2026-cct-europe-series-15-8714e1/

## P4 — Accès au Major, année par année

| Période | Mode d'accès | Source | Confiance |
| --- | --- | --- | --- |
| 2016 à 2019 | qualifications ouvertes, puis fermées, puis Minors régionaux et qualification finale | [R6] (résumé) | Probable |
| 2020 | Valve crée les Regional Major Rankings (RMR), classements à points qui remplacent les Minors pour le Major de Rio 2020 (annulé) | [R6] (résumé) | Probable |
| 2021 à 2024 | tournois RMR régionaux ; à partir du cycle du BLAST Paris Major 2023, les invitations aux RMR suivent le classement de Valve ; 24 équipes qualifiées par Major (Shanghai 2024 : 14 d'Europe, 7 des Amériques, 3 d'Asie) | [R5], [R6] | Confirmé (24 équipes), Probable (invitations aux RMR) |
| Début 2025 | règlement révisé après Shanghai 2024 : Majors à 32 équipes, RMR remplacés par des Major Regional Qualifiers (MRQ) ; le classement régional de Valve (VRS) distribue les invitations aux étapes 2 et 3 et aux MRQ | [R4] | Confirmé (presse concordante) |
| 11 juin 2025 | Valve annule les MRQ de l'automne : les 32 équipes du Major de Budapest (24 novembre au 14 décembre 2025) sont toutes invitées d'après le VRS, à la date d'invitation du 8 octobre 2025 | [R3] | Confirmé |
| Règlement en vigueur | 32 invitations : 16 pour l'étape 1, 8 pour l'étape 2, 8 pour l'étape 3 ; trois étapes en système suisse à 16 équipes, puis phase finale à élimination directe pour les 8 meilleurs de l'étape 3 ; trois listes régionales (Europe, Amériques, Asie) ; quotas fixés d'après les résultats du Major précédent (hiver 2025 : Europe 6/5/5, Amériques 6/2/2, Asie 4/1/1) ; un « dernier qualificatif régional » seulement si les invitations ne suffisent pas | [R1] | Confirmé |

Conséquence pour les données (ADR-013) : `moderne-2023` est découpé en trois écosystèmes datés, `moderne-2023` (RMR, jusqu'au 1er janvier 2025), `moderne-2025-mrq` (MRQ, jusqu'au 11 juin 2025) et `moderne-2025-vrs` (invitations VRS, depuis le 11 juin 2025).

## P3 — Circuits Tier 2 et Tier 3

- **Règles de Valve pour tous les organisateurs** [R2] : un tournoi « classé » invite par les listes du VRS, publié chaque mois (au moins deux équipes par liste choisie, dans l'ordre du classement). Un Tier 1 envoie au moins 20 invitations directes en partant du premier. Un Tier 2 peut passer entièrement par des qualifications ouvertes ; s'il invite par le VRS, c'est au moins 4 équipes, toutes classées au-delà de la 12e place mondiale. Invitations libres (« wildcards ») : 2 pour 8 invitations VRS. Les tournois non classés plafonnent leurs rémunérations (100 000 $ par tournoi, 250 000 $ par an). Aucun accord ne peut empêcher une équipe de jouer ailleurs. Les délais d'annonce visent les tournois de 2025 (annonce avant le 1er septembre 2024) : ce régime s'applique donc depuis 2025.
- **Champion of Champions Tour (CCT)** [R9] : circuit multirégional lancé en août 2022 par GRID avec des partenaires (dont FACEIT) ; séries régionales en ligne et en LAN qui rapportent des points CCT, finale mondiale à 500 000 $ ; événements classés par niveaux (ex. « B-Tier »).
- **ESL Challenger League** [R7] : division la plus haute gérée par ESEA, au-dessus d'Advanced ; elle tient aujourd'hui le rôle de l'ancienne division Premier (date du remplacement non trouvée).

## P1 — Ligue amateur en ligne (ESEA)

- Structure actuelle [R7] : Open → Intermediate → Main → Advanced → ESL Challenger League ; montée et descente d'après les phases finales de chaque saison (le nombre exact d'équipes promues n'a pas été lu).
- Réforme récente [R7] : ESEA est devenue une ligue « classée VRS », avec un format commun à toutes les régions en groupes Advanced, Main, Intermediate, Entry, puis Open10 (Europe) ou Open9-10 (Amérique du Nord), et une saison régulière suivie de phases finales puis d'une étape « Finals ». Date (numéro de saison) non établie ; une page d'aide parle de la saison 58.
- Ancienne division Premier : sommet historique de la ligue, remplacée par l'ESL Challenger League (date non établie).
- Non trouvés : nombre de saisons par an, places de promotion, date d'apparition des divisions Intermediate et Advanced.

## P2 — Ladder en ligne (FACEIT)

- Dix niveaux de compétence fondés sur l'Elo [R8] ; le niveau 10 commence à 2 001 et n'a pas de plafond ; le statut « Challenger » distingue les 1 000 meilleurs joueurs de niveau 10 ; le niveau 1 commence à 100 (les bornes des niveaux intermédiaires ont été revues et les guides divergent).
- Lien avec la ligue : les groupes Open10 (Europe) et Open9-10 (Amérique du Nord) d'ESEA laissent penser que l'entrée y dépend du niveau FACEIT (déduction à partir des noms, non lue dans un règlement).
- Non trouvés : accès à la FACEIT Pro League, seuils d'accès aux coupes ouvertes.

## Questions encore ouvertes

1. Calendrier ESEA : saisons par an, places de promotion par division, date de la réforme « VRS-Ranked » et de l'arrivée du groupe Entry.
2. Dates des MRQ du Major d'Austin 2025 et nombre exact de places par région.
3. Date de création du VRS (premières publications) et de son usage pour les invitations aux RMR.
4. Écosystèmes de 1999 à 2022 (P5), hors du périmètre de cette recherche.
