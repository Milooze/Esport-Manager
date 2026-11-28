# UI_BENCHMARK — Benchmark fonctionnel et direction visuelle

Projet « Esport Manager » · Unity 6, interface en UI Toolkit · rédigé le 2026-11-28.

Document de direction, à relire avant toute maquette et tout écran UXML/USS, par le designer UI comme par le critique QA. Il nourrit les écrans de `Docs/GDD.md` et la bible `ArtDirection/bible.md` (phase 6). Architecture : [ARCHITECTURE.md](ARCHITECTURE.md) ; décision de référence : ADR-009 dans [DECISIONS.md](DECISIONS.md). Les valeurs chiffrées (couleurs, tailles, durées) sont des valeurs de départ, à valider en prototype.

## 1. Règle d'usage des références

**Source.** 36 captures d'écran du jeu commercial Esports Manager 2026, fournies par l'utilisateur le 2026-11-27, dossier « Screen inspiration » (`D:\JEUX\CLAUDE\Screen inspiration`). Elles ont été inventoriées écran par écran : informations affichées, actions, besoins du joueur, faiblesses.

**Règle.** Ces captures sont une checklist fonctionnelle, rien de plus. Elles répondent à une seule question : de quelles informations et de quelles actions le joueur a-t-il besoin ici ? On ne copie rien de ce jeu. Chaque écran part du besoin du joueur (section 3), jamais de l'image.

**Interdits.**

