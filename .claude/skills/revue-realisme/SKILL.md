---
name: revue-realisme
description: Faire comparer par le critique QA une période simulée à l'histoire réelle (dominations, carrières, salaires, transferts, structures) et lister les écarts. À utiliser après un rapport de calibration ou avant de valider un réglage.
---

# Revue de réalisme

1. **Entrées** : un rapport de `Docs/Calibration/` (sinon lance d'abord `simuler-periode`) ; la référence réelle de la même période dans `Research/` (histoire, économie, écosystème) ; les critères chiffrés de `Docs/GDD.md`.
   - **Période projetée** (après la date du jour, comme les saisons de la v0.1 au-delà de 2026) : la référence devient les tendances sourcées jusqu'à aujourd'hui, la projection de `Docs/memory/WORLD_MODEL.md` et les cibles du GDD ; chaque verdict est marqué « contre projection ».
2. **Confier la revue au sous-agent `critique-qa`**, qui n'a pas produit le réglage. Il compare, critère par critère :
   - dominations : nombre d'équipes différentes au sommet, durée des règnes, surprises ;
   - carrières : âge des débuts, du pic et de la retraite, durée au plus haut niveau ;
   - économie : salaires et cashprizes par palier, inflation, faillites et créations d'organisations ;
   - transferts : volume par fenêtre, cascades, montants, cohérence des destinations ;
   - structures : taille des staffs, présence de coachs et d'analystes, académies ;
   - méta : adoption des technologies tactiques, effet des patchs.
3. **Règles** : un écart se mesure contre une référence sourcée (pour une période projetée, contre la projection) ; une référence manquante devient une question dans `Research/questions-ouvertes.md`, pas une supposition. Aucun jugement sur une personne réelle.
4. **Sortie** `Docs/QA/<AAAA-MM-JJ>-realisme.md` : tableau des critères (simulé, réel, écart, verdict), écarts classés (bloquant, important, mineur), cause probable et paramètre à régler.
5. **Suite** : le `designer-simulation` traite les écarts bloquants, puis une nouvelle `simuler-periode` vérifie l'effet. Consigne la revue dans `Docs/JOURNAL.md`.
