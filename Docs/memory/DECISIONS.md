# Décisions (ADR)

Format court : contexte, décision, conséquences. Les plus récentes en bas.

## ADR-001 — Unity 6 et noyau de simulation en C# pur (2026-11-27)
- **Contexte** : brief (`PROMPT_MAITRE.md`) et guide de mise en place.
- **Décision** : Unity 6 (URP, UI Toolkit) pour l'interface ; simulation en C# pur, sans Unity, déterministe, découpée en Assembly Definitions `EM.<Module>`.
- **Conséquences** : la simulation se teste et tourne hors éditeur (harnais .NET, futur runner headless).

## ADR-002 — Documents de mémoire dans docs/memory (2026-11-27)
- **Contexte** : la directive demande `docs/memory/DECISIONS.md`, `ARCHITECTURE.md` et `UI_BENCHMARK.md`.
- **Décision** : ces trois documents vivent dans `Docs/memory/` (sous Windows, `docs` et `Docs` sont le même dossier). Les autres documents du brief (STATUS, TOOLS, GDD, BACKLOG…) restent dans `Docs/`. Les arbitrages demandés à l'utilisateur vont dans `QUESTIONS.md`, à la racine.
- **Conséquences** : le futur `CLAUDE.md` pointera vers ces chemins.

## ADR-003 — Deux modes de carrière dès la création de partie (2026-11-27)
- **Contexte** : directive.
- **Décision** : `CareerMode.FromZeroToMajor` (structure partie de zéro, budget quasi nul, aucun sponsor, pas de gaming house, recrues à défauts, joueurs étudiants ou salariés, débauchage) et `CareerMode.EstablishedTeam` (club en place avec son ADN, sa direction, ses fans et son budget de transferts). Un seul `CareerState` pour les deux ; les différences viennent des données (`ModeAProfile`, `ClubProfile`).
- **Conséquences** : la création de partie commence par le choix du mode ; le mode B exige un club actif l'année du départ.

## ADR-004 — Pyramide compétitive pilotée par les données, par période (2026-11-27)
- **Contexte** : la directive décrit l'écosystème actuel (ladder et qualifications ouvertes, ligues Open, Intermediate, Main, Advanced, Tier 2-3 à points, qualifications, Major). L'écosystème réel a changé au fil des années.
- **Décision** : une `EcosystemDefinition` par période et par région (paliers, circuits, passages), lue dans `Data/world/ecosystems`. `PyramidNavigator` calcule les prochaines étapes et le chemin vers le Major. Un palier Tier 1 est ajouté pour les équipes établies du mode B.
- **Conséquences** : chaque ère aura son écosystème ; seul le moderne existe pour l'instant.

## ADR-005 — Économie réelle round par round, datée par version (2026-11-27)
- **Contexte** : directive : pas de rounds abstraits, l'économie exacte de Counter-Strike et son évolution de 1.6 à CS2.
- **Décision** : un `CsRuleset` daté (économie, format, armes, paniers, pool, utilitaires) dans `Data/eras/rulesets`, choisi par `RulesetTimeline` à la date du match. Le moteur gère les paliers du bonus de défaite (remise à zéro ou décrément, compteur initial par mi-temps), les primes par condition de victoire et par arme, le bonus de pose, les primes du poseur et du désamorceur, le refus du bonus aux T survivants au temps écoulé, le plafond, MR15 ou MR12, les prolongations, la remise à zéro de l'argent à chaque mi-temps.
- **Conséquences** : chaque patch sourcé devient une nouvelle règle datée, sans toucher au code.

## ADR-006 — IGL virtuel déterministe et explicable (2026-11-27)
- **Décision** : `BuyPlanner` applique des règles ordonnées (pistol ; dernier round avant la remise à zéro ; full buy ; round bonus ; balle de match adverse ; eco ou hero buy ; bonus au maximum ; demi-achat), paramétrées par une `BuyPolicy` d'IGL. Chaque décision porte sa raison. `SaveAdvisor` décide des saves en tenant compte du bonus de défaite perdu.
- **Conséquences** : les consignes du manager et la discipline des joueurs moduleront ces décisions en phase 5.

## ADR-007 — Valeurs non vérifiées marquées, jamais présentées comme des faits (2026-11-27)
- **Contexte** : la recherche de la phase 1 a été interrompue ; plusieurs valeurs viennent de la mémoire ou de la directive.
- **Décision** : `provenance.status = "Unverified"` sur ces fichiers, et la liste des points à vérifier dans `Research/questions-ouvertes.md`. Les tests vérifient la mécanique avec des valeurs de test, pas les valeurs historiques.
- **Conséquences** : chaque règle passe en `Sourced` au fil de la recherche.

## ADR-008 — Jeu de base neutre et packs de noms (2026-11-27)
- **Contexte** : brief (phase 2, point A) : les marques et les noms réels appartiennent à des tiers.
- **Décision** : identifiants et noms neutres dans `Data/` ; `NamePack` dans `UserData/packs/` (non versionné) pour les noms réels (FACEIT, ESEA, clubs…). Exception provisoire : noms d'armes et de cartes réels dans `Data/eras/` tant que l'usage du projet n'est pas tranché (QUESTIONS.md, Q1).
- **Conséquences** : passage au neutre complet si une publication est décidée.

## ADR-009 — Identité visuelle originale ; références = checklist fonctionnelle (2026-11-27)
- **Contexte** : directive : les captures d'Esports Manager 2026 servent de checklist fonctionnelle ; leur rendu est daté.
- **Décision** : aucune reprise de leur design. Identité propre : sombre, haute précision, typographie nette, animations fluides, dans l'esprit des habillages broadcast modernes sans en reprendre aucune charte. Détails dans `UI_BENCHMARK.md`.
- **Conséquences** : la bible artistique de la phase 6 partira de `UI_BENCHMARK.md`.

## ADR-010 — Harnais .NET hors Unity (2026-11-27)
- **Décision** : `Tools/SimHarness` compile les mêmes fichiers que Unity, en netstandard2.1 et C# 9, et lance les tests NUnit avec `dotnet test` (SDK .NET 10 installé le 2026-11-27).
- **Conséquences** : vérification sans l'éditeur ; les tests restent compatibles avec le Test Runner d'Unity.

## ADR-011 — Recherche interrompue, reprise ère par ère (2026-11-27)
- **Contexte** : quatre chercheurs en parallèle ont épuisé deux fois la limite d'usage (environ 4 millions de tokens) ; trois fichiers complets ont été conservés (Football Manager, concurrents, 1999-2003).
- **Décision** : reprendre les six ères manquantes une par une, avec un périmètre borné, en commençant par ce qu'exigent l'économie et la pyramide (patchs, règles des Majors, circuits).
- **Conséquences** : la fin de la phase 1 et la porte de la phase 2 sont décalées.

