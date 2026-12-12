---
name: ajouter-entite
description: Ajouter à la base un joueur, une équipe, un tournoi ou une règle datée, de la recherche à la validation. À utiliser quand on demande d'ajouter, de sourcer ou de corriger une entité de Data/ ou d'un pack de UserData/.
---

# Ajouter une entité

1. **Cadrer** : type (joueur, équipe ou organisation, tournoi, règle datée, écosystème), réel ou fictif, ère et date de validité. Lis `Docs/DATA_SCHEMA.md` et `.claude/rules/data.md`.
2. **Où l'écrire** :
   - entité fictive ou paramètre de jeu → `Data/<dossier>/<id>.json` ;
   - entité réelle (identité publique, rosters, résultats sourcés) → `Data/` avec une provenance `Sourced` (ADR-039) ; sa personnalité, ses attributs estimés et les doutes à son sujet → dossier `complements/` d'un pack `Real` de `UserData/packs/`, chaque bloc avec sa provenance (ADR-040) ;
   - règle de jeu datée → nouveau fichier daté (`Data/eras/rulesets/<jeu>-<AAAA-MM-JJ>.json`), jamais une modification rétroactive.
3. **Rechercher** (entité réelle ou fait historique) : sous-agent `historien`, un sujet, plafond de requêtes annoncé. Liquipedia seulement par le script d'ingestion (API MediaWiki, règles de `data.md`) ; HLTV jamais en automatique.
4. **Écrire** : identifiant kebab-case = nom du fichier ; champs du type C# uniquement (lecture stricte) ; `provenance` complète (statut, sources avec URL et date, notes) ; estimations marquées avec leur méthode ; doutes en `uncertain` et dans `Research/questions-ouvertes.md`. Personnalité réelle : seulement des comportements publics documentés, sinon neutre.
5. **Valider** : `dotnet test Tools/SimHarness/EM.Sim.Tests` (charge tout `Data/`) ; `dotnet run --project Tools/validators` à 0 (ADR-038, ADR-039 ; `--packs` pour un pack modifié) ; aucune référence cassée, aucun chevauchement de rosters, aucune date impossible.
6. **Relire** : sous-agent `critique-qa` sur le fichier (vérité, provenance, rien de privé dans `Data/`).
7. **Consigner** : `Docs/JOURNAL.md` (ce qui a été ajouté, sources, doutes), puis commit avec le fichier et, s'il y a lieu, la question ouverte.
