# Managers esport existants — concurrents et leçons

*Recherche Phase 1.1, rédigée le 2026-11-27. Priorité : Esports Manager 2026 (Neurona Games / indie.io, Steam 2749950) et ShotCaller 26 (Specific Impulse, Steam 1878980), puis revue plus brève des autres managers esport. Les prix sont ceux affichés par Steam lors de la consultation (EUR, région de consultation, novembre 2026) sauf mention contraire.*

---

## 0. Méthode et limites de collecte

- **Sources** : pages Steam des jeux, flux RSS d'actualités Steam (notes de patch), pages publiques d'avis de la communauté Steam, communiqués, tests critiques, OpenCritic. Aucune page Liquipedia ou HLTV n'a été utilisée.
- **Avis Steam** : l'endpoint JSON `appreviews` renvoyait, via notre outil de lecture, la page d'accueil du magasin au lieu des données. Nous avons donc lu quatre listes publiques de 10 avis chacune sur Steam Community : les avis négatifs les plus utiles (toutes langues), les positifs les plus utiles (toutes langues), les plus utiles en anglais et les plus récents, soit **40 avis**. Les décomptes de thèmes ci-dessous portent sur ces listes de 10 et ne sont pas statistiquement représentatifs (estimation : un échantillon de 40 avis choisis par « utilité » surreprésente les avis longs et argumentés).
- **Avis non recopiés** : les exemples sont des reformulations courtes.

---

## 1. Esports Manager 2026 (Neurona Games, édité par indie.io)

### 1.1 Fiche d'identité

| Champ | Donnée |
|---|---|
| Développeur | Neurona Games, fondé en 2019 par Andrii Chupyr et Bohdan Buiak ; communiqué de lancement daté de Cracovie (Pologne)[^5] |
| Historique | Développement commencé en 2019 sous le titre « Esports Manager: MOBA », projet abandonné puis réorienté vers Counter-Strike[^3] |
| Éditeur | indie.io[^1] |
| Sortie | 6 juillet 2026 sur PC (Steam et boutique indie.io)[^5][^6] ; 7 juillet en heure japonaise[^4] |
| Démo | Première démo au Steam Sports Fest de décembre 2025[^6] ; démo de décembre 2025 avec des équipes sud-américaines[^11] |
| Prix | 19,99 $ (2026), -20 % au lancement[^5] ; 18,99 € sur Steam, à -40 % jusqu'au 5 décembre 2026[^1][^2] |
| Plateformes | Windows ; macOS ajouté par le patch 1.1.2 (29/08/2026) ; portages mobile et Steam Deck annoncés en chantier (septembre 2026)[^12] |
| Langues | Interface en 11 langues, dont le français[^1] ; Inven note l'absence du coréen[^3] |
| Intérêt avant sortie | Plus de 180 000 ajouts en liste de souhaits[^5] |
| Pic de joueurs | Environ 5 000 joueurs simultanés au lancement (SteamDB cité par Automaton)[^4] |
| IA générative | Visages des joueurs et logos in-game générés par IA, selon la déclaration Steam[^1] |
| Modèle économique | Achat unique ; mode solo uniquement ; succès Steam, Steam Cloud[^1][^10] |

Le directeur produit Andrii Chupyr résume l'intention ainsi : « Every system in this game exists because the real world of esports demanded it. »[^5]

### 1.2 Contenu : équipes, joueurs, licences, données

- **Volume** : plus de 325 organisations réelles selon le communiqué[^5] ; plus de 325 équipes et plus de 1 900 joueurs réels selon le site officiel cité par Automaton[^4].
- **Organisations citées** : Eternal Fire, Copenhagen Wolves, Passion UA, m80, GamerLegion, NiP (communiqué)[^5] ; FaZe Clan, NAVI, GamerLegion, Eternal Fire, Copenhagen Wolves, Heroic, Fnatic dans les captures (Inven)[^3] ; Team Vitality reprenable (Automaton)[^4].
- **Personnes réelles** : joueurs comme ZywOo (Mathieu Herbaut) et s1mple (Oleksandr Kostyliev) ; l'animateur James Banks, le commentateur Ne0kai, l'entraîneur BIT ; les casters Affinity et Boggs prêtent leur voix aux lignes de commentaire[^3]. La démo de décembre 2025 proposait Pain Gaming Academy, 9z, Kru Esports et Bestia, avec des joueurs comme JonY BoY et Noktse ; des équipes sans licence (T1, KOI) en étaient absentes[^11].
- **Base modifiable** : le joueur gère sa propre base (joueurs, équipes, sponsors, tournois, staff) et peut par exemple recréer des effectifs de 2016 ou organiser un Major dans sa ville[^5] ; une base communautaire permet d'aligner les effectifs sur la scène réelle[^3] ; le Steam Workshop (août 2026) accepte images, tactiques et bases[^12]. La grande mise à jour d'août indique qu'une base de joueurs « placeholder » est désormais fournie et recommande les bases communautaires[^12] (portée exacte non documentée, voir Questions ouvertes).
- **Cartes** : les sept cartes de l'Active Duty au lancement, Dust 2, Mirage, Inferno, Nuke, Overpass, Ancient et Anubis[^3], plus Cache ajoutée en août 2026 avec des tactiques par défaut[^12].
- **Démarrage** : création du manager (aptitudes, apparence), reprise d'une équipe existante ou création d'une structure (logo, couleurs)[^4] ; depuis la 1.1.4 (11/10/2026), choix de l'année de départ entre 1970 et 2026[^12] (bac à sable : le brief situe le premier Counter-Strike en 1999).

### 1.3 Systèmes de management

