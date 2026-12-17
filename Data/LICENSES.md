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
Aucun fichier de Data/ n'est tiré de Liquipedia.
<!-- liste-liquipedia:fin -->
