# Patchs et économie de Counter-Strike, 1999 à aujourd'hui

Recherche bornée de l'ADR-019 (questions E1 à E13 de `Research/questions-ouvertes.md`). Commencée le 2026-11-28. Toutes les sources ont été consultées le 2026-11-28 sauf mention contraire. Le contenu est reformulé.

Niveaux de confiance :
- **Confirmé** : source primaire (code ou notes de version de Valve) ou deux sources indépendantes concordantes.
- **Probable** : une seule source secondaire (wiki communautaire, presse).
- **Inconnu** : rien de fiable trouvé dans le budget de recherche ; la valeur des données reste `Unverified`.

## 1. Barèmes de référence

### 1.1 Counter-Strike 1.6 (version Steam finale)

Source [S1] : code de ReGameDLL_CS, réimplémentation par rétro-ingénierie de la DLL serveur de CS 1.6, fichiers `regamedll/dlls/gamerules.h` et `regamedll/dlls/multiplay_gamerules.cpp`, branche master — https://github.com/s1lentq/ReGameDLL_CS — consulté le 2026-11-28. Les valeurs lues sont celles du jeu d'origine (les ajouts du projet sont isolés par des macros `REGAMEDLL_ADD` et `REGAMEDLL_FIXES`).

| Élément | Valeur dans CS 1.6 | Confiance |
| --- | --- | --- |
| Victoire par élimination sur une carte à bombe | 3 250 $ pour les T comme pour les CT | Confirmé [S1] |
| Explosion de la bombe | 3 500 $ aux T | Confirmé [S1] |
| Désamorçage | 3 250 $ aux CT, et 800 $ à chaque T | Confirmé [S1] |
| Temps écoulé sans pose | 3 250 $ aux CT ; les T encore en vie ne touchent rien au début du round suivant | Confirmé [S1] |
| Bonus de défaite | 1 400 $ à la première défaite, puis +500 $ par défaite consécutive tant que le bonus est sous 3 000 $ : 1 400, 1 900, 2 400, 2 900, 3 400 $ | Confirmé [S1] |
| Bonus de défaite : particularités | une seule variable pour les deux camps ; quand une équipe qui avait perdu au moins deux rounds de suite gagne, la variable repasse à 1 500 $ (et non 1 400 $) ; aucune diminution progressive | Confirmé [S1] |
| Prime d'élimination | 300 $, quelle que soit l'arme | Confirmé [S1] |
| Coéquipier tué | −3 300 $ | Confirmé [S1] |
| Prime personnelle du poseur ou du désamorceur | absente des deux fichiers lus (le code de la bombe n'a pas été lu) | Inconnu |
| Argent de départ et plafond | absents de ces fichiers ; 800 $ et 16 000 $ selon Wikipédia, sans version précise (`Research/histoire/1999-2003.md`, note [^1]) | Probable |

Conséquence pour le moteur : `lossBonusAfterWin = Reset` et l'échelle 1 400 à 3 400 $ reproduisent la 1.6, sauf la remise à 1 500 $ après une série et le partage de la variable entre les camps. L'écart (100 $ sur certains rounds) est documenté dans la règle `cs16-2003`.

## 2. Chronologie datée des changements

Sources des lignes ci-dessous (toutes consultées le 2026-11-28) :
- [V1] Valve, « Counter-Strike: Global Offensive Update Released », notes du 23 janvier 2013 (l'en-tête de la note porte « 1/23/12 », coquille) — https://store.steampowered.com/news/9802/
- [V2] Valve, notes de la mise à jour du 14 août 2013 (Arms Deal) — https://store.steampowered.com/news/11265
- [V3] Valve, notes de la mise à jour du 13 mars 2019 (14 mars UTC, version 1.36.8.2), recopiées depuis le blog CS:GO — https://www.teamfortress.tv/post/932572/cs-go-update-for-3-13-19-3-14-19-utc-1-36-8-2
- [P1] Red Bull, analyse du patch économique de mars 2019 — https://redbull.com/ke-en/csgo-economy-patch-analysis ; Upcomer, « CSGO March 13 update: AUG nerf, Prisma Case, and loss bonus changes » — https://upcomer.com/csgo-march-update-aug-price-change-prisma-case-loss-bonus/
- [P2] NAVI, article du 15 mai 2019 sur la limite du bonus de défaite — https://navi.gg/en/publications/3844-csgo-update-loss-bonus-limit ; concordant : GuruGamer — https://gurugamer.com/esports/csgo-update-patch-hltv-supported-event-slight-economy-changes-3231
- [P3] Dexerto, « CSGO June 15 patch notes: M4A1-S nerfs, Ancient map changes » — https://dexerto.com/csgo/csgo-june-15-patch-notes-1849034 ; concordant : Escorenews (16 juin 2022 en heure UTC) — https://escorenews.com/en/csgo/news/35058-valve-nerfs-m4a1s-in-cs-go
- [P4] PC Gamer, « One of PC gaming's most iconic guns just got nerfed » — https://www.pcgamer.com/one-of-pc-gamings-most-iconic-guns-just-got-nerfed ; concordants : NME — https://www.nme.com/news/a-counter-strike-global-offensive-update-has-nerfed-the-awp-3352083 et TheGamer — https://www.thegamer.com/csgo-awp-nerf-half-magazine/
- [P5] MP1st, « Counter-Strike: Global Offensive Update Introduces CZ75-Auto, Rebalances Weapons » — https://mp1st.com/news/counter-strike-global-offensive-update-introduces-cz75-auto-rebalances-weapons ; détails ultérieurs du CZ75-Auto : résumé de recherche citant le wiki Counter-Strike (Fandom) et bo3.gg — https://bo3.gg/wiki/cz75-auto (pages non lues : le wiki Fandom refuse les lectures automatisées)
- [P6] Ginx, « The Krieg conundrum, or the rise and fall of the SG553 » — https://www.ginx.tv/en/cs-go/krieg-conundrum-rise-fall-sg553 ; Fandom, article sur la méta de l'AUG — https://www.fandom.com/articles/csgo-aug-meta (date indirecte)
- [P8] Mise à jour du 9 octobre 2018 : Talkesport, « CSGO update for 10/9/18: Valve brings huge changes in economy » — https://www.talkesport.com/news/csgo-update-for-10-9-18-valve-brings-huge-changes-in-economy/ ; NAVI — https://navi.gg/en/publications/2370-csgo-update-economic-changes-and-more ; Sport1 (octobre 2018) — https://www.sport1.de/esports/counter-strike-go/2018/10/cs-go-update-mehr-geld-und-pistolrounds-verlieren-an-bedeutung ; GameStar (titre : deux nouvelles cartes, nerf du CZ, AUG et SG 553 moins chers) — https://www.gamestar.de/artikel/counter-strike-global-offensive-zwei-neue-karten-nerf-fuer-cz-aug-und-sg553-jetzt-guenstiger,3335704.html. La note du 13 mars 2019 [V3] précise que les équipes commencent « toujours » la mi-temps avec un compteur de 1, ce qui confirme l'antériorité.
- [P7] PC Gamer, mise à jour « Guns, Guides, and Games » de CS2 — https://www.pcgamer.com/games/fps/counter-strike-2-introduces-the-games-biggest-shake-up-in-years-now-when-reloading-you-lose-all-the-mags-remaining-ammo ; concordant : Gfinity — https://www.gfinityesports.com/article/cs2s-reload-mechanic-gets-reworked-with-the-latest-patch

| Date | Version | Changement | Avant → après | Source | Confiance |
| --- | --- | --- | --- | --- | --- |
| 2013-01-23 | CS:GO | Prime d'élimination de l'AWP | 50 $ → 100 $ | [V1] | Confirmé |
| 2013-01-23 | CS:GO | Prix du cocktail Molotov (T) ; grenade incendiaire (CT) | Molotov : ancien prix non indiqué → 500 $ ; incendiaire : 850 $ inchangé | [V1] | Confirmé |
| 2013-01-23 | CS:GO | Glock réservé aux T, Five-SeveN réservé aux CT | achat par les deux camps → un seul camp | [V1] | Confirmé |
| 2013-08-14 | CS:GO | Arrivée du M4A1-S et de l'USP-S (mise à jour Arms Deal) | prix et chargeur non donnés par les notes | [V2] | Confirmé (ajout), Inconnu (valeurs) |
| 2014-02-12 | CS:GO | Arrivée du CZ75-Auto, alternative automatique au P250 | — | [P5] | Probable |
| 2014-09-02 | CS:GO | CZ75-Auto déplacé à l'emplacement du Tec-9 et du Five-SeveN | prix → 500 $ | [P5] (résumé) | Probable |
| 2014-12-10 | CS:GO | CZ75-Auto : prime d'élimination réduite ; chargeur réduit puis rétabli plus tard | prime 300 $ → 100 $ ; chargeur 12 → 8 | [P5] (résumé) | Probable |
| 2018-10-09 | CS:GO | Chaque mi-temps commence avec une défaite déjà comptée (cvar `mp_starting_losses`) ; une victoire remet toujours le compteur à zéro | première défaite d'une mi-temps 1 400 $ → 1 900 $ | [P8] | Confirmé (presse concordante) |
| 2018-10-09 | CS:GO | Baisse de prix des deux fusils à lunette ; nerf du CZ75-Auto (détail non trouvé) | AUG 3 300 $ → 3 150 $ ; SG 553 3 000 $ → 2 750 $ | [P8], [P6] | Probable (montants), Confirmé (date) |
| 2019-03-13 | CS:GO | Bonus de défaite fondé sur un compteur de défaites : une victoire retire une défaite au lieu de remettre le compteur à zéro ; chaque mi-temps commence avec un compteur de 1 ; nouveau cvar `mp_consecutive_loss_aversion`, plafond par `mp_consecutive_loss_max` | remise à zéro → décrément d'un palier ; première défaite d'une mi-temps 1 400 $ → 1 900 $ ; barème 1 400 / 1 900 / 2 400 / 2 900 / 3 400 $ | [V3], [P1] | Confirmé |
| 2019-03-13 | CS:GO | AUG ramené à son prix d'origine | 3 150 $ → 3 300 $ | [V3], [P1] | Confirmé |
| 2019-03-13 | CS:GO | Baisse du prix des fusils à pompe | Nova → 1 050 $, Sawed-Off → 1 100 $, MAG-7 → 1 300 $ (anciens prix non donnés) | [V3] | Confirmé |
| 2019-03-13 | CS:GO | M4A1-S : chargeur et réserve augmentés | 20 → 25 balles ; réserve → 75 | [V3] ; l'ancien chargeur de 20 balles est déduit du retour arrière de 2022 [P3] | Confirmé |
| 2019-05-14 | CS:GO | Compteur de défaites plafonné : une équipe au bonus maximal (3 400 $) qui gagne un round redescend toujours à 2 900 $ | — | [P2] | Confirmé (deux articles de presse) |
| 2022-06-15 | CS:GO | M4A1-S : chargeur réduit, réserve augmentée | 25 → 20 balles ; réserve 75 → 80 | [P3] | Confirmé |
| 2022-11-18 | CS:GO | AWP : chargeur divisé par deux ; Dust2 retiré du pool Active Duty ; M4A1-S moins efficace à distance | AWP 10 → 5 balles | [P4] | Confirmé |
| 2026-03-19 | CS2 | Mise à jour « Guns, Guides, and Games » : recharger fait perdre les balles restant dans le chargeur ; l'AWP porte un chargeur de 5 et deux chargeurs de réserve | réserve de l'AWP 3 → 2 chargeurs | [P7] | Probable |

### Limite du moteur relevée (pour la phase 5)

Depuis le 14 mai 2019, Valve plafonne le compteur à 4 défaites et paie le bonus d'après le compteur avant la défaite : une équipe qui gagne alors qu'elle est au bonus maximal touche 2 900 $ à sa défaite suivante. `LossBonusTracker` plafonne le compteur à la longueur du barème (5) : elle toucherait 3 400 $. Corriger ce point demande un changement de code (un plafond de compteur distinct du barème), pas de données. Entre le 13 mars et le 14 mai 2019, le compteur n'était pas plafonné, ce que le moteur ne reproduit pas non plus pour les longues séries.

### 2.1 Counter-Strike 2

Sources : [C1] Dust2.us, « CS2 5/23 Update: Most Important Changes » (23 mai 2024) — https://dust2.us/news/48823/cs2-5-23-update-most-important-changes ; [C2] Profilerr, « Fire Sale Update » (24 mai 2024) — https://profilerr.net/fire-sale-update-cs2 ; [C3] Shacknews, sortie de CS2 le 27 septembre 2023 — https://shacknews.com/article/137230/counter-strike-2-pc-launch ; [C4] références de commandes : csdb.gg — https://csdb.gg/commands/mutiplayer/mp_overtime_startmoney et DatHost — https://dathost.com/docs/cs2-overtime-settings ; [C5] Dot Esports, « What is MR12 in CS2? » — https://dotesports.com/?p=997388 et ESTNN, « MR12 Arrives in CS2 » — https://estnn.com/mr12-arrives-in-cs2.

| Date | Version | Changement | Avant → après | Source | Confiance |
| --- | --- | --- | --- | --- | --- |
| 2023-09-27 | CS2 | Sortie de CS2, qui remplace CS:GO ; format MR12 (24 rounds, 13 pour gagner) | MR15 → MR12 | [C3], [C5] | Confirmé |
| 2023-09-27 | CS2 | Argent de départ des prolongations (valeur par défaut de `mp_overtime_startmoney`, aussi celle des Majors) | 10 000 $ ; certains organisateurs jouent à 12 500 $ | [C4] | Confirmé (deux sources concordantes, non Valve) |
| 2024-05-23 | CS2 | Mise à jour « Fire Sale » : économie du camp CT | M4A4 3 100 → 3 000 $ ; grenade incendiaire 600 → 500 $ ; bonus des T quand la bombe posée est désamorcée 800 → 600 $ | [C1], [C2] | Confirmé |
| 2026-04 (jour à établir) | CS2 | Achats forcés moins chers pour les deux camps, M4A1-S renforcé à distance | valeurs non trouvées | blog Swap.gg — https://swap.gg/blog/cs2-april-2026-update ; la même source fait entrer Thera dans le pool actif, ce que contredisent les deux historiques du pool [M1] [M2] : source peu fiable ; la page de SteamDB.com sur ce patch renvoie à l'accueil | Inconnu |

Primes connues par les commandes `cash_*` (valeurs par défaut citées par csdb.gg et TotalCS, sans date) : poseur 300 $ (`cash_player_bomb_planted`), élimination sur une carte à bombe 3 250 $ (`cash_team_elimination_bomb_map`), bombe posée puis désamorcée 800 $ (`cash_team_planted_bomb_but_defused`, valeur antérieure au 23 mai 2024). Prime du désamorceur (`cash_player_bomb_defused`) : valeur non trouvée.

## 3. Formats de match

| Période | Format | Source | Confiance |
| --- | --- | --- | --- |
| Avant fin 2004 | MR12 courant ; un article de l'ESL d'août 2004 propose MR15, adopté par la CPL pour la CPL Winter 2004 | résumé de recherche d'un billet du blog ESEA — https://blog.esea.net/mr12test (page injoignable le 2026-11-28) | Probable, non appliqué aux données |
| Années 2010 (CS 1.6) | prolongations MR3 à 10 000 $ (règlement de la DreamHack Summer 2011, adapté de celui des WCG 2010) | https://www.readkong.com/page/dreamhack-summer-2011-counter-strike-1-6-rules-4427918 | Probable |
| CS:GO | MR15, prolongations MR3 à 10 000 $ (ex. règlement IEM Rio 2022) | https://pro.eslgaming.com/tour/wp-content/uploads/2022/08/IEM-Rio-2022-CSGO-Game-Specific-Rules.pdf (titre et résumé de recherche) | Probable |
| CS2 | MR12, prolongations MR3 à 10 000 $ par défaut et aux Majors | [C4], [C5] | Confirmé |

## 4. Pool de cartes officiel (Active Duty)

Sources : [M1] Wikipédia, « List of competitive Counter-Strike maps » (modifiée le 28 septembre 2026) — https://en.wikipedia.org/wiki/List_of_competitive_Counter-Strike_maps ; [M2] Mythras, « CS2 Active Duty map pool history » (mise à jour le 10 octobre 2026) — https://gamertagmythras.com/blog/counter-strike-2/cs2-active-duty-map-pool-history ; [M3] Dexerto, « CS:GO March 29 Patch Notes – Valve add Vertigo to competitive map pool » — https://dexerto.com/csgo/valve-announce-surprising-cache-replacement-in-csgo-map-pool-patch-notes-498293 et Upcomer — https://upcomer.com/cs-go-patch-removes-cache-pushes-vertigo-ez4ence ; [M4] Win.gg, « Train dropped from Active Duty map pool, replaced by Ancient » — https://win.gg/news/train-dropped-from-active-duty-map-pool-replaced-by-ancient/ et Digistatement, mise à jour du 3 mai — https://digistatement.com/csgo-active-duty-map-pool-ancient-replaces-train-in-may-3-update/ ; [M5] op.gg, copie des notes de Valve de juillet 2026 — https://op.gg/da/cs2/news/701021228894259245 et Bo3.gg — https://bo3.gg/news/cs2-major-update-cache-replaces-overpass-in-active-duty ; [P4] pour novembre 2022.

| Date | Entrée | Sortie | Pool en vigueur après le changement | Source | Confiance |
| --- | --- | --- | --- | --- | --- |
| 2019-03-29 | Vertigo | Cache | Dust2, Inferno, Mirage, Nuke, Overpass, Train, Vertigo (reconstitué) | [M3] ; Wikipédia hésite entre mars et mai 2019 [M1] | Confirmé (date), Probable (pool) |
| 2021-05-03 | Ancient | Train | Ancient, Dust2, Inferno, Mirage, Nuke, Overpass, Vertigo (reconstitué) | [M4], [M1] | Confirmé |
| 2022-11-18 | Anubis | Dust2 | Ancient, Anubis, Inferno, Mirage, Nuke, Overpass, Vertigo | [P4], [M1] | Confirmé |
| 2023-09-27 | (sortie de CS2) | — | même pool | [M2], cohérent avec [M1] | Confirmé |
| 2024-04-25 | Dust2 | Overpass | Ancient, Anubis, Dust2, Inferno, Mirage, Nuke, Vertigo | [M2] (jour), [M1] (mois) | Confirmé |
| 2025-01-28 | Train | Vertigo | Ancient, Anubis, Dust2, Inferno, Mirage, Nuke, Train | [M2], [M1] | Confirmé |
| 2025-07-16 | Overpass | Anubis | Ancient, Dust2, Inferno, Mirage, Nuke, Overpass, Train | [M2], [M1] | Confirmé |
| 2026-01-21 | Anubis | Train | Ancient, Anubis, Dust2, Inferno, Mirage, Nuke, Overpass | [M2], [M1] (un autre résumé donne le 22 janvier, fuseau horaire) | Confirmé |
| 2026-07-08 | Cache | Overpass | Ancient, Anubis, Cache, Dust2, Inferno, Mirage, Nuke | [M5], [M2] ; Wikipédia donne le 6 juillet | Confirmé |

Avant le 29 mars 2019, le pool déduit à rebours est Cache, Dust2, Inferno, Mirage, Nuke, Overpass, Train, mais ni sa date de début ni les rotations de 2013 à 2018 (création du groupe Active Duty, Cobblestone, retours de Train et de Nuke) n'ont été établies : les règles antérieures gardent un pool vide (« fixé par l'organisateur »).

## 5. Conséquences pour les données (`Data/eras/rulesets`)

Règles corrigées :
- `cs16-2003` : date au 12 septembre 2003 ; désamorçage payé 3 250 $ (et non 3 500 $) ; aucune prime au poseur ni (probablement) au désamorceur ; T survivants au temps écoulé privés d'argent ; dix armes ajoutées (Elite, Five-SeveN, TMP, MAC-10, UMP45, M3, XM1014, G3SG1, SG550, M249) avec leurs prix et chargeurs du code.
- `csgo-2012` : prime de l'AWP à 50 $ ; grenade incendiaire à 850 $ ; Glock et Five-SeveN achetables par les deux camps.
- `cs2-2023` : prolongations à 10 000 $ (et non 12 500 $) ; grenade incendiaire à 600 $ (baissée à 500 $ le 23 mai 2024) ; AWP à 5 balles ; ajout du CZ75-Auto et des quatre fusils à pompe.
- `cs-1999-beta` : notes seulement (rien de daté trouvé pour les versions 1.0 à 1.5).

Règles datées créées (copie de la précédente, seuls les changements sourcés appliqués) : `csgo-2013-01-23`, `csgo-2013-08-14`, `csgo-2014-02-12`, `csgo-2014-09-02`, `csgo-2014-12-10`, `csgo-2018-10-09`, `csgo-2019-03-13`, `csgo-2019-03-29`, `csgo-2021-05-03`, `csgo-2022-06-15`, `csgo-2022-11-18`, `cs2-2024-04-25`, `cs2-2024-05-23`, `cs2-2025-01-28`, `cs2-2025-07-16`, `cs2-2026-01-21`, `cs2-2026-07-08`.

Toutes gardent `provenance.status = Unverified` : la provenance est portée par le fichier entier, et chaque fichier hérite de valeurs non vérifiées (prix de mémoire, camps d'achat, conventions de format). Leurs notes distinguent ce qui est confirmé, probable et non vérifié. Une provenance par valeur ou par changement permettrait d'afficher comme faits les seuls changements sourcés (changement de code, à décider).

Non appliqué faute de preuve suffisante : passage de MR12 à MR15 fin 2004 (une source), pool officiel avant le 29 mars 2019, prix de CS:GO modifiés à des dates inconnues (Galil AR, FAMAS, SSG 08, Tec-9, M4A1-S), changements de CS2 de mars et avril 2026, plafond du compteur de défaites du 14 mai 2019 (règle de moteur, voir 2).

## 6. Questions encore ouvertes

Voir `Research/questions-ouvertes.md` : E1 (18 ou 19 juin 1999), E2 (barème 1.0 à 1.5), E4 (MR12 ou MR15 avant 2005), E5 (autres valeurs d'août 2012), E9 (date du M4A1-S à 2 900 $), E10 (montants exacts de 2014 et 2018), E13 (pool de 2013 à 2018), E14 et E15 (nouvelles).
