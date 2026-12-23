# Licences des données

Ce fichier recense les licences des données de `Data/` (dépôt public, ADR-039). Le reste du dépôt (code, documents) reste « tous droits réservés » (ADR-031), de même que les fichiers de `Data/` qui ne viennent pas de Liquipedia (règles, écosystèmes, entités fictives, écrits par le projet).

## Liquipedia (CC-BY-SA 3.0)

Les données tirées de Liquipedia (identités publiques, équipes, tournois et résultats de Counter-Strike) sont réutilisées et modifiées sous licence Creative Commons Attribution-ShareAlike 3.0 (https://creativecommons.org/licenses/by-sa/3.0/).

- Source : Liquipedia (https://liquipedia.net/counterstrike/), contributeurs de Liquipedia.
- Données tirées de Liquipedia, modifiées : mises au schéma du jeu (`Docs/DATA_SCHEMA.md`), champs réduits à l'identité publique, aux équipes et aux résultats sourcés ; chaque fichier cite la révision de sa page (permalien `oldid`) et la date de consultation dans sa `provenance`.
- Ces fichiers restent sous CC-BY-SA 3.0 : une copie ou une version modifiée doit conserver cette licence et cette attribution.
- Collecte : API MediaWiki de Liquipedia, selon ses conditions d'utilisation (ADR-024, ADR-026).

### Fichiers concernés

Liste écrite par l'import (`Tools/ingestion`, ADR-046) entre les deux marqueurs ci-dessous ; `Tools/validators` refuse un fichier de `Data/` sourcé de liquipedia.net qui n'y figure pas.

<!-- liste-liquipedia:debut (bloc généré par Tools/ingestion, ADR-046 : ne pas éditer) -->
- `Data/teams/3dmax.json` : « 3DMAX » (révision 3467626, consulté le 2026-12-23)
- `Data/teams/aurora-gaming.json` : « Aurora Gaming » (révision 3448247, consulté le 2026-12-23)
- `Data/teams/b8.json` : « B8 » (révision 3461704, consulté le 2026-12-23)
- `Data/teams/complexity.json` : « Complexity » (révision 3472616, consulté le 2026-12-23)
- `Data/teams/faze-clan.json` : « FaZe Clan » (révision 3480791, consulté le 2026-12-23)
- `Data/teams/g2-esports.json` : « G2 Esports » (révision 3454263, consulté le 2026-12-23)
- `Data/teams/heroic.json` : « HEROIC » (révision 3460175, consulté le 2026-12-23)
- `Data/teams/m80.json` : « M80 » (révision 3450534, consulté le 2026-12-23)
- `Data/teams/metizport.json` : « Metizport » (révision 3483061, consulté le 2026-12-23)
- `Data/teams/mouz.json` : « MOUZ » (révision 3424497, consulté le 2026-12-23)
- `Data/teams/natus-vincere.json` : « Natus Vincere » (révision 3480789, consulté le 2026-12-23)
- `Data/teams/nrg.json` : « NRG » (révision 3479702, consulté le 2026-12-23)
- `Data/teams/og.json` : « OG » (révision 3482622, consulté le 2026-12-23)
- `Data/teams/team-falcons.json` : « Team Falcons » (révision 3482764, consulté le 2026-12-23)
- `Data/teams/team-liquid.json` : « Team Liquid » (révision 3459499, consulté le 2026-12-23)
- `Data/teams/team-vitality.json` : « Team Vitality » (révision 3480182, consulté le 2026-12-23)
- `Data/teams/wildcard.json` : « Wildcard » (révision 3482856, consulté le 2026-12-23)
- `Data/tournaments/blast-major-2025-austin.json` : « BLAST/Major/2025/Austin » (révision 3464510, consulté le 2026-12-23) ; « BLAST/Major/2025/Austin/Stage 1 » (révision 3147837, consulté le 2026-12-23) ; « BLAST/Major/2025/Austin/Stage 2 » (révision 3147516, consulté le 2026-12-23) ; « BLAST/Major/2025/Austin/Stage 3 » (révision 3151532, consulté le 2026-12-23) ; « BLAST/Major/2025/Austin/Playoffs » (révision 3153383, consulté le 2026-12-23)
- `Data/world/data-state/etat-cs.json` : Liquipedia (https://liquipedia.net/counterstrike/), API MediaWiki — consulté le 2026-12-23
<!-- liste-liquipedia:fin -->