- **Interface** : menus Squad, Staff, Training, Tactics, Scouting, Transfers, Tournaments, Finance alignés à gauche, dans une disposition proche de Football Manager, avec un tutoriel[^3] ; glossaire in-game de 124 articles depuis la 1.1.4[^12].
- **Entraînement** : quatre sous-onglets (Coach, Map Practice, Psychologist, Physiotherapist), un pourcentage de « readiness » par joueur, un entraînement de cartes ciblé sur les prochains adversaires ; les stats d'après-match (kills, morts, assists, % de headshots, dégâts, MVP) alimentent le cycle suivant[^3] ; plannings hebdomadaires mêlant compétences et bien-être, séances de psychologie et de cohésion[^1][^10].
- **Transferts et contrats** : achat, vente, prêt ; montants, durées et conditions, avec les conseils des recruteurs et du directeur financier[^3]. Les patchs ont ajouté : interdiction de renégocier raccourcie, blocage de six mois des nouvelles recrues, expiration des offres, prêts refondus (août)[^12] ; rééquilibrage des prix du milieu de marché, des stars sous-payées qui exigent au moins 60 % de leur valeur, une IA qui signe plus de jeunes libres et repère les joueurs surpayés (1.1.3)[^12] ; plus aucun intérêt de l'IA pour un joueur affiché à plus de 2,5 fois sa valeur (1.1.2)[^12] ; gel des transferts avant un Major (1.1.1)[^12] ; rachats de roster (1.1.4)[^12]. Des promesses aux joueurs existent (correctif en 1.1.4.1)[^12].
- **Académie** : gérée par le joueur avec ses recrutements, promotions et budget (août), budget séparé depuis la 1.1.4[^12].
- **Staff et dialogues** : analystes, coachs, managers juniors, spécialistes médias[^1] ; le staff envoie des messages sur des décisions (logement, répartition du budget) auxquels on répond par choix multiples ; le studio annonçait des centaines d'interactions et 50 scénarios de discussion uniques[^3].
- **Sponsors** : contrats indexés sur des statistiques en jeu (kills, headshots, poses et désamorçages de bombe)[^3], ou sur des objectifs comme les assists et les parcours en playoffs[^8].
- **Opérations** : achats de fournitures, réservation des voyages pour les tournois[^3], bootcamps[^8], merchandising et questions juridiques[^4].
- **Compétitions** : calendrier menant à un objectif de « Grand Slam »[^1] ; ajouts d'août : gestion du map pool, double élimination et phases de groupes, tournois Tier 3 et Tier 4, onglet statistiques, récompenses, avantage du terrain en LAN, refonte du classement « ERS » du jeu, palmarès sur les profils[^12] ; groupes GSL en Bo3 (1.1.1)[^12] ; nouveau classement mondial, salle des trophées, revenus des autocollants des Majors, veto selon l'identité du club (1.1.4)[^12]. Pas de mode histoire ni d'écran de fin[^1].

### 1.4 Vue de match et moteur de round