- Reprendre une mise en page : position des blocs, proportions, ordre des panneaux, enchaînement des fenêtres.
- Reprendre la palette, l'iconographie, les typographies, les illustrations ou les effets (halos, flous, textures).
- Recopier un texte, un libellé, un nom de module, de métrique maison ou de classement.
- Décrire ou imiter un logo ; mettre dans le jeu de base une équipe, un joueur, une photo, une carte officielle ou une marque réels (seule exception, provisoire : les noms d'armes et de cartes, ADR-008).
- Reprendre la charte d'un organisateur de compétitions : l'inspiration broadcast reste générale.
- Donner une capture comme image de référence à un outil de génération, ou s'en servir comme fond de maquette.

**Contrôle.** À chaque maquette, le critique QA pose notre écran à côté de la capture la plus proche. Si les structures se superposent, on recommence.

## 2. Ce que les captures nous apprennent

### 2.1 Dix enseignements fonctionnels

1. **Le temps est le moteur.** Une coque permanente (date, bouton d'avance, messagerie) rythme tout le jeu. Rien n'y dit pourtant ce qui attend une décision, ni quel est le prochain événement.
2. **Le jour de match est une séquence.** Avant-match, veto, plan de jeu, direct, fin de round, mi-temps, bilan de carte, carte suivante, mise à jour du tournoi. Les étapes doivent s'enchaîner sans rupture.
3. **L'économie du round structure tout.** Les plans se rangent par type d'achat et le direct suit l'argent de chaque joueur. Il manque l'économie collective : banque, palier du bonus de défaite, prévision.
4. **Le staff filtre l'information.** Le recruteur estime un salaire, le juriste un délai de réponse ; leur niveau règle la qualité de l'information. C'est l'idée à généraliser, avec des fourchettes visibles.
5. **La fiche joueur est le gabarit central.** Identité, attributs, contrat, transfert, statistiques. Les métriques de la communauté (impact, KAST, ADR) sont attendues, mais sans repère elles ne disent rien.
6. **Le playbook fait la profondeur.** Stratégie par carte et par camp, tactiques par type d'achat, créateur organisé par phases du round. Il manque la maîtrise, l'efficacité, la validation et le déroulé dans le temps.
7. **Entraînement, maîtrise des cartes et veto forment une chaîne.** Les cartes qu'on travaille préparent le veto. L'interface doit montrer cette chaîne jusqu'aux résultats.
8. **La compétition se planifie.** Calendrier, palier, dotation, points de classement, phase suisse, playoffs. L'enjeu, l'éligibilité et le statut de notre équipe doivent se lire sans règlement.
9. **Les systèmes sont liés, l'interface ne le montre pas.** Objectifs de sponsors fondés sur les stats de match, matériel débloqué par le niveau de la base, cohésion liée aux langues, recrutement lié au staff. Chaque lien doit être visible et cliquable.
10. **Le joueur choisit son implication.** Sélection simple ou avancée, gestion automatique des rounds, vitesse de visionnage. On l'étend en délégation par domaine, pour l'occasionnel comme pour l'expert.

Ces constats recoupent les critiques relevées dans `Research/genre/concurrents.md` : on ne sait pas ce qui a décidé un match, rien ne permet de monter depuis le bas, les négociations se réduisent à des essais de prix, la boîte de réception déborde.

### 2.2 Huit raisons pour lesquelles leur rendu fait daté

1. **Du décor au lieu de la structure** : fonds texturés, halos, flous, papier peint de logos, cartes du monde purement décoratives.
2. **Aucun système de design** : plusieurs styles de boutons, de typographies et de casses, trois familles d'icônes qui cohabitent.
3. **Deux directions artistiques qui se contredisent** : photos réalistes de portraits et de produits à côté d'icônes plates et d'une 3D low-poly.
4. **Des couleurs qui veulent tout dire** : le même vert signale l'action, la victoire, la bonne valeur et la qualification ; le sens repose sur le seul couple rouge-vert.
5. **Une hiérarchie inversée** : titres et fil d'Ariane en grand, données clés en petit, texte gris sur fond gris.
6. **Une densité déséquilibrée** : écrans à moitié vides à côté de tableaux minuscules, pagination à l'ancienne, liens soulignés de page web, barre latérale fixe qui prend un huitième de la largeur.
7. **Rien ne bouge, rien ne guide** : fenêtres modales posées sur un fond flou, transitions sèches, aucune animation qui explique un changement.
8. **Une visualisation de données approximative** : étoiles pour tout, décimales inutiles, axes tronqués, jauges sans libellé, formats de nombres et de dates incohérents.

## 3. Checklist fonctionnelle par domaine

### 3.0 Règles transverses

- **Monde fictif d'abord** : une équipe se lit par son nom, son sigle de 3 ou 4 lettres et son emblème généré, jamais par un logo seul. Les noms passent par le pack de noms actif.
- **Décider en voyant les conséquences** : chaque écran de décision montre l'impact (budget, moral, calendrier) et l'avis du staff, avec une fourchette qui se resserre avec son niveau.
- **Le contexte reste visible** : inspecteur latéral ou tiroir plutôt que fenêtre modale ; la modale sert aux seules confirmations irréversibles.
- **Délégation par domaine** : aucune, conseils ou automatique, pour l'entraînement, la stratégie, les contrats, la presse et les achats en match.
- **Tout est relié** : chaque nom ouvre sa fiche, chaque fiche propose ses actions (statistique, suivi, offre).
- **Listes sans pagination** : listes virtualisées, filtres visibles en puces, recherches sauvegardées, tri explicite.
- **Explications partout** : glossaire au survol de chaque sigle ; décomposition « pourquoi » de chaque note, prix et probabilité.
- **Vérité des données** : une donnée historique estimée ou non vérifiée porte une puce de provenance ; elle ne s'affiche jamais comme un fait.
- **Actions destructrices en retrait** : forfait, licenciement, résiliation passent par un menu secondaire, avec leurs conséquences chiffrées.

### 3.1 Coque et navigation (date, avance du temps, boîte de réception)

- **Infos** : date en jeu (jour, date, saison, période : mercato, compétition, trêve) ; prochain événement et compte à rebours ; décisions en attente, bloquantes ou non ; trésorerie et budget transferts avec tendance ; moral moyen et alertes ; messages non lus par priorité ; identité du manager et du club.
- **Actions** : avancer d'un jour, jusqu'au prochain événement ou jusqu'à une date ; interrompre l'avance ; jouer le match le jour J ; ouvrir un module ; tout rechercher ; naviguer dans l'historique ; agir depuis un message.
- **On fait mieux** : un bouton d'avance qui annonce ses arrêts et liste les blocages avant de partir ; un rail d'icônes repliable au lieu d'une barre fixe ; une palette de commandes (Ctrl+K) ; une boîte de réception triée (« À décider », « À savoir », « Archivé ») avec actions directes et résumé hebdomadaire ; les réglages de fenêtre rangés dans les options.

### 3.2 Création de partie (manager, choix du mode, choix d'équipe)

- **Infos** : les modes A « From Zero to Major » et B « Équipe établie », expliqués chacun en une phrase, avec leur difficulté ; la date de départ et les règles d'époque qu'elle fixe (format, économie, pool de cartes) ; en mode B, la fiche de chaque club (ambition de la direction, moyens, effectif, ADN, objectifs, difficulté calculée et justifiée) ; en mode A, le point de départ (trésorerie quasi nulle, aucun sponsor, bas de la pyramide, vivier de joueurs amateurs).
- **Actions** : créer le manager (parcours, traits, identité, portrait) ; choisir le mode, la date et le monde (Histoire ou Libre, prévus par le prompt maître) ; fonder sa structure (nom, sigle, couleurs, emblème, région) ou reprendre un club ; recruter ses premiers joueurs (mode A) ; valider après un récapitulatif.
- **On fait mieux** : un parcours de manager (ancien joueur, analyste, entrepreneur, créateur de contenu) avec atouts et défauts chiffrés, au lieu de curseurs obscurs ; des traits dont l'effet s'écrit en clair ; des objectifs de saison visibles avant de signer ; la difficulté du défi séparée des réglages du jeu.

### 3.3 Effectif et profil joueur

- **Infos effectif** : cinq de départ avec un rôle précis (entry, second entry, support, lurker, sniper, IGL), banc et académie ; couverture des rôles et doublons ; physique, moral, cohésion et cohésion linguistique, avec cause et tendance ; langues parlées ; fins de contrat et alertes.
- **Infos profil** : identité, âge, nationalité, langues ; rôles et adéquation chiffrée à chaque rôle ; attributs (actuel, potentiel estimé, variation sur 7 et 30 jours, focus d'entraînement) ; forme, santé, fatigue, humeur et leurs facteurs ; personnalité, défauts connus et relations ; contrat, salaire, valeur ; statistiques par période et par contexte ; historique annoté.
- **Actions** : titulariser, mettre sur le banc, désigner l'IGL (choix unique), changer un rôle, comparer deux joueurs, discuter, régler l'entraînement, prolonger, mettre sur la liste des transferts.
- **On fait mieux** : attributs en entiers sur 20, colorés seulement s'ils comptent pour le rôle ; un brassard d'IGL qu'on déplace, avec son effet affiché ; un encart « points d'attention » avec l'action recommandée ; des fourchettes pour les joueurs observés par le scouting.

### 3.4 Contrats, négociation, transferts

- **Infos** : demandes du joueur ou du club, plage d'acceptation estimée, patience de l'agent, offres concurrentes ; termes (salaire, durée, primes, clause de départ, préavis, obligations de contenu, période d'essai) ; impact sur la masse salariale et le budget, coût total ; date de réponse estimée ; suivi des transferts par étape (cible, offre, négociation, accord, attente, finalisé) ; fenêtres et verrous avec leur date de levée ; arrivées, départs, prêts.
- **Actions** : proposer, contre-proposer, retirer une offre, ajouter une clause, accepter ou refuser une offre reçue, échelonner un paiement, prêter, résilier.
- **On fait mieux** : une vraie négociation en plusieurs tours, sur une frise ; un récapitulatif avant envoi ; l'explication d'un refus ; des clauses propres à l'esport ; montant total et échéancier lisibles pour les gros transferts du mode B.

### 3.5 Scouting

- **Infos** : base de joueurs et de staff filtrable (rôle, région, âge, palier, statut contractuel, prix, langue) ; niveau de connaissance de chaque joueur et fourchettes d'attributs ; forme récente et statistiques avec taille d'échantillon ; adéquation avec l'équipe (rôle manquant, langue commune, style) ; coût total estimé (indemnité et salaire sur la durée) comparé au budget ; recruteurs disponibles et missions en cours.
- **Actions** : rechercher, filtrer, sauvegarder une recherche, suivre un joueur, comparer côte à côte, envoyer un recruteur sur une région ou un tournoi, demander un rapport, ouvrir une négociation.
- **On fait mieux** : un vrai brouillard de recrutement (on ne voit que ce que le staff a observé) ; un code d'accessibilité financière ; les joueurs retraités exclus par défaut ; des rapports de mission qui arrivent dans la boîte de réception.

### 3.6 Entraînement, emploi du temps et installations

- **Infos** : semaine type en jours et créneaux (scrims, travail individuel, revue de démos, tactique, cartes, repos) ; charge et fatigue prévues ; progression attendue par joueur et par attribut ; maîtrise des cartes (globale, attaque, défense) et déclin des cartes délaissées ; maîtrise des tactiques du playbook ; niveau du coach et des spécialistes ; installations : niveau, effets dans l'unité des attributs, coûts récurrents, palier suivant.
- **Actions** : poser et déplacer des séances, régler l'intensité par joueur, répartir les heures entre les cartes, entraîner une tactique, appliquer un préréglage (préparation de tournoi, développement, récupération), déléguer au coach, améliorer ou revendre une installation.
- **On fait mieux** : une projection à 30 jours avant de valider ; le risque de surmenage affiché ; un lien direct entre une tactique peu maîtrisée et la séance qui la corrige ; des installations dont l'effet se lit poste par poste.

### 3.7 Staff

- **Infos** : postes par pôle (direction ; sportif : coach, analyste, recruteur ; performance : psychologue, kinésithérapeute ; business : finances, juridique, communication, événementiel) ; niveau, attributs clés, effet chiffré sur le jeu, salaire, fin de contrat, satisfaction ; postes vacants et bénéfice perdu ; masse salariale du staff.
- **Actions** : recruter, prolonger, licencier, fixer une priorité (région ciblée par le recruteur, analyste centré sur le prochain adversaire), déléguer un domaine.
- **On fait mieux** : un poste vacant devient une carte fantôme avec son coût et son manque à gagner ; chaque conseil du jeu indique quel membre du staff l'a produit, et avec quelle confiance.

### 3.8 Sponsors, boutique et finances

- **Infos** : revenu de chaque sponsor, actif ou en attente ; objectifs avec progression, échéance et projection au rythme actuel ; termes (durée, exclusivité, pénalité, renouvellement) ; emplacements (tenue, habillage de diffusion, base, réseaux) ; matériel : effet dans l'unité des attributs, durée, usure, prix, état possédé ou équipé, par joueur ; finances : solde, revenus et dépenses par poste, prévision de trésorerie sur 12 semaines, masse salariale et plafond.
- **Actions** : accepter, négocier ou résilier un sponsor, affecter un emplacement, acheter ou revendre du matériel, équiper un joueur ou toute l'équipe, fixer un budget par poste.
- **On fait mieux** : le solde et le reste disponible visibles sur tout écran où l'on dépense ; une notification en match quand un objectif de sponsor avance ; un seul système de niveau ; un comparateur avant/après pour chaque achat.

### 3.9 Stratégies, tactiques et créateur de tactiques

- **Infos** : playbook par carte, par camp et par type d'achat ; style de l'équipe et ses effets (tempo, prise de risque, utilitaires) ; pour chaque tactique : maîtrise, taux de réussite et nombre d'essais, coût en utilitaires, prérequis de roster, dernière utilisation ; dans le créateur : phases du round, ordres par joueur, positions, trajectoires, utilitaires, minutage.
- **Actions** : choisir carte et camp, affecter des tactiques par glisser-déposer, régler leur fréquence d'appel, créer, dupliquer, versionner, tester une tactique contre plusieurs profils de défense, l'envoyer à l'entraînement.
- **On fait mieux** : une validation en temps réel (conflits, prérequis, coût face au type d'achat) ; un aperçu animé ; des contrôles de cohérence du playbook (type d'achat vide, option unique trop prévisible) ; des suggestions contre le prochain adversaire.

### 3.10 Veto des cartes

- **Infos** : pool de cartes de l'événement à sa date ; format et ordre du veto (bans, choix, décisive, choix du camp) ; par carte : nos résultats et ceux de l'adversaire avec leurs effectifs, maîtrise, camp préféré, note de l'analyste ; recommandation et confiance ; vetos passés de l'adversaire.
- **Actions** : bannir, choisir, choisir son camp, appliquer un plan de veto préparé, déléguer à l'IGL ou au coach.
- **On fait mieux** : l'ordre du veto conservé sur une frise ; un plan de veto par adversaire ; des états codés par icône, texte et couleur d'équipe ; le désaccord éventuel de l'IGL affiché (mode B).

### 3.11 Match (avant-match, vue 2D/3D, fin de round, mi-temps, tableau des scores, score par carte)

- **Infos avant-match** : tournoi, phase, format de série ; enjeux (gains, points, place dans le groupe, objectifs de sponsors) ; forme des deux équipes ; cartes probables ; composition et plan validés ; joueurs fatigués ou indisponibles.
- **Infos en direct** : score, round sur le total du format (MR15 ou MR12), mi-temps, balle de match, prolongations, chrono, état de la bombe, joueurs en vie ; par joueur : PV, protection, kit, utilitaires, arme, argent, K/D, ADR ; par équipe : banque, type d'achat, palier du bonus de défaite ; fil des éliminations ; frise des rounds ; série : score par carte, auteur de chaque choix, carte décisive.
- **Infos fin de round et mi-temps** : condition de victoire, joueur clé, effets économiques, prévision d'achat ; à la mi-temps, score de la mi-temps, efficacité des tactiques jouées, adaptation de l'adversaire, moral et fatigue.
- **Infos tableau des scores et fin de carte** : K, D, A, ADR, KAST, HS %, duels d'ouverture, clutchs, dégâts d'utilitaires, note ; attaque et défense séparées ; MVP ; valeur d'équipement par round.
- **Actions** : regarder, temps forts seulement ou résultat immédiat ; vitesse, pause, round suivant ; temps mort ; consigne d'achat et de tactique pour le round suivant ; discours de mi-temps ; changer de vue ; revoir un round ; déclarer forfait (en retrait, avec confirmation).
- **On fait mieux** : la vue met en scène le calcul de la simulation rapide, donc le même résultat ; le manager agit pendant le match ; l'IGL explique ses appels ; l'économie se lit d'un coup d'œil (voir 3.14).

### 3.12 Statistiques joueurs et équipe

- **Infos** : classements des joueurs et des équipes ; seuil minimal de cartes par défaut ; colonnes de contexte (équipe, rôle, âge, nationalité, valeur) ; centile par rôle et par ligue ; tendance et variation de rang ; fiabilité de l'échantillon ; fiche équipe : roster, pool de cartes (taux de victoire, choix et bans habituels), style détecté, confrontations avec nous, prochain match.
- **Actions** : filtrer par période, rôle, région, palier, carte, camp, LAN ou en ligne ; trier ; configurer les colonnes ; centrer sur mon équipe ; épingler pour comparer ; suivre un joueur ; préparer le match contre une équipe.
- **On fait mieux** : chaque métrique a sa définition au survol et son repère (« top 10 % des supports ») ; aucune pagination ; un chemin direct du chiffre à la décision.

### 3.13 Tournois (fiche, phase suisse, playoffs, coupes en ligne)

- **Infos** : calendrier de saison ; fiche de l'événement (palier, LAN ou en ligne, lieu, dates, état, format par phase, dotation et points par place, pool de cartes, plateau) ; éligibilité avec motifs, conditions et date limite ; statut de notre équipe (inscrite, invitée, qualifiée, éliminée) ; phase suisse (bilans, appariements, classement, départages, places restantes) ; playoffs (tableau, chemin vers la finale) ; coupes en ligne (inscription, check-in, taille du tableau, horaire, frais, gains, points).
- **Actions** : s'inscrire, rejoindre des qualifications, décliner ; inscrire l'équipe à plusieurs coupes d'un coup ; filtrer sur nos matchs ; scouter un adversaire depuis une carte de match ; regarder ou simuler un match ; demander un rappel.
- **On fait mieux** : la probabilité de qualification de chaque équipe ; des alertes de conflit de dates et de fatigue de voyage ; les objectifs de la direction et des sponsors rattachés aux événements.

### 3.14 Ce qui manque aux captures et que nos modes et notre économie exigent

**A. Progression dans la pyramide (mode A).**

- **Infos** : la pyramide entière, des ladders et coupes ouvertes à la ligue Open, puis Intermédiaire, Main et Advanced, le circuit Tier 2-3 à points de classement, le Tier 1, les qualifications du Major et le Major ; notre position ; conditions de passage (meilleures places, seuil ou rang au classement, invitation, inscription libre) ; points acquis et leur expiration ; échéances proches ; revenus typiques de chaque niveau.
- **Actions** : choisir le circuit visé, s'inscrire en lot, accepter une invitation, planifier la saison autour des montées.
- **On fait mieux** : le chemin le plus court vers le Major toujours affiché, avec une projection « au rythme actuel » ; chaque palier franchi gardé comme jalon de carrière.

**B. Disponibilités et contrats des joueurs semi-pros (mode A).**

- **Infos** : occupation (joueur à plein temps, étudiant, emploi à temps partiel ou à plein temps) ; heures disponibles par semaine ; créneaux bloqués (cours, travail) ; examens et congés ; possibilité de voyager pour une LAN ; créneau commun de l'équipe et joueur qui le limite ; contrat (aucun, amateur, semi-pro, pro) ; part des gains, matériel fourni, clause de départ, préavis ; défauts connus (tilt, visée irrégulière, indiscipline, conflits d'ego) ; risque de débauchage, ses causes et les clubs intéressés.
- **Actions** : passer un joueur en semi-pro ou en pro, ajuster sa part des gains, ajouter une clause, faire une promesse, caler entraînements et matchs sur les disponibilités, prévoir un remplaçant.
- **On fait mieux** : les conflits détectés dès l'inscription (trois joueurs en cours un mardi à 14 h) ; la chance mensuelle d'approche affichée avec l'effet d'un meilleur contrat.

**C. ADN et hiérarchie de l'équipe (mode B).**

- **Infos** : style de jeu (structuré, agressif, hybride, réactif) ; autorité de l'IGL (dictatoriale, collaborative, contestée) ; hiérarchie (centrée sur l'IGL, sur la star, horizontale) ; rigidité du système ; cohésion, moral, tensions d'ego ; état de crise, ses causes et sa durée ; maturité du livre tactique de chaque carte ; attentes de la direction (palier minimal, patience) et pression des fans ; humeur des médias.
- **Actions** : faire évoluer le projet de jeu par étapes, changer d'IGL, arbitrer un conflit, parler à la presse ou aux fans, négocier budget et délais avec la direction.
- **On fait mieux** : le coût du changement affiché avant d'agir (perte de cohésion, semaines d'adaptation d'une recrue) ; une crise ouvre un tableau de bord dédié, avec ses voies de sortie.

**D. Économie du round pendant le match.**

- **Infos** : argent de chaque joueur et repère du plafond ; banque et valeur d'équipement de chaque équipe ; palier du bonus de défaite et règle de la version (remise à zéro ou décrément après une victoire, compteur de départ à chaque mi-temps) ; plancher du round suivant (l'argent minimal, même en cas de défaite) ; type d'achat des deux équipes, estimé par l'analyste pour l'adversaire ; primes d'élimination par arme, bonus de pose, primes du poseur et du désamorceur ; bonus refusé aux survivants au temps écoulé ; argent perdu au plafond ; format MR15 ou MR12 et prolongations de l'époque.
- **Actions** : consigne d'achat (forcer, économiser, équiper un héros), consigne de repli, temps mort, délégation à l'IGL.
- **On fait mieux** : un reçu de round qui détaille chaque gain et chaque perte d'argent ; une prévision d'achat pour les deux équipes ; un repli conseillé chiffré (« garder trois fusils vaut plus que le bonus perdu »).

| Type d'achat | Puce | Sens |
| --- | --- | --- |
| Pistol | PISTOL | premier round d'une mi-temps, avec l'argent de départ |
| Éco | ÉCO | on garde l'argent pour s'équiper au round suivant |
| Demi-achat | DEMI | équipement partiel : pistolet amélioré et protection |
| Force buy | FORCE | on dépense tout, même sans fusil pour chacun |
| Hero buy | HÉROS | l'équipe économise, un joueur riche s'équipe seul |
| Full buy | COMPLET | fusils, protections et utilitaires pour les cinq |
| Save | REPLI | en cours de round, on renonce pour garder son équipement |

**E. Explication des décisions de l'IGL.**

- **Infos** : appel du round (achat, tactique, rythme) et règle qui l'a déclenché ; raisons classées (argent adverse estimé, palier de défaite, score, balle de match, tendances adverses, état des joueurs) ; profil d'achat de l'IGL ; confiance ; écart avec la consigne du manager ; adhésion de chaque joueur (suivie, partielle, refusée) et sa cause ; journal lisible du match.
- **Actions** : valider ou contredire un appel (selon l'autorité de l'IGL et sa relation avec le manager), fixer une consigne pour le round suivant, revoir le round.
- **On fait mieux** : refus et applications partielles visibles, avec leurs conséquences (moral, relations, presse).

## 4. Notre direction visuelle : « Régie »

Le manager dirige une régie : il voit tout, précisément, et décide vite. L'inspiration vient des habillages broadcast esport modernes en général ; on ne reprend la charte d'aucun organisateur.

### 4.1 Principes

1. **Le chiffre est le héros.** Les données clés sont les plus grands éléments de l'écran ; le décor n'existe pas.
2. **Une couleur, un sens.** Neutres pour la structure, un seul accent pour l'action, des couleurs d'état réservées, des couleurs d'équipe réservées au match.
3. **La netteté plutôt que les effets.** Ni texture, ni flou, ni halo : aplats, filets de 1 px, profondeur par la valeur des gris.
4. **Le mouvement explique.** Une animation montre d'où vient un chiffre ou où va un élément ; sinon, rien ne bouge.
5. **La décision d'abord.** Chaque écran de décision montre les conséquences, la recommandation et l'incertitude.
6. **Le contexte ne disparaît jamais.** Panneaux et tiroirs plutôt que fenêtres modales.
7. **Lisible sans logo.** Sigles, emblèmes et portraits générés : tout fonctionne dans un monde entièrement fictif.
8. **PC d'abord.** Souris et clavier dictent l'ergonomie ; la manette s'adapte, jamais l'inverse.

**Motifs propres.** Repères de cadrage (quatre angles de 1 px, comme un viseur de caméra) autour de l'élément sélectionné ; étiquettes de régie (petite capitale condensée précédée d'un bloc d'accent de 2 px) ; frises fines comme fil conducteur (rounds, saison, négociation, veto) ; icônes au trait d'un seul jeu, armes comprises, dessinées pour le projet ; avatars et emblèmes vectoriels procéduraux tant qu'aucune image n'est générée (QUESTIONS.md, Q10), puis portraits stylisés en bichromie, homogènes pour joueurs et staff.

### 4.2 Système de couleurs

Tokens en variables USS (`--em-*`), définis une fois et redéfinis par mode daltonien. Valeurs de départ, à valider en phase 6.

| Token | Rôle unique | Valeur |
| --- | --- | --- |
| `--em-bg-0` | fond de l'application | `#0B0D10` |
| `--em-bg-1` | panneaux | `#12151A` |
| `--em-bg-2` | cartes, survol de ligne | `#191D23` |
| `--em-bg-3` | champs, état pressé | `#222730` |
| `--em-line` | filets et séparateurs | `#2A303A` |
| `--em-text-1` | texte principal, chiffres | `#EEF1F5` |
| `--em-text-2` | libellés, texte secondaire | `#A9B1BD` |
| `--em-text-3` | texte tertiaire (4,6:1 au moins sur `bg-0` à `bg-2`, jamais sur `bg-3`) | `#7D8693` |
| `--em-accent` | action principale, sélection, focus | `#8A7DFF` |
| `--em-pos` | gain, hausse, victoire | `#3DDC97` |
| `--em-neg` | perte, baisse, défaite | `#FF5C6C` |
| `--em-warn` | attention, échéance proche | `#FFB547` |
| `--em-info` | information, aide, glossaire | `#5AB8FF` |
| `--em-team-a`, `--em-team-b` | les deux équipes d'un match | couleurs des clubs, contrôlées au chargement |

- **Base sombre neutre** : gris à peine froids, jamais ardoise ni teintés de vert ; la profondeur vient de l'écart entre `bg-0` et `bg-3`, sans ombre portée.
- **Un seul accent** : un violet électrique, distinct des teintes de la référence et des couleurs d'état. Sur un bouton d'accent, le texte est sombre (`bg-0`), pour un contraste de 6:1.
- **Couleurs sémantiques toujours doublées** : `pos` avec ▲, « + » ou ✓ ; `neg` avec ▼, « − » ou ✕ ; `warn` avec un triangle « ! » ; `info` avec « i ». Aucun sens n'est porté par la couleur seule.
- **Couleurs d'équipe** : prises dans l'identité des deux clubs. Si elles sont trop proches ou mal distinguées en vision daltonienne, la seconde équipe prend sa couleur secondaire, puis une paire de repli (glacier `#66D1FF`, solaire `#FFD84D`). La couleur d'une équipe ne change jamais à la mi-temps : le camp s'affiche par une icône (pointe pour l'attaque, bouclier pour la défense) et un texte (ATT, DÉF).
- **Données** : rampe séquentielle à une teinte pour les cartes de chaleur ; rampe divergente froid-chaud autour de la moyenne du rôle, doublée de flèches.
- **Modes daltoniens** (protanopie, deutéranopie, tritanopie) : `pos` et `neg` passent à un couple bleu-orange, les couleurs d'équipe sont recontrôlées ; un simple jeu de variables suffit.
- **En direct** : pastille blanche pulsée et mention « EN DIRECT », sans couleur de plus.

### 4.3 Typographie

- **Deux familles, pas plus.** Une sans-serif condensée pour les titres, les chiffres, les scores et les en-têtes de colonnes. Une sans-serif très lisible pour le texte : grand œil, ouvertures larges, 1, l, I et 0, O bien distincts.
- **Chiffres tabulaires partout** : les colonnes s'alignent et un compteur animé ne fait pas trembler sa ligne. On retient des fontes qui les ont par défaut ; à défaut, chasse fixe forcée par la balise `<mspace>` du texte riche, à valider en prototype.
- **Licence et couverture** : fontes sous licence OFL, glyphes français complets (accents, ligatures, guillemets, espace fine insécable), choisies en phase 6 et consignées dans la bible avec leur licence.
- **Échelle** (px à 1080p, échelle 100 %) : 12 légende (minimum absolu), 13 cellule compacte, 14 texte courant, 16 titre de carte, 20 titre de section et d'écran, 32 chiffre clé, 48 à 64 score du bandeau de match.
- **Casse** : capitales réservées aux libellés courts (trois mots au plus, interlettrage de 4 %) ; casse de phrase partout ailleurs.
- **Formats** : une seule couche de mise en forme fr-FR pour tout le jeu : `1 350 000 $`, `13,5 k$`, `1,08`, `58 %`, `dim. 15 févr. 2026`. Un score s'écrit en grands chiffres (`13–6`), un bilan en puce (`2–1`) : les deux ne se confondent jamais.

### 4.4 Grille et densité

- Unité de 4 px, grille de 8 px. Référence 1920×1080 ; mise à l'échelle de 80 à 150 % ; essais de 1280×720 à 3840×2160.
- **Coque** : rail d'icônes de 56 px (232 px déplié, en superposition), barre d'état de 56 px, contenu sur 12 colonnes (gouttières de 16 px, marges de 24 px).
- **Modèle par défaut : liste et inspecteur.** La liste prend 7 ou 8 colonnes, l'inspecteur 4 ou 5 et coulisse depuis la droite.
- **Lignes de tableau** de 28 px (compact), 32 px (standard) ou 40 px (confort), au choix du joueur.
- **Densité** : celle d'un grand jeu de gestion sportive (repère : Football Manager, dont on ne copie pas l'interface), sans surcharge. En mode compact à 1080p, 25 à 30 lignes de tableau visibles. Chaque zone a une fonction : un écran à moitié vide est un défaut.
- **États vides utiles** : un banc vide propose de recruter un remplaçant et montre trois profils ; une liste filtrée vide propose d'élargir les filtres.
- **Affichage progressif** : l'essentiel à l'écran, le détail au survol ou dans l'inspecteur.

### 4.5 Composants

Une bibliothèque UI Toolkit commune (UXML, USS), chaque composant documenté avec ses états : repos, survol, focus, sélection, désactivé, chargement, vide.

- **Carte** : fond `bg-2`, filet de 1 px, rayon de 2 px, sans ombre ; en-tête avec titre, valeur clé et une action ; sélection par repères de cadrage et accent.
- **Tableau de données** : liste multicolonne virtualisée ; en-têtes figés ; tri sur plusieurs colonnes signalé par son ordre (1, 2) ; colonnes configurables et préréglages ; chiffres alignés à droite ; notre équipe ou notre joueur épinglés en tête ; opacité réduite quand l'échantillon est trop faible.
- **Barre de statistique** : valeur actuelle pleine, potentiel en contour fantôme, variation fléchée, trait de la moyenne du rôle, point d'accent si l'attribut est en focus d'entraînement.
- **Radar d'attributs** : six à huit axes en centiles du rôle, pas en valeurs brutes (sinon tous les profils se ressemblent) ; valeurs écrites ; deux profils superposés au plus (trait plein, pointillé) ; toujours accompagné de la liste chiffrée.
- **Frises** : rounds (30 ou 24 cases, plus des blocs de prolongation), saison (une barre par événement, découpée en phases), négociation (tours), veto (étapes), historique (événements annotés).
- **Puces d'état** : icône, texte et couleur, toujours ensemble ; par exemple Qualifié, En vie, Éliminé ; Disponible, En cours, En examen ; Blessé ; Fatigué ; Contrat < 3 mois ; Verrouillé jusqu'au 12 mars ; Estimé, Non vérifié (provenance).
- **Jauge d'estimation** : valeur, fourchette, confiance et auteur (« recruteur, niveau 14 »).
- **Info-bulle de glossaire** : définition, formule, repère, lien vers le glossaire complet.

### 4.6 Animation

- **Utile ou absente.** On anime un changement d'état, l'arrivée d'une donnée, un changement de contexte. Aucune boucle décorative, hors la pastille « en direct ».
- **Durées** : retour d'appui de 80 à 100 ms ; survol, 120 ms ; tiroir ou inspecteur, 160 à 200 ms ; changement d'écran, 200 ms au plus (fondu et glissement de 8 px) ; compteurs, 250 à 400 ms sans jamais bloquer la saisie ; séquences de diffusion (fin de round, mi-temps), 1 à 2 s, passables et raccourcies dès la vitesse x2.
- **Compteurs animés** : argent, rang, note et score défilent jusqu'à leur nouvelle valeur ; l'écart s'affiche une seconde à côté (« +1 250 $ » en `pos`), puis s'efface.
- **Courbes d'accélération** : sortie rapide pour les entrées, accélération douce pour les déplacements, jamais de rebond.
- **Technique** : transitions USS sur `translate`, `scale` et `opacity` seulement (jamais sur la largeur ou la hauteur, qui recalculent la mise en page) ; éléments animés déclarés en `UsageHints.DynamicTransform`.
- **Option « mouvements réduits »** : fondus seulement, compteurs instantanés.

### 4.7 Vue de match

- **Radar tactique 2D vectoriel d'abord** (QUESTIONS.md, Q9). Carte tracée en vecteurs (Painter2D) sur un fond neutre désaturé : murs, niveaux, sites marqués par un contour et une lettre, jamais par un aplat rouge. Jetons à l'initiale ou au sigle du joueur : cercle pour une équipe, hexagone pour l'autre, avec une pointe d'orientation. Les jetons proches se regroupent avec un compteur et s'écartent au survol.
- **Utilitaires à leur taille réelle**, en contour ou en hachures pour ne jamais ressembler à un joueur, avec un anneau de durée restante ; trajectoires de grenades en pointillés ; flashs signalés sans éblouir l'écran.
- **3D en option** (URP), bascule instantanée avec les mêmes jetons et les mêmes couleurs : une maquette tactique sobre où seuls les équipes et les utilitaires sont saturés ; toits et feuillages qui s'effacent au-dessus des joueurs ; caméras pilotées (Cinemachine) pour les ralentis de clutch.
- **Cartes** : le jeu de base dessine des plans originaux ; un pack local pourra en fournir d'autres (QUESTIONS.md, Q1).
- **Ce que le HUD montre**, adapté aux règles de l'époque (30 ou 24 rounds, prolongations, plafond d'argent, modèle de bonus de défaite) :
  - bandeau de score : sigles, camp (icône et texte), score, round sur le total, mi-temps, balle de match, prolongation, chrono, anneau de bombe avec repères « désamorçage encore possible avec kit » et « sans kit » ;
  - ligne économique de chaque équipe : banque, valeur d'équipement, type d'achat, palier du bonus de défaite (points pleins et montant en clair), plancher du round suivant ;
  - bandes joueurs : PV en barre, protection, kit, utilitaires, arme, argent avec repère du plafond, K/D et ADR du match ; un mort se replie en une ligne fine avec l'instant de sa mort ;
  - fil des éliminations : arme, tir à la tête, tir à travers une fumée, prime gagnée ;
  - carnet de l'IGL : appel du round, raisons, adhésion des joueurs ;
  - frise des rounds cliquable et courbe de probabilité de victoire ;
  - commandes du manager : vitesse, pause, round suivant, temps forts, résultat immédiat, temps morts restants, consignes avec délai de recharge ;
  - commentaire écrit en sous-titres, voix en option.
