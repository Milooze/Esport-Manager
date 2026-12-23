# Essai Liquipedia : ce que contient le wikitext (2026-12-14)

Essai borné de BACKLOG P0 n°2 : trois pages lues par `Tools/ingestion` (API MediaWiki, `action=query`, une seule requête pour les trois titres, ADR-024 et ADR-026). Rien n'a été écrit dans `Data/` ; le wikitext est dans le cache local (`Data/_cache/liquipedia/`, ignoré par git). Ce fichier décrit la **structure** des pages (modèles et noms de champs), pas les valeurs : les valeurs iront dans `Data/` par l'import, avec leur source.

## Sources (consultées le 2026-12-14)

| Page | Révision | Taille du wikitext | Permalien |
|---|---|---|---|
| Joueur : ZywOo | 3480085 (2026-12-10) | 37 011 caractères | https://liquipedia.net/counterstrike/index.php?title=ZywOo&oldid=3480085 |
| Équipe : Team Vitality | 3480182 (2026-12-11) | 40 740 caractères | https://liquipedia.net/counterstrike/index.php?title=Team_Vitality&oldid=3480182 |
| Tournoi : BLAST/Major/2025/Austin | 3464510 (2026-10-29) | 123 070 caractères | https://liquipedia.net/counterstrike/index.php?title=BLAST%2FMajor%2F2025%2FAustin&oldid=3464510 |

Contenu sous CC-BY-SA 3.0 (`Data/LICENSES.md`).

## Joueur : modèle `Infobox player`

- Identité : `id` (pseudonyme affiché), `ids` (anciens pseudonymes), `name` (nom civil), `birth_date` (date complète `AAAA-MM-JJ`), `country`, `status` (`Active`…), `years_active`.
- Jeu : `team` (équipe actuelle, titre de page), `roles` (liste : `awp`, `rifle`…), `csgo` et `cs2` (`y` si le joueur a joué à ce jeu).
- Identifiants externes : `esea`, `faceitdb`, `5ewin`, `steam64ID` ; réseaux sociaux (`twitter`, `twitch`…), sans usage pour le jeu.
- Parcours : `team_history`, une suite de modèles `{{TH|début – fin|équipe}}` ; les dates sont partielles (`2016-08-??`, `2014-??-??`), ce que nos dates partielles savent lire (ADR-034).
- Les tableaux « Player achievements table » et « Player team roster » n'ont aucun contenu dans le wikitext : ils sont produits par Lua depuis LiquipediaDB. Les résultats d'un joueur ne se lisent donc pas sur sa page.

Pour `Data/` (ADR-039, `PublicDataRules`) : la date de naissance complète est refusée pour un réel, on n'en garde que l'année ; le nom civil et le pays sont publics et sourcés ; `roles` se traduit vers nos rôles (sniper, rifleur, capitaine) ; les réseaux sociaux ne sont pas repris.

## Équipe : modèles `Infobox team` et `Squad`

- `Infobox team` : `name`, `location` (pays), `location2` (région), `region` (`eu`…), `founders`, `ceo`, `manager`, `igl`, `coaches` (liste avec drapeaux et liens), `created` (une date par jeu : organisation, puis section CS), `csgo` et `cs2`, liens.
- `Squad` (`status=active`, `status=former`…) : un modèle `{{Person|flag|id|name|role|igl|joindate|inactivedate|leavedate|newteam}}` par membre ; `role=Coach` pour le staff ; les dates portent souvent une référence (`<ref name=…/>`) et parfois une note (`{{abbr|date|…}}`) à retirer.
- Les remplaçants ponctuels sont dans `Stand-in` ; l'effectif courant de « Team roster » est produit par Lua.

Pour `Data/` : l'effectif actif donne les appartenances à la date d'état (ADR-043) ; les anciens membres donnent l'historique daté ; l'entraîneur et le manager vont dans `StaffMember`. Le CEO et les fondateurs ne sont pas repris : le jeu n'en a pas l'usage.

## Tournoi : modèles `Infobox league`, `TeamCard`, `TeamPrizePool`

