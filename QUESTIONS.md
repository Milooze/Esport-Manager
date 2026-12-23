# Questions à arbitrer

Mise à jour : 2026-12-23. Pour chaque question : ma recommandation, et l'option « choisis » si tu veux que je tranche.

## Encore ouvertes

- **Q22 — Contact du User-Agent Liquipedia** (2026-12-23 ; confidentialité, sans option « choisis ») : qui définit `EM_LIQUIPEDIA_CONTACT`, et dans quel shell ? L'ADR-026 dit que l'utilisateur la définit lui-même, dans l'onglet du Terminal qui lance l'outil ; `Docs/STATUS.md` note qu'il ne peut pas le faire, et les essais réels du 14 au 17 décembre l'ont passée, avec son accord, en préfixe d'une seule commande lancée par l'agent (ni fichier, ni historique de shell). Recommandation : confirmer cette pratique par un ADR qui amende l'ADR-026 (préfixe d'une seule commande réseau, jamais dans un fichier, un script ni la configuration, accord avant chaque exécution avec le nombre de requêtes prévu). D'ici la réponse, l'ADR-026 s'applique tel qu'écrit.

## Tranchées

| Question | Décision | Référence |
| --- | --- | --- |
| Q1 Usage du projet | Jeu de base neutre, compatible publication ; noms réels uniquement par pack | ADR-012 |
| Q2 Accès au Major après 2024 | Écosystème réel daté (RMR, MRQ, puis classement de Valve) | ADR-013 |
| Q3 Mode A dès 1999 | Toutes les époques, chacune avec son écosystème ; pyramide moderne d'abord | ADR-014 |
| Q4 Joueurs du mode A | Générés (fictifs) | ADR-015 |
| Q5 ADN des clubs réels | Documenté, sinon estimé et marqué | ADR-016 |
| Q6 Monnaie | Dollar US partout | ADR-017 |
| Q7 Plafond à 10 000 $ | Plafond à 16 000 $ ; 10 000 $ = argent de départ des prolongations | ADR-018 |
| Q8 Dates des patchs | Recherche bornée faite le 2026-11-28 | ADR-019 |
| Q9 Vue de match | Radar tactique 2D pour la v0.1, 3D possible ensuite | ADR-020 |
| Q10 Assets | Interface vectorielle et procédurale, polices OFL, aucune image générée | ADR-021 |
| Q11 Identité git | Milooze, configurée le 2026-11-28 | `Docs/TOOLS.md` |
| Q12 Dépôt GitHub | https://github.com/Milooze/Esport-Manager, public par choix de l'utilisateur (« Pousser en public ») | ADR-028 |
| Q13 Plugin Unity | Installé le 2026-11-28 | `Docs/TOOLS.md` |
| Q14 Données Liquipedia | API MediaWiki pour la v0.1, sous conditions ; LiquipediaDB plus tard si besoin | ADR-024 |
| Q15 Périmètre de la v0.1 | Ère moderne CS2 d'abord, puis remontée ère par ère | ADR-022 |
| Q16 Modèle d'évolution du monde | Validé | ADR-023 |
| Q17 Contact du User-Agent Liquipedia | E-mail de l'utilisateur, dans la variable `EM_LIQUIPEDIA_CONTACT` qu'il définit lui-même | ADR-026 |
| Q18 Identité git publique | Adresse noreply de GitHub pour les commits de ce dépôt depuis le 2026-11-29 ; les trois premiers commits publiés gardent l'adresse personnelle (historique non réécrit) | ADR-031 |
| Q19 Dépôt public et noms réels | Le dépôt source public n'est pas une publication du jeu ; les armes et cartes réelles de `Data/eras/` sont neutralisées avant le premier build distribué | ADR-031 |
| Q20 Guide de mise en place | Retiré du dépôt le 2026-11-29 ; copie locale, ignorée par git | ADR-031 |
| Q21 Licence du dépôt public | Tous droits réservés : aucun fichier de licence | ADR-031 |