---

Les ADR-012 à 021 tranchent les questions Q1 à Q10 de `QUESTIONS.md`, sur la réponse « choisis » de l'utilisateur (2026-11-28) : chaque décision suit la recommandation qui y figurait.

## ADR-012 — Q1 : jeu de base neutre, compatible publication (2026-11-28)
- **Décision** : l'usage final reste ouvert, mais tout est construit pour qu'une publication reste possible. Les noms réels (circuits, clubs, joueurs, jeu, cartes, marques d'armes) ne s'affichent que par un pack de `UserData/`. Les identifiants techniques actuels (ex. `de_inferno`, `ak47`) restent pendant le développement ; avant toute publication, ils seront renommés et les cartes remplacées par des cartes originales. Cela clôt l'exception provisoire de l'ADR-008 pour l'affichage.
- **Conséquences** : ajouter un nom neutre par défaut aux armes et aux cartes (backlog) ; l'interface n'affiche jamais un identifiant comme nom.

## ADR-013 — Q2 : accès au Major réel et daté (2026-11-28)
- **Décision** : modéliser l'accès au Major année par année, qualifications RMR tant qu'elles ont existé, invitations par classement régional ensuite, dès que les dates sont sourcées (question P4). En attendant, l'écosystème moderne garde un palier générique « qualifications du Major ».
- **Conséquences** : `moderne-2023` sera découpé en écosystèmes datés après la recherche.

## ADR-014 — Q3 : mode A à toutes les époques, pyramide moderne d'abord (2026-11-28)
- **Décision** : le mode A sera jouable à toute époque, avec l'écosystème de l'ère. Seul l'écosystème moderne existe : tant que les autres ères ne sont pas construites, un départ en mode A n'est possible qu'à partir de 2023 (garde-fou déjà présent dans `CareerFactory`).
- **Conséquences** : un écosystème par ère, à construire depuis `Research/histoire/`.

## ADR-015 — Q4 : recrues du mode A générées (2026-11-28)
- **Décision** : les rosters de départ du mode A sont des joueurs fictifs générés. Aucun défaut (tilt, ego, indiscipline) n'est prêté à une personne réelle ; les vrais joueurs n'apparaissent qu'avec des données documentées.
- **Conséquences** : un générateur de joueurs (identité neutre, attributs, défauts, occupation) à écrire avec le modèle de joueur.

## ADR-016 — Q5 : ADN des clubs réels documenté, sinon estimé et marqué (2026-11-28)
- **Décision** : l'ADN d'un club réel (style, autorité de l'IGL, crise…) n'est renseigné que s'il est documenté par des sources datées ; sinon il est estimé et marqué `Estimated`, avec sa méthode. Les trois clubs fictifs servent de référence et de base de tests.
- **Conséquences** : écrire la méthode d'estimation de l'ADN avant d'importer des clubs réels (phase 4).

## ADR-017 — Q6 : dollar US partout (2026-11-28)
- **Décision** : toutes les valeurs monétaires (économie in-game, cashprizes, salaires, budgets) sont en dollars US ; une conversion d'affichage pourra venir plus tard.

## ADR-018 — Q7 : plafond d'argent à 16 000 $ (2026-11-28)
- **Décision** : plafond à 16 000 $ dans toutes les versions tant qu'aucune source ne dit autre chose ; 10 000 $ reste l'argent de départ des prolongations de CS:GO, à sourcer (question E12).

## ADR-019 — Q8 : recherche ciblée « patchs et économie » avant le moteur de round (2026-11-28)
- **Décision** : une recherche bornée (requêtes plafonnées, un sujet à la fois, fichier écrit au fil de l'eau) répond aux questions E1 à E13 et P1 à P4 de `Research/questions-ouvertes.md`, puis transforme chaque patch sourcé en règle datée. Elle se fait dans une session neuve, après la remise à zéro de la limite d'usage, pour que les règles `deny` de `.claude/settings.json` soient chargées.
- **Conséquences** : le moteur de round (phase 5) attend ces règles.

## ADR-020 — Q9 : radar tactique 2D pour la v0.1 (2026-11-28)
- **Décision** : la vue de match de la v0.1 est un radar tactique 2D vectoriel soigné (positions, utilitaires, éliminations, économie dans le HUD) ; l'architecture laisse la porte ouverte à une vue 3D plus tard. Cela répond aussi au point C de la phase 2 du brief.

## ADR-021 — Q10 : interface vectorielle et procédurale, sans images générées (2026-11-28)
- **Décision** : sans abonnement Higgsfield, aucune image générée pour l'instant. Interface vectorielle et procédurale (typographie, icônes, données, radar), polices sous licence libre (OFL). Budget de crédits : 0 (`Docs/TOOLS.md`).
- **Conséquences** : la bible artistique de la phase 6 se construit avec ces moyens.

## ADR-022 — Q15 : première version jouable sur l'ère moderne (2026-11-28)
- **Contexte** : question Q15. Le brief proposait un départ en 1999-2000 ; la directive du 2026-11-27 décrit surtout l'écosystème actuel. Réponse de l'utilisateur : « Ère moderne d'abord ».
- **Décision** : la v0.1 démarre dans l'ère CS2 (départ proposé : janvier 2026), avec les deux modes, la pyramide moderne et les règles CS2 (MR12). Périmètre proposé, à figer dans le GDD : Europe et Amérique du Nord, environ 40 équipes établies et 250 joueurs (fictifs dans le jeu de base, réels par le pack local), paliers inférieurs peuplés d'équipes générées, 2 à 3 saisons jouables. Ensuite, le jeu remonte le temps ère par ère (2020-2023, puis CS:GO, puis 1.6 et les débuts), ce qui garde l'objectif d'un monde historique depuis 1999.
- **Conséquences** : la recherche priorise CS2 et l'écosystème 2023-2026 (patchs, accès au Major, ligues) ; au-delà de la date de départ, le monde suit la projection décrite dans `WORLD_MODEL.md` ; en v0.1, le mode « Histoire » se limite à l'état réel de départ et au calendrier déjà annoncé ; les rosters réels passent par l'API Liquipedia (Q14).

## ADR-023 — Q16 : modèle d'évolution du monde validé (2026-11-28)
- **Décision** : `Docs/memory/WORLD_MODEL.md` est validé par l'utilisateur (« oui, valide ») : paramètres annuels sourcés pour le passé et projetés pour le futur, frontière de niveau, arbre de technologies tactiques, économie à scénarios bornés, structures pilotées par l'économie, mode Histoire avec divergence.
- **Conséquences** : la porte de la phase 2 est franchie (A : ADR-012 ; B : ADR-022 ; C : ADR-020 ; D : ce modèle). Prochaine étape : la phase 3.

## ADR-024 — Q14 : API MediaWiki de Liquipedia pour la v0.1 (2026-11-28)
- **Contexte** : pas de clé LiquipediaDB ; l'utilisateur demande si l'API MediaWiki suffit.
- **Décision** : oui pour la v0.1, dont le volume est modeste (environ 40 équipes et 250 joueurs, soit quelques centaines de pages). Un script d'ingestion (`Tools/ingestion/`) lit le wikitext par l'API, jamais les pages HTML : une requête toutes les 2 s au plus, `action=parse` évité (1 toutes les 30 s au plus), gzip, client réutilisé, cache local systématique dans `Data/_cache/`, User-Agent qui identifie le projet avec un contact (Q17). Attribution CC-BY-SA 3.0 dans `Data/LICENSES.md` et dans les crédits ; les données réelles vont dans le pack local (ADR-012). LiquipediaDB reste l'option si le volume grandit (ères historiques) ou si Liquipedia le demande.
- **Conséquences** : ces conditions viennent de résumés tiers ; l'agent ne peut pas lire la page officielle (`liquipedia.net/api-terms-of-use`, bloquée par les règles `deny`) : l'utilisateur la relit avant la première ingestion. Elles seront reprises dans le futur `CLAUDE.md`.

## ADR-025 — Plafond du compteur de défaites (2026-11-28)
- **Contexte** : la recherche du 2026-11-28 (`Research/economie/patchs-et-economie.md`, ligne du 2019-05-14) montre que, depuis le 14 mai 2019, le compteur de défaites est plafonné à 4 après chaque versement : une équipe au bonus maximal qui gagne un round ne touche plus que 2 900 $ à sa défaite suivante. Le moteur versait 3 400 $.
- **Décision** : `EconomyRules.LossCountCapAfterPayout` (absent avant le 14 mai 2019, 4 ensuite) ; `LossBonusTracker` plafonne le compteur après chaque versement ; « bonus au maximum » veut désormais dire que la prochaine défaite paierait le palier maximal. Nouvelle règle datée `csgo-2019-05-14`, plafond ajouté aux règles suivantes ; 60 tests verts.
- **Conséquences** : restent non reproduits, faute de besoin immédiat : le compteur sans plafond entre le 13 mars et le 14 mai 2019 (longues séries), et le bonus de la 1.6 commun aux deux camps.

## ADR-026 — Q17 : contact de l'utilisateur dans le User-Agent Liquipedia (2026-11-28)
- **Contexte** : les conditions de l'API demandent un User-Agent qui identifie le projet avec un moyen de joindre son auteur (ADR-024). Réponse de l'utilisateur : son e-mail.
- **Décision** : les scripts d'ingestion envoient `EsportManager/0.1 (<contact>)`, le contact étant lu dans la variable d'environnement utilisateur `EM_LIQUIPEDIA_CONTACT`. L'utilisateur la définit lui-même : le garde-fou de confidentialité de Claude Code interdit à l'agent d'écrire l'adresse à côté d'une identification de logiciel. L'adresse n'apparaît dans aucun fichier ; les scripts refusent de démarrer si la variable manque.
- **Conséquences** : à reprendre dans la règle de collecte du futur `CLAUDE.md` ; pour changer de contact, l'utilisateur modifie la variable.

## ADR-027 — Projet Unity : 6.3 LTS, racine du dépôt, aucun service en ligne (2026-11-28)
- **Contexte** : phase 3. Le skill `new-unity-project` propose la dernière version (6000.6.11f1, flux « Supported ») ; le skill `unity-cli` recommande la dernière LTS pour un projet de longue durée. La CLI refuse de créer un projet dans un dossier non vide.
- **Décision** : Unity 6.3 LTS (6000.3.29f1), installé dans `D:\Unity\Editors` (C: n'a que quelques Go libres) ; modèle URP 3D (`com.unity.template.urp-blank`), PC de bureau seulement, sans lien Unity Cloud (`--no-cloud`), donc sans compte joueur, Remote Config ni Cloud Save. Projet créé dans un dossier temporaire puis fusionné à la racine (`Packages/`, `ProjectSettings/`, réglages URP et scène d'exemple) ; Newtonsoft ajouté par la commande `package add` de l'éditeur avant la fusion ; réglages URP et scène déplacés sous `Assets/_Project/` par l'éditeur. Contenu tutoriel du modèle (`Readme`, `TutorialInfo`) non repris. Les captures de « Screen inspiration » restent locales (ignorées par git).
- **Conséquences** : passage à la prochaine LTS (6.7) à planifier après la v0.1 ; Cinemachine et le package Pipeline viennent de l'échafaudage par défaut de la CLI ; licence Unity Personal activée le 2026-11-28.

## ADR-028 — Dépôt GitHub public (2026-11-28)
- **Contexte** : le dépôt `Milooze/Esport-Manager` répond sans authentification ; un passage en privé n'a pas abouti. Réponse de l'utilisateur : « Pousser en public ».
- **Décision** : le dépôt reste public. N'y entrent que le code, les données neutres, la recherche sourcée (résumés et citations courtes) et les documents du projet.
- **Conséquences** : `UserData/` (packs réels), `Data/_cache/` et « Screen inspiration » (captures d'un jeu commercial) restent ignorés par git ; aucune donnée personnelle (adresse, contact du User-Agent) dans un fichier versionné ; tout ajout de contenu tiers vérifie sa licence avant le commit.

## ADR-029 — Fin de la phase 3 : assemblies de présentation, scènes vides, runner minimal (2026-11-29)
- **Contexte** : points 1 à 3 du backlog P0. Unity ne compile pas une Assembly Definition sans script ; la scène d'exemple du modèle partage son profil de volume avec les deux assets URP ; le moteur de saison n'existe pas encore.
- **Décision** :
  - Références : `EM.Game` → Core, CounterStrike, Data ; `EM.UI` → Game, Core, CounterStrike (pas Data : l'interface reçoit des instantanés et envoie des commandes) ; `EM.DebugTools` → Game, UI, Core, CounterStrike ; `EM.Editor`, plateforme Editor seulement → toutes. Le « noyau » désigne Core et CounterStrike. Un fichier repère `internal` par assembly vide.
  - Scènes `Boot`, `MainMenu`, `Game` créées vides par `EditorSceneManager` (ni caméra ni lumière : la coque UI Toolkit de la phase 7 dira s'il faut une caméra ou la couleur de fond des `PanelSettings`), dans cet ordre dans les paramètres de build. `SampleScene` supprimée ; `SampleSceneProfile` gardé, car c'est le profil de volume de `PC_RPAsset` et `Mobile_RPAsset`.
  - Runner (`Tools/runner`) : `--from`, `--years` et `--seeds` obligatoires, pour qu'aucune valeur de simulation ne soit cachée dans le code ; rapport `Docs/Calibration/<AAAA-MM-JJ>-<sujet>.md` ; l'horloge ne sert qu'aux métadonnées du rapport (date, durée) ; empreinte de `DeterministicRng` par graine pour repérer un générateur modifié ; codes de sortie 0 (rapport écrit), 1 (données invalides ou illisibles), 2 (arguments).
- **Conséquences** : `EM.DebugTools` est compilé dans tous les builds jusqu'à la phase 7, où se tranche son exclusion des builds publiés. Dans l'espace de noms `EM.Editor`, `Editor` désigne le namespace : écrire `UnityEditor.Editor`. Le profil de volume du modèle reste à remplacer ou à renommer en phase 6.

## ADR-030 — Revue de la phase 3 : garde-fou des sources, définitions de calibration, réglages reportés (2026-11-29)
- **Contexte** : revue adversariale des livrables de la phase 3 (quatre agents en lecture seule), 45 constats dont 31 confirmés (`Docs/QA/2026-11-29-revue-phase-3.md`). Les règles de collecte n'étaient imposées qu'à WebFetch ; le GDD ne définissait ni la saison ni l'agrégation des cibles à une seule borne ; des packages et réglages du modèle URP restent dans le projet.
- **Décision** :
  - Hook `PreToolUse` sur Bash et PowerShell (`.claude/hooks/garde-sources.sh`) : une commande qui lance une requête réseau (curl, wget, Invoke-WebRequest, requests…) vers `hltv.org` ou `liquipedia.net` est refusée. WebFetch est aussi refusé sur `www.liquipedia.net`.
  - `.gitignore` : tout `.csproj` de `Tools/` est versionné, ses `bin/` et `obj/` ignorés.
  - ScriptableObjects réservés à la présentation (interface, audio) ; la simulation ne lit que `Data/`.
  - Calibration (design) : une saison est une année civile ; l'intersaison est la pause de fin d'année (décembre et janvier) ; une cible à une seule borne doit être respectée par chaque graine.
  - Reporté à une session dédiée, éditeur ouvert : retrait des packages sans usage ou liés à des services en ligne (Unity Version Control, Multiplayer Center, module Unity Analytics, Visual Scripting, AI Navigation) ; statistiques matérielles et diagnostics du moteur selon ce que permet la licence Personal, sans contourner une option réservée aux licences payantes ; Player Settings du modèle (`companyName`, identifiant, fenêtre) ; provenance imposée au chargement (`ProvenanceStatus.Unknown = 0`, refusé par chaque `Validate()`).
- **Conséquences** : chaque commande Bash ou PowerShell passe par le hook (refus = code 2, avec un message) ; une requête vers Liquipedia passe par le script d'ingestion. Les questions Q18 à Q21 attendent l'utilisateur.

## ADR-031 — Arbitrages Q18 à Q21 : identité des commits, portée de « publication », guide, licence (2026-11-29)
- **Contexte** : la revue de la phase 3 (constats A1, C7, A6, A12) a soulevé quatre questions sur le dépôt public. Réponses de l'utilisateur : « Noreply pour la suite », « Non, seul le jeu distribué compte », « Le retirer du dépôt », « Tous droits réservés ».
- **Décision** :
  - Q18 : ce dépôt commite avec l'adresse noreply de GitHub, réglée au niveau du dépôt (`git config user.email`, hors fichiers versionnés), dès le commit de la revue. Les trois premiers commits publiés gardent l'adresse personnelle : pas de réécriture de l'historique ni de push forcé. L'utilisateur active « Keep my email private » dans GitHub.
  - Q19 : la « publication » de l'ADR-012 désigne la distribution du jeu (un build). Le dépôt source public peut garder provisoirement les identifiants et libellés réels des armes et des cartes de `Data/eras/` ; leur neutralisation est obligatoire avant le premier build distribué. Les noms réels de joueurs, de clubs et de circuits restent dans les packs locaux.
  - Q20 : « Esport Manager CS — Guide de mise en place.md » est retiré du suivi git et ignoré ; la copie locale est gardée.
  - Q21 : aucun fichier de licence ; le code reste « tous droits réservés ».
- **Conséquences** : l'ADR-028 couvre aussi les métadonnées des nouveaux commits ; `CLAUDE.md` (§1 et §3) et `.claude/rules/data.md` le disent ; le BACKLOG (P0 n°4) date la neutralisation au premier build distribué.

## ADR-032 — Réglages Unity et provenance imposée (2026-11-29)
- **Contexte** : points reportés de la revue de la phase 3 (A3, A4, A8, C2 ; ADR-030), traités éditeur ouvert. Licence Unity Personal (`InternalEditorUtility.HasPro()` faux) ; projet lié à aucun projet Unity Cloud (ADR-027). Un fichier de `Data/` sans `provenance` se chargeait avec une provenance nulle, un fichier dont la provenance n'écrivait pas `status` prenait `Sourced` (la valeur 0 de l'énumération), et aucun `Validate()` ne regardait la provenance.
- **Décision** :
  - Packages (A3) : `package remove` de `com.unity.collab-proxy`, `com.unity.multiplayer.center`, `com.unity.modules.unityanalytics`, `com.unity.visualscripting` et `com.unity.ai.navigation`, dont aucun package ni asset ne dépendait (`packages-lock.json`, `Assets/`). Restent 43 dépendances directes : `com.unity.cinemachine` 3.1.8, `com.unity.ide.rider` 3.1.0, `com.unity.ide.visualstudio` 2.0.26, `com.unity.inputsystem` 1.20.1, `com.unity.nuget.newtonsoft-json` 3.2.2, `com.unity.pipeline` 1.0.1, `com.unity.render-pipelines.universal` 17.3.0, `com.unity.test-framework` 1.6.0, `com.unity.timeline` 1.8.13, `com.unity.ugui` 2.0.0, et 33 modules moteur (`accessibility`, `adaptiveperformance`, `ai`, `androidjni`, `animation`, `assetbundle`, `audio`, `cloth`, `director`, `imageconversion`, `imgui`, `jsonserialize`, `particlesystem`, `physics`, `physics2d`, `screencapture`, `terrain`, `terrainphysics`, `tilemap`, `ui`, `uielements`, `umbra`, `unitywebrequest`, `unitywebrequestassetbundle`, `unitywebrequestaudio`, `unitywebrequesttexture`, `unitywebrequestwww`, `vectorgraphics`, `vehicles`, `video`, `vr`, `wind`, `xr`). Les modules sans usage s'élagueront avant le premier build distribué (BACKLOG P1 n°13).
  - Collecte vers Unity (A4), établie par l'API de l'éditeur (`script eval` : réflexion, lecture de l'IL), puis contre-vérifiée par la revue `Docs/QA/2026-11-29-revue-reglages-provenance.md` :
    - diagnostics du moteur (« Diagnostics Data », `m_EngineDiagnosticsEnabled`) : valeur par défaut du projet mise à 0 par le setter public et documenté `EngineDiagnosticsSettings.enabled`, celui qu'appelle la page Project Settings > Services > Diagnostics après confirmation, sans contrôle de licence. Cette page n'affiche son menu qu'à un éditeur connecté et pour un projet lié à Unity Cloud. Ce projet ne l'étant pas, aucune interface ne montre l'option, et l'éditeur tient déjà ces données pour coupées : le menu des profils de build affiche « Diagnostics Data Disabled (Requires linking to Cloud Project) », et le getter rendait déjà faux. La valeur 0 ne jouera donc que si le projet est lié un jour. C'est un écart assumé à la lettre de la consigne (« ce que l'interface normale permet ») : il va dans le sens protecteur et ne contourne aucune licence. D'après le texte de cette page, couper ces données coupe toute autre collecte « Developer Data » du projet ;
    - statistiques matérielles (`submitAnalytics: 1`) : laissées. En 6000.3, aucune interface ne les montre, quelle que soit la licence : `PlayerSettings.submitAnalytics` est interne, l'inspecteur des Player Settings ne fait que la lire dans `OnEnable`, et l'éditeur installé (extension Windows ; Android et iOS non examinées) ne contient ni libellé ni contrôle de licence pour elle. Les couper obligerait à écrire le champ sérialisé, ce que la consigne exclut. Le lecteur Windows lit ce réglage (`UnityPlayer.dll`) ;
    - déjà coupés et inchangés : Cloud Diagnostics, rapports de plantage, performance reporting, Unity Analytics, Ads et Purchasing (`UnityConnectSettings.asset`).
  - Player Settings (A8), par `script eval` : `companyName` `EsportManager`, définitif ; avec `productName` (`EsportManager`, inchangé), il fixe le dossier des futures sauvegardes (`persistentDataPath` : `AppData\LocalLow\EsportManager\EsportManager`), si bien que changer l'un ou l'autre déplacerait les sauvegardes. Identifiant Standalone `com.esportmanager.game` ; fenêtre redimensionnable ; 1920 × 1080. Le mode d'affichage reste « Fullscreen Window » à la résolution native : le jeu démarre en plein écran fenêtré, la taille de 1920 × 1080 et le redimensionnement ne jouent qu'en fenêtré, et le mode par défaut se tranchera avec l'écran d'options (BACKLOG P2 n°7). Le niveau de qualité Mobile du modèle reste : il est exclu de la cible Standalone, dont le niveau par défaut est PC.
  - Provenance (C2) : `ProvenanceStatus.Unknown = 0` en tête de l'énumération ; les quatre statuts passent aux valeurs 1 à 4, et tous les fichiers de `Data/` écrivent le leur par son nom. `Provenance.ValidateRequired` signale, dans le `Validate()` de `CsRuleset`, `ClubProfile`, `ModeAProfile`, `EcosystemDefinition` et `BuyPolicy`, une provenance absente, `Unknown` ou hors de l'énumération. `EcosystemDefinition` reprend la validation qui vivait dans `PyramidNavigator` ; `BuyPolicy` reçoit la sienne (identifiant, `saveBelowWinChance` dans [0, 1]), que `GameDataCatalog` appelle désormais. Les ratios de `BuyPolicy`, `ClubProfile`, `ModeAProfile` et `TeamDna` refusent aussi NaN. `JsonDataLoader` n'accepte une énumération que par le nom d'une seule valeur définie : un numéro changerait de sens à chaque insertion de valeur, et Newtonsoft combinerait une liste de noms (« Sourced, Estimated ») en une autre valeur.
- **Conséquences** :
  - Un fichier sans provenance ou sans statut se charge encore, mais `GameDataCatalog.Errors` le signale : le runner rend 1 et `DataFilesTests` échoue. L'amorce de la phase 7 devra refuser un catalogue dont la liste d'erreurs n'est pas vide (BACKLOG P2 n°5). Un statut écrit par un numéro ou par plusieurs noms lève `InvalidDataException`. Les packs de noms (`NamePack`) n'ont pas encore de provenance (phase 4). Les fixtures de test portent une provenance `Design`. 87 tests verts dans Unity et hors Unity.
  - Peut encore partir vers Unity, sans mesure : les statistiques matérielles d'un build (`submitAnalytics`). La page Diagnostics dit que couper ses données coupe toute autre collecte « Developer Data », sans dire si ces statistiques en font partie ; le module Unity Analytics retiré portait une API d'exécution (`Analytics.deviceStatsEnabled`) dont le lien avec elles n'est pas établi. À mesurer au premier build distribué (BACKLOG P1 n°13). Hors du projet : les statistiques d'usage de l'éditeur et de la Unity CLI, réglages de l'utilisateur non examinés ici. « Aucun service en ligne » (ADR-027) se lit donc « aucun service lié au projet ».

## ADR-033 — Jeu personnel : vrais noms par le pack local, équipe à soi, menu de triche F1 (2026-11-30)
- **Contexte** : l'ADR-012 laissait l'usage final ouvert. Message de l'utilisateur du 2026-11-30 : « Le jeu me sera uniquement destiné donc utilise les vrais noms des joueurs et des vraies équipes avec bien sûr la possibilité de créer la sienne. Il faut également qu'il soit possible d'ajouter des joueurs personnalisés depuis un menu de « triche » accessible avec la touche F1 ». Le dépôt source reste public (ADR-028).
- **Décision** :
  - Usage : jeu personnel ; aucun build distribué n'est prévu.
  - Vrais noms : le jeu de l'utilisateur affiche les vrais joueurs, équipes, staffs et tournois. Ils viennent d'un pack réel local (`UserData/packs/`), chargé d'office quand il est présent. Les données réelles n'entrent jamais dans `Data/` ni dans le dépôt public : ce sont des données personnelles de tiers (dates de naissance, parcours), sous licence CC-BY-SA quand elles viennent de Liquipedia. Le jeu de base public reste neutre : il sert de repli sans pack, de base aux tests et au générateur. Le monde fictif complet prévu par l'ADR-022 (environ 40 équipes et 250 joueurs fictifs écrits à la main) est abandonné : sans pack, le générateur de la phase 5 peuple le monde.
  - Équipe à soi : le mode A crée déjà sa structure (`ModeAStartKind.NewOrganization`) ; le schéma admet en plus des organisations créées par l'utilisateur, pour fonder son équipe à n'importe quel palier.
  - Joueurs personnalisés : créés depuis le menu F1, enregistrés dans la sauvegarde et exportables vers un pack personnel de `UserData/packs/`, réutilisable d'une carrière à l'autre. Le menu F1 devient un menu de triche, gardé dans les builds de l'utilisateur : `EM.DebugTools` reste compilé partout, ce qui clôt la question laissée ouverte par l'ADR-029.
  - Inchangé : aucune triche, aucun crime, aucune addiction, aucune accusation ni aucun défaut inventés pour une personne réelle (ADR-015) ; attributs d'un joueur réel estimés selon une méthode écrite ; personnalité tirée de comportements publics documentés, sinon neutre.
- **Conséquences** :
  - Schéma version 1 (ADR-034) : origine de chaque entité (réelle, fictive, générée, personnalisée), packs en dossiers avec un manifeste ; une entité réelle dans `Data/` est une erreur de chargement.
  - BACKLOG : la neutralisation des noms d'armes et de cartes (P0 n°4) n'a plus d'échéance, faute de build distribué ; reste leur nom affiché, l'interface n'affichant jamais un identifiant. L'élagage des modules et la mesure de la collecte (P1 n°13) se font avant le premier build, distribué ou non. Le menu F1 gagne la création de joueurs et d'équipes personnalisés.
  - `CLAUDE.md` (§1 et §12), le GDD (§2, §4 et §8), `.claude/rules/data.md` et `Docs/DATA_SCHEMA.md` le disent.

## ADR-034 — Schéma de données version 1 (2026-11-30, revu le 2026-12-01)
- **Contexte** : BACKLOG P0 n°1 (types prévus par `DATA_SCHEMA.md`), ADR-033 (vrais noms par pack local, entités personnalisées), règles transverses du schéma (source par champ, `estimated`, `uncertain`), leçon de l'ADR-032 (une valeur par défaut silencieuse avait fait passer un fichier sans statut pour `Sourced`). Le brouillon a été relu avant le code par trois agents (`Docs/QA/2026-11-30-revue-conception-schema-v1.md` : 36 constats, dont 8 bloquants), puis corrigé.
- **Décision** :
  - Version : `schemaVersion` dans chaque fichier, vérifiée sur l'arbre JSON avant la désérialisation (clés en double refusées, aucune chaîne convertie en date) ; une autre version est refusée avec un renvoi à `Tools/migrations`. La migration est du code d'`EM.Data` sur le JSON brut, testée et idempotente, avec une copie `.v0.bak` de chaque fichier de `UserData/` qu'elle modifie.
  - Champs obligatoirement écrits (`FieldPresence`) : tout nombre, booléen, date ou énumération non nullable, sauf `[MayBeOmitted]` ; tout champ `[MustBeWritten]`, null compris (période ouverte, structure active, tournoi international). Les nouvelles énumérations, et `Occupation`, `Flaw`, `Playstyle`, `IglAuthority`, `HierarchyType`, `GameVersion`, commencent par `Unknown`.
  - Origine (`EntityOrigin` : `Real`, `Fictional`, `Generated`, `Custom`) des joueurs, staffs, organisations et tournois. `Data/` n'admet que `Fictional` ; un pack `Real` que `Real` ; un pack `Custom` que `Custom`. Préfixes réservés : `custom-` et `gen-`.
  - Provenance par bloc plutôt qu'enveloppe par valeur : la provenance du fichier vaut pour tout le fichier, et un bloc (identité, naissance, profil, appartenance, contrat, instantané, personnalité, tempérament, poste) peut porter la sienne. `Sourced` exige une source, `Estimated` sa méthode, `uncertain` la nature du doute.
  - Dates partielles (`PartialDate` : « 2019 », « 2019-05 », « 2019-05-14 ») pour les faits des sources ; périodes à fin exclue, chevauchement certain (erreur) ou seulement possible ; instantanés `asOf`, dont le premier peut valoir « depuis toujours ».
  - Entité réelle : champs absents des sources facultatifs (naissance, profil, attributs, contrats, instantanés), naissance à l'année seule, attributs de jeu toujours `Estimated`, contrat et instantané avec provenance propre, blocs protégés (personnalité, tempérament) absents ou `Sourced` (ADR-035), climat du vestiaire et autorité d'IGL contestée seulement avec une source, aucun `Flaw`. Équipe hors du monde simulé : son nom seul (`organizationName`), jamais simulée. Clé externe `externalIds.liquipedia`.
  - Entité personnalisée d'un pack : gabarit (joueur sans équipe, un seul bloc d'attributs « depuis toujours » ; structure sans instantané).
  - `Organization` remplace `ClubProfile` : identité, anciens noms datés, instantanés (finances, ADN, climat, attentes, points de classement). L'ADN est scindé en identité durable (`TeamDna`) et climat du vestiaire (`TeamClimate`). Les rosters se déduisent des appartenances des joueurs, seule source de vérité.
  - Joueur : attributs décimaux de 1 à 20 (la progression avance par petits pas), dont l'AWP et une familiarité par rôle ; tempérament et personnalité (neuf traits) à part.
  - Packs en dossiers avec un manifeste (`Real`, `Custom`, `Names` ; `referenceDate` obligatoire pour un pack réel ; `dependsOn`), chargés seulement à la demande : ni les tests ni le runner n'en lisent. Une fiche fautive d'un pack est écartée et signalée dans `PackIssues`, sans bloquer le jeu ; une erreur du jeu de base reste bloquante. Noms affichés typés et datés.
  - `WorldParams` : années documentées seulement, paramètres par région et par palier.
  - Reportés : méta par période (`EraMeta`) et effets des technologies tactiques (version 2, avec le moteur de round) ; noms affichés des armes et des cartes ; type `Sponsor` ; règles de marché hors du mode A.
  - Écartés : enveloppe `{ value, source }` par champ (taille doublée pour un cas rare) ; prêts entre structures au-delà du statut `Loan` ; propension aux blessures (donnée de santé d'une personne réelle).
- **Conséquences** : 31 fichiers de `Data/` migrés, les trois clubs fictifs passés de `Data/teams/archetypes/` à `Data/teams/` (instantané daté du début du premier écosystème de leur circuit) ; pack de noms local rangé dans `UserData/packs/noms-reels/`. `CareerFactory` (mode B) lit l'instantané en vigueur au départ et un climat neutre s'il manque ; la structure du mode A s'appelle `custom-org`. Les validateurs entre fichiers (références, rosters, circuits) restent à écrire (BACKLOG P0 n°1).

- **Amendement du 2026-12-01 (relecture adversariale, 15 constats)** :
  - Packs robustes : chaque fichier d'un pack est lu, contrôlé et enregistré sous try/catch (sauf manque de mémoire) ; il est écarté et cité dans `PackIssues` avec le type de l'erreur. Une liste écrite `null` est une erreur, comme `schemaVersion` hors de [0, 2147483647]. `PartialDate` : années 1 à 9998.
  - Lecture stricte : entiers sans décimale, booléens, dates exactement `AAAA-MM-JJ` (convertisseur `StrictDateConverter`), clés en double à la casse près refusées, valeur `Unknown` d'une énumération refusée quand elle est écrite.
  - Preuve par trait (`evidence`) pour les blocs protégés ; `TeamDna` et `TeamClimate` ont leur provenance de bloc ; traits nullables.
  - Garde de `Data/` : parcours récursif, tout `.json` hors du premier niveau d'un dossier connu est une erreur.
  - Climat par défaut : plus de constante neutre ; l'appelant de `CareerFactory.CreateEstablished` le fournit.

## ADR-035 — Personnalité des joueurs réels : sources publiques, sinon fiction tirée par partie (2026-12-01)
- **Contexte** : l'ADR-015 interdisait de prêter un défaut à une personne réelle ; la relecture du schéma (`Docs/QA/2026-11-30-revue-conception-schema-v1.md`) montrait qu'avec des traits tous neutres, les vrais joueurs se ressembleraient tous (pilier 3, critère C20). Demande de l'utilisateur du 2026-12-01 : prendre ce que l'on trouve en ligne sur la personnalité des vrais joueurs (comportements publics, favorables ou non) et, à défaut, leur associer une personnalité aléatoire, tirée par un système à concevoir. La citation exacte, qui nomme des joueurs, n'est pas recopiée dans le dépôt public.
- **Décision** :
  - Traits documentés : la personnalité (ambition, ego, discipline, professionnalisme, loyauté, fair-play, maîtrise de soi, provocation, sociabilité) et le tempérament en match (sang-froid, régularité, grands matchs) d'une personne réelle peuvent prendre des valeurs tirées de comportements publics documentés (interviews, articles, moments diffusés, incidents rapportés), favorables ou non. Le bloc porte alors une provenance `Sourced`, avec ses sources datées, et ne vit que dans le pack local.
  - À défaut, le bloc reste absent du pack. Chaque partie tire alors des traits de fiction, à partir de la graine de la sauvegarde et de l'identifiant du joueur. Ils ne sont rangés que dans la sauvegarde et l'interface les signale comme « traits de fiction de cette partie ». Le système de tirage (distributions `Design`, sans aucun stéréotype lié à la nationalité) se conçoit avec la note de collectif.
  - Inchangé : jamais de triche, de crime, d'addiction, de santé, de vie privée ni d'accusation, ni aucun fait inventé ; aucun `Flaw` pour une personne réelle (les défauts sont une mécanique de génération). Les notes de recherche sur des personnes réelles restent locales (`UserData/`), jamais dans `Research/` ni dans `Data/`.
  - Recherche bornée : d'abord les joueurs les plus documentés du pack (Tier 1), avec un plafond de requêtes fixé d'avance.
- **Conséquences** : l'ADR-015 se lit désormais « aucun défaut inventé ». `CLAUDE.md` §4, `.claude/rules/data.md` et `DATA_SCHEMA.md` le disent ; le schéma version 1 accepte un bloc protégé `Sourced` quelles que soient ses valeurs, à condition qu'une preuve (`evidence`) cite au moins une source par trait renseigné (amendement de l'ADR-034 du 2026-12-01) : une source pour un trait avec neuf valeurs est refusée.

## ADR-036 — Départ depuis l'état le plus récent du monde réel (2026-12-01)
- **Contexte** : l'ADR-022 proposait un départ en janvier 2026 ; un pack réel ingéré fin 2026 décrit les effectifs de fin 2026, et un départ antérieur exigerait de relire chaque page à sa révision de janvier. Réponse de l'utilisateur du 2026-12-01 : « Part de l'état le plus récent avec les effectifs actuels ».
- **Décision** :
  - Une carrière avec le pack réel commence à sa `referenceDate`, avec les effectifs actuels ; un départ antérieur est refusé.
  - Les données décrivent le monde au départ : à la création de partie, chaque entité prend son dernier instantané antérieur ou égal à cette date. Ensuite, la sauvegarde seule fait foi. Le calendrier déjà annoncé devient, en mode Histoire, une suite d'événements programmés, abandonnés à la première divergence.
  - Amendement de l'ADR-022 : la v0.1 démarre à la date du pack réel (fin 2026 ou début 2027) et dure 2 à 3 saisons ; sans pack, le monde de base peut partir à toute date que couvrent les données.
- **Conséquences** : l'ingestion lit l'état courant des pages, sans révision datée. `WorldParams` couvre les années documentées jusqu'à la dernière année complète ; les années suivantes se projettent à la création de partie (phase 5). Le GDD (§8) et le BACKLOG le disent.

## ADR-037 — Note de collectif et traits de fiction (2026-12-01, conception)
- **Contexte** : demande de l'utilisateur du 2026-12-01 : « ajoute aussi une note de collectif exemple si les deux joueurs sont Français cela ajoute un bonus et ça sur plusieurs critères un peu comme le système de fifa (fait des recherches) ». Recherche bornée : `Research/genre/chimie-collective.md` (EA FC : comptes par groupe à paliers et plafond bas, plus de géométrie de terrain ; Football Manager : cohésion, temps ensemble, groupes sociaux ; Counter-Strike : langue de communication, temps ensemble, anciens coéquipiers, rôles). ADR-035 : traits de fiction pour les joueurs réels non documentés.
- **Décision** (toutes les valeurs sont `Design`, dans `Data/`, à calibrer en phase 5) :
  - Note de collectif d'un roster (cinq joueurs actifs et l'entraîneur), de 0 à 100 : somme de critères plafonnés, chacun avec son détail dans le `DecisionLog` (« pourquoi 72 ? »), comme les liens de FC affichés joueur par joueur.
    - Langue commune (20) : part des paires de joueurs qui partagent une langue (`profile.languages`) ; un roster international qui parle anglais obtient le maximum.
    - Nationalité (15) : paliers sur le plus grand groupe d'une même nationalité (2, 3, puis 4 ou 5 joueurs), à la manière de FC ; jamais un malus pour un roster international.
    - Temps ensemble (30) : moyenne, sur les paires, d'une courbe concave et saturante des mois passés dans le même roster, quelle que soit la structure (appartenances datées) ; les matchs joués ensemble s'y ajoutent pendant la partie.
    - Anciens coéquipiers (10) : bonus par paire ayant déjà partagé un roster avant le roster actuel, plafonné.
    - Rôles (15) : un IGL et un sniper, sans doublon de rôle principal rare, pondéré par la familiarité de chacun avec son rôle.
    - Personnalités (10) : neutre par défaut ; malus si plusieurs ego élevés, ou si provocation forte et fair-play faible se croisent ; bonus de sociabilité moyenne. Traits inconnus : valeurs neutres.
    - Entraîneur : petit bonus s'il partage une langue avec tout le roster, plafonné (repris de FC).
  - Effet en partie : la note module légèrement la coordination (échanges, timing des utilitaires, communication), jamais directement un duel, dans des bornes `Design` basses ; le climat du vestiaire tend vers elle. Elle baisse avec une recrue (temps ensemble) et remonte avec les semaines et les matchs.
  - Traits de fiction (ADR-035) : pour un joueur réel sans personnalité ou tempérament documentés, la partie tire chaque trait autour de la valeur neutre (écart type `Design`, bornes 1 à 20), avec quelques corrélations `Design` (provocation et ego, maîtrise de soi et sang-froid). La graine combine celle de la sauvegarde et l'identifiant du joueur : même partie, mêmes traits. Aucune dépendance à la nationalité, à l'âge ou à l'origine. Les traits sont rangés dans la sauvegarde et marqués comme fiction. Garde-fou (ADR-015) : pour un joueur réel, le tirage se fait dans une bande `Design` autour du neutre, avec un plancher sur le fair-play, la maîtrise de soi, la discipline et le professionnalisme, pour ne jamais lui prêter un défaut marqué ; les autres traits (ambition, ego, provocation, sociabilité) peuvent s'écarter davantage. `EffectivePersonality` et `EffectiveTemperament` sont retirés : ils rendaient 10 au lieu du tirage. Le tirage lui-même reste à coder (phase 5).
- **Conséquences** : types `ChemistryRules` et `PersonalityGenerationRules` (`Data/world/rules/`), calcul dans `EM.Sim.Core` (note par critère, traits tirés par `DeterministicRng`) avec leurs tests ; BACKLOG P0 n°4. Les poids ci-dessus sont des points de départ, pas des faits.

## ADR-038 — Validateurs entre fichiers : garde des noms réels et fiches de pack fautives (2026-12-05)
- **Contexte** : la relecture adversariale des validateurs (13 constats de logique, 15 d'outil et de documents) a montré que la garde lisait le texte brut de `Data/` (sources, clés, identifiants : faux positifs bloquants dès l'import du pack réel), que `Errors` citait des identifiants réels (slugs de noms), que les fiches de pack fautives restaient chargées contre la documentation, et qu'aucun chemin automatique ne lançait la garde avant un commit.
- **Décision** :
  - Garde : chaque `.json` de `Data/` (hors `_cache/`) est lu en arbre ; seules les valeurs de chaîne des champs de nom sont comparées, décodées et normalisées NFC, en mot entier sans tenir compte de la casse (limite testée du côté lettre ou chiffre), sans la provenance, les clés ni les identifiants. Termes : pseudos, alias, nom complet (jamais le prénom ni le nom seuls), structures, tournois, staff, `organizationName` des fiches d'un pack `Real`, et noms `Circuit`, `Tier`, `Sponsor` des packs de noms (`Real` ou `Names`) ; cartes, objets et module admis (ADR-031). Elle tourne dès qu'un pack `Real` ou `Names` est chargé, en ordre ordinal.
  - Messages : `Errors` et `Warnings` ne citent jamais un identifiant ni un nom d'entité de pack ; la garde dit « fichier Data/x.json : contient un nom d'une entité du pack P (détail dans PackIssues) ». Détails et doutes de pack (préfixe « doute : ») vont dans `PackIssues`.
  - Fiche de pack fautive : une référence introuvable ou hors de portée vers une structure ou un joueur écarte la fiche (retirée des listes et de l'index des identifiants), références recontrôlées jusqu'au point fixe ; date impossible, chevauchement, circuit, carte ou région : signalés, fiche gardée.
  - Instantanés et régions : intervalle borné par la vie certaine de la structure ; région d'organisation, instantané sans écosystème, paliers de `WorldParams` de l'année, circuit d'entrée du mode A : erreurs.
  - Outil : `--packs` avec un pack introuvable ou écarté : code 1 ; identifiant vide, `--root` vide ou invalide : code 2 (aussi `Tools/migrations`). Sans `--packs`, contrôle des packs locaux `Real` et `Names` pour la garde ; `--no-local-packs` pour s'en passer.
  - Avant commit : hook `PreToolUse` `.claude/hooks/garde-commit.sh` (à déclarer dans `.claude/settings.json`, matcher `Bash|PowerShell`, délai 180 s, à côté de `garde-sources.sh`) qui refuse un `git commit` dont l'index touche `Data/` si l'outil ne sort pas avec 0. Pas encore installé (2026-12-05) : la version proposée laisse passer `git commit -am` et `git add … && git commit`, et la garde ne lit pas encore les entrées sans cible des packs de noms (`Docs/QA/2026-12-05-revue-validateurs.md`).
- **Conséquences** : `DATA_SCHEMA.md` et `GameDataCatalog` le disent ; `CLAUDE.md` §8 et `.claude/rules/data.md` restent à mettre à jour par le directeur technique. Non retenu : relâcher le contrôle du `mapPool` d'un tournoi réel (QA-11, à sourcer d'abord). Le contrôle de région d'un tournoi sans circuit n'existe pas : le circuit est obligatoire (`Tournament.Validate`) et la région est déjà contrôlée par la règle du circuit.
