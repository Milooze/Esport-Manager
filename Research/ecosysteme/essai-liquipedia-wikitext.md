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
   Recommandation : les sous-pages, pour rester sur l'API de base ; un nouvel essai borné (deux ou trois sous-pages) le vérifiera, avec l'accord de l'utilisateur.
3. Les noms d'équipe dans `TeamCard`, `team` et `{{TH}}` sont des titres de page : l'import a besoin d'une table titre de page vers identifiant de `Data/` (et des redirections).
4. Les niveaux `liquipediatier` et `publishertier` alimentent la table des niveaux Liquipedia vers nos circuits (BACKLOG P0 n°2).

## Comportement de l'outil

- Une requête pour trois titres, code 0, aucune page manquante ni redirection ; rien d'écrit hors du cache.
- Le fichier `.lock` (vide) reste dans le cache après l'exécution : le verrou tient à l'ouverture exclusive, pas à la présence du fichier.
