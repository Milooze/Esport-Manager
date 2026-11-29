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
