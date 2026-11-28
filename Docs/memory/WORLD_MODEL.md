# Modèle d'évolution du monde (phase 2, point D du brief)

Proposition du 2026-11-28, à valider (`QUESTIONS.md`, Q16). Elle tient compte de l'ADR-022 : la v0.1 démarre dans l'ère moderne (CS2), puis le jeu remonte le temps ère par ère.

## Principe

Le monde évolue par des **paramètres annuels** (`WorldParams`), interpolés au jour près. Pour le passé, ils sont calés sur la recherche, sourcés ou estimés et marqués. Au-delà de la dernière année documentée, ils sont **projetés**. Les acteurs (joueurs, clubs, organisateurs, sponsors) ne lisent que ces paramètres et leur propre état : aucune règle d'époque n'est écrite en dur.

## 1. Niveau des joueurs

- Attributs sur l'échelle 1 à 20, absolus, donc comparables d'une époque à l'autre.
- Une **frontière de niveau** par année (niveau moyen et plafond de la scène) monte avec le temps. Elle fixe la qualité des jeunes qui arrivent et le niveau des équipes générées.
- Carrière individuelle : progression, pic puis déclin selon l'âge (courbe à caler sur la recherche), modulés par la qualité de l'entraînement et du staff, le temps de jeu, le niveau des adversaires, la forme et le moral.
- Changement de version du jeu (1.6 → CS:GO → CS2) : transfert partiel des compétences. La visée passe en grande partie, la lecture du jeu en partie ; la connaissance des utilitaires et des cartes repart de plus bas. La vitesse d'adaptation dépend de l'adaptabilité du joueur. Hors v0.1.

## 2. Méta

- Un **arbre de technologies tactiques** (ex. défauts lents, exécutions d'utilitaires, rôles spécialisés, double AWP, anti-eco organisé). Chacune a une date d'apparition historique (mode Histoire) ou une probabilité de découverte (mode Libre et futur).
- Une équipe adopte une technologie plus vite si elle a un coach et des analystes, si elle affronte des équipes qui la maîtrisent et si son ADN s'y prête.
- Chaque patch (`CsRuleset` daté) change la valeur des technologies : une arme affaiblie fait reculer les styles qui en dépendent. La méta se réorganise d'elle-même.

## 3. Économie

- Paramètres annuels : cashprizes par palier, salaires médians par palier, taille du marché des sponsors, audiences, droits de diffusion.
- Budget d'un club : revenus (sponsors selon le palier, les résultats et les fans ; cashprizes ; ventes de joueurs) moins dépenses (salaires, staff, gaming house, bootcamps, déplacements).
- Futur : trois scénarios bornés (croissance, stagnation, contraction) et une marche aléatoire seedée autour de la tendance des dernières années, sans jamais d'emballement irréaliste.

## 4. Structures

- Nombre d'organisations pro par palier et par région, piloté par l'économie : création quand le marché grandit, disparition quand un club n'a plus de trésorerie.
- Taille et rôles des staffs selon l'année (coach, analyste, préparateur mental, académies).
- L'écosystème compétitif change par période (`EcosystemDefinition` datée, par exemple RMR puis classement régional). Pour le futur, l'écosystème courant est reconduit, avec des événements rares possibles (nouvelle ligue, nouveau format).

## 5. Histoire et divergence

- Mode **Histoire** : les événements réels documentés (tournois, transferts, changements de version) arrivent à leur date tant que les actions du joueur ne les contredisent pas. Dès qu'un transfert ou un résultat diverge, les conséquences en cascade sont simulées et le monde suit sa propre route.
- Mode **Libre** : tout est procédural dès le départ.
- **En v0.1 (départ en 2026)**, l'avenir n'est pas connu : le mode Histoire se limite à l'état réel de départ et au calendrier déjà annoncé ; le reste suit la projection.

## 6. Calibration

Le runner simule plusieurs années sur plusieurs graines. Pour la v0.1 : réalisme des 2 à 3 saisons simulées (dominations, salaires, transferts, nombre d'organisations), comparé aux saisons réelles récentes. Les critères chiffrés seront fixés dans le GDD (phase 3).

## Ce que ça demande au code

- `WorldParams` daté dans `Data/world/`, avec provenance.
- Un arbre de technologies tactiques en données.
- Des courbes d'âge et de progression.
- Un générateur de joueurs et d'équipes qui lit la frontière de niveau de l'année (voir ADR-015).