- **Deux points de vue** : diffusion (on voit tout) ou équipe (on ne voit que ce que notre équipe perçoit, avec la dernière position connue des adversaires).

### 4.8 Accessibilité

- Contraste d'au moins 4,5:1 pour le texte et 3:1 pour les éléments d'interface, vérifié par un test automatique sur les tokens.
- Aucune information portée par la seule couleur : icône, forme ou texte en plus ; modes daltoniens par simple changement de variables.
- Échelle de l'interface de 80 à 150 % ; texte de 12 px au minimum à 100 %.
- Clavier complet : chaque action atteignable, focus visible (accent et repères de cadrage), raccourcis remappables et listés ; manette prévue pour la navigation de base.
- Mouvements réduits, aucun flash plein écran, sous-titres pour tout commentaire.
- Composants extensibles : un libellé français est 20 à 30 % plus long qu'en anglais ; aucun texte tronqué sans info-bulle.
- Pause possible à tout moment ; les décisions minutées restent optionnelles.

### 4.9 Performance

- **Cibles** : 60 fps sur tous les écrans de gestion et dans la vue 2D à 1080p ; aucune action d'interface au-delà de 200 ms, hors avance du temps, qui affiche sa progression et reste interruptible.
- **Listes virtualisées** pour des milliers de joueurs : aucune ligne créée hors de l'écran.
- **Données préparées hors du fil principal** par le noyau, livrées en instantanés immuables ; liaison de données d'exécution d'Unity 6 pour ne rafraîchir que ce qui change.
- **Radar 2D et HUD** : fond de carte tracé une fois, jetons déplacés par transformation, aucun retraçage vectoriel complet ni aucune allocation à chaque image ; un seul jeu d'icônes vectorielles, atlas pour les portraits.
- **Mesure** : configuration de référence fixée en phase 7, profileur à chaque jalon, écrans les plus chargés en premier (scouting, tableau des scores, phase suisse).