- `Infobox league` : `name`, `shortname`, `organizer`, `type` (`Offline`…), `prizepoolusd`, `liquipediatier` (`S-Tier`…), `publishertier` (`Major`), `country`, `city`, `venue`, `sdate`, `edate`, `game` (`cs2`), `map1` à `map7` (pool de cartes), `team_number`, `previous` et `next` (titres de page).
- `TeamCard` (un par participant) : `team`, `p1` à `p5`, `c` (entraîneur), `s1` (remplaçant, `s1dnp` s'il n'a pas joué), `qualifier` (mode de qualification, ici par le classement de Valve).
- `TeamPrizePool` : des `{{Slot|usdprize=…|count=…}}` **sans équipe** ; avec `tournament1` à `tournament4`, le classement final est calculé par Lua à partir des sous-pages des phases. **Le classement final d'un tournoi récent n'est donc pas dans le wikitext de la page.**
- Les résultats des phases sont transclus depuis des sous-pages (`BLAST/Major/2025/Austin/Stage 1` à `Stage 3`) et le tableau final par `{{ShowBracket|<identifiant>}}`, stocké ailleurs.
- Les pages plus anciennes ou plus petites écrivent souvent le classement à la main (`{{prize pool slot|place=…|équipe}}`, comme le match d'exhibition de cette page).

## Conclusions pour l'import

1. Joueurs et équipes : le wikitext suffit (identité, rôles, appartenances datées, staff).
2. Tournois : l'en-tête et les participants suffisent ; **le classement final, lui, manque** pour les tournois récents. Trois voies, à trancher par un ADR avant l'import des résultats :
   - lire le wikitext des sous-pages (phases et tableau final, même API, même cadence) et calculer le classement nous-mêmes ;
   - `action=parse` ou `action=expandtemplates` sur la page, limité à 1 requête toutes les 30 s et qui produit un rendu à interpréter ;
   - une clé LiquipediaDB (création de compte : décision de l'utilisateur).
   Recommandation : les sous-pages, pour rester sur l'API de base ; vérifiée par le second essai ci-dessous et retenue par l'ADR-044.
3. Les noms d'équipe dans `TeamCard`, `team` et `{{TH}}` sont des titres de page : l'import a besoin d'une table titre de page vers identifiant de `Data/` (et des redirections).
4. Les niveaux `liquipediatier` et `publishertier` alimentent la table des niveaux Liquipedia vers nos circuits (BACKLOG P0 n°2).

## Second essai : sous-pages du tournoi (2026-12-14)

Trois sous-pages lues en une requête, avec l'accord de l'utilisateur :

| Page | Révision | Taille | Permalien |
|---|---|---|---|
| BLAST/Major/2025/Austin/Playoffs | 3153383 (2025-06-23) | 5 051 caractères | https://liquipedia.net/counterstrike/index.php?title=BLAST%2FMajor%2F2025%2FAustin%2FPlayoffs&oldid=3153383 |
| BLAST/Major/2025/Austin/Stage 3 | 3151532 (2025-06-19) | 18 740 caractères | https://liquipedia.net/counterstrike/index.php?title=BLAST%2FMajor%2F2025%2FAustin%2FStage_3&oldid=3151532 |
| BLAST/Major/2025/Austin/Stage 1 | 3147837 (2025-06-12) | 18 462 caractères | https://liquipedia.net/counterstrike/index.php?title=BLAST%2FMajor%2F2025%2FAustin%2FStage_1&oldid=3147837 |

- **Tableau final** : `{{Bracket|Bracket/8|id=…}}`, une rencontre par paramètre `R<tour>M<n>` ; chaque `{{Match}}` porte `opponent1` et `opponent2` (`{{TeamOpponent|<code>}}`), `date` (texte avec fuseau), `finished`, et une `{{Map}}` par carte : `map`, `finished` (`true` ou `skip`), points par mi-temps (`t1t`, `t1ct`, `t2t`, `t2ct`) et par prolongation (`o1t1t`…). Le vainqueur se déduit des cartes gagnées ; `finished` du match peut rester vide alors que les cartes sont finies.
- **Phase suisse** : `SwissTableLeague` liste les seize équipes par code avec des couleurs (`bg`, `pbg`) et un ordre provisoire (`temp_tie`) : un affichage, pas un classement ; les matchs de chaque ronde sont dans des `Matchlist` (même `{{Match}}`), ce qui suffit pour refaire les bilans.
- **Codes d'équipe** : les matchs nomment les équipes par des codes de modèle (`vit`, `vitality`, `navi`, `mouz`…), et une même équipe a plusieurs codes selon la page. Il faut les résoudre par les pages de modèles d'équipe.
- Conclusion : le classement final se calcule depuis les sous-pages ; décision écrite dans l'ADR-044.

## Troisième essai : phase 2 et codes d'équipe (2026-12-14)

Deux requêtes, avec l'accord de l'utilisateur.

| Lecture | Résultat | Source |
|---|---|---|
| BLAST/Major/2025/Austin/Stage 2 | révision 3147516 (2025-06-12), 18 266 caractères | https://liquipedia.net/counterstrike/index.php?title=BLAST%2FMajor%2F2025%2FAustin%2FStage_2&oldid=3147516 |
| `Template:TeamTemplate/vit` et `Template:Team/vit` | pages manquantes (deux formes devinées) | même requête |
| Modèles utilisés par BLAST/Major/2025/Austin/Stage 3 (`prop=templates`, espace 10) | 25 modèles, aucun modèle d'équipe ; seul `Template:TeamOpponent` contient « Team » | API, consultée le 2026-12-14 |

- Avec les quatre phases en cache, `--results` classe la phase 2 et le tableau final ; les phases 1 et 3 restent refusées à cause de codes en double pour une même équipe dans une même page (`fq` et `flyquest`, `vit` et `vitality`, `tl` et `liquid`).
- **Les données des modèles d'équipe ne sont pas des pages transcluses** : `{{TeamOpponent|code}}` les lit par Lua dans un stockage propre à Liquipedia, invisible dans les liens de modèles. Le wikitext et `prop=templates` ne suffisent donc pas pour résoudre un code.
- Voies possibles, à trancher en amendant l'ADR-044 :
  - `action=expandtemplates` sur un texte qui appelle un modèle d'affichage d'équipe pour une liste de codes, en une requête par lot (cadence de 30 s, ADR-024), puis lecture des liens vers les pages d'équipe dans le résultat ;
  - une table des codes tenue dans `Data/` pour les équipes de la v0.1, chaque code vérifié une fois par la voie précédente ;
  - une clé LiquipediaDB (création de compte : décision de l'utilisateur).
  Recommandation : `expandtemplates` par lots, réservé à la résolution des codes (jamais aux résultats), et la table qui en sort, mise en cache.

## Quatrième essai : codes d'équipe par `expandtemplates` (2026-12-15)

Une requête `action=expandtemplates` (ADR-045), avec l'accord de l'utilisateur, sur les 37 codes des pages du Major en cache, consultée le 2026-12-15 (jour local ; 2026-12-14T23:06Z), un jour après les pages :

- `{{Team|code}}` rend un lien pour chacun des 37 codes, et chaque lien a été lu comme une page d'équipe. Ce n'est pas la preuve que ces pages existent : en `prop=wikitext`, un lien rouge ne se distingue pas d'un lien valide (relecture QA 14, I1) ; l'existence et les redirections restent à vérifier par une requête `prop=info` avant d'écrire quoi que ce soit dans `Data/` ;
- les alias se rejoignent (`vit` et `vitality` vers Team Vitality, `tl` et `liquid` vers Team Liquid, `fq` et `flyquest` vers FlyQuest) ;
- `--results "BLAST/Major/2025/Austin"` donne alors un classement complet et contrôlé par la dotation (code 0) : trois phases suisses de 16 équipes puis un tableau de 8, 32 équipes classées de 1 à 31-32, championne Team Vitality devant The MongolZ.

La voie de l'ADR-045 fonctionne sur ce cas. Avant de s'appuyer dessus pour écrire dans `Data/`, la relecture QA 14 demande trois corrections : vérifier l'existence des pages et leurs redirections (`prop=info`, `redirects=1`) et n'accepter que l'espace de noms principal ; une seule normalisation des codes pour le collecteur et le lecteur de matchs (un code écrit `[[x]]` ou `{{lc:X}}` échappe aujourd'hui au blocage) ; afficher le jour de consultation des codes et l'inclure dans le constat « pages lues des jours différents ».

## Cinquième essai : tout le tournoi lu le même jour (2026-12-17)

Avec l'accord de l'utilisateur, trois requêtes, code 0 à chaque commande :

- `--refresh "BLAST/Major/2025/Austin"` : une requête légère (`prop=revisions`, `rvprop=ids|timestamp`, `redirects=1`, sans contenu) ; les 5 pages sont inchangées depuis le 2026-12-14 ; aucune n'est retéléchargée, chacune est notée vérifiée le 2026-12-17 (ADR-043 précisé) ;
- `--teamcodes "BLAST/Major/2025/Austin" --refresh-codes` : une requête `expandtemplates` et une requête `prop=info` (`redirects=1`) ; 36 codes vérifiés sur 37 ; `stream team` rend un lien vers une page qui **n'existe pas** (lien rouge : le constat I1 de la relecture QA 14 était fondé) ; `team usa blast` redirige vers `Team USA`. Ces deux codes ne servent qu'au match d'exhibition de la page principale ; ils n'entrent pas dans le classement ;
- `--results "BLAST/Major/2025/Austin"` (hors ligne) : classement complet de 32 équipes, contrôlé par la dotation, par pages d'équipe vérifiées, pages et codes consultés le 2026-12-17.

Le classement est identique à celui du quatrième essai. Neuf requêtes en tout depuis le premier essai.

## Comportement de l'outil

- Six requêtes en tout pour les quatre essais, code 0 à chaque fois ; rien d'écrit hors du cache.
- Le fichier `.lock` (vide) reste dans le cache après l'exécution : le verrou tient à l'ouverture exclusive, pas à la présence du fichier.

## Sixième essai : première écriture réelle (2026-12-23)

Accord de l'utilisateur ; contact passé en préfixe d'une seule commande (ADR-048). `--refresh` : 1 requête légère, les 5 pages du Major d'Austin inchangées depuis le 2026-12-14, vérifiées le jour même. `--teamcodes --refresh-codes` : 2 requêtes, 36 codes vérifiés sur 37 (`stream team` : page manquante ; `team usa blast` : redirection vers Team USA ; tous deux hors classement). `--teams` : 2 requêtes (une légère, une de contenu pour 31 pages). Total : 5 requêtes, 14 depuis le premier essai.

Constat : le champ `region` de l'infobox d'équipe s'écrit tantôt en abrégé (`eu`, `na`, `sa`), tantôt en toutes lettres (`europe`, `north america`, `south america`, `cis`, `asia`, `china`, `oceania`). La table d'import range désormais `europe` et `north america` ; les autres régions n'ont pas de région de jeu en v0.1 (ADR-022).
