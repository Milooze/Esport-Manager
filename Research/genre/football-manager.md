# Football Manager — anatomie du genre de référence

*Recherche Phase 1.1, rédigée le 2026-11-27, puis revérifiée source par source le même jour (corrections intégrées, chiffres d'avis Steam relevés le 27/11/2026 au soir). Périmètre : la série Football Manager (Sports Interactive, éditée par SEGA), en priorité FM26 (novembre 2025) et FM27 (sorti le 10 novembre 2026), avec les évolutions marquantes des éditions antérieures. Les seuils chiffrés publiés par la communauté (FM Scout, Passion4FM, FIFPlay, Guide to Football) ne sont pas officiels : ils sont signalés comme tels. Les chiffres in-game (budgets, salaires) sont des valeurs de la base de données du jeu, pas des données réelles.*

---

## 0. Repères : éditions, plateformes, audience

### 0.1 Chronologie des nouveautés structurantes

| Édition | Sortie | Nouveautés structurantes | Accueil |
|---|---|---|---|
| FM2005 | nov. 2004 | Première édition sous la marque « Football Manager » après la séparation d'avec Eidos (qui garde le nom *Championship Manager*) ; moteur de match 2D ; rapports des entraîneurs ; « job centre » ; résiliation amiable ; « mind games » entre managers[^2] | 5e jeu PC le plus vite vendu de tous les temps à l'époque[^2] |
| FM2007 | — | Scouting refondu (barres d'expérience), clubs affiliés (feeder/parent), davantage d'interactions avec les médias[^2] | — |
| FM2008 | — | Transfer Centre, finances refondues, système de conseillers, visages FaceGen pour les joueurs générés[^2] | — |
| FM2009 | — | Premier moteur de match 3D, nouveau système de conférences de presse, managers et staff féminins[^2] | — |
| FM2010 | — | UI refondue, outil d'analyse de match, *touchline shouts* (consignes criées)[^2] | — |
| FM2012 | — | Transferts et contrats revus, système de « Tone » (ton des réponses)[^2] | — |
| FM2013 | — | Director of Football, impôts, Classic Mode (partie raccourcie)[^2] | — |
| FM2017 | — | Inbox redessinée, rôles Data Analyst et Sports Scientist, Social Feed, plus de 1 500 animations en motion capture[^2] | — |
| FM2018 | 10 nov. 2017 | « Dynamics » (hiérarchie du vestiaire, cohésion), scouting fondé sur une connaissance de 0 à 100 %, Medical Centre, visages 3D générés[^2][^57] | Metacritic PC 82 ; GameSpot salue les Dynamics, GamesRadar+ les critique[^57] |
| FM2019 | 2 nov. 2018 | Entraînement refondu (séances et plannings hebdomadaires), tactiques refondues (styles, phases), licence Bundesliga, VAR, avis de l'agent pendant les négociations[^56] | Metacritic 86 ; Steam 88 % de 4 186 avis en anglais[^56] |
| FM2020 | 18 nov. 2019 (19 nov. selon Steam) | Development Centre, Club Vision, Playing Time Pathway, nouveaux rôles de staff[^55][^61] | Metacritic PC 84 ; plus de 3 M d'unités vendues[^61] ; Steam 90 % de 6 880 avis[^55] |
| FM2021 | 24 nov. 2020 | Gestes et « Quick Chats » dans les interactions, jour de match refondu, xG maison (« SIxG »), rapports mensuels du Performance Analyst, approche directe des agents, revue de fin de saison[^54] | Steam 94 % de 9 487 avis[^54] |
| FM2022 | 8 nov. 2021 | Data Hub, réunions de staff (près de 4 000 options de dialogue), rôle Wide Centre-Back[^58] | Metacritic 85[^58] |
| FM2023 | 8 nov. 2022 | Compétitions UEFA sous licence[^59] | ~5 M de joueurs en juin 2023, soit plus du double d'une édition ordinaire (~2 M)[^59] |
| FM2024 | 6 nov. 2023 | Reprise des sauvegardes FM23, J.League sous licence, IA de transfert plus stratégique, *Intermediaries*, TransferRoom, Set Piece Creator, objectifs individuels de joueurs, modes Real World / Your World[^53][^60] | Steam 92 % de 11 715 avis[^53] ; 20 M de joueurs (oct. 2026), record de la série[^60] |
| FM25 | — | Annulé en février 2025, la qualité étant jugée insuffisante ; le temps gagné est reporté sur FM26[^1] | — |
| FM26 | 4 nov. 2025 (Switch : 4 déc. 2025) | Passage à Unity, tactiques « avec / sans ballon », Portal, football féminin intégré, licence complète Premier League, TransferRoom intégré au recrutement[^1][^3] | Steam 38 % de 15 678 avis en anglais au 27/11/2026[^3] ; toutes langues, 35 % de 37 920 avis, dont 23 % de positifs la semaine de sortie[^69] ; ~10 M de joueurs, 2e score de la série[^1] |
| FM27 | 10 nov. 2026 | Tactical Effectiveness, Tactical Tweaks, *shouts* reconstruits, nouvelle navigation, retour des tirages de coupe et du Deadline Day, Continue Flow, Squad Cost Ratio[^4][^6][^7][^9][^10] | Steam 83 % de 1 451 avis en anglais[^4], 83 % de 3 339 avis toutes langues[^70] ; OpenCritic 81, 83 % de critiques favorables (30 critiques)[^50] |

Les dates manquantes ne sont pas données par les sources lues ; la série sort en général une édition par an, en octobre ou novembre de l'année qui précède son millésime[^2].

### 0.2 Faits utiles à l'architecture et au périmètre

- **Moteur graphique et moteur de simulation séparés.** FM26 utilise Unity pour la présentation, mais le moteur de match, les tactiques et la prise de décision des joueurs restent des systèmes propriétaires de Sports Interactive[^1]. C'est exactement la séparation `EM.Sim.Core` / présentation prévue par le brief.
- **Fonctionnalités retirées puis rendues.** FM26 sort sans management international ; celui-ci arrive par une mise à jour gratuite en mai 2026 (avec un mode Coupe du monde 2026), puis SI annonce en juillet 2026 l'arrêt des mises à jour de FM26[^1].
- **Taille du monde.** FM2020 annonce 50 pays jouables, 2 500 clubs et plus de 500 000 joueurs et membres de staff réels[^55]. Dans FM27, on choisit parmi 59 nations masculines et 12 féminines, chaque championnat étant « jouable » ou « consultable », et la base peut être réduite par continent, nation, division ou réputation ; un indicateur « Estimated Game Speed » montre l'effet de ces choix sur la vitesse[^13]. FM27 revendique plus de 18 millions de modifications de base et 1 500 mises à jour de compétitions[^8].
- **Données.** La base est tenue par un réseau de chercheurs bénévoles complété par des salariés ; elle est mise à jour en général deux fois par an, dont une mise à jour de février liée au mercato d'hiver[^2]. Pour le football féminin de FM26, les chiffres divergent : plus de 35 000 joueuses sous licence[^1], plus de 36 000[^15], ou environ 34 000 joueuses et membres de staff dans quelque 4 000 clubs[^44] ; TechRadar mentionne une équipe de recherche dédiée de 40 personnes[^47].
- **Modes de transfert au démarrage (FM27)** : « Original » (effectifs intégrant tous les transferts connus), « Real World » (les transferts réels se produisent à leur date), « Your World » (base figée au début de la saison 2026/27)[^13]. FM24 proposait déjà Real World et Your World, présentés comme des modes de jeu[^53].
- **Univers fictif optionnel.** Parmi les réglages avancés de FM27, non modifiables après la création de la partie : « Fake Players and Staff », qui remplace tous les noms réels par un univers alternatif ; l'ajout de joueurs générés pour compléter les effectifs des équipes jouables ; calendrier réel ou aléatoire ; masquage des attributs ; autorisation de l'éditeur en jeu[^13]. C'est, côté FM, l'équivalent du « jeu de base neutre » envisagé par le brief. FM27 propose aussi deux modes multijoueurs, Online Career et Shuffle Draft[^13].
- **Durée de vie commerciale.** Les pages Steam de FM2019, FM2021, FM2024 et FM26 indiquent que ces jeux ne sont plus vendus sur Steam[^56][^54][^53][^3]. FM27 est vendu 59,99 € sur Steam (2026), avec Denuvo limité à 5 activations de machine par jour[^4] ; FM26 était annoncé à 49,99 £ / 59,99 $ (2025)[^44].

---

## 1. Boucles de jeu et rythme d'avance du temps

### 1.1 Boucle quotidienne : « Continue » et interruptions

- Le temps avance avec le bouton **Continue** jusqu'au prochain événement qui demande l'attention. FM27 formalise ce rythme avec le **Continue Flow** : trois préréglages (*Streamlined*, peu d'interruptions ; *Balanced* ; *Comprehensive*) et un mode *Custom* qui règle la fréquence des pauses pour les messages, résultats, matchs et actualités ; Continue peut aussi mener vers d'autres zones clés que le Portal, parcourir les messages ou sauter aux non lus[^7]. Des réglages séparés définissent la fréquence à laquelle Continue ouvre le Transfer Hub, mercato ouvert ou fermé[^27].
- **Jours spéciaux.** Le jour de clôture du mercato, l'horloge s'arrête plus souvent pour laisser le temps de boucler des affaires[^22]. Le Deadline Day, absent de FM26, revient dans FM27 comme un événement mis en scène[^7][^27][^47]. Les tirages au sort de coupe redeviennent une séquence présentée par un animateur (tirer l'équipe suivante, tout tirer, accélérer)[^7].
- **Délégation.** L'écran Club > Responsibilities répartit les tâches entre manager et staff, notamment les matchs amicaux, les causeries et les prêts[^14]. L'adjoint peut organiser les amicaux de pré-saison, renouveler des contrats et composer l'équipe (*Quick Pick*)[^23].
- **Limite connue.** Dans son test de FM26, PC Gamer reproche une surcharge d'informations hors terrain qui ralentit l'écoulement du temps et finit par épuiser[^45].

### 1.2 Boucle hebdomadaire et cycle du match

- **Entraînement hebdomadaire.** Depuis FM2019, le manager compose des séances et des plannings hebdomadaires, délégables au staff[^56]. Dans FM27, les plannings se copient-collent, la charge physique est visible pour la semaine en cours et les suivantes, l'équipe senior travaille l'exécution du plan de jeu (presser haut, défendre en bloc bas) au lieu de séances par unités, et l'on peut fixer un type de préparation par séance avant un match[^9][^8]. La revue d'entraînement (performance collective, éloges ou critiques rapides) revient[^8].
- **Avant le match.** Réunion de conseil tactique avec suggestions ; ajustements tactiques valables pour le seul match suivant (FM23)[^21] ; *pre-match briefings* (FM24)[^53] ; rapport sur l'adversaire, dont la qualité dépend des recruteurs et analystes (composante « Next Match Info » de FM27)[^12].
- **Pendant et après.** Composition, causerie, consignes en cours de match (voir §10), puis messages du Data Hub résumant les enseignements clés (FM27)[^8].
- **Réunions de staff.** Introduites en grand dans FM22 avec près de 4 000 options de dialogue[^58] ; FM27 regroupe leurs suggestions dans un seul message avec des liens pour tout appliquer ou une partie[^8].

### 1.3 Boucles mensuelle et saisonnière

| Fréquence | Événements (sources) |
|---|---|
| Mensuelle | Rapports mensuels sur les finances, les joueurs prêtés, les notes du board et des supporters (FM27)[^8] ; rapports mensuels du Performance Analyst (FM21)[^54] |
| Mercato (2 fenêtres) | Réunions de recrutement avant et vers la fin de chaque fenêtre (FM23)[^21] ; offres d'agents tout au long de la fenêtre, plus nombreuses à l'approche de la clôture (FM27)[^7] |
| Pré-saison | Amicaux (recettes de billetterie utiles aux petits clubs)[^21] ; travail physique intensif à réserver à cette période[^23] |
| Annuelle | Arrivée des jeunes du centre (*youth intake*), autour de mars en Angleterre dans l'exemple d'un guide[^32] ; revue de fin de saison (FM21)[^54] ; messages de fin de saison sur les meilleurs joueurs, écrans de « Best XI » saisonniers et historiques (FM27)[^8] ; liste NXGN 50 des 50 meilleurs espoirs dans un message (FM27)[^8] |
| Pluriannuelle | Plan à cinq ans du board avec classements attendus (FM26)[^16] |
| Inter-saison | Les attributs peuvent baisser naturellement quand les joueurs sont en vacances ou s'entraînent peu[^23] |

---

## 2. Écrans principaux et organisation de l'information

### 2.1 Du sidebar au Portal, puis à la navigation par responsabilités

- **FM24** : barre latérale, écrans Accueil et Inbox séparés[^15].
- **FM26** : le **Portal** fusionne l'accueil et la boîte de réception en un seul hub (filtres de messages, aperçu du calendrier sur deux semaines) ; barre de navigation en haut ; recherche étendue aux objets, aux informations et à la navigation ; glossaire **FMPedia** ; 6 marque-pages par défaut parmi 24 ; interface en **tuiles** et **cartes** sur tous les écrans[^15][^3]. Critique majeure : trop de clics, menus pensés pour la manette au détriment du PC[^48][^47].
- **FM27** revoit la navigation en invoquant des revues internes et les retours des joueurs, avec l'objectif de réduire les clics et de redevenir familier aux habitués ; la page officielle ne présente pas ces changements comme des réponses à des critiques précises[^6] :
  - menu principal en six responsabilités : **Portal, Squad, Tactics, Recruitment, Training, Club**, chaque entrée ouvrant directement son contenu (Squad montre l'effectif), avec menus déroulants (Squad : vue d'ensemble, équipe première, jeunes, dynamics, prêts) et un menu secondaire commutable ;
  - écran d'arrivée de chaque entrée réglable dans les préférences ;
  - tuiles désormais informatives (la navigation passe par les menus), certaines **échangeables** contre une autre tuile de même taille, y compris sur l'interface de match ;
  - **panneaux de contrôle** sous la navigation (Squad : réunions d'équipe, délégation ; Recruitment : budgets, conseils du staff, *recruitment focus*, portée et budget du scouting) ;
  - cartes plein écran, moins nombreuses ; messages colorés par thème, rapports de scout ouverts dans le message, **offres multiples pour un même joueur regroupées**, actions possibles sans quitter le message ; infobulles enrichies ;
  - mise à l'échelle adaptative (tableaux remplis sans défilement, écrans ultra-larges), trois modes d'échelle réservés aux écrans 1440p et plus (Default, Detailed, Condensed selon une page officielle ; Large, Medium, Small selon une autre), polices agrandies, raccourcis clavier de nouveau modifiables, marque-pages étiquetés et réordonnables[^6][^11].
- **Messagerie.** Lors d'une table ronde à Séoul (11 juillet 2026), Ant Farley (SI) a indiqué que FM avait testé une messagerie de type WhatsApp avant de l'abandonner au profit d'un courriel consulté sur un ordinateur portable[^65].

### 2.2 Les écrans clés et ce qu'ils montrent

| Écran | Contenu (sources) |
|---|---|
| Profil joueur | Attributs, historique des blessures, comparaison, rapport d'entraîneur[^20] ; progression des attributs sur les 12 derniers mois dans l'onglet d'entraînement individuel[^23] ; attributs clés par rôle[^21] ; note de 1 à 5 étoiles pour chaque rôle avec et sans ballon (FM26)[^5] ; FM27 : vue personnelle et carrière en plein écran, défilement rapide dans son effectif et ceux des rivaux[^7] |
| Drapeaux de statut | Abréviations : Wnt (club intéressé), Bid (offre), Trn (transfert conclu), Req/Lst (liste des transferts), Unh (mécontent), Fut (avenir incertain), PR (a réagi à un propos médiatique), Inj, Sus, Rst, Lmp (manque de rythme), Tut/Lrn (tuteur/élève), Wp (permis de travail)[^20][^66] ; FM27 : jusqu'à 3 drapeaux empilés, nouveaux drapeaux cours de langue, diplômes d'entraîneur, formation au leadership[^8] |
| Effectif | Squad Planner et Team Report (profondeur par poste, étoiles), vues personnalisables, vue Contrats avec clauses libératoires, aperçu du centre de formation[^14] |
| Dynamics | Hiérarchie d'influence, groupes sociaux, bonheur individuel[^62][^63] |
| Tactiques | Quatre vues (avec ballon, sans ballon, les deux côte à côte, combinée) et *Visualiser* (FM26)[^5] |
| Recrutement | Hub unique (FM26) relié au Squad Planner, indices visuels de durée de contrat, TransferRoom (*Requirements*, *Pitch Opportunities*)[^44][^3] ; base de joueurs avec filtres rapides (libres, fins de contrat, clauses libératoires)[^14] |
| Club | Installations (stade, *corporate*, entraînement, formation), responsabilités du staff, finances[^14] ; valeur estimée du club[^20] ; rivaux notables, culture des supporters et attentes du board dès l'aperçu du club (FM27)[^13] |
| Monde | FM27 : écrans Club, Compétition (résultats, tenants, leaders statistiques, équipe de la semaine), hub des compétitions, Nation, cartes de chaleur[^7] ; fil d'actualités scindé entre contenu personnalisé et actualité mondiale/transferts[^7] |
| Données | Data Hub (FM22)[^58] ; pour FM26, TechRadar le classe parmi les absents[^47] alors que la page officielle des tactiques FM26 évoque un lien direct des consignes vers le Data Hub[^5] (écart à vérifier) ; FM27 l'alimente de messages d'avant-match et d'une précision décimale accrue des stats par 90 minutes[^8] |

---

## 3. Attributs

### 3.1 Attributs visibles (échelle 1 à 20)

| Catégorie | Nb | Attributs (VO) |
|---|---|---|
| Technique | 14 | Corners, Crossing, Dribbling, Finishing, First Touch, Free Kick Taking, Heading, Long Shots, Long Throws, Marking, Passing, Penalty Taking, Tackling, Technique |
| Mental | 14 | Aggression, Anticipation, Bravery, Composure, Concentration, Decisions, Determination, Flair, Leadership, Off the Ball, Positioning, Teamwork, Vision, Work Rate |
| Physique | 8 | Acceleration, Agility, Balance, Jumping Reach, Natural Fitness, Pace, Stamina, Strength |
| Gardien | 11 | Aerial Reach, Command of Area, Communication, Eccentricity, Handling, Kicking, One on Ones, Punching (Tendency), Reflexes, Rushing Out (Tendency), Throwing |

Sources : liste FM27[^42], recoupée avec les astuces officielles de FM23[^21].

Points de conception notables :
- Certaines valeurs sont des **tendances**, pas des qualités : Eccentricity, Punching et Rushing Out ne sont pas « meilleurs » quand ils sont hauts[^42].
- **Aggression** mesure l'implication dans les duels, pas la méchanceté ; la tendance aux fautes relève de l'attribut caché Dirtiness[^42][^21].
- **Teamwork** est défini comme la disposition à suivre les consignes tactiques et à travailler pour l'équipe[^42] : FM encode donc l'obéissance tactique dans un attribut visible.
- **Natural Fitness** joue sur la récupération et sur la conservation des attributs avec l'âge ; l'arrêt des penalties dépend surtout d'Anticipation, Reflexes, Concentration, Agility et Handling[^21].
- FIFPlay propose une grille de lecture non officielle : 1-5 très faible, 6-10 de médiocre à modeste, 11-14 bon, 15-17 très bon, 18-20 exceptionnel[^42].

### 3.2 Attributs cachés (échelle 1 à 20)

Les listes varient selon les guides ; FIFPlay présente la sienne comme des exemples et non une liste complète[^42]. Tableau consolidé :

| Attribut caché (VO) | Effet documenté | Comment le jeu le laisse deviner |
|---|---|---|
| Adaptability | Vitesse d'adaptation à un pays, une culture, un club ; risque de mal du pays et de mauvaise intégration aux groupes sociaux[^41] ; détermine aussi pendant combien de temps la personnalité de l'effectif peut façonner un jeune, au plus jusqu'à 24 ans, et une valeur basse peut empêcher d'acquérir certains traits à l'entraînement[^17] | Rapport de scout, formule du type : plutôt exposé aux difficultés de la vie à l'étranger[^41] |
| Ambition | Pousse vers les grands clubs et les gros salaires ; favorise la progression ; fait les bons tuteurs[^17] | Étiquette de personnalité[^17] |
| Consistency | Régularité au niveau maximal ; distincte de Concentration, qui gère les trous pendant un match[^41] | Rapport de scout, formule du type : très régulier, ou plutôt irrégulier[^41] |
| Controversy | Liée aux styles médiatiques (Outspoken à partir de 15) ; un joueur à forte Controversy ignore plus volontiers les directives du manager sur les nouveaux rôles, l'entraînement, les traits et le tutorat[^17] | Style médiatique (Outspoken si élevé)[^17] |
| Dirtiness | Tendance à enfreindre les règles : fautes, cartons, aggravée par le trait « Argues With Officials »[^41] | Rapport de scout : esprit de compétition qui le pousse parfois à contourner les règles[^41] |
| Important Matches | Rendement dans les matchs à enjeu (derbys, coupes, finales, adversaires réputés)[^41] | Rapport de scout, formule du type : apprécie, ou n'apprécie pas, les grands matchs[^41] ; rapports d'entraîneurs utilisés pour choisir les joueurs « des grands soirs »[^37] |
| Injury Proneness | Fréquence des blessures, pas leur gravité[^41] | Rapport de scout, formule du type : assez sujet aux blessures[^41] ; historique des blessures du profil[^20] |
| Loyalty | Accepte un salaire moindre pour rester[^17] | Personnalité (Loyal, Devoted…)[^17] |
| Pressure | Gestion des situations exigeantes[^42][^17] | Personnalité (Iron Willed, Resilient) ; style médiatique Unflappable[^17] |
| Professionalism | Sérieux et progression à l'entraînement ; réceptivité au tutorat[^17] | Personnalité (Professional, Model Professional)[^17] |
| Sportsmanship | Fair-play pendant les matchs[^42] ; réceptivité au tutorat[^17] | Personnalité (Sporting, Honest)[^17] |
| Temperament | Contrôle des émotions[^42][^17] | Personnalité, styles Volatile et Short-Tempered[^17] |
| Versatility | Facilité à apprendre et à conserver de nouveaux postes[^41][^23] | Rapport de scout, formule du type : peut jouer à plusieurs postes[^41] |

Determination et Leadership sont visibles mais entrent dans le calcul de la personnalité[^17]. Passion4FM ajoute qu'on finit aussi par connaître ces valeurs à force de suivre un joueur[^41].

### 3.3 La controverse « attributs contre rôles »

Début 2024, des joueurs de FM24 se plaignaient sur le forum officiel que le rôle et le poste pesaient plus que les attributs : un gardien remplaçant de 17 ans aligné en attaquant marquait plusieurs matchs de suite, un défenseur central replacé en pointe marquait 15 buts dans la saison[^52]. FM27 répond en partie par la composante « Player Ability » de la Tactical Effectiveness[^12] et par un moteur qui donne plus de poids à Marking et Anticipation en défense, à Flair et Dribbling pour les gestes techniques[^10][^34].

---

## 4. Capacité actuelle, potentiel, progression, pic et déclin

### 4.1 Current Ability (CA) et Potential Ability (PA)

- **Échelle** : CA et PA vont de 0 à 200 selon BTFM (FM Scout, 2019)[^18], de 1 à 200 selon CAE (FM Scout, 2021)[^43]. Le CA condense les attributs en une note qui reflète la capacité, pas la forme ; le PA est un plafond, qui n'est pas garanti[^18]. Le profil standard n'affiche pas ces nombres : le manager voit des **étoiles**, relatives et dépendantes du staff[^42].
- **Ce que contient le CA** (analyse communautaire de CAE, écrite à l'époque de FM21, poids jugés inchangés jusqu'à FM24 par des commentateurs) : une somme pondérée des attributs visibles et du pied faible, avec des poids propres à chaque poste ; Consistency et Important Matches n'y entrent pas[^43]. Le CA se « dépense » : un rôle aux nombreux attributs clés (environ 15 pour un Advanced Forward) le dilue, un rôle étroit (environ 9 pour un Poacher) le concentre ; des attributs gonflés au-delà de ce que permet le CA redescendent en quelques jours à un mois[^43]. BTFM indique au contraire que quelques attributs cachés et la forme entrent dans l'algorithme[^18] : les deux guides divergent.
- **Le PA n'est pas calculé** : il est fixé par les chercheurs dans l'éditeur, soit fixe, soit aléatoire dans une bande ; le CA ne peut jamais le dépasser[^43].
- **Repères de niveau** : 130 pour un joueur correct de Premier League, 140 bon, 150 de premier plan, 170 classe mondiale selon CAE[^43] ; environ 180 pour la classe mondiale et 192 pour les meilleurs de l'histoire selon BTFM[^18] (écart entre guides).
- **Potentiel aléatoire (PA négatif)** pour les jeunes, généralement de moins de 22 ans : la base stocke une bande, et chaque nouvelle partie tire une valeur dans cette bande[^18][^19].

| PA négatif | Bande de PA | Joueurs concernés dans la base FM26 |
|---|---|---|
| -10 | 170-200 | 4 (ex. Lamine Yamal)[^19] |
| -9,5 (« -95 ») | 160-190 | 8 (ex. Pau Cubarsí)[^19] |
| -9 | 150-180 | 47[^19] |
| -8,5 (« -85 ») | 140-170 | 171[^19] |
| -8 … -1 | de 130-160 à 0-20, par pas de 10 points ; bandes de 30 points, sauf les plus basses tronquées à 0 (-1,5 : 0-30 ; -1 : 0-20) | —[^18] |

Les demi-paliers existent depuis FM 2016[^19]. Blessures et mauvais développement peuvent maintenir un joueur sous le bas de sa bande[^18].

- **Étoiles** : or pour l'équipe première, argent pour les jeunes ou les joueurs très en dessous du niveau du club, noires quand le staff doute[^18]. Elles dépendent du jugement du staff (deux membres peuvent diverger), du **groupe de référence** (un titulaire de milieu de tableau de Premier League vaut environ 4 étoiles chez lui, 2 au Barça, 5 dans un club inférieur), de la réputation du championnat, de la forme récente et de l'emballement médiatique[^18].

### 4.2 Progression

- **Facteurs** : âge, personnalité, temps de jeu, installations, attributs mentaux et cachés, staff de formation[^18]. L'entraînement compte surtout avant 18 ans, le temps de jeu ensuite ; au-delà de 24 ans, les progrès sont moins spectaculaires[^21]. Le guide débutant de FM26 résume : 18-23 ans, progression rapide ; 24-28, maturité ; après 30, déclin, utile sur contrats courts[^16].
- **Pics par poste (football)** : gardiens 31-35 ans, défenseurs et milieux 27-32, attaquants 26-31 ; le mental progresse avec l'expérience, le physique décline en fin de carrière[^21].
- **Blessures** : une blessure grave peut réduire temporairement Bravery ; ischios, ligaments du genou et tendon d'Achille peuvent coûter Pace et Acceleration ; colonne et épaule, Agility[^21]. Une équipe moyenne subit 50 à 70 blessures en équipe première par saison, soit environ 2,5 par joueur pour un effectif de 25 ; la plupart durent moins de 28 jours et plus de la moitié moins d'une semaine ; les blessures à l'entraînement ne sont pas plus probables qu'en match, et la charge de travail comme les styles de jeu intenses augmentent le risque[^21].
- **Tutorat (mentoring)** : efficace jusqu'à 24 ans et d'autant plus que le joueur est jeune ; plus réceptif sous 100 matchs seniors ; un tuteur haut placé dans la hiérarchie influence davantage ; de bons liens sociaux renforcent l'effet[^21]. Les tuteurs ambitieux sont efficaces, les élèves professionnels et sportifs réceptifs, les joueurs controversés imperméables[^17]. Le tutorat peut transmettre des traits[^35].
- **Centre de formation** : le Head of Youth Development façonne personnalités, postes, rôles et attributs des jeunes ; Junior Coaching, Youth Recruitment et Youth Facilities jouent sur la qualité des promotions, Training Facilities sur la progression de tous[^21]. Development Centre (FM2020) pour suivre les jeunes jusqu'à l'équipe première[^55] ; prêts pour gagner de l'expérience[^21] ; FM24 : l'IA prête ses jeunes de façon contextuelle (un joueur trop frêle part dans une équipe plus physique)[^28].
- **Traits (anciennement *Player Preferred Moves*)** : 61 traits dans FM27, en 8 familles (Defending, Ball Control, Passing, Shooting, Movement, Set Pieces, Dribbling/Running, General). La plupart changent la **fréquence** d'une action (l'attribut en fixe la réussite) ; quelques-uns ajoutent une capacité (Curls Ball). Ils s'apprennent ou se perdent à l'entraînement en semaines ou mois, par tutorat ou naturellement ; jeunes, professionnels et profils adaptés apprennent mieux ; certains traits ne s'enlèvent pas[^35].

---

## 5. Personnalité, moral, interactions, vestiaire, promesses

### 5.1 Personnalités dérivées des attributs cachés

La personnalité affichée est une étiquette calculée à partir de Determination et Leadership (visibles) et d'Ambition, Controversy, Loyalty, Pressure, Professionalism, Sportsmanship, Temperament (cachés, 1-20)[^17]. Seuils publiés par FM Scout (mise à jour de mai 2022, origine communautaire, non officiels)[^17] :

| Personnalité (VO) | Conditions principales |
|---|---|
| Model Citizen | Ambition 12-20, Determination 14-20, Loyalty 15-20, Pressure 14-20, Professionalism 15-20, Sportsmanship 15-20, Temperament 15-20 |
| Perfectionist | Ambition 14-20, Determination 14-20, Professionalism 14-20, Temperament 1-9 |
| Resolute | Ambition 5-20, Determination 15-17, Professionalism 15-20, Pressure 1-16, Sportsmanship 12-20 |
| Model Professional / Professional | Professionalism 20 / 18-20, Temperament 10-20 |
| Driven / Determined | Determination 17-20, avec Ambition 12-20 / 1-11 |
| Born Leader / Leader | Determination 20 et Leadership 20 / Leadership 19-20 |
| Charismatic Leader | Leadership, Sportsmanship et Temperament 18-20 |
| Ambitious / Very Ambitious | Ambition 16-20 / 20, Determination 1-17, Loyalty 1-10 |
| Devoted | Ambition 5-8, Determination 18-20, Loyalty 20 |
| Loyal / Fairly Loyal | Ambition 1-7, Determination 6-17, Loyalty 17-19 / Ambition 6-14, Determination 1-14, Loyalty 15-20, Professionalism 1-14 |
| Unambitious | Ambition 1-5, Determination 1-17, Loyalty 11-20 |
| Mercenary\* / Fickle\* | Ambition 16-20, Determination 1-17, Loyalty 1-3 / Ambition 15-20, Determination 1-14, Loyalty 1-14, Professionalism 1-14 |
| Slack\* / Casual\* | Determination 1-9, Temperament 5-20, avec Professionalism 1 / 1-4 |
| Temperamental\* | Professionalism 1-10, Temperament 1-4 |
| Spineless\* / Low Self-Belief\* / Easily Discouraged\* | Professionalism 5-20 et Sportsmanship 1-17, avec Determination 1-10 et Pressure 1 / Determination 1-10 et Pressure 1-3 / Ambition 1-10 et Determination 1 |
| Balanced | Ambition, Determination, Loyalty, Professionalism et Sportsmanship tous 1-14 |

\* Selon FM Scout, ces étiquettes négatives ne s'appliquent qu'aux joueurs générés par le jeu (*newgens*)[^17]. Les plages se recoupent, ce qui suppose un ordre de priorité non documenté.

**Styles médiatiques** (FM Scout, mêmes réserves)[^17] : Confrontational (Sportsmanship et Temperament 1-4), Evasive (Controversy 6-14, Pressure 15-20, Professionalism 15-20, Temperament 7-14), Level-Headed (Controversy 1-14, Temperament 7-20, Loyalty 11-20), Media-Friendly (Controversy 1-14), Outspoken (Controversy 15-20), Reserved (Controversy 1-5, Professionalism 15-20, Temperament 7-20), Short-Tempered (Temperament 1-4), Unflappable (Pressure et Temperament 15-20), Volatile (Temperament 1-6).

**Évolution** : la personnalité peut changer avec l'encadrement et la maturité ; la personnalité collective de l'effectif déteint sur les jeunes selon leur Adaptability[^17].

### 5.2 Moral

- Échelle nommée de *Abysmal* à *Superb* ; les paliers intermédiaires ne sont pas détaillés par la source ; le moral peut varier pendant un match[^26].
- **Facteurs** : temps de jeu au regard du statut, qualité et ressenti de l'entraînement, résultats et forme, causeries, conversations privées, propos dans les médias, traitement des coéquipiers, intégration dans le groupe, relation et respect envers le manager, salaire et comparaison avec les coéquipiers, primes collectives, acclimatation (ville, distance du pays, Adaptability), adéquation entre ambitions du club et du joueur, activité au mercato[^26].
- **Déclencheurs ponctuels (astuces FM23)** : victoires et nouveaux contrats remontent le moral ; enchaîner les offres pour des joueurs au même poste le fait baisser ; demander à un joueur de jouer malgré la douleur risque de le froisser ; changer souvent les statuts déstabilise[^21] ; proposer trop de joueurs en peu de temps fait baisser le moral du groupe[^22] ; un joueur épuisé accepte plus volontiers un repos, mais beaucoup détestent une mise à l'écart trop longue[^23] ; trop de « Star Players » pour le temps de jeu disponible crée des mécontents, la rotation aide, et une recrue doit recevoir un statut que le temps de jeu confirme[^25].
- **Effet** : boucle vertueuse ou vicieuse entre moral, relations et performances, via la cohésion et la familiarité tactique[^26]. En match, un joueur peu déterminé réagit mal quand son équipe encaisse en premier[^24].

### 5.3 Interactions

- Ton des réponses (FM2012)[^2] ; gestes et *Quick Chats* informels (FM21)[^54] ; réunions de staff (FM22)[^58] ; réunions d'équipe accessibles depuis le panneau de contrôle de l'effectif (FM27)[^6][^16].
- FM27 ajoute des félicitations groupées pour plusieurs récompenses et des explications quand un joueur refuse d'aller parler à un coéquipier mécontent[^8].
- Les **attributs du manager** pèsent sur causeries, conversations, réunions avec le board, contrats, transferts et entraînement[^33] ; dans FM27, palmarès de joueur, diplômes d'entraîneur, style de management et personnalité choisis à la création déterminent capacité, réputation, style et attributs de départ[^13]. Le guide FM21 de BTFM détaille leur rôle[^71] :
  - un curseur de style répartit les points entre attributs d'entraîneur et attributs mentaux, avec cinq profils prédéfinis (Disciplinarian, Motivator, Youth Development, Knowledgeable, Task Master) ;
  - Determination fait accepter plus souvent les demandes adressées au board ; Level of Discipline filtre les petites plaintes que les joueurs font remonter ; Motivating pèse sur les causeries et les réunions d'équipe ; Man Management sur l'entraînement et les entretiens individuels, surtout avec les joueurs de plus de 23 ans ;
  - Player Knowledge et Youngster Knowledge fixent la connaissance initiale des attributs ; Adaptability, les chances de trouver un poste à l'étranger ;
  - ces attributs évoluent avec les diplômes, les interactions, le style de jeu et les résultats.
- Un témoignage rapporte qu'un manager sous-qualifié dans un grand club voit ses joueurs ignorer ses briefings d'avant-match[^63].
- Conseil récurrent des guides : adapter l'approche à la personnalité (franchise pour certains, réassurance, patience ou promesse de temps de jeu pour d'autres)[^26].

### 5.4 Dynamique de vestiaire (depuis FM2018)

- **Hiérarchie** en pyramide à quatre paliers : *Team Leaders*, *Highly Influential*, *Influential*, *Other Players*[^67] ; les joueurs âgés, expérimentés et anciens au club montent plus souvent vers le sommet[^67]. Le choix d'un leader ne dépend pas que de l'attribut Leadership mais de l'influence réelle du joueur : un leader favorable fait mieux passer les messages du manager, un leader fâché peut retourner le groupe[^64].
- **Contagion** : le mécontentement des leaders se propage ; vendre un joueur influent rend mécontents ceux qui sont sous lui dans la hiérarchie[^62][^63].
- **Groupes sociaux** : un groupe central (*Core*), deux groupes secondaires et les autres joueurs[^63] ; ils se forment notamment selon l'âge, la nationalité et l'ancienneté au club[^64]. Quatre ou cinq recrues d'un même pays risquent de former un clan[^63] ; 10 recrues ou plus dans un même mercato nuisent à l'harmonie ; une langue commune aide[^16] ; des joueurs qui se citent mutuellement comme « favoris » améliorent l'harmonie[^21].
- En 2026, la composante « Player Buy-In » de FM27 s'appuie explicitement sur la hiérarchie et les groupes sociaux[^12].

### 5.5 Promesses

- Le **Playing Time Pathway** (FM2020) fixe le statut d'un joueur (de *fringe* à *star*) et son temps de jeu présent et futur sur la durée du contrat[^55]. Attribuer un statut qu'on ne peut pas honorer rend le joueur malheureux[^25].
- FM27 : les jeunes accordent plus de poids au temps de jeu dans leurs choix de carrière, et la promesse de considérer le club comme un tremplin (*stepping stone*) pèse davantage dans les négociations de contrat[^7] ; un jeune qui ne joue pas devient mécontent, ce que FM Scout présente comme un conseil plutôt que comme une mécanique décrite[^27].
- Exemple de gestion : face à une demande de départ, l'influence du joueur dans le vestiaire doit guider la réponse ; un manager a conservé un joueur clé dont l'offre reçue n'atteignait pas le prix minimum convenu, et refusé plus de temps de jeu à un autre, un seul coéquipier ayant soutenu sa demande[^63].
- La liste exhaustive des types de promesses et leurs conséquences chiffrées dans FM26/27 n'ont pas pu être sourcées (voir Questions ouvertes).

---

## 6. Transferts, IA des clubs, négociations, contrats, agents

### 6.1 L'IA de recrutement, moteur des transferts en chaîne

- **FM24** : les managers IA repèrent les déséquilibres de leur effectif en tenant compte de leur style (une équipe de *gegenpress* sans milieu endurant cherchera ce profil), pondèrent davantage forme et réputation, privilégient le PA plutôt que le CA pour les doublures, et prêtent leurs jeunes selon leurs besoins de développement[^28]. Le marché est présenté comme plus concurrentiel[^53].
- **FM26** : TransferRoom intégré ; *Requirements* (âge, niveau, rôle avec et sans ballon recherchés) et *Pitch Opportunities* (ce que cherchent les autres clubs) rendent les besoins des clubs IA visibles au joueur ; le Director of Football devient plus actif[^3][^44].
- **FM27** : les listes de cibles des managers IA et des DoF ont été revues pour privilégier l'expérience et le leadership dans le vestiaire, ce qui peut changer leur comportement sur le marché ; règles de **Squad Cost Ratio** et dépenses mondiales réajustées[^7][^27] ; chaque club et manager IA décide en tenant compte de la Tactical Effectiveness, y compris pour recruter[^12].
- **Chaîne de remplacements** : aucune source lue ne décrit explicitement la cascade. Elle découle logiquement de la détection de besoins ci-dessus : un départ crée un déséquilibre que l'IA cherche à combler (estimation : déduite du fonctionnement décrit pour FM24 et FM27).

### 6.2 Négociation, contrats et clauses (éléments sourcés)

| Élément | Détail |
|---|---|
| Statut et temps de jeu | Négocié au contrat (Playing Time Pathway)[^55] |
| Clause libératoire (*minimum fee release clause*) | Visible dans la vue Contrats ; filtrable dans la base de joueurs[^14] ; exigée par l'agent dans les demandes du joueur (FM24)[^29] |
| Pourcentage à la revente (*sell-on*) | FM27 : le vendeur qui doit reverser un pourcentage demande plus ; visible dans le rapport de scout[^7][^27] |
| Paiement échelonné, bonus additionnels | Échéanciers et paiements différés reportent la dette[^36] ; l'historique de transferts affiche les bonus additionnels (FM27)[^27] ; le DoF conseille sur les montants et les échéanciers (FM27)[^8] |
| Primes | Primes de but et de compétition motivantes mais coûteuses[^36][^21] |
| Prêts | Clause « peut jouer en coupe », à désactiver pour que le prêté ne soit pas lié en coupe ; un prêt de fenêtre à fenêtre ne se rappelle que mercato ouvert[^22] ; FM27 : clubs parents IA un peu plus conciliants avant de rappeler un prêté[^8] |
| Règles | Indemnité (*compensation*) due pour un joueur libre de moins de 24 ans ; un joueur qui a déjà joué pour deux clubs dans la saison peut être recruté mais ne joue pas avant la fin de saison, sauf passage d'un championnat à cheval sur deux années vers un championnat sur une année civile[^22] ; permis de travail anglais révisés dans FM27 (permis ESC réservés aux moins de 23 ans)[^8] ; FFP et sanctions (voir §9) |
| Tactiques de négociation | Prix délirant = joueur pas à vendre[^21] ; joueurs listés en général moins chers ; un joueur blessé suscite peu d'intérêt jusqu'à sa guérison ; louer publiquement un manager peut faciliter les accords, le critiquer peut les compliquer ; un joueur rejoint plus volontiers un club qu'il a en favori ; un long contrat peut obliger à payer au-dessus de la valeur estimée ; déclarer son intérêt déstabilise ses propres joueurs au poste ; « Offer To Clubs » et le statut d'indésirable facilitent un départ[^22] |

### 6.3 Agents et intermédiaires

- Retour de l'agent pendant la négociation (FM2019)[^56] ; approche directe des agents (FM21)[^54].
- **FM24** : demander à l'agent l'intérêt du marché sur l'un de trois tons, *Desperate*, *Keen* ou *Curious* ; si le joueur veut partir, l'agent donne sa valeur et les clubs les plus intéressés, sinon il refuse d'aider ; demander ses conditions (dont clause libératoire minimale et durée de contrat attendue, certaines contestables) ; prix discuté affiché en couleur sur le profil jusqu'à expiration[^29].
- **Intermediaries** (FM24) : courtiers recrutés par le DoF pour vendre un joueur, commission plafonnée à 10 % du transfert ; leur portée détermine les clubs intéressés, leur compétence la valeur obtenue, et un intermédiaire plus connu mais moins compétent peut coûter plus cher ; ultimatum à tous les intermédiaires possible (première offre retenue, fin après un mois sans offre, sans choix de l'intermédiaire ni visibilité de sa commission) ; contourner l'agent d'un joueur réticent peut fâcher le joueur et le vestiaire[^29].
- **FM27** : offres d'agents tout au long de la fenêtre, en hausse vers la clôture ; écran agents dans TransferRoom[^7][^27].

---

## 7. Scouting et staff

### 7.1 Scouting et connaissance du monde

- **Connaissance** : depuis FM2018, échelle de connaissance de 0 à 100 %[^2] ; la note d'un joueur dépend de la connaissance qu'en ont les recruteurs ; le *scouting focus* définit le type de joueur et l'urgence ; le forfait de scouting détermine la taille de la base visible et peut être élargi contre paiement[^62]. FM27 parle de *scouting range* (couverture), réglée selon la taille du club et payée sur le budget[^14].
- **Faire progresser la connaissance** : recruter des scouts originaires d'un pays, acquérir un club affilié, envoyer des scouts dans de nouveaux territoires ; un joueur observé plusieurs fois révèle mieux ses forces et faiblesses ; plus de connaissance fait apparaître plus de joueurs dans la recherche ; observer l'adversaire suivant révèle sa tactique et ses joueurs clés, mais une mission sur un autre continent fait perdre du temps de trajet[^23].
- **Masquage des attributs** : option de partie qui cache les attributs tant qu'ils ne sont pas observés[^13] ; un auteur la laisse active parce qu'il veut écrire sur le scouting, en précisant que c'est affaire de préférence[^33] ; le guide débutant de FM26 conseille de la désactiver pour trouver plus facilement des joueurs[^16].
- **Rapports** : FM26 cherche et évalue selon les rôles avec et sans ballon, avec un code couleur d'adéquation au système[^44] ; FM27 y ajoute la Tactical Effectiveness du joueur (impact immédiat ou temps d'adaptation), son rôle sans ballon et les pourcentages à la revente ; les rapports s'ouvrent dans les messages et les points d'étape listent joueurs et notes[^27][^8].
- **Qualité du jugement** : les étoiles dépendent des attributs Judging Player Ability et Judging Player Potential du staff[^18][^16].

### 7.2 Staff : rôles et attributs

| Rôle | Fonctions documentées | Attributs mis en avant par les guides |
|---|---|---|
| Assistant Manager | Conférences de presse, conseils tactiques, entraînement, amicaux, renouvellements, *Quick Pick*[^16][^23] | Tactical Knowledge, Man Management[^16] |
| Coaches (senior, jeunes) | Séances par domaine, notés en étoiles par domaine ; une charge « Heavy » fait se plaindre les joueurs d'un manque d'entraînement individuel[^32] ; les entraîneurs à temps partiel ont moins de temps pour entraîner[^23] | Domaine de coaching, Working with Youngsters[^16][^32] |
| Chief Scout, Scouts | Rapports de scouting ; un staff de nationalités variées apporte la connaissance de ses pays[^32][^23] | Judging Player Ability/Potential, nationalité ; Adaptability utile pour choisir les pays et la durée des missions[^16][^32] |
| Director of Football (depuis FM2013) | Recrutement et renvoi du staff, offres pour des joueurs, vente des joueurs listés, contrats du staff ; conseils sur montants et échéanciers dans FM27[^2][^32][^27] | Jugement des joueurs, connaissance[^32] |
| Head of Youth Development | Façonne personnalités, postes, rôles et attributs des promotions ; sa personnalité déteint sur les jeunes[^21][^32] | Coaching, Professionalism[^32] |
| Physio | Récupération plus rapide, prévention[^16] | Physiotherapy (un auteur remplacerait tout physio sous 15, seuil personnel)[^32] |
| Sports Scientist (FM2017) | Charge et prévention ; attribut séparé du physio depuis FM2018, Medical Centre avec évaluation du risque[^2][^62] | Sports Science[^62] |
| Data / Performance Analyst | Données, rapports mensuels, préparation de l'adversaire[^2][^54][^12] | — |
| Set Piece Coach (FM24) | Routines de coups de pied arrêtés[^53] | — |

- **Attributs de staff dans FM26** : mentaux (Authority, Determination, Motivating), coaching (Attacking, Defending, Fitness, Goalkeeping, Possession, Set Pieces, Tactical, Technical), connaissance (Tactical Knowledge), affichés sur une échelle à huit paliers : Unsuited, Reasonable, Competent, Average, Good, Very Good, Outstanding, Elite ; Goalkeeping remplace trois anciens attributs et Fitness deux ; un entraîneur assigné à plus d'un des neuf domaines d'entraînement voit sa note en étoiles baisser ; la formule de calcul n'est pas publiée[^31]. Les neuf domaines de FM27 sont Attacking, Defending et Possession (chacun en version Tactical et Technical), Goalkeeping, Fitness et Set Pieces, notés en demi-étoiles sur 5[^72]. Le guide débutant FM26, écrit avant la sortie, cite encore Man Management, Working with Youngsters et les attributs de jugement[^16] : divergence à vérifier.
- **Vie du staff** : relations qui se renforcent, membres « favoris » l'un de l'autre qui partent ensemble quand le manager change de club ; résiliation amiable acceptée à la prise de fonction ; offres d'emploi via le Job Centre[^23][^21][^20]. Dans FM27, les équipes féminines sous l'égide de la FIFA doivent employer au moins deux femmes dans le staff, dont une entraîneuse principale ou adjointe, règle appliquée aussi à l'IA[^8].

---

## 8. Presse, médias, direction du club

### 8.1 Presse et médias

- **Jalons** : *mind games* (FM2005), davantage d'interactions médias (FM2007), nouveau système de conférences de presse (FM2009), ton des réponses (FM2012), Social Feed (FM2017)[^2] ; l'écran réseaux sociaux disparaît dans FM26[^15].
- **Conférences** : les réponses façonnent l'image du manager auprès des joueurs, des supporters et du board ; sécher la première peut déplaire au board, et l'on peut ensuite y envoyer l'adjoint pour gagner du temps[^16]. Parmi les avis Steam les plus lus de FM27, un joueur de près de 200 h juge les interactions et les conférences de presse inchangées[^75].
- **Conséquences documentées** : critiquer trop souvent les arbitres peut valoir une suspension de banc, l'adjoint dirigeant alors le match suivant[^25] ; refuser des offres d'emploi et démentir les rumeurs de départ améliorent la relation avec le board et les supporters[^21] ; un joueur peut réagir à un propos médiatique (drapeau PR)[^20] ; les éloges publics envers un autre manager peuvent faciliter les transferts avec lui[^22].
- **FM27** : actualités plus variées tout au long de la saison (présentations des clubs, bilans de mi-saison, spéculations sur les postes, fin de championnat), médias in-game aux angles divers, fil d'actualités scindé[^7].

### 8.2 Board, vision du club, supporters

- **Club Vision** (FM2020) : culture de club et objectifs pluriannuels qui pèsent sur les transferts, le style de jeu et les attentes en compétition[^55]. Dans FM26, l'écran du board présente les valeurs de long terme, un **plan à cinq ans** avec classements attendus et des tâches en cours (objectifs financiers, sportifs)[^16]. FM27 affiche les attentes du board, les rivaux et la culture des supporters dès l'aperçu du club[^13].
- **Sanctions** : ne pas répondre aux attentes a des conséquences[^54] ; en cas de dette, le board peut prendre la main sur le budget de transferts et vendre lui-même des joueurs jusqu'à retour à l'équilibre ou clôture du mercato[^28][^36].
- **Relation au board** : refuser les offres d'autres clubs améliore la relation avec board et supporters ; dépasser la masse salariale l'abîme[^21]. Le board peut agrandir le stade si les finances suivent et que les tribunes sont pleines, voire construire un nouveau stade ; il signale un terrain en mauvais état ; une affluence faible peut déclencher une journée portes ouvertes à prix réduit[^21]. Les installations (stade, *corporate*, entraînement, formation) se défendent auprès du board pour obtenir des investissements[^14].
- **Supporters** : indicateur de confiance des supporters (FM23)[^25] ; notes du board et des supporters dans les rapports mensuels de FM27[^8].

---

## 9. Finances

- **Budgets** : un curseur répartit l'enveloppe entre budget de transferts et masse salariale[^30][^21]. Exemples de budgets de départ dans FM27 (valeurs in-game, livres sterling, saison 2026/27, avant toute réaction du board)[^30] :

| Club | Budget transferts | Masse salariale hebdomadaire |
|---|---|---|
| Arsenal | 152,7 M£ | 4 950 k£ |
| Brighton | 67,7 M£ | 2 227 k£ |
| Manchester City | 48,9 M£ | 5 906 k£ |
| Real Madrid | 43 M£ | 6 285 k£ |
| Leeds United | 0 | 1 797 k£ |
| Hebburn (National League North) | 0 | ~5,7 k£ |

  La liste couvre 2 587 clubs de 167 championnats ; beaucoup de clubs démarrent sans budget de transferts[^30].
- **Revenus et suivi (FM24)** : droits TV à durée fixe, primes de compétition, paiements de « parachute » après relégation, billetterie et sponsoring qui varient avec promotion ou relégation, classement des abonnements, prêts suivis à part des transferts définitifs, moins de recettes « diverses »[^28]. Une recrue très réputée fait vendre des maillots ; les amicaux contre de grands clubs rapportent de la billetterie[^22][^21].
- **Contraintes** : budget de transferts pouvant devenir négatif avec obligation de vendre ; sanctions du fair-play financier (limites d'effectif et de dépenses, amendes, recettes retenues), masse salariale verrouillée à l'approche d'une infraction ; administration judiciaire, salaires impayés suivis d'une interdiction de recrutement, accord de remboursement des créanciers[^28]. FM27 introduit le **Squad Cost Ratio**[^7][^27]. Les clubs passent professionnels dès la promotion et doivent repasser semi-professionnels après une relégation, sous peine de pénalités[^28].
- **Hygiène budgétaire conseillée** : 3 ou 4 joueurs clés au plus, 4 stars au maximum, 7 ou 8 titulaires réguliers, 20 à 22 joueurs sans coupe d'Europe ; surveiller les engagements salariaux pluriannuels[^36].

---

## 10. Moteur de match, tactiques, consignes, causeries

### 10.1 Représentation du match

- Moteur 2D dès FM2005, 3D dès FM2009, +1 500 animations en FM2017[^2]. Les faits marquants (*Notable Events*) ne se revoient que pour les matchs joués en détail complet (FM23)[^20].
- **FM26** : rendu Unity (éclairage dynamique, terrains qui réagissent à la pluie, la chaleur ou la neige, stades rafraîchis), centaines d'animations nouvelles s'appuyant sur des données Hawk-Eye pour les actions avec ballon, en complément de la motion capture hors ballon introduite avec FM24 ; écran de synthèse du match (infos en direct, conseils du staff, informations en temps réel sur le championnat) ; xG, xA, endurance, cartes de chaleur et graphiques de *momentum* ; faits marquants **dynamiques**, plus nombreux dans les matchs disputés[^44] ; système de caméras reconstruit et cinématiques repensées[^15].
- **FM27, présentation du jour de match** : cinématiques d'avant-match composées de plusieurs angles choisis selon l'enjeu, le stade et le lieu (des centaines de combinaisons possibles selon SI), qui évoluent avec la carrière (plus de drapeaux pour un manager installé depuis longtemps) ; foules plus expressives et drapeaux plus nombreux pour un grand match qu'en amical ; ambiance sonore selon la division ; cycle jour-nuit dynamique sur les 90 minutes ; saisons visibles sur la végétation ; météo qui marque la pelouse[^73].
- **FM27** : vitesse et accélération recalées sur des données Hawk-Eye et l'avis de scientifiques du sport ; nouveaux gestes (feintes de corps, elasticos, *heel chops*) réussis surtout par les joueurs à fort Flair et Dribbling ; endurance qui limite les sprints en fin de match ; duels défensifs avec jockeying ; meilleures courses dans le dos[^10][^34]. La vue **2D** est soignée : disques plus petits avec pieds, reprise des faits marquants dès la sortie du match, vitesse de lecture propre aux matchs passés[^8]. Cartes de chaleur et zones d'action reviennent, cartes de passes dans le Data Hub[^10].

### 10.2 Tactiques FM26-FM27

- Deux formations par tactique, **avec ballon** et **sans ballon** ; le jeu propose trois formations défensives complémentaires de la formation offensive choisie, tout en laissant libre de combiner ; le staff signale les montages risqués ; quatre vues et un *Visualiser* qui montre l'évolution du bloc selon la position du ballon sur une grille de neuf zones[^5].
- **Rôles** : chaque joueur reçoit un rôle avec ballon et un rôle sans ballon, chacun noté sur cinq étoiles dans les rapports ; les **devoirs (Attack/Support/Defend) disparaissent** ; Mezzala, Enganche et Trequartista sont retirés, comme Segundo Volante et Carrilero selon FM Scout ; nouveaux rôles comme Channel Forward ou Wide Central Midfielder ; les rôles comptent moins de consignes figées[^5][^15]. Guide to Football recense 82 fiches de rôles, soit 79 rôles distincts, un même rôle pouvant figurer à plusieurs postes[^39].
- **Consignes d'équipe** : 28 contrôles d'équipe et 47 fiches de consignes de joueur recensés[^40]. Sans ballon : ligne d'engagement (Low Block, Mid Block, High Press), hauteur et comportement de la ligne, déclenchement du pressing, transition défensive (regroupement ou contre-pressing), tacles, pièges de pressing (intérieur ou extérieur), empêcher la relance courte du gardien, attitude face aux centres (les empêcher ou les laisser venir). Avec ballon : **mentalité sur 7 crans** (de *Very Defensive* à *Very Attacking*), directivité des passes, tempo, largeur, transition offensive, liberté créative (plus discipliné ou plus expressif), gestion du temps, recherche des coups de pied arrêtés ; dernier tiers (dribbles, patience, frappes de loin, type de centre) ; progression (courses de soutien, couloir privilégié, passe dans les pieds ou dans l'espace) ; relance (traverser ou contourner le pressing, dégagements aux six mètres courts ou longs, vitesse et cible de la distribution du gardien)[^38]. Les consignes contre l'adversaire (*Opposition Instructions*) subsistent : FM27 les compte dans la complexité tactique[^9][^66].
- **FM27** : jusqu'à trois tactiques préparées, la principale restant la plus familière ; nouvelles consignes individuelles d'attaque de la surface (arriver tard ou attaquer la ligne ; premier poteau, second poteau ou axe)[^12][^10].

### 10.3 En match : causeries, *shouts*, ajustements

- **Causeries** (avant-match, mi-temps, fin de match) choisies par ton : un guide décrit un ton calme associé au statut d'outsider, puis un ton calme invitant à garder foi en l'équipe, bien reçu par tous sauf une recrue prêtée en janvier, pas encore habituée au style du manager[^37]. Conseils génériques : positif contre plus faible, prudent contre plus fort ; encourager à la mi-temps quand on mène, exiger plus quand on perd ; féliciter ou critiquer sans excès à la fin[^16].
- ***Shouts*** : introduits en FM2010[^2], **retirés de FM26**[^15][^47], puis **reconstruits dans FM27** : ils agissent sur l'état mental plutôt que de donner de petits bonus d'attributs, chaque joueur réagissant selon sa personnalité et la situation ; le staff en résume l'effet dans le fil du banc, le langage corporel des joueurs change[^10][^34].
- ***Tactical Tweaks*** (FM27) : changements collectifs (plus d'urgence, jeu plus direct, plus de largeur, moins de pressing) ou individuels (inverser les ailiers, faire monter le gardien) appliqués depuis le bord du terrain, sans limite de nombre, actifs jusqu'à désactivation, certains incompatibles ; le staff conseille quand les lancer et les arrêter et signale les changements de l'entraîneur adverse[^10][^34]. Formule résumée par FM Scout : les *shouts* changent ce que les joueurs ressentent, les *tweaks* ce qu'ils font, les remplacements qui est sur le terrain[^34].
- **Stabilité** : des changements tactiques fréquents ou radicaux empêchent les joueurs de se stabiliser et dégradent la performance ; les recrues ont besoin de temps, et en signer beaucoup d'un coup casse le rythme ; les joueurs venus d'une autre culture footballistique s'adaptent lentement[^24].

### 10.4 Les joueurs suivent-ils les consignes ?

FM n'affiche pas de « refus » explicite d'une consigne, mais plusieurs mécanismes modulent l'exécution :
- **Tactical Effectiveness (FM27)**, quatre composantes affichées en jauges sur les écrans Tactiques, Entraînement et Recrutement[^9][^12] :
  1. *Tactical Understanding* : compréhension du cadre (bloc, hauteur de ligne, timing du pressing, patience), construite par l'entraînement et la constance du manager ;
  2. *Player Ability* : attributs et aptitude au poste pour exécuter, avec et sans ballon ; les joueurs et entraîneurs d'élite exécutent mieux et plus vite ;
  3. *Player Buy-In* : adhésion au projet, selon le respect pour la réputation du manager, son leadership, les relations, les personnalités, la hiérarchie et les groupes sociaux, et la cohérence entre la tactique et les tendances déclarées du manager ;
  4. *Next Match Info* : connaissance de l'adversaire, selon le scouting et les analystes.
  Aucune valeur numérique ni formule n'est publiée[^12].
- **Complexité tactique (FM27)** : plus on empile de consignes d'équipe, individuelles et contre l'adversaire, plus le plan met du temps à prendre mais plus son plafond est haut ; un plan simple donne vite des résultats avec un plafond bas ; les effectifs de bas niveau peinent avec des consignes exigeantes[^9].
- **Attributs et traits** : Teamwork mesure la disposition à suivre les consignes[^42] ; des traits contraires au rôle travaillent contre lui, et trop de traits contradictoires rendent un joueur imprévisible et moins enclin à suivre les consignes[^35] ; la consigne « Creative Freedom » arbitre entre discipline et improvisation[^38].
- **Autorité du manager** : un manager sous-qualifié peut voir ses briefings d'avant-match ignorés (témoignage)[^63] ; Level of Discipline et Man Management du manager jouent sur les interactions individuelles[^71].
- **Cohésion** : dans FM27, une cohésion d'équipe faible fait que des joueurs doublent leurs courses dans la surface ou prennent de mauvaises décisions ; Anticipation et Off The Ball soutiennent les appels intelligents[^10].
- **Perception par les joueurs** : parmi les dix avis anglais les plus utiles de FM27, l'un reproche des joueurs qui ignorent les consignes, un autre une Tactical Understanding identique pour un vétéran de 36 ans et pour un adolescent, qui rend inutiles les joueurs expérimentés, un troisième des *shouts* sans effet perceptible et des résultats qui semblent aléatoires[^75]. Une mécanique d'exécution peu visible est donc vécue comme de l'arbitraire (estimation : lecture de trois avis sur dix, non représentative).

---

## 11. Ce que la critique et la communauté saluent ou reprochent

### 11.1 Ce qui est salué
- **Profondeur et addiction de la boucle** : même les tests sévères de FM26 jugent la boucle de base toujours addictive[^47] ; PC Gamer note FM27 79/100 en le trouvant addictif malgré des frustrations[^50].
- **Tactiques et moteur de match** : les tactiques avec/sans ballon et le nouveau moteur sont les points les plus loués de FM26, y compris par les avis négatifs (The Guardian 8/10 ; GameSpot 5/10 qui voudrait les mêmes tactiques avec l'ancienne interface)[^45][^47]. Pour FM27, Wccftech (8,5/10) fait du système tactique le point fort, GamingBolt (8/10) salue tactiques, entraînement et recrutement[^50].
- **Licences et ampleur du monde**, arguments centraux de SI : licence Premier League, football féminin intégré, nouvelles ligues[^1][^3] ; à l'inverse, The Games Machine reproche à FM27 des licences perdues (voir ci-dessous)[^50].
- **Retour en grâce de FM27** : Steam « très positif » (87 % selon iXBT le 13/11/2026, qui cite aussi une moyenne OpenCritic de 82 et une 13e place des ventes Steam ; 83 % de 1 451 avis en anglais et 83 % de 3 339 avis toutes langues lors de notre consultation), plus de 76 000 joueurs simultanés au pic ; l'auteur juge payant l'essai gratuit de cinq jours offert avant la sortie[^51][^4][^70].

### 11.2 Ce qui est reproché
- **Régression d'interface (FM26)** : nombre de clics, navigation fastidieuse, disposition pensée pour les consoles au détriment du PC, simplification au détriment de la profondeur (Mashable 6/10), réapprentissage forcé (The Guardian)[^45][^48][^47].
- **Fonctionnalités manquantes (FM26)** : management international, *shouts*, onglet de profondeur d'effectif, Data Hub, création de club, modes Versus et Challenge, Deadline Day, statistiques avancées[^47][^15].
- **Bugs et finition** : plus de 13 000 bugs signalés sur le forum selon un joueur cité, textes décalés, boutons inactifs, gels[^46] ; FM26 classé septième jeu le plus mal noté de l'histoire de Steam d'après Steam250, après environ 3 900 avis[^46], avec 82 % d'avis négatifs dès les premiers jours[^49]. Au 27/11/2026, la page Steam affiche 38 % d'avis positifs sur 15 678 en anglais (« plutôt négatives ») et 67 % sur 272 avis des 30 derniers jours[^3]. Critiques : notes de 5 à 8/10 ; Metacritic « mitigé », plus bas score de la série[^45][^1].
- **Itération annuelle peu ambitieuse** : VideoGamer (7/10) estime que la révolution promise n'est pas là et que d'anciens systèmes grincent ; GameReactor (6/10) le trouve moins addictif ; pour FM27, TheSixthAxis (7/10) voit un progrès sans l'étincelle d'antan et Areajugones (8/10) un épisode peu ambitieux mais bienvenu[^45][^50].
- **Moteur et réalisme** : l'affaire « attributs contre rôles » de FM24[^52] ; pour FM27, des critiques jugent encore le moteur imparfait (Everyeye, 7,5/10)[^50].
- **Licences perdues** : The Games Machine (8,9/10) juge la perte de licences officielles d'équipes dans FM27 comme un sérieux défaut, sans que la source précise lesquelles[^50].
- **Rythme** : surcharge d'information qui ralentit le temps (PC Gamer, FM26)[^45].

### 11.3 Avis Steam : chiffres et échantillons

L'endpoint public d'histogramme des évaluations Steam donne, semaine par semaine, les avis positifs et négatifs toutes langues ; ses totaux peuvent différer du score affiché sur la page, qui ne retient que les avis en anglais et peut exclure certains avis (voir Questions ouvertes).

| Indicateur | FM26 | FM27 |
|---|---|---|
| Page Steam, avis en anglais | 38 % de 15 678 ; 67 % de 272 sur 30 jours[^3] | 83 % de 1 451[^4] |
| Histogramme, toutes langues | 35 % de 37 920 (13 261 positifs, 24 659 négatifs), du 4/11/2025 au 27/11/2026[^69] | 83 % de 3 339 (2 783 positifs, 556 négatifs), depuis le 10/11/2026[^70] |
| Semaine de sortie | 23 % de 17 683 avis, soit 47 % de tous les avis du jeu[^69] | 83 % de 1 966[^70] |
| Suite | Quatre premières semaines : 27 % de 23 553 ; ensuite : 48 % de 14 367 ; de fin septembre à fin novembre 2026 : 66 % de 657[^69] | Deuxième semaine : 78 % de 720 ; troisième semaine, en cours : 89 % de 653[^70] |

Les pourcentages agrégés sont calculés à partir des cumuls hebdomadaires de l'histogramme. La part des avis en anglais est d'environ 41 % pour FM26 et 43 % pour FM27 (calcul : avis anglais affichés rapportés au total de l'histogramme).

**Échantillon FM26** : les dix avis négatifs en anglais jugés les plus utiles[^74] critiquent tous l'interface (clics, informations cachées, densité réduite, mise à l'échelle sur grand écran) ; neuf listent des fonctions retirées (données d'analyse, outils pour les jeunes, management international, *shouts*, records) ; huit comparent défavorablement le jeu à FM24 ; sept signalent bugs et performances (plantages, gels, limite à 60 images par seconde) ; cinq visent le moteur (coups de pied arrêtés, dribbles). Cinq saluent pourtant les tactiques avec et sans ballon. Exemple reformulé : un vétéran qui dit cumuler 25 000 heures sur la série conseille d'attendre les correctifs, tout en louant le nouveau système tactique.

**Échantillon FM27** : parmi les dix avis en anglais les plus utiles, quatre positifs et six négatifs[^75], quatre jugent l'interface meilleure que celle de FM26 et deux la trouvent encore mal finie (alignements, menus qui se chevauchent, lenteurs sur un portable de 14 pouces) ; cinq critiquent le moteur de match (organisation défensive, hors-jeu, passes en retrait, frappes de loin trop efficaces) ; quatre discutent la Tactical Effectiveness, saluée pour sa profondeur ou accusée de fausser les résultats ; six comparent avec FM24 ou FM26, souvent pour dire que FM27 dépasse FM26 sans retrouver la finition de FM24. L'avis le plus utile, près de 1 900 votes, est une plaisanterie sur le temps que le jeu engloutit.

---

## Pour le jeu

**Échelles et représentation des joueurs**
- Attributs visibles sur **1-20**, regroupés en familles (technique, mental, physique, plus une famille propre au rôle, comme le gardien chez FM) ; les **tendances** (style) sont à séparer des **qualités** (niveau), comme Eccentricity ou Rushing Out[^42]. Pour CS, prévoir des tendances (agressivité de peek, prise d'info, appétit pour l'AWP) distinctes des qualités (visée, réflexes) (estimation : transposition directe du principe FM).
- Attributs cachés sur **1-20**, révélés par des **phrases de rapports** (scout, coach), une **étiquette de personnalité** et un **style médiatique** calculés par seuils[^17][^41]. Le principe FM des étiquettes négatives réservées aux joueurs générés[^17] correspond à la règle du brief : pas de trait négatif inventé pour une personne réelle.
- **CA/PA 0-200** et **potentiel en bande de 30 points** tirée par partie pour les jeunes[^18][^19] : rejouabilité sans trahir l'histoire (estimation : appliquer les bandes aux joueurs fictifs et aux joueurs réels jeunes uniquement quand leur carrière réelle n'est pas encore écrite à la date de départ).
- **Étoiles relatives** au groupe de référence et au jugement du staff[^18] : à reprendre tel quel, avec une connaissance de **0 à 100 %** par région et un **masquage optionnel** des attributs[^2][^13].
- **Le CA comme budget** : FM traite le CA comme une enveloppe répartie selon des poids propres au poste et ramène vers ce budget les attributs qui le dépassent[^43]. Transposition : un niveau global par joueur, réparti selon les poids de son rôle CS (AWPer, entry, support, lurker, IGL), qui borne les attributs et empêche les profils parfaits (estimation : principe FM appliqué aux rôles CS, poids à calibrer avec la recherche 1.2).
- **Univers fictif en option** : FM27 sait remplacer tous les noms réels par un univers alternatif dès la création de la partie[^13] ; l'architecture du brief (jeu neutre et pack réel importable) a donc un précédent direct dans la série de référence.

**Progression**
- Paramètres FM (football) : entraînement dominant avant 18 ans, temps de jeu ensuite, progrès plus lents après 24 ans, pics de 26 à 35 ans selon le poste[^21]. Ces courbes **ne sont pas transposables** à CS : les pics et déclins par rôle et par ère doivent venir de la recherche 1.2 (estimation : la dépendance au physique est différente en esport).
- Tutorat sous conditions (moins de 24 ans, moins de 100 matchs, influence de la hiérarchie, liens sociaux)[^21] → transposable en « années de carrière pro » et « nombre de matchs officiels » (estimation).
- Traits = **fréquence** d'une action, attribut = **réussite**[^35] : bonne séparation pour un moteur de round (fréquence de peek agressif vs précision du duel).

**Vestiaire et consignes**
- Hiérarchie à 4 paliers et groupes sociaux (groupe central, deux secondaires, non affiliés)[^67][^63] : pour un roster CS de 5 titulaires et 1 ou 2 remplaçants, réduire à 3 paliers (leader ou IGL, cadres, recrues) et un ou deux groupes (estimation : un effectif de 6 à 8 personnes ne peut pas produire la granularité d'un effectif de 25).
- **Probabilité de suivre une consigne** : reprendre la décomposition FM27 en quatre composantes (compréhension, capacité, adhésion, information sur l'adversaire)[^12] et la notion de **complexité** (plafond haut mais apprentissage long)[^9], en ajoutant ce que FM ne fait pas : un refus ou une application partielle visible et un journal explicatif (exigence du brief).
- *Shouts* = effet sur l'état mental modulé par la personnalité ; *tweaks* = changements persistants jusqu'à annulation[^10][^34] → transposition directe en temps morts CS (discours) et consignes entre les rounds (estimation).
- **Rendre l'exécution visible** : les avis FM27 très lus reprochent des consignes ignorées, une compréhension tactique identique quel que soit l'âge et des *shouts* sans effet perçu[^75]. Une probabilité d'exécution non affichée passe pour de l'arbitraire : chaque refus doit être montré et expliqué, et l'expérience doit accélérer l'apprentissage d'un système (estimation : leçon tirée de ces avis).
- **Attributs du manager et du staff** : discipline (quelles plaintes remontent), motivation (causeries), gestion humaine (entretiens), détermination (demandes à la direction)[^71] ; dans le module CS, ce rôle d'autorité se partage entre manager, coach et IGL (estimation).

**Transferts et économie**
- IA de clubs fondée sur la **détection de déséquilibres** par rôle et style, PA privilégié pour les doublures, poids de l'expérience et du leadership[^28][^27] : base du remplacement en cascade.
- Agents (ton de l'approche, demandes comprenant clause libératoire et durée) et **intermédiaires** (commission plafonnée à 10 %, ultimatum d'un mois)[^29] ; pourcentages à la revente qui renchérissent la demande[^27] ; Deadline Day avec horloge ralentie[^22].
- Budget unique réparti par **curseur** transferts / salaires[^30] ; garde-fous de type fair-play financier ou Squad Cost Ratio[^28][^7] à transposer en règles par ère (estimation : les règles de plafond salarial n'existent pas en esport, mais la faillite d'organisation, si).
- Hygiène d'effectif : 3-4 joueurs clés, 4 stars au plus dans un effectif de football[^36] → en CS, une star par équipe et un IGL (estimation à calibrer sur l'histoire).

**Temps et interface**
- Préréglages de **Continue Flow** (peu, moyen, beaucoup d'interruptions, ou réglage fin)[^7] et rapports mensuels[^8].
- Ne jamais régresser sur l'ergonomie PC : raccourcis remappables, marque-pages, densité réglable, messages actionnables, offres groupées[^6] ; FM26 montre qu'une interface jugée régressive, cumulée aux bugs et aux fonctionnalités manquantes, peut faire tomber un jeu profond à 38 % d'avis positifs[^3][^48][^47].
- Séparer strictement simulation et présentation, comme SI le fait sous Unity[^1].
- **Le lancement compte double** : FM26 a reçu 47 % de tous ses avis Steam la semaine de sa sortie, à 23 % de positifs ; un an plus tard, le cumul reste à 35 % alors que les deux derniers mois sont à 66 %[^69]. Toute version publique doit être complète et stable dès le premier jour (estimation : leçon tirée des chiffres).
- **Présentation pilotée par l'enjeu** : faits marquants plus nombreux dans les matchs disputés (FM26)[^44], cinématiques et foules qui varient avec l'importance du match et l'ancienneté du manager (FM27)[^73] → en CS, l'habillage (public, intro, commentaires) doit croître avec l'ère et l'enjeu du match (estimation).

## Questions ouvertes

- Noms exacts des paliers de hiérarchie et règles d'accès dans FM26/27 : la source lisible la plus précise est un extrait de recherche du manuel officiel (page en HTTP 403).
- Liste complète des promesses (temps de jeu, recrutement, installations…), délais et conséquences chiffrées d'une promesse rompue dans FM26/27 : seule la promesse « tremplin » de FM27 est documentée par nos sources.
- Liste complète des clauses de contrat dans FM26/27 (prolongation optionnelle, hausse annuelle, clause de relégation, prime de fidélité…) : non trouvée dans les sources lisibles.
- Noms et contenu des modes de faits marquants (FM26/27) et durée réelle d'un match simulé à l'écran.
- Pondération des attributs dans le calcul du CA selon le poste : le guide de CAE renvoie à un graphique et à un calculateur que notre outil n'a pas pu lire ; validité pour FM26/27 inconnue ; désaccord entre CAE et BTFM sur la place des attributs cachés et de la forme.
- Règles du Squad Cost Ratio de FM27 : ratio, seuils et sanctions non détaillés par FM Scout au 21/10/2026.
- Histogramme Steam : ses totaux incluent-ils des avis exclus du score affiché (clés obtenues hors Steam, avis jugés hors sujet) ?
- Composantes et seuils de la confiance du board, règles de licenciement.
- Mécanique des conférences de presse FM26/27 (types de questions, tons disponibles, effets chiffrés).
- Échelle et effet numérique de la Tactical Effectiveness et de la Tactical Complexity (aucune formule publiée).
- Attributs de staff de FM26/27 (Authority, Motivating…) : définitions officielles, et sort de Man Management, Working with Youngsters et Judging Ability/Potential, encore cités par un guide écrit avant la sortie de FM26.
- Seuils de personnalité et styles médiatiques : origine communautaire (mai 2022), règle de priorité entre plages qui se recoupent, validité pour FM26/27.
- Pics d'âge par poste dans FM26/27 (source : astuces FM23).
- Licences d'équipes perdues dans FM27 (mention de The Games Machine).
- Écarts de chiffres : football féminin FM26 (34 000 / 35 000 / 36 000) ; OpenCritic FM27 (81 et 83 % lors de notre lecture, 82 et 64 % dans un extrait antérieur)[^68] ; Steam FM27 (83 % en anglais vs 87 % selon iXBT).
- Raison du retrait des anciennes éditions de Steam (licences ? fin de support ?) : non documentée.
- Temps de calcul d'une saison selon la taille de la base : seul l'indicateur « Estimated Game Speed » est documenté.

## Sources

[^1]: Football Manager 26 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_26 — consulté le 2026-11-27
[^2]: Football Manager (série) — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager — consulté le 2026-11-27
[^3]: Football Manager 26 — page Steam — https://store.steampowered.com/app/3551340/ — consulté le 2026-11-27
[^4]: Football Manager 27 — page Steam — https://store.steampowered.com/app/4530370/ — consulté le 2026-11-27
[^5]: In Possession, Out of Possession: FM26's New Tactical Evolution (officiel) — https://www.footballmanager.com/fm26/features/possession-out-possession-fm26s-new-tactical-evolution — consulté le 2026-11-27
[^6]: FM27: Clearer Interface & Smoother Navigation (officiel) — https://www.footballmanager.com/fm27/features/fm27-clearer-interface-smoother-navigation — consulté le 2026-11-27
[^7]: FM27: A Deeper, More Immersive Football World (officiel) — https://www.footballmanager.com/fm27/features/deeper-more-immersive-world — consulté le 2026-11-27
[^8]: FM27: 2D Match Engine, In-Game Editor and Deeper World Upgrades (officiel) — https://footballmanager.com/fm27/features/fm27-2d-match-engine-game-editor-and-deeper-world-upgrades — consulté le 2026-11-27
[^9]: FM27: Own Your Tactical Vision — Training & Tactical Effectiveness (officiel) — https://www.footballmanager.com/fm27/features/fm27-training-and-tactical-effectiveness — consulté le 2026-11-27
[^10]: FM27: Take Control From The Touchline — Tactical Tweaks & Match Engine (officiel) — https://www.footballmanager.com/fm27/features/fm27-tactical-tweaks-and-match-engine-upgrades — consulté le 2026-11-27
[^11]: FM27: Greater Individual Expression — création du manager et accessibilité (officiel) — https://www.footballmanager.com/fm27/features/fm27-more-personal-accessible-and-yours — consulté le 2026-11-27
[^12]: Tactical Effectiveness: Understanding FM27's Key New Feature (The Dugout, FM Stag, 06.11.26) — https://www.footballmanager.com/the-dugout/tactical-effectiveness-understanding-fm27s-key-new-feature — consulté le 2026-11-27
[^13]: Top Tips for Starting Your First FM27 Save (The Dugout, 30.10.26) — https://www.footballmanager.com/the-dugout/top-tips-starting-your-first-fm27-save — consulté le 2026-11-27
[^14]: Maximising Your First Hours on FM27 (The Dugout, Paul Madden, 29.10.26) — https://www.footballmanager.com/the-dugout/maximising-your-first-hours-fm27 — consulté le 2026-11-27
[^15]: FM24 vs FM26: Complete Comparison Guide (FM Scout, Stam, 05/10/2025) — https://www.fmscout.com/a-fm24-vs-fm26-comparison-guide.html — consulté le 2026-11-27
[^16]: FM26 Beginner's Guide: Tips for New Players (FM Scout, Stam, 13/10/2025) — https://www.fmscout.com/a-beginners-guide-to-football-manager-2026.html — consulté le 2026-11-27
[^17]: Guide to Player Personalities on Football Manager (FM Scout, BTFM, mis à jour le 25/05/2022) — https://www.fmscout.com/a-guide-to-player-personalities-football-manager.html — consulté le 2026-11-27
[^18]: Football Manager Current and Potential Ability Guide (FM Scout, BTFM, 22/10/2019) — https://www.fmscout.com/a-football-manager-current-and-potential-ability-guide.html — consulté le 2026-11-27
[^19]: Football Manager 2026 Negative PA Talents (FM Scout, Stam, 29/10/2025) — https://www.fmscout.com/a-football-manager-2026-negative-pa-talents.html — consulté le 2026-11-27
[^20]: Football Manager 2023 Hints and Tips, interface (FM Scout, 26/05/2023) — https://www.fmscout.com/a-football-manager-2023-hints-and-tips.html — consulté le 2026-11-27
[^21]: Football Manager 2023 Hints and Tips, astuces générales (FM Scout) — https://www.fmscout.com/a-football-manager-2023-hints-and-tips.html?pg=1 — consulté le 2026-11-27
[^22]: Football Manager 2023 Hints and Tips, transferts (FM Scout) — https://www.fmscout.com/a-football-manager-2023-hints-and-tips.html?pg=2 — consulté le 2026-11-27
[^23]: Football Manager 2023 Hints and Tips, adjoint, entraînement, scouting (FM Scout) — https://www.fmscout.com/a-football-manager-2023-hints-and-tips.html?pg=3 — consulté le 2026-11-27
[^24]: Football Manager 2023 Hints and Tips, match (FM Scout) — https://www.fmscout.com/a-football-manager-2023-hints-and-tips.html?pg=4 — consulté le 2026-11-27
[^25]: Football Manager 2023 Hints and Tips, divers (FM Scout) — https://www.fmscout.com/a-football-manager-2023-hints-and-tips.html?pg=5 — consulté le 2026-11-27
[^26]: Morale and Relationships in Football Manager (FM Scout, BTFM, 25/05/2022) — https://www.fmscout.com/a-morale-and-relationships-in-football-manager.html — consulté le 2026-11-27
[^27]: FM27 Transfers: What's New and How It Works (FM Scout, Stam, 21/10/2026) — https://www.fmscout.com/a-fm27-transfers.html — consulté le 2026-11-27
[^28]: FM24 Smarter Transfers & Finance (FM Scout, Stam, 20/09/2023) — https://www.fmscout.com/a-fm24-new-transfer-and-finance-systems.html — consulté le 2026-11-27
[^29]: Offloading Players Changed in FM24 (FM Scout, Stam, 22/09/2023) — https://www.fmscout.com/a-fm24-offloading-players.html — consulté le 2026-11-27
[^30]: FM27 Starting Transfer and Wage Budgets (FM Scout, Stam, 01/11/2026) — https://www.fmscout.com/a-fm27-starting-transfer-and-wage-budgets.html — consulté le 2026-11-27
[^31]: FM26 Coach Rating Calculator (FM Scout) — https://www.fmscout.com/f-fm26-coach-rating-calculator.html — consulté le 2026-11-27
[^32]: Back to Football Manager Basics 02 — Backroom Staff (FM Scout, 28/11/2017) — https://www.fmscout.com/a-back-to-basics-02-backroom-staff.html — consulté le 2026-11-27
[^33]: Back to Football Manager Basics 01 — Getting Started (FM Scout, 17/11/2017) — https://www.fmscout.com/a-back-to-basics-01-getting-started.html — consulté le 2026-11-27
[^34]: FM27 Match Engine Explained (FM Scout, Stam, 09/10/2026) — https://www.fmscout.com/a-fm27-match-engine.html — consulté le 2026-11-27
[^35]: Football Manager Player Traits: The Ultimate Guide (FM Scout, mis à jour le 22/11/2026) — https://www.fmscout.com/a-player-traits-guide.html — consulté le 2026-11-27
[^36]: How to avoid getting into heavy debt (FM Scout, 12/11/2023) — https://www.fmscout.com/a-how-to-avoid-getting-into-heavy-debt.html — consulté le 2026-11-27
[^37]: How to approach a match from start to finish on Football Manager (FM Scout, 11/06/2020) — https://www.fmscout.com/a-how-to-approach-a-match-on-football-manager.html — consulté le 2026-11-27
[^38]: FM26 Team Instructions (Guide to Football) — https://fm.guidetofootball.com/fm26/instructions/team/ — consulté le 2026-11-27
[^39]: FM26 Roles (Guide to Football) — https://fm.guidetofootball.com/fm26/roles/ — consulté le 2026-11-27
[^40]: FM26 Instructions, index (Guide to Football) — https://fm.guidetofootball.com/fm26/instructions/ — consulté le 2026-11-27
[^41]: Football Manager Guide to Hidden Attributes (Passion4FM, 10/09/2024) — https://www.passion4fm.com/?p=14158 — consulté le 2026-11-27
[^42]: Football Manager 27 Attributes (FIFPlay) — https://www.fifplay.com/football-manager-27-attributes/ — consulté le 2026-11-27
[^43]: The Definitive Guide to Current Ability in Football Manager (FM Scout, CAE, mis à jour le 05/01/2021) — https://www.fmscout.com/a-guide-to-current-ability-in-football-manager.html — consulté le 2026-11-27
[^44]: Football Manager 26: What's New, What's Changed (GamingBolt, Stuart Glover, 29/10/2025) — https://gamingbolt.com/football-manager-26-whats-new-whats-changed-and-what-to-expect — consulté le 2026-11-27
[^45]: The verdict's out on Football Manager 26 (Planet Football, Nestor Watach, 06/11/2025) — https://www.planetfootball.com/latest/football-manager-26-reviews-verdict-critics — consulté le 2026-11-27
[^46]: Despite 2-Year Wait, FM26 Is One Of Steam's Worst Reviewed Games (OpenCritic / TheGamer, Jack Coleman, 05/11/2025) — https://opencritic.com/news/23225/despite-2-year-wait-football-manager-26-is-one-of-steams-worst-reviewed-games — consulté le 2026-11-27
[^47]: Football Manager 26 review (TechRadar, Ford James, 12/11/2025) — https://www.techradar.com/gaming/football-manager-26-review — consulté le 2026-11-27
[^48]: Football Manager 26 Given a Red Card on PC (Push Square, Sammy Barker, 06/11/2025) — https://www.pushsquare.com/news/2025/11/football-manager-26-given-a-red-card-on-pc-for-putting-ps5-players-first — consulté le 2026-11-27
[^49]: FM26 Instantly Became One of the Top 10 Worst Games on Steam, Receiving 82% Negative Reviews (iXBT) — https://ixbt.games/en/news/2025/11/05/football-manager-26-momentalno-popala-v-top-10-xudsix-igr-v-steam-poluciv-82-otricatelnyx-otzyvo.html — consulté le 2026-11-27 (extrait de recherche)
[^50]: Football Manager 27 (OpenCritic) — https://opencritic.com/game/21676/view — consulté le 2026-11-27
[^51]: Football Manager 27 redeems itself after the failure of the previous installment (iXBT, 13/11/2026) — https://ixbt.games/en/news/2026/11/13/football-manager-27-reabilitirovalas-posle-provala-prosloi-casti-igroki-dovolny.amp.html — consulté le 2026-11-27
[^52]: FM24 players are concerned about attributes not mattering enough (TechRadar, Catherine Lewis, 02/01/2024) — https://www.techradar.com/gaming/consoles-pc/football-manager-2024-players-are-concerned-about-attributes-not-mattering-enough-saying-it-makes-the-game-a-joke — consulté le 2026-11-27
[^53]: Football Manager 2024 — page Steam — https://store.steampowered.com/app/2252570/ — consulté le 2026-11-27
[^54]: Football Manager 2021 — page Steam — https://store.steampowered.com/app/1263850/ — consulté le 2026-11-27
[^55]: Football Manager 2020 — page Steam — https://store.steampowered.com/app/1100600/ — consulté le 2026-11-27
[^56]: Football Manager 2019 — page Steam — https://store.steampowered.com/app/872790/ — consulté le 2026-11-27
[^57]: Football Manager 2018 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_2018 — consulté le 2026-11-27
[^58]: Football Manager 2022 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_2022 — consulté le 2026-11-27
[^59]: Football Manager 2023 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_2023 — consulté le 2026-11-27
[^60]: Football Manager 2024 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_2024 — consulté le 2026-11-27
[^61]: Football Manager 2020 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_2020 — consulté le 2026-11-27
[^62]: 4 essential Football Manager 2018 tips (FourFourTwo, Fraser Gilbert, 13/11/2017) — https://www.fourfourtwo.com/features/4-essential-football-manager-2018-tips-will-make-you-a-better-player — consulté le 2026-11-27
[^63]: Guide de la dynamique de vestiaire FM2018 (The Set Pieces, Oli Young-Myles, déc. 2017 environ) — https://thesetpieces.com/?p=19246 — consulté le 2026-11-27
[^64]: Football Manager 18's New Dynamics System Explained (Gamer Matters, Amirul Ashraf, 10/10/2017) — https://gamermatters.com/football-manager-18s-new-dynamics-system-explained/ — consulté le 2026-11-27
[^65]: Creating the 'Football Manager' of Esports: Esports Manager 2026 (Inven Global, Byungho Kim, 11/07/2026) — https://www.invenglobal.com/articles/23674/creating-the-football-manager-of-esports-esports-manager-2026 — consulté le 2026-11-27
[^66]: Football Manager Abbreviations and Terminology (FM Scout) — https://www.fmscout.com/a-football-manager-abbreviations-and-terminology.html — consulté le 2026-11-27
[^67]: Manuel officiel SI, FM2021 — Squad and Team Report / Dynamics (page en HTTP 403, fait lu dans l'extrait) — https://community.sports-interactive.com/manual/football-manager-2021/your-squad-team-report-and-dynamics-r766 — consulté le 2026-11-27 (extrait de recherche)
[^68]: Football Manager 27 — OpenCritic, valeur antérieure 82 / 64 % — https://opencritic.com/game/21676/view — consulté le 2026-11-27 (extrait de recherche)
[^69]: Football Manager 26 — histogramme public des évaluations Steam (JSON, toutes langues, cumuls hebdomadaires) — https://store.steampowered.com/appreviewhistogram/3551340?l=english&review_score_preference=0 — consulté le 2026-11-27
[^70]: Football Manager 27 — histogramme public des évaluations Steam (JSON, toutes langues, cumuls hebdomadaires) — https://store.steampowered.com/appreviewhistogram/4530370?l=english&review_score_preference=0 — consulté le 2026-11-27
[^71]: Managerial Attributes Guide for Football Manager (FM Scout, BTFM, 25/01/2021, écrit pour FM21) — https://www.fmscout.com/a-guide-to-managerial-attributes-in-football-manager.html — consulté le 2026-11-27
[^72]: Absolute Best Coaches in FM27 (FM Scout, Stam, 06/11/2026) — https://www.fmscout.com/a-football-manager-2027-best-coaches.html — consulté le 2026-11-27
[^73]: FM27: The Spectacle of Match Day (officiel) — https://www.footballmanager.com/fm27/features/fm27-elevated-match-day-atmosphere — consulté le 2026-11-27
[^74]: Football Manager 26 — dix avis négatifs en anglais les plus utiles (Steam Community) — https://steamcommunity.com/app/3551340/homecontent/?userreviewsoffset=0&p=1&numperpage=10&browsefilter=toprated&appid=3551340&appHubSubSection=17&l=english&filterLanguage=english&searchText=&maxInappropriateScore=100 — consulté le 2026-11-27
[^75]: Football Manager 27 — dix avis en anglais les plus utiles (Steam Community) — https://steamcommunity.com/app/4530370/homecontent/?userreviewsoffset=0&p=1&numperpage=10&browsefilter=toprated&appid=4530370&appHubSubSection=10&l=english&filterLanguage=english&searchText=&maxInappropriateScore=100 — consulté le 2026-11-27