## 5. Écran par écran : comment on surpasse la référence

### 5.1 Coque et boîte de réception

*Chez la référence : une avance du temps aveugle et une messagerie qui déborde.*
- **Frise des 14 prochains jours** dans la barre d'état : matchs, fin du mercato, échéances de contrats et de sponsors, examens des joueurs (mode A). Le bouton d'avance s'arrête sur ces repères et dit pourquoi.
- **Bouton d'avance à trois états** : « Avancer » quand rien n'attend ; « 3 décisions » quand quelque chose bloque (liste dépliable, chaque ligne mène à l'action) ; « Jouer le match » le jour J.
- **Fil de décisions** : chaque message est une carte avec un verbe (répondre, valider, inscrire), une échéance et ses conséquences ; une négociation tient en un seul fil, avec sa frise.
- **Briefing du lundi** : une page résume la semaine passée (résultats, forme, finances) et annonce la suivante ; les messages de routine s'y regroupent au lieu d'encombrer la boîte.
- **Palette de commandes** : on tape « prolonger » suivi d'un nom, ou le nom d'une carte, et on arrive sur l'action.

### 5.2 Profil joueur

*Chez la référence : un bloc d'identité répété sur chaque onglet, des attributs à deux décimales, des sigles sans repère.*
- **Bandeau d'identité compact** et permanent (96 px de haut), au lieu d'une colonne qui prend un tiers de l'écran : sigle, rôles, âge, langues, contrat, valeur, puces d'état explicables.
- **Adéquation aux rôles** en barres chiffrées (entry, support, lurker, sniper, IGL) : le choix du rôle devient une lecture.
- **« Pourquoi ça bouge »** : chaque variation d'attribut s'annote (séance, blessure, installation, âge) ; la courbe montre la cause, pas seulement le bruit.
- **Statistiques situées** : période et contexte au choix, centile du rôle, carte de chaleur carte × camp, journal des matchs qui mène au rapport.
- **Relations et place** : liens avec l'IGL, le coach et chaque coéquipier (affinité, tension, langue commune) ; disponibilités et risque de débauchage (mode A) ; rang dans la hiérarchie et accord avec l'ADN du club (mode B).
- **Barre d'actions** contextuelle et comparaison côte à côte en un clic.

### 5.3 Négociation de contrat

*Chez la référence : une fenêtre qui masque le candidat, un salaire saisi à l'aveugle, un envoi sans récapitulatif.*
- **Table de négociation en trois colonnes**, sans fenêtre qui masque : à gauche le joueur (niveau, potentiel en fourchette, demandes, offres concurrentes, patience de l'agent) ; au centre les termes, en curseurs ; à droite les conséquences (masse salariale avant et après, coût total, budget restant, effet sur la hiérarchie).
- **Jauge d'acceptation avec bande d'incertitude** : meilleur est le recruteur, plus la bande est étroite ; au survol, les raisons (« veut être titulaire », « attend 4 000 à 4 600 $ »).
- **Frise des tours** : offre, contre-offre, dernière offre ; la patience de l'agent baisse à chaque tour inutile.
- **Clauses de notre monde** : part des gains et matériel fourni (mode A) ; échéancier, bonus de titres et pourcentage à la revente (mode B) ; obligations de contenu ; période d'essai.
- **Intégration prévue** de la recrue (mode B) : perte de cohésion et semaines d'adaptation, selon la rigidité du système, son adéquation et les egos ; alerte « il gagnerait plus que votre star ».
- **Récapitulatif avant envoi**, et date de réponse placée sur un mini-calendrier, entre les matchs et la fin du mercato.

### 5.4 Créateur de tactiques

*Chez la référence : un mur de cases à cocher, une carte qui illustre sans réagir, aucune notion de temps.*
- **La partition de l'IGL** : une frise horizontale par phase (achat, départ, début, milieu, fin, après la pose ou reprise) et une ligne par joueur ; on y dépose des ordres (aller, tenir, lancer une fumée, flasher pour un coéquipier, attendre le signal, rôder).
- **Grande carte centrale** : quand on fait glisser le temps, les jetons suivent leurs trajectoires et les utilitaires apparaissent avec leur durée.
- **Validation en direct** : rush et maintien dans la même phase, deux snipers sans deux joueurs capables, utilitaires plus chers que le type d'achat, minutage impossible. Chaque alerte propose une correction.
- **Banc d'essai** : N rounds simulés contre trois profils de défense ; taux de réussite avec intervalle, carte de chaleur des morts, moment de rupture, revisionnage 2D accéléré.
- **Complexité et apprentissage** : une tactique riche demande plus d'entraînement ; lien direct vers la séance correspondante.
- **Détails** : choix exclusifs en contrôles segmentés, options cumulables en interrupteurs, versions comparables, description générée depuis la structure (elle ne peut pas diverger).

### 5.5 Veto

*Chez la référence : un état final trié par ordre alphabétique, sans aide à la décision.*
- **Frise des étapes** qui se remplit (ban, ban, choix, choix, décisive, camp) avec une courte animation de verrouillage ; l'ordre ne se perd jamais.
- **Panneau d'aide par carte** : nos résultats et ceux de l'adversaire avec effectifs, maîtrise, camp préféré, probabilité estimée, note de l'analyste ; recommandation avec confiance et raisons.
- **Veto blanc** : la veille du match, on répète le veto contre les choix probables de l'adversaire ; le plan retenu s'applique seul si l'on délègue.
- **Voix de l'IGL** (mode B) : s'il n'est pas d'accord, il le dit ; passer outre coûte selon son autorité.
- **Vignettes** : mini-plan de chaque carte ; états par icône (✕, ✓, ◆), couleur d'équipe et texte.

### 5.6 Match en direct

*Chez la référence : un spectacle passif, des panneaux qui masquent la carte, aucune économie collective.*
- **Bandeau de régie** : score, round sur 24 ou 30, balle de match, prolongations, chrono, anneau de bombe avec ses fenêtres de désamorçage.
- **Ligne économique** sous le bandeau : banques, types d'achat, paliers de défaite, planchers du round suivant. L'économie se lit sans ouvrir le tableau des scores.
- **Carnet de l'IGL** : « dernier round de la mi-temps, on dépense tout » ou « ils sont à 1 800 $ de moyenne, éco probable : on joue lent », puis l'adhésion (« 4 sur 5 ont suivi ; un joueur a forcé un duel »).
- **Fenêtres de décision** optionnelles aux moments clés (sauver l'équipement ou reprendre le site), en nombre limité.
- **Courbe de probabilité** du round et du match ; ses chutes brutales deviennent des signets de revisionnage ; frise des rounds cliquable pour revoir un round en 2D.
- **Rythme maîtrisé** : x1, x2, x4, x8, round suivant, temps forts seulement, résultat immédiat ; raccourcis clavier.
- **Vue équipe** avec brouillard, pour que tout savoir de l'adversaire ne tue pas le suspense.

### 5.7 Fin de round et mi-temps

*Chez la référence : une annonce qui couvre la carte, aucune explication économique, une mi-temps sans bilan.*
- **Volet de fin de round** de 1,5 s au plus : condition de victoire, joueur clé, puis enchaînement direct sur la phase d'achat suivante.
- **Reçu de round** pour chaque équipe : une ligne par mouvement (victoire ou défaite avec son palier, primes par arme, pose, désamorçage, bonus refusé, dépenses, argent perdu au plafond) et la nouvelle banque ; il rappelle la règle de la version (palier remis à zéro ou décrémenté).
- **Prévision d'achat** des deux équipes pour le round suivant, avec confiance.
- **Vestiaire de mi-temps** : score de la mi-temps, efficacité de chaque tactique jouée, adaptation détectée chez l'adversaire, moral et fatigue, trois recommandations ; retouche rapide du plan de seconde mi-temps ; discours (encourager, calmer, exiger) avec l'effet probable selon la personnalité de chacun.
- **Fin de carte en deux temps** : un écran héros (score, score de série, carte suivante et son auteur, MVP avec trois chiffres et une phrase), puis les données détaillées, triables, notre équipe en tête, attaque et défense séparées.

### 5.8 Phase suisse et playoffs

*Chez la référence : des logos sans nom, aucun classement, aucun lien entre les rondes.*
- **Treillis des bilans** : colonnes de 0–0 à 3–x reliées par des liens animés (le vainqueur monte, le perdant descend) ; au survol d'une équipe, son parcours et ses adversaires possibles s'allument.
- **Classement latéral** : rang, V-D, différences de cartes et de rounds, départage expliqué, puce Qualifié, En vie ou Éliminé.
- **Probabilité de qualification** de chaque équipe, calculée en simulant la suite de la phase, en micro-barre.
- **Mode « et si »** : on fixe un résultat futur et les probabilités se recalculent (« si telle équipe perd, une victoire nous qualifie »).
- **Cartes de match** : sigle et emblème, tête de série, rang, heure, format, état, score de chaque carte ; actions directes (scouter, regarder, simuler, me prévenir).
- **Un seul canevas** de la phase suisse aux playoffs, zoomable, avec mini-carte et filtre sur nos matchs ; chemin probable de notre équipe jusqu'à la finale.
- **Coupes en ligne** (mode A) : liste de la semaine, inscription groupée avec contrôle des disponibilités, rappel de check-in.

### 5.9 Entraînement

*Chez la référence : des jauges sans libellé, trois cartes à cocher, aucune semaine type.*
- **Semainier** : jours × créneaux, séances à glisser ; en mode A, les créneaux bloqués (cours, travail) sont hachurés et le créneau commun s'affiche, avec le joueur qui le limite.
- **Courbe de fraîcheur** de l'équipe sur la semaine (charge, fatigue, risque de surmenage), qui se déforme en direct quand on ajoute une séance.
- **Budget d'heures** réparti entre cartes et tactiques par curseurs à total fixe, avec le gain projeté à 30 jours et le déclin des cartes délaissées.
- **Focus par joueur** limité à trois attributs, avec leur pertinence pour le rôle et la progression attendue.
- **Rapport du coach** en phrases courtes et actionnables ; préréglages automatiques avec aperçu avant validation.

## 6. Ce que la simulation doit fournir à l'interface

### 6.1 Principes d'architecture

- **`EM.UI` ne contient aucune règle** et ne lit jamais l'état mutable. Le noyau expose des services de lecture qui renvoient des instantanés immuables (`readonly struct`, ou `record` en déclarant `IsExternalInit`, absent de netstandard2.1). Des présentateurs de `EM.UI` en font des modèles de vue liables (`INotifyBindablePropertyChanged`).
- **Rien ne se calcule dans l'interface** : palier, plancher, prévision d'achat, probabilité, adéquation viennent du noyau ou du module de jeu.
- **Commandes** : l'interface agit par commandes validées par le noyau ; un refus renvoie ses motifs, que le bouton d'avance affiche.
- **Incertitude** : toute valeur estimée est une `Estimate<T>` (à créer) : valeur, minimum, maximum, confiance, auteur.
- **Explications structurées** : `DecisionEntry` garde `Category` et `Message` pour le journal et le menu F1, et reçoit une clé stable, des paramètres et des facteurs pondérés. Le noyau n'écrit pas les phrases du joueur : `EM.UI` les formule en fr-FR.
- **Provenance et noms** : toute donnée historique arrive avec son `ProvenanceStatus` ; tout nom affiché passe par le `NamePack` actif.
- **Règles datées** : `RulesetTimeline.GetAt(date)` donne le `CsRuleset` du match (`EconomyRules`, `MatchFormatRules`, armes, paniers, pool, utilitaires). Le HUD en déduit 24 ou 30 rounds, les prolongations et le plafond, sans constante.
- **Un seul moteur** : la vue de match met en scène une trace produite par la simulation (`RoundTrace`, phase 5) ; elle ne simule rien. Résultat immédiat et match regardé donnent le même score.
- **Aides de calcul** (probabilité de qualification, banc d'essai, veto blanc) : flux `DeterministicRng` séparé et seedé, sans effet sur le déterminisme de la partie.

### 6.2 Données par écran

Sources : Core = `EM.Sim.Core`, CS = `EM.Sim.Games.CounterStrike`, Data = `EM.Data`. Les types cités existent ; « à créer » signale les autres.

| Écran | Données à fournir | Source |
| --- | --- | --- |
| Coque | date, saison, période ; prochain événement ; décisions en attente (bloquante, échéance, commande) ; trésorerie, budget transferts, tendances ; non-lus par priorité ; frise des 14 jours (calendrier à créer) | Core |
| Boîte de réception | événements du domaine (à créer) : catégorie, priorité, échéance, fil, actions, conséquences prévues ; briefing hebdomadaire | Core |
| Création de partie | `CareerMode`, `CareerStartConfig` ; `ModeAProfile` ; `ClubProfile` (trésorerie, budget de transferts, `TeamDna`, `BoardExpectations`) ; règles d'époque de la date choisie ; difficulté et ses facteurs ; parcours de manager (à créer) | Core, CS, Data |
| Effectif | cinq de départ, rôles, IGL, banc, académie ; physique, moral, cohésion, cohésion linguistique et tensions d'ego, avec explication ; couverture des rôles ; créneau commun (`AvailabilityRules`, mode A) ; hiérarchie (`HierarchyType`, mode B) | Core |
| Profil joueur | identité, langues, `Occupation`, `ContractStatus`, valeur ; attributs (actuel, potentiel en `Estimate`, écarts à 7 et 30 jours, focus) ; adéquation aux rôles ; défauts connus (`Flaw`) ; état et facteurs ; relations ; chance d'approche (`PoachingModel`) et ses facteurs ; historique annoté ; statistiques par période et contexte, avec centiles | Core, CS |
| Négociation, transferts | demandes, plage acceptable en `Estimate`, patience, offres concurrentes ; clauses permises (époque, palier) ; impact sur la masse salariale et le budget ; date de réponse ; tours ; prévision d'intégration (`IntegrationForecast`) ; étapes, fenêtres, verrous et date de levée | Core |
| Scouting | requête filtrée, triée, virtualisée ; connaissance par joueur ; fourchettes ; adéquation ; coût total ; missions | Core |
| Entraînement, installations | planning et disponibilités ; charge et fatigue prévues ; progression projetée ; maîtrise des cartes (aujourd'hui `MapBook.Maturity`, valeur unique, à détailler par camp et avec déclin) et des tactiques ; effets des installations par joueur et par attribut | Core, CS |
| Staff | postes, niveaux, effets chiffrés, salaires, contrats, manque à gagner des postes vacants | Core |
| Sponsors, boutique, finances | contrats, objectifs (progression, échéance, projection) ; matériel par joueur ; grand livre ; prévision de trésorerie sur 12 semaines | Core |
| Stratégies, créateur | playbook (carte × camp × `BuyType`, fréquences) ; tactique (phases, ordres par joueur, utilitaires, minutage) ; validation (conflits, prérequis, coût) ; efficacité (essais, taux, intervalle) ; résultats du banc d'essai | CS |
| Veto | pool daté (`CsRuleset`) ; format du veto de l'événement ; stats par carte des deux équipes avec effectifs ; maîtrise ; camp préféré ; recommandation expliquée ; avis de l'IGL | CS, Data |
| Avant-match | enjeux, forme, cartes probables, probabilité de victoire et ses facteurs, liste de préparation | Core, CS |
| Match en direct | `MatchState` (scores, rounds joués, mi-temps, balle de match, prolongations) ; chrono et bombe ; par joueur : PV, protection, kit, utilitaires, arme, argent (`PlayerWallet`) et plafond, K/D/A, ADR ; par équipe : banque, valeur d'équipement, `BuyPlan` (type, héros, raison), palier (`LossBonusTracker`), plancher ; `RoundTrace` (à créer : événements horodatés, positions sur le graphe de zones de la carte, utilitaires, duels) ; `IglCall` (à créer : `BuyPlan`, tactique, raisons, confiance, adhésion par joueur) ; probabilité de victoire | CS |
| Fin de round, mi-temps | `RoundResult` (camp vainqueur, condition, poseur, désamorceur, éliminations, survivants) ; `EconomyTransaction` de `RoundEconomyResolver` ; décision de repli (`RoundEndDecision`) ; prévision d'achat des deux équipes ; bilan de mi-temps (à créer : efficacité par tactique, adaptation adverse, moral, fatigue) | CS |
| Fin de carte, série | tableau complet, attaque et défense séparées ; frise des rounds avec valeur d'équipement ; courbe de probabilité ; MVP ; enseignements de l'analyste ; score par carte et auteur des choix | CS |
| Statistiques | agrégats précalculés par période et contexte ; centiles par rôle et par ligue ; fiabilité ; variation de rang | Core, CS |
| Tournois | fiche (palier, format, dotation et points par place, pool, éligibilité et motifs) ; phase suisse (bilans, appariements, départages) ; playoffs ; probabilité de qualification et scénarios ; coupes en ligne (inscription, check-in) | Core |
| Pyramide (mode A) | `EcosystemDefinition` (paliers, circuits, `ProgressionLink`) ; position ; `PyramidNavigator.NextSteps` et `PathToMajor` ; points et leur expiration ; projection | Core, Data |
| ADN du club (mode B) | `TeamDna` (style, autorité de l'IGL, hiérarchie, rigidité, cohésion, moral, tensions d'ego, crise, livres tactiques) ; `BoardExpectations` (palier minimal, patience, pression des fans) ; humeur des médias | Core |

### 6.3 Contrats à enrichir ou à créer en premier

1. **`EconomyTransaction`** : ajouter un type de ligne (victoire, défaite et palier, prime d'arme, pose, poseur, désamorceur, bonus refusé) et l'arme en cause. L'écart entre `Requested` et `Applied` donne déjà l'argent perdu au plafond.
2. **`DecisionEntry`** : clé stable, paramètres, facteurs pondérés ; c'est la base du carnet de l'IGL et de tous les « pourquoi ».
3. **`KillEvent`** : passeur, tir à la tête, tir à travers une fumée, instant du round, prime versée.
4. **`RoundTrace`** et le graphe de zones de chaque carte : ils relient le moteur, le radar 2D, la 3D et le revisionnage.
5. **`IglCall`** : il englobe le `BuyPlan`, la tactique appelée, la règle déclenchée, la confiance et l'adhésion de chaque joueur.
6. **`Estimate<T>`** : il porte l'incertitude du staff partout, du scouting au veto.