- **Représentation** : vue 2D de dessus, joueurs pilotés par l'IA, tableau des scores, économie et fil des kills en direct[^3] ; fusillades, équipement, déplacements et fumigènes visibles ; veto des cartes ; rounds de 2 minutes ; victoire au premier à 13 rounds[^4].
- **Contrôle** : entre les rounds, stratégie d'achat (full buy, eco) et consignes tactiques, temps morts[^4] ; ordres du type rush A, tenir B, disputer le mid, eco ; système tactique automatique pour qui ne veut pas tout piloter[^3].
- **Tactiques** : stratégies nommées par carte et par côté, avec stratégie d'achat, positions de départ individuelles et règles de timing pour le début, le milieu et la fin de round par pas de 30 ou 60 secondes[^3] ; désignation d'un porteur de C4 (1.1.2) ; éditeur de positions personnalisées (1.1.3.1)[^12].
- **Évolution du moteur** (notes de patch)[^12] : refonte visuelle des cartes, caméra à la souris, cônes de vision, nouveaux trajets, traceurs et flashbangs, logique d'achat et pénétration des armures revues (août) ; défuses et retakes corrigés (1.1.1) ; économie de l'AWP (achat seulement si le kit complet est payable, sinon don d'un coéquipier, 1.1.2) ; champ de vision de 106°, option de brouillard de guerre, journal de chaque round, pénalité de précision en mouvement, nouveau peek pour les meilleurs riflers, biais de côté par carte tirés de données de tournois, partage de grenades à l'achat, et ouverture en « 3D sim » des matchs des autres clubs (1.1.3) ; fenêtre de stats, frise de lecture, radar de bombe, moins de tirs à travers les murs, meilleurs retakes et trajets (1.1.3.1) ; replays sauvegardables et partageables (1.1.4).
- **Critiques à la sortie** : peu de moments dignes d'être regardés, pas de faits marquants ni de replays, matchs répétitifs ; bots qui quittent un site déjà pris, abandonnent des rounds ou ignorent un désamorçage (Inven)[^3] ; bots qui marchent dans leurs propres grenades, défenseurs qui ne reprennent pas un site en surnombre, rushs solitaires ; les développeurs promettaient un correctif dès le lendemain (Automaton)[^4]. Un premier patch de plus de 25 correctifs arrive un jour après la sortie[^3].

### 1.5 Suivi post-lancement

| Date (2026) | Version | Contenu marquant[^12] |
|---|---|---|
| 7 juillet | 1er patch | Plus de 25 correctifs[^3] |
| 21 août | Major August Update | Cache, Workshop, académie, refonte des cartes et de la vision, Tier 3/4, double élimination, refonte ERS, monde IA qui évolue, retraites, base par défaut mise à jour et base de joueurs « placeholder » |
| 26 août | 1.1.1 | Défuses et retakes, armures, GSL en Bo3, gel des transferts avant les Majors |
| 29 août | 1.1.2 | macOS, porteur de C4, forme (les méformes guérissent environ trois fois plus vite), AWP, seuil de 2,5 fois la valeur |
| 4 sept. | 1.1.3 | Vision 106°, brouillard de guerre, journal de match, veto enregistré (jusqu'à 3 cartes toujours bannies, 2 toujours choisies), règles de transfert, académie, feuille de route vers mobile et Steam Deck |
| 11 sept. | 1.1.3.1 | Fenêtre de stats, frise de lecture, radar de bombe, IA des bots, éditeur de positions |
| 1er-8 oct. | Soldes d'automne | — |
| 11 oct. | 1.1.4 | Replays, éditeur de maillots, rachats de roster, salle des trophées, glossaire, autocollants des Majors, budget de l'académie, classement mondial, année de départ 1970-2026, emails refaits |
| 17 oct. | 1.1.4.1 | Lettre mensuelle de réputation, titres de réputation liés aux trophées, correctifs (molotovs, pauses, promesses, transferts pendant les tournois, règles d'effectif de l'IA, potentiel) |
| 23 nov. | — | Candidature aux Steam Awards (catégorie des jeux que l'on « gère » plutôt que l'on joue) |

### 1.6 Accueil critique

| Média | Note | Ce qui est salué | Ce qui est reproché |
|---|---|---|---|
| BuffGaming (14/07/2026) | 8/10[^7] | Authenticité des vraies organisations, décisions lourdes (contrats, rookie ou vétéran, bootcamp ou économies), coaching en direct avec temps morts menant à une remontée, scouting tenant compte de la forme, de la personnalité, de la motivation et de la chimie, sponsors à objectifs[^8] | Transferts discutables de l'IA, matchs aléatoires malgré un effectif supérieur, inter-saison répétitive, manque de mentorat, de personnalités fortes, de conflits internes, de pression médiatique[^8] |
| JsemGamer (08/08/2026) | 65 % (OpenCritic)[^7] | Boucle de gestion addictive, arbitrages de recrutement, progression d'un jeune, effet visible de l'entraînement de cartes, sponsors à objectifs, ajustements en match, menus logiques[^9] | IA de match illogique (site abandonné, bombe ignorée, rachats coûteux), rotations hors contexte, impossible de savoir ce qui a décidé un match, négociations réduites à des essais de prix, pas de chemin naturel pour monter depuis le bas, dialogues répétitifs où la réponse prudente gagne toujours, tutoriel qui ne relie pas les systèmes, commentaires répétitifs[^9] |
| Pragalicious (20/07/2026) | 7/10[^7] | Pour les fans de CS et d'esport | Pas encore au niveau de Football Manager[^7] |
| Thumb Culture | 4/5 (Gold)[^7] | Jeu adoré | Imparfait, ajouts de gameplay suggérés[^7] |
| Inven Global (11/07/2026) | sans note | Premier vrai manager CS depuis plus de dix ans selon l'auteur ; licences difficiles à obtenir | Module de dialogue moins signifiant que les interactions de FM, matchs peu spectaculaires, pas de tournois de bas niveau (une équipe neuve affronte d'emblée NAVI ou Heroic), peu de variance (aucune demande de transfert ni conflit en deux heures) ; recommandation prudente[^3] |
| Hotspawn, InsertCoins (cités par Inven) | — | — | Visages IA grossiers (Hotspawn) ; contenu généré qui nuit à l'authenticité d'un jeu à vraies équipes (InsertCoins)[^3] |
| DLCompare (07/07/2026) | sans note | Premiers avis largement positifs, net progrès depuis le playtest, économie, communication et transferts intéressants[^10] | — |
| Cultura Geek (démo, 09/12/2025) | sans note | Boucle de gestion fonctionnelle | Présentation brute, démo jugée précipitée[^11] |

### 1.7 Avis Steam : chiffres et tendances

**Chiffres**
- Au lancement : 240 avis, 80 % positifs, « très positives » (Automaton, 7 juillet)[^4] ; « plutôt positives » quelques jours plus tard (Inven, 11 juillet)[^3].
- Au 27/11/2026 : **70 % de 977 avis en anglais** sur toute la vie du jeu (« plutôt positives »), et **92 % de 798 avis sur les 30 derniers jours** (« très positives »)[^1][^2]. Un extrait de recherche de la page Steam donnait « plutôt positives » sur 1 964 avis, probablement toutes langues confondues[^17].

**Tendances par liste (10 avis par liste)**

| Liste | Composition | Thèmes et fréquences |
|---|---|---|
| Négatifs les plus utiles, toutes langues[^13] | 10 négatifs ; anglais 4, chinois 3, russe 2, espagnol 1 ; 1 à 60 h de jeu ; juillet à novembre | IA de round et réalisme 7/10 ; tactiques sans effet perceptible 6 ; résultats aléatoires ou prévisibles 6 ; transferts, contrats, salaires 5 ; économie, finances, sponsors 4 ; répétitivité 4 ; corvées de staff et d'interface 4 ; maladies et blessures 3 ; prix 2 ; fonctions manquantes (sauvegarde manuelle, partage de tactiques, simulation après le veto) 2 |
| Positifs les plus utiles, toutes langues[^14] | 10 positifs ; russe 5, anglais 3, chinois 1, turc 1 ; 7,5 à 138 h | Plaisir de fan de la scène pro et des vrais joueurs 4 ; récits émergents et humour 4 ; mais réserves sur la profondeur et la rejouabilité 5, le comportement en match (3 critiques, 3 notent des progrès), le staff superficiel 3, les transferts 3, l'art généré par IA 2 |
| Les plus utiles, en anglais[^15] | 4 positifs, 6 négatifs ; 0,6 à 111 h | IA de round 8/10 ; crédibilité de la simulation 4 ; transferts et négociations 4 ; progression trop facile 2 ; prix et attentes 2. Points forts cités : interface façon FM, calendrier des tournois, base personnalisable, potentiel du moteur, rythme des mises à jour |
| Les plus récents (26-27 nov.)[^16] | 9 positifs, 1 négatif ; 12 à 508 h | Amusant et reposant 4 ; apprendre à concevoir ses tactiques 1 ; inspiration 1 ; mises à jour saluées 1 ; critiques : répétitivité à base de clics 1, impression d'un jeu truqué 1 |

**Exemples reformulés**
- Un joueur de 42 h aime le son, l'interface et le concept, mais réclame une sauvegarde manuelle, un meilleur placement des bots et des négociations abouties ; il changerait d'avis si c'était corrigé[^15].
- Un fan de CS et de FM trouve certaines tactiques côté terroriste imbattables et la simulation rapide peu crédible, et demande un remboursement[^15].
- Un avis chinois signale qu'une équipe très bien notée perd en simulation rapide, ce qui oblige à jouer chaque match[^13].
- Un joueur russe de 138 h veut un rôle d'entry fragger, une circulation libre entre académie et équipe première, un directeur général dont les compétences progressent et des analystes utiles au-delà de l'avant-match[^14].
- Un avis de novembre (35 h) : le monde paraît vide après quelques saisons, le mercato manque de concurrence, le staff d'élite est trop facile à recruter, tous les joueurs finissent au maximum, l'argent ne compte plus[^15].
- Un avis espagnol pointe une synergie fondée sur la langue jugée irréaliste… tandis qu'un autre regrette l'absence de prise en compte de la langue et de la chimie : la mécanique divise[^13][^14].

### 1.8 Ce qu'Esports Manager 2026 nous apprend

1. **Le fantasme CS est porteur** : vrais joueurs, veto, appels d'achat et temps morts suffisent à créer l'attachement et un bon démarrage commercial (180 000 listes de souhaits, ~5 000 joueurs simultanés)[^5][^4].
2. **La crédibilité du moteur de round décide de l'avis** : l'IA de round est le premier motif de critique dans les trois listes d'avis utiles[^13][^14][^15], et l'essentiel des patchs de juillet à octobre porte sur elle[^12].
3. **Le joueur doit comprendre pourquoi il gagne ou perd** : absence de retour clair (JsemGamer) et matchs perçus comme aléatoires reviennent partout[^9][^13].
4. **La pyramide des compétitions est indispensable** : l'absence de tournois de bas niveau a été corrigée en août par des Tier 3 et Tier 4[^3][^12].
5. **La longévité exige de la variance humaine** : demandes de transferts, conflits, pression médiatique, mentorat manquent selon les tests et les avis[^3][^8][^15].
6. **Le suivi rapide paie** : dix publications majeures en trois mois et demi[^12], et un score récent nettement supérieur au score cumulé[^1] (estimation : la causalité entre patchs et remontée n'est pas établie, d'autres facteurs comme les soldes ont pu jouer).

---

## 2. ShotCaller 26 (Specific Impulse)

| Champ | Donnée |
|---|---|
| Développeur et éditeur | Specific Impulse ; franchise « ShotCaller » sur Steam[^18] |
| Statut | « Coming soon » en accès anticipé, date à annoncer ; aucun avis, aucune actualité publiée sur Steam au 27/11/2026[^18][^20] |
| Plan d'accès anticipé | Environ 12 mois, version complète visée en 2027 ; prix relevé progressivement pendant l'accès anticipé ; retours via Discord (canaux de test, sondages réguliers)[^18] |
| Manques déclarés | Art final des joueurs, équipes, marques et organisations ; scènes finales de la maison d'équipe, des voyages, de l'hôtel et de l'arène ; interactions finales, persistance du monde, succès et statistiques ; art temporaire[^18] |
| Plateformes | Windows, SteamOS / Linux ; minimum Ryzen série 3000, 8 Go de RAM, RTX 2060 ; recommandé Ryzen série 5000, 16 Go, RTX 3050[^18] |
| Langue | Anglais uniquement[^18] |
| Fonctions Steam | Solo, succès, Steam Workshop, achats intégrés (non expliqués), partage familial ; mods soumis via Discord[^18] |

**Concept et mécaniques annoncées**
- Manager inspiré de Counter-Strike : on démarre avec un roster de cinq joueurs et un compte vide, on construit une marque et une équipe jusqu'au sommet, on gagne des trophées, on séduit des sponsors et l'on gère cinq personnalités dont le moral et la forme réagissent à nos décisions[^18].
- **Maison d'équipe en 3D** servant de hub : roster, résultats, messagerie, vitrines de merchandising[^18] ; signature et développement de joueurs, négociation de sponsors, conception de produits dérivés[^19].
- **Boîte de réception centrale** : invitations aux tournois, offres de sponsors, demandes de presse, logistique de voyage, alertes du coach ; nos réponses modifient les relations avec marques, organisations et tournois[^18].
- **Modèle d'IA local** qui anime équipes, joueurs, marques et sponsors : les personnages parlent, négocient et réagissent dans leur rôle ; tout tourne sur la machine du joueur sans envoi de données, activé par défaut, remplaçable par des réponses préécrites[^18].
- **Jour de match** : seule la description courte parle de « faire les appels » ; la vue de match n'est pas décrite, et les étiquettes Turn-Based Tactics, Real Time Tactics, First-Person, 2D ou 3D sont ajoutées par les utilisateurs, donc non confirmées[^18].
- Contenu mature déclaré : armes, fusillades, explosions, mort[^18].

**Ce que ShotCaller 26 nous apprend**
- La **messagerie comme cœur narratif** (relations avec marques et tournois) rejoint l'inbox de FM et le choix de SI d'un courriel « sur ordinateur portable » plutôt qu'une messagerie instantanée[^3].
- Les **dialogues générés** par un modèle local sont une piste de différenciation, mais le studio les rend désactivables : le jeu doit rester jouable avec des réponses écrites (estimation : un modèle génératif est difficile à concilier avec une simulation déterministe et seedée comme celle du brief, et sa configuration minimale élevée, RTX 2060, en découle probablement).
- Peu de faits vérifiables : ShotCaller 26 est à surveiller, pas encore à étudier.

---

## 3. Autres managers esport

Le site Nodal recense 57 jeux proches de ShotCaller 26, dont une vingtaine de managers esport[^19]. Automaton note que la plupart des managers esport antérieurs portaient sur des MOBA, comme Teamfight Manager 2[^4] ; Inven voit en Esports Manager 2026 le premier vrai manager CS depuis plus de dix ans[^3].

### 3.1 La vague « tactical FPS » de 2025-2027

| Jeu (Steam) | Studio | Sortie / statut | Vue et contrôle du match | Contenu et systèmes notables | Avis Steam | IA générative déclarée |
|---|---|---|---|---|---|---|
| CS Manager (3418500) | Crumana | 6 août 2026 ; 24,49 € | Temps morts et consignes en temps réel ; choix de l'IGL et du sniper ; rythme ; plan d'attaque et de défense par site | 140+ équipes de l'élite à l'amateur ; création de structure ; attentes du propriétaire ; cohésion selon personnalités, langues parlées, voyages et calendrier ; 8 cartes | 83 % de 102 (très positives)[^23] | Non mentionnée |
| FRAGLINE: Esports Manager (4923480) | HARB Studios | Accès anticipé 26 août, 1.0 le 1er nov. 2026 ; 14,99 € | Radar 2D ou résolution rapide qui lit quand même les tactiques ; mouvements, positions et utilitaires dessinés ; 12 curseurs tactiques ; taux de victoire par tactique | Budget unique partagé salaires / transferts en plafonds stricts ; registre comptable et autonomie de trésorerie ; scouting avec brouillard ; contrats à 24 clauses ; IA qui fait des offres pour vos joueurs ; pré-contrats ; potentiel caché ; chimie par nationalité et langue ; portail d'actualités ; 1 200 clubs générés, 53 nationalités | 75 % de 32 ; 60 % de 15 récents[^35] | 145 illustrations d'actualités, sans personnes[^35] |
| Headshot Manager (5068500) | Shrouded Pharaoh Games | 19 oct. 2026 ; 20,49 € | Scène 3D façon broadcast ; horloge figée entre les rounds pour décider achats, tactique et prise de risque ; adjoint dont on peut ignorer les conseils | Veto avec maîtrise des cartes publique ; pistol, force, eco ; 7 cartes originales ; contrats, moral, ego, loyauté, forme ; qualifications, invitationals, Tier 1 et Major de mi-saison ; rédaction d'actualités générée ; données modifiables | 1 avis[^36] | Portraits et logos[^36] |
| Esports Manager: FPS (4326170) | Delta Inc. | Accès anticipé 23 oct. 2026 ; 9,75 € | Radar en direct avec lignes de vue, fumigènes et flashs ; playbook nommé par carte et par achat ; temps morts après une série de rounds perdus ; probabilité de victoire mise à jour pendant la préparation | Mode Draft Cup ; traits de personnalité ; forme, moral et chimie hebdomadaires ; académie, installations ; tout est fictif, sans affiliation à Valve | 1 avis[^25] | Hors gameplay uniquement[^25] |
| Rush B: Esports Manager (4417410) | Lazy Penguin Studios | 2027 | Radar 2D ; réactions selon attributs, personnalité, moral et pression ; appels en direct ; préparation du veto ; rapports (efficacité tactique, économie, contrôle de carte) | 24 attributs, 20 modificateurs de personnalité ; joueurs fictifs | —[^24] | Portraits des joueurs générés, aide à la traduction[^24] |
| IGL: In Game Leader (4746870) | CleverByte Games | À venir | 3D en temps réel ; éditeur de stratégies 3D (fumigènes, flashs, grenades, points de passage) et livre de stratégies ; classé en ligne, spectateur, caméra broadcast, carrière hors ligne | 28 attributs, relation d'équipe, momentum ; achats par joueur ; marché avec négociation, y compris entre joueurs en ligne | —[^26] | Traductions initiales relues[^26] |
| FPS Pro Team Manager (2767860) | Lo² | 2026 prévu, playtest ouvert, gratuit | Choix d'achat, force-buy ou save ; tactiques de round préfaites ou maison ; éditeur de déplacements et de grenades | Tournois du LAN local aux majors ; sponsors à objectifs et pénalités ; Workshop ; bases et dates de départ au choix | —[^33] | Non mentionnée |

### 3.2 Managers MOBA, multi-jeux et anciens

| Jeu (Steam) | Studio | Sortie | Principe | Avis Steam | Prix |
|---|---|---|---|---|---|
| Teamfight Manager (1372810) | Team Samoyed | 1er mars 2021 | Combats d'une minute façon deathmatch, l'équipe qui fait le plus de kills gagne ; pick & ban selon les habitudes des joueurs et les compositions ; entraînement attaque, défense, champions ; installations | 83 % de 1 180 (anglais)[^21] | 9,75 € |
| Teamfight Manager 2 (3009300) | Team Samoyed | Accès anticipé 25 mai 2026 | Vraie carte MOBA à cinq rôles ; tactiques d'équipe et individuelles ; les attributs pilotent les décisions de l'IA plutôt que des dégâts bruts ; scouting des parties classées ; Workshop (champions, équipes, joueurs, cartes, tournois) ; ligue en ligne | 74 % de 868 ; 75 % de 148 récents[^22] | 19,50 € |
| Esports Godfather (1278540) | Asteroid Game Studio | 23 mai 2024 | Deck-building : on commande l'équipe avec des cartes tactiques ; draft de plus de 50 héros ; plans d'entraînement selon les traits ; méta qui change à chaque patch | 94 % de 1 114 ; 61 % de 72 récents[^31] | 16,99 € |
| eSports Legend (907270) | 90Games / Coconut Island Games | 16 oct. 2018 | MOBA : amateurs jusqu'au titre mondial, 4 ligues et des dizaines de coupes, bans puis picks | 61 % de 1 037 (mitigées)[^32] | 8,19 € |
| ESports Club (656200) | Hangzhou Xinlan Network Technology | 30 juin 2017, toujours en accès anticipé, dernière mise à jour il y a plus de 8 ans | FPS et MOBA ; moteur simulant tactiques FPS, armes et économie ; effets de l'âge, des blessures et des émotions | 51 % de 1 393 (mitigées)[^29] | 8,99 € |
| ESport Manager (652660) | InImages / Manager Games S.A. | 18 juin 2018 | FPS et MOBA, 3 ligues de 48 équipes par mode, 40 compétences par joueur, base à aménager, vie quotidienne (salle de sport, repos, repas) | 41 % de 154 (mitigées)[^28] | 9,99 € |
| Pro Gamer Manager (408740) | Raptor Claw Games / 501 Industries | 28 avr. 2016 | Carrière d'un joueur unique façon tycoon : loyer, second emploi qui grignote le temps de jeu | 48 % de 595 (mitigées)[^30] | 9,99 € |
| eSports Manager (643370) | defStudios | Accès anticipé à venir | Mode MOBA d'abord, Shooter et Battle Royale prévus ; 80+ équipes ; tournois de classement qui donnent des invitations, championnat du monde en fin de saison | —[^27] | — |
| ESMO: Esports Manager Online (4753330) | Cymbale Studio | À venir ; gratuit avec achats intégrés | Club persistant multi-jeux (MOBA en 2D, tactical shooter et « car soccer » en 3D) ; MMO multiplateforme PC, iOS, Android ; marché en enchères temps réel ; ladders | —[^34] | — |

### 3.3 Ce que ces jeux nous apprennent

- **Les simulations multi-jeux génériques déçoivent** : ESport Manager, ESports Club, Pro Gamer Manager et eSports Legend plafonnent entre 41 et 61 % d'avis positifs, et ESports Club n'est plus mis à jour depuis plus de huit ans[^28][^29][^30][^32]. Notre architecture multi-jeux ne doit pas diluer la profondeur de chaque module.
- **Les mieux notés ont une promesse simple et lisible** : combats d'une minute et pick & ban (Teamfight Manager, 83 %)[^21] ; cartes tactiques et méta qui évolue à chaque patch (Esports Godfather, 94 %)[^31].
- **La niche CS se remplit en 2026** : au moins huit managers d'inspiration Counter-Strike sortis ou annoncés entre juillet 2026 et 2027 (Esports Manager 2026, CS Manager, FRAGLINE, Headshot Manager, Esports Manager: FPS, Rush B, IGL, FPS Pro Team Manager), plus ShotCaller 26[^1][^23][^35][^36][^25][^24][^26][^33][^18] (estimation : décompte des pages Steam lues, liste non exhaustive).
- **Socle devenu standard** : radar 2D ou vue 3D, veto, appels d'achat, temps morts, playbook par carte, chimie par langue, sponsors à objectifs, modding. Aucune des pages lues ne décrit une évolution des versions du jeu, de la méta ou de l'économie de l'esport au fil des ères ; Esports Manager 2026 propose bien une année de départ de 1970 à 2026, sans que la source dise ce qui change selon l'année[^12].
- **L'IA générative est fréquente et visible** : portraits ou logos dans Esports Manager 2026, Headshot Manager et Rush B, illustrations dans FRAGLINE ; les visages d'Esports Manager 2026 sont critiqués par la presse et par des joueurs[^1][^36][^24][^35][^3][^14].

---

## 4. Synthèse comparative

| Critère | Football Manager 27 | Esports Manager 2026 | ShotCaller 26 | Concurrents CS 2026 |
|---|---|---|---|---|
| Vue de match | 2D et 3D, faits marquants, données riches[^42] | 2D de dessus, replays depuis la 1.1.4[^3][^12] | Non décrite[^18] | Radar 2D (FRAGLINE, Rush B, EM: FPS), 3D (Headshot, IGL)[^35][^24][^25][^36][^26] |
| Contrôle en match | Tactiques avec/sans ballon, Tactical Tweaks, *shouts* agissant sur le mental[^42] | Achat, ordres, temps morts, stratégies minutées par carte et côté[^3][^4] | « Appels » le jour de match[^18] | Appels entre rounds, playbooks, curseurs tactiques[^35][^36][^25] |
| Exécution des consignes | Tactical Effectiveness à 4 composantes (compréhension, capacité, adhésion, info)[^37] | Exécution par l'IA de round, contestée[^13][^15] | — | Réactions selon personnalité, moral, pression (Rush B)[^24] |
| Monde et données | Base de recherche, licences, modes de transfert[^44] | 325+ organisations réelles, base éditable, Workshop[^5][^12] | Monde simulé par modèle local[^18] | Surtout fictif ou généré, données modifiables[^25][^35][^36] |
| Profondeur humaine | Personnalités, hiérarchie, groupes sociaux, médias[^43] | Moral, santé mentale, dialogues, promesses ; jugée insuffisante[^1][^9][^12] | Cinq personnalités, inbox relationnelle[^18] | Ego, loyauté, chimie (Headshot)[^36] |
| Accueil Steam | 83 % (1 443 avis en anglais)[^52] | 70 % cumulé, 92 % récent[^1] | Pas sorti[^18] | De 1 à 102 avis[^23][^35][^36] |

---

## 5. Ce qu'on reprend

1. **La navigation par responsabilités et l'ergonomie PC de FM27** (menu Portal, Squad, Tactics, Recruitment, Training, Club ; raccourcis remappables ; offres groupées ; messages actionnables)[^41]. Les joueurs d'Esports Manager 2026 saluent justement sa disposition façon FM[^15].
2. **Le cœur tactique de CS tel qu'Esports Manager 2026 l'a posé** : veto, appels d'achat (pistol, eco, force, full), temps morts, stratégies nommées par carte et par côté avec fenêtres de timing de 30 ou 60 secondes, porteur de bombe désigné[^3][^4][^12]. BuffGaming décrit une remontée obtenue grâce aux temps morts et aux changements tactiques : le coaching en direct fonctionne[^8].
3. **Les sponsors à objectifs statistiques** (headshots, assists, poses de bombe, parcours en playoffs), salués par plusieurs tests[^3][^8][^9].
4. **L'entraînement de cartes et la préparation de l'adversaire** : map practice ciblé dans Esports Manager 2026[^3], composante « Next Match Info » dans FM27, qui dépend des recruteurs et des analystes[^37].
5. **La décomposition de l'exécution tactique de FM27** en compréhension, capacité, adhésion et information, avec la notion de complexité (plan simple vite efficace mais plafonné, plan riche lent mais plus haut)[^37][^49] : c'est la base naturelle de notre probabilité de suivre une consigne.
6. **Les attributs cachés révélés par les rapports**, l'étiquette de personnalité et le style médiatique calculés par seuils[^43][^51], avec les étiquettes négatives réservées aux joueurs générés[^43].
7. **Agents, intermédiaires et vie du mercato** : approche de l'agent selon un ton, demandes incluant clause libératoire et durée, intermédiaires à commission plafonnée (10 %), pourcentages à la revente, Deadline Day[^40][^50].
8. **Une base de données ouverte et éditable**, Workshop compris : plébiscitée par les joueurs d'Esports Manager 2026, qui l'utilisent pour aligner les effectifs ou rejouer des matchs historiques[^5][^12][^14][^15].
9. **Les outils de lecture du match** : journal de chaque round, frise de lecture, fenêtre de statistiques, replays partageables (Esports Manager 2026)[^12].
10. **Des attributs qui pilotent les décisions de l'IA** plutôt que des chiffres de dégâts bruts (Teamfight Manager 2)[^22], et une **méta qui change avec les patchs** (Esports Godfather)[^31].
11. **La cohésion par langue et nationalité** (CS Manager, FRAGLINE)[^23][^35], à calibrer avec prudence car un avis d'Esports Manager 2026 juge cette synergie irréaliste[^14].

## 6. Ce qu'on fait mieux

1. **Un moteur de round crédible et explicable.** L'IA de round domine les critiques (7/10 des avis négatifs utiles, 8/10 des avis utiles en anglais)[^13][^15] et Esports Manager 2026 n'a ajouté un journal de match qu'en septembre[^12]. Notre moteur doit produire un log lisible de chaque décision dès la première version (exigence du brief).
2. **Un seul moteur pour la simulation rapide et le match regardé.** Les joueurs constatent des écarts entre simulation rapide et match joué[^13][^15] ; Esports Manager 2026 simule d'ailleurs la suite d'un match quitté en cours de route[^12]. Le même calcul doit servir aux deux.
3. **Dire au joueur pourquoi il a gagné ou perdu** : JsemGamer ne sait pas si la tactique, les attributs, le moral ou l'économie ont décidé[^9] ; FM27 affiche des jauges d'efficacité[^49]. Nous ajouterons les refus et applications partielles de consignes, visibles et expliqués.
4. **Une pyramide de compétitions par ère dès le lancement** : Esports Manager 2026 a dû ajouter des Tier 3 et Tier 4 après coup[^3][^12] ; notre calendrier historique doit contenir les LAN locales, les qualifications et les ligues de chaque époque.
5. **Un marché vivant et concurrentiel** : avis et tests reprochent le manque de concurrence au mercato, des transferts IA absurdes et des négociations sans contre-offres[^8][^9][^15]. Nous reprendrons la détection des besoins de l'IA façon FM24 (déséquilibres par rôle et style)[^45] pour produire de vraies cascades de remplacement.
6. **Un staff qui compte et qui progresse** : directeur général sans progression et analyste limité à l'avant-match sont reprochés à Esports Manager 2026[^14], comme le staff d'élite trop facile à recruter[^15].
7. **La profondeur humaine** : mentorat, conflits internes, pression médiatique et motivation manquent selon BuffGaming[^8] ; JsemGamer trouve que la réponse prudente gagne toujours dans les dialogues[^9]. Nos personnalités, notre hiérarchie de vestiaire et nos dramas documentés doivent rendre les choix risqués parfois payants.
8. **Un monde historique de 1999 à 2026** avec versions du jeu, méta, économie et structures qui évoluent : aucune page lue n'en décrit l'équivalent[^12][^23][^35][^36].
9. **Le contenu réel sans dépendre des licences** : la démo d'Esports Manager 2026 omettait les équipes sans licence[^11] et le jeu fournit désormais une base de joueurs « placeholder » en recommandant les bases communautaires[^12]. Notre architecture « jeu neutre + pack importable » prend ce problème à la racine.
10. **La rejouabilité longue** : la répétitivité après quelques saisons est un reproche récurrent[^8][^15] ; l'évolution du monde par ère et les trajectoires divergentes sont notre réponse.
11. **L'ergonomie complète au lancement** : sauvegarde manuelle, filtres (sponsors), partage de tactiques réclamés[^15] ; FM26 a montré le prix d'une interface jugée régressive (38 % d'avis positifs)[^38][^48].

## 7. Ce qu'on évite

1. **Sortir avec une interface régressive ou des fonctions de base manquantes** : management international, *shouts*, Deadline Day et autres absents au lancement de FM26[^39], interface pensée pour la manette au détriment du PC[^48].
2. **Les visages générés de piètre qualité** : critiqués par Hotspawn et InsertCoins[^3] et par des joueurs qui demandent leur retrait[^14]. Pour nos joueurs fictifs, la qualité doit primer et l'usage de l'IA doit être déclaré ; aucun visage réel ne doit être généré (règle du brief).
3. **Le hasard inexpliqué** : côté terroriste imbattable, contres qui semblent scriptés, outsiders qui gagnent trop souvent[^15][^13].
4. **La boîte de réception spammée** : courriels envahissants et inbox écrasante reprochés à Esports Manager 2026[^15] ; FM27 regroupe les offres et laisse régler la fréquence des interruptions[^41][^47].
5. **L'économie triviale et la progression uniforme** : argent qui ne compte plus, staff d'élite trop accessible, joueurs qui atteignent tous les mêmes maximums[^15].
6. **Les simulations multi-jeux superficielles**, qui plafonnent entre 41 et 61 % d'avis positifs[^28][^29][^30][^32].
7. **Un rôle qui compte plus que les attributs** : l'affaire FM24 des défenseurs et gardiens efficaces en attaque[^46].
8. **Des maladies et blessures excessives et des boucles de forme** : reprochées à Esports Manager 2026[^13], corrigées en partie par la 1.1.2 (méformes trois fois plus courtes)[^12].
9. **Un cœur de simulation dépendant d'un modèle génératif** : ShotCaller 26 rend son modèle local désactivable[^18] ; chez nous, toute génération de texte restera décorative et hors de la boucle déterministe (estimation : contrainte déduite du RNG seedé exigé par le brief).
10. **Un tutoriel qui montre où cliquer sans expliquer comment les systèmes interagissent**[^9] ; préférer un glossaire et des infobulles, comme le glossaire de 124 articles d'Esports Manager 2026 ou FMPedia[^12][^44].

---

## Pour le jeu

- **Critères de qualité du moteur de round** (à inscrire dans le GDD) : un comportement de bot aberrant (site abandonné, bombe ignorée, grenade sur soi) est un défaut bloquant, puisque c'est la première cause d'avis négatif du concurrent direct[^13][^15] ; chaque round doit produire un journal lisible[^12].
- **Paramètres observés chez Esports Manager 2026** (choix de ce jeu, à vérifier sur l'histoire réelle en 1.2 avant usage) : format MR12, premier à 13 ; rounds de 2 minutes ; pool de 7 cartes en 2026 ; champ de vision de 106° ; blocage de transfert de 6 mois après signature ; gel des transferts avant un Major ; exigence d'au moins 60 % de la valeur pour une star sous-payée ; plus d'intérêt de l'IA au-delà de 2,5 fois la valeur ; avantage du terrain en LAN ; tournois Tier 1 à 4[^4][^3][^12].
- **Ordres de grandeur de contenu** : Esports Manager 2026, 325+ organisations et 1 900+ joueurs réels[^4][^5] ; CS Manager, 140+ équipes[^23] ; FRAGLINE, 1 200 clubs générés[^35]. La cible du brief pour la première version (environ 40 équipes et 250 joueurs historiques) est donc modeste en volume, et doit se distinguer par la profondeur historique.
- **Fréquence de mise à jour attendue** : Esports Manager 2026 a publié environ une mise à jour importante toutes les une à deux semaines entre fin août et mi-octobre 2026[^12] (estimation : comptage des entrées du flux RSS).
- **Prix du segment** (repère, hors périmètre de monétisation du projet) : 9,75 à 24,49 € pour les managers esport indépendants récents, 59,99 € pour FM27[^25][^23][^35][^52].
- **Leviers d'immersion qui fonctionnent** : vrais casters et figures de la scène (Esports Manager 2026)[^3], salle des trophées et palmarès sur les profils[^12], récits émergents racontés par les joueurs[^14].
- **Modèle de consigne** : combiner les quatre composantes FM27[^37] avec les réactions selon personnalité, moral et pression annoncées par Rush B[^24], et ajouter ce que personne ne montre : le refus, l'application partielle et leurs conséquences.

## Questions ouvertes

- Esports Manager 2026 : nombre total d'avis toutes langues (1 964 dans un extrait de recherche) et cause des 798 avis anglais publiés en 30 jours (soldes, mise à jour, campagne de communauté ?).
- Esports Manager 2026 : que recouvre la base de joueurs « placeholder » d'août 2026 ? Les noms réels des joueurs sont-ils toujours sous licence ? Que signifient les « biographies Faceit » citées dans la 1.1.3.1 ?
- Esports Manager 2026 : nature de la « 3D sim » mentionnée dans la 1.1.3 ; effet réel du choix de l'année de départ (1970-2026) sur le monde.
- Esports Manager 2026 : chiffre de 1 900 joueurs réels (source unique) ; ventes.
- ShotCaller 26 : date d'accès anticipé, prix, vue de match, modèle de langage utilisé et configuration requise, nature des achats intégrés, existence d'un titre ShotCaller antérieur (franchise Steam).
- Managers non couverts faute de budget de recherche : LoL Esports Manager (Riot Games), managers CS par navigateur des années 2000, Esports Life Tycoon, Esports Team Manager, No Scope CEO, Esport Manager: Last Pick, Legends Esport Manager, MOBA Esport Manager 25, League Manager 2023, Esports History.
- Ventes de Teamfight Manager et de Teamfight Manager 2.
- Avis Steam : un échantillonnage plus large par l'endpoint JSON (inaccessible avec l'outil utilisé) permettrait des fréquences robustes.

## Sources

[^1]: Esports Manager 2026 — page Steam — https://store.steampowered.com/app/2749950/Esports_Manager_2026/ — consulté le 2026-11-27
[^2]: Esports Manager 2026 — page Steam (anglais, USD) — https://store.steampowered.com/app/2749950/Esports_Manager_2026/?l=english&cc=us — consulté le 2026-11-27
[^3]: Creating the 'Football Manager' of Esports: Esports Manager 2026 (Inven Global, Byungho Kim, 11/07/2026) — https://www.invenglobal.com/articles/23674/creating-the-football-manager-of-esports-esports-manager-2026 — consulté le 2026-11-27
[^4]: Esports Manager 2026 (Automaton, 07/07/2026) — https://automaton-media.com/articles/newsjp/20260707-453726/ — consulté le 2026-11-27
[^5]: Esports Manager 2026 Launches Today (communiqué, GamesPress, 06/07/2026) — https://www.gamespress.com/Esports-Manager-2026-Launches-Today-Build-a-Championship-Team-or-Watch — consulté le 2026-11-27
[^6]: Esports Manager 2026 (indie.io) — https://www.indie.io/games/esports-manager-2026 — consulté le 2026-11-27
[^7]: Esports Manager 2026 (OpenCritic) — https://opencritic.com/game/21015/esports-manager-2026 — consulté le 2026-11-27
[^8]: Esports Manager 2026 Review (BuffGaming, Nikola Otašević, 14/07/2026) — https://www.buffgaming.rs/esports-manager-2026-review-the-problem-wasnt-my-team-it-was-me/ — consulté le 2026-11-27
[^9]: Esports Manager 2026 recenzia (JsemGamer, Lukáš Murín, 08/08/2026) — https://jsemgamer.cz/clanek/esports-manager-2026-recenzia-dobry-zaklad-podkopava-zapasova-ai — consulté le 2026-11-27
[^10]: Esports Manager 2026: Deep Dive into Competitive Esports (DLCompare, 07/07/2026) — https://www.dlcompare.com/gaming-news/deep-dive-into-esports-in-esports-manager-2026 — consulté le 2026-11-27
[^11]: Esports Manager 2026 tiene una nueva demo en Steam con equipos argentinos (Cultura Geek, 09/12/2025) — https://culturageek.com.ar/esports-manager-2026-tiene-una-nueva-demo-en-steam-con-equipos-argentinos/ — consulté le 2026-11-27
[^12]: Esports Manager 2026 — flux RSS des actualités et notes de patch Steam — https://store.steampowered.com/feeds/news/app/2749950/ — consulté le 2026-11-27
[^13]: Esports Manager 2026 — avis négatifs les plus utiles, toutes langues (Steam Community) — https://steamcommunity.com/app/2749950/negativereviews/?browsefilter=toprated&filterLanguage=all — consulté le 2026-11-27
[^14]: Esports Manager 2026 — avis positifs les plus utiles, toutes langues (Steam Community) — https://steamcommunity.com/app/2749950/positivereviews/?browsefilter=toprated&filterLanguage=all — consulté le 2026-11-27
[^15]: Esports Manager 2026 — avis les plus utiles en anglais (Steam Community) — https://steamcommunity.com/app/2749950/reviews/?browsefilter=toprated&filterLanguage=english — consulté le 2026-11-27
[^16]: Esports Manager 2026 — avis les plus récents (Steam Community) — https://steamcommunity.com/app/2749950/reviews/?browsefilter=mostrecent&snr=1_5_100010_&p=1 — consulté le 2026-11-27
[^17]: Esports Manager 2026 — page Steam, total « Mostly Positive (1,964 reviews) » — https://store.steampowered.com/app/2749950/Esports_Manager_2026/ — consulté le 2026-11-27 (extrait de recherche)
[^18]: ShotCaller 26 — page Steam — https://store.steampowered.com/app/1878980/ShotCaller_26/ — consulté le 2026-11-27
[^19]: ShotCaller 26 et jeux similaires (Nodal) — https://nodal.gg/game/shotcaller-26-1878980 — consulté le 2026-11-27
[^20]: ShotCaller 26 — flux RSS des actualités Steam (vide) — https://store.steampowered.com/feeds/news/app/1878980/ — consulté le 2026-11-27
[^21]: Teamfight Manager — page Steam — https://store.steampowered.com/app/1372810/ — consulté le 2026-11-27
[^22]: Teamfight Manager 2 — page Steam — https://store.steampowered.com/app/3009300/ — consulté le 2026-11-27
[^23]: CS Manager — page Steam — https://store.steampowered.com/app/3418500/ — consulté le 2026-11-27
[^24]: Rush B: Esports Manager — page Steam — https://store.steampowered.com/app/4417410/ — consulté le 2026-11-27
[^25]: Esports Manager: FPS — page Steam — https://store.steampowered.com/app/4326170/ — consulté le 2026-11-27
[^26]: IGL: In Game Leader — page Steam — https://store.steampowered.com/app/4746870/ — consulté le 2026-11-27
[^27]: eSports Manager (defStudios) — page Steam — https://store.steampowered.com/app/643370/ — consulté le 2026-11-27
[^28]: ESport Manager (InImages) — page Steam — https://store.steampowered.com/app/652660/ — consulté le 2026-11-27
[^29]: ESports Club — page Steam — https://store.steampowered.com/app/656200/ — consulté le 2026-11-27
[^30]: Pro Gamer Manager — page Steam — https://store.steampowered.com/app/408740/ — consulté le 2026-11-27
[^31]: Esports Godfather — page Steam — https://store.steampowered.com/app/1278540/ — consulté le 2026-11-27
[^32]: eSports Legend — page Steam — https://store.steampowered.com/app/907270/ — consulté le 2026-11-27
[^33]: FPS Pro Team Manager — page Steam — https://store.steampowered.com/app/2767860/ — consulté le 2026-11-27
[^34]: ESMO: Esports Manager Online — page Steam — https://store.steampowered.com/app/4753330/ — consulté le 2026-11-27
[^35]: FRAGLINE: Esports Manager — page Steam — https://store.steampowered.com/app/4923480/ — consulté le 2026-11-27
[^36]: Headshot Manager — page Steam — https://store.steampowered.com/app/5068500/ — consulté le 2026-11-27
[^37]: Tactical Effectiveness: Understanding FM27's Key New Feature (The Dugout, 06.11.26) — https://www.footballmanager.com/the-dugout/tactical-effectiveness-understanding-fm27s-key-new-feature — consulté le 2026-11-27
[^38]: Football Manager 26 — page Steam — https://store.steampowered.com/app/3551340/ — consulté le 2026-11-27
[^39]: Football Manager 26 review (TechRadar, 12/11/2025) — https://www.techradar.com/gaming/football-manager-26-review — consulté le 2026-11-27
[^40]: Offloading Players Changed in FM24 (FM Scout, 22/09/2023) — https://www.fmscout.com/a-fm24-offloading-players.html — consulté le 2026-11-27
[^41]: FM27: Clearer Interface & Smoother Navigation (officiel) — https://www.footballmanager.com/fm27/features/fm27-clearer-interface-smoother-navigation — consulté le 2026-11-27
[^42]: FM27: Tactical Tweaks and Match Engine Upgrades (officiel) — https://www.footballmanager.com/fm27/features/fm27-tactical-tweaks-and-match-engine-upgrades — consulté le 2026-11-27
[^43]: Guide to Player Personalities on Football Manager (FM Scout, 2022) — https://www.fmscout.com/a-guide-to-player-personalities-football-manager.html — consulté le 2026-11-27
[^44]: Football Manager 26 — Wikipédia (en) — https://en.wikipedia.org/wiki/Football_Manager_26 — consulté le 2026-11-27
[^45]: FM24 Smarter Transfers & Finance (FM Scout, 20/09/2023) — https://www.fmscout.com/a-fm24-new-transfer-and-finance-systems.html — consulté le 2026-11-27
[^46]: FM24 players are concerned about attributes not mattering enough (TechRadar, 02/01/2024) — https://www.techradar.com/gaming/consoles-pc/football-manager-2024-players-are-concerned-about-attributes-not-mattering-enough-saying-it-makes-the-game-a-joke — consulté le 2026-11-27
[^47]: FM27: A Deeper, More Immersive Football World (officiel) — https://www.footballmanager.com/fm27/features/deeper-more-immersive-world — consulté le 2026-11-27
[^48]: Football Manager 26 Given a Red Card on PC (Push Square, 06/11/2025) — https://www.pushsquare.com/news/2025/11/football-manager-26-given-a-red-card-on-pc-for-putting-ps5-players-first — consulté le 2026-11-27
[^49]: FM27: Training and Tactical Effectiveness (officiel) — https://www.footballmanager.com/fm27/features/fm27-training-and-tactical-effectiveness — consulté le 2026-11-27
[^50]: FM27 Transfers: What's New and How It Works (FM Scout, 21/10/2026) — https://www.fmscout.com/a-fm27-transfers.html — consulté le 2026-11-27
[^51]: Football Manager Guide to Hidden Attributes (Passion4FM, 10/09/2024) — https://www.passion4fm.com/?p=14158 — consulté le 2026-11-27
[^52]: Football Manager 27 — page Steam — https://store.steampowered.com/app/4530370/ — consulté le 2026-11-27
