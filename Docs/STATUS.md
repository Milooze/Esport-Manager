# STATUS

Mise à jour : 2026-12-23, **première écriture réelle dans `Data/` faite** (accord de l'utilisateur, ADR-048) : Major d'Austin 2025, 17 structures, le tournoi et son classement complet de 32 équipes, date d'état 2026-12-23, liste des licences ; 5 requêtes (14 en tout) ; validateurs à 0, 663 SimHarness et 561 tests d'ingestion verts sur le vrai `Data/` ; table d'import complétée (régions écrites en toutes lettres : europe, north america) ; A-m4 et A-m5 de QA 21 corrigés ; prochaine étape : les autres corrections de QA 21 (A-I1 d'abord : `--import "A|B"`), avant le deuxième import ; arrêt vers 95 % de la fenêtre de 5 h.

## Où on en est

- **Phase 0 (outils)** : terminée (`Docs/TOOLS.md`). Unity 6.3 LTS (6000.3.29f1) installé dans `D:\Unity\Editors`, licence Unity Personal active, conditions de l'éditeur acceptées.
- **Phase 1 (recherche)** : en partie. Faits : Football Manager, concurrents, ère 1999-2003, patchs et économie, accès au Major. Manquent : six ères, sources, chronologie, synthèse.
- **Phase 2 (décisions)** : franchie (porte : ADR-023 ; décisions de la phase : ADR-012 à 026).
- **Phase 3 (projet et fondations)** : terminée le 2026-11-29 (ADR-027 à 029).
  - Projet Unity à la racine du dépôt : URP, PC de bureau, sans service lié au projet ; Newtonsoft 3.2.2 et Test Framework 1.6.0.
  - Huit assemblies qui compilent : `EM.Sim.Core`, `EM.Sim.Games.CounterStrike`, `EM.Data`, `EM.Tests.EditMode`, et, vides, `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor` (Editor seulement). Dossiers `Assets/_Project/UI/` (UXML, USS, Themes), `Art/`, `Audio/`, `Data/`, `ThirdParty/`.
  - Scènes vides `Boot`, `MainMenu`, `Game`, dans cet ordre dans les paramètres de build ; scène d'exemple retirée (son profil de volume reste, utilisé par les assets URP).
  - Runner headless `Tools/runner` : charge `Data/`, parcourt le calendrier, écrit `Docs/Calibration/<date>-<sujet>.md` ; aucune saison simulée avant le moteur de la phase 5.
  - 60 tests verts dans Unity (EditMode) et hors Unity à la fin de la phase ; 87 depuis l'ADR-032.
  - `CLAUDE.md`, `.claude/rules/`, cinq sous-agents, trois skills, hook qui réinjecte ce fichier après une compaction ; `GDD.md`, `DATA_SCHEMA.md`, `BACKLOG.md`, `JOURNAL.md`, `CHANGELOG.md`.
  - Git : LFS, remote `origin`, branche `main`. Le dépôt GitHub `Milooze/Esport-Manager` est **public**, par choix de l'utilisateur : rien de privé ni de tiers n'y va (`UserData/` et « Screen inspiration » restent ignorés). Depuis la revue, les commits de ce dépôt utilisent l'adresse noreply de GitHub ; les trois premiers commits publiés gardent l'adresse personnelle (ADR-031).
- **Revue de la phase 3** (2026-11-29, `Docs/QA/2026-11-29-revue-phase-3.md`, ADR-030) : 45 constats, 31 confirmés. Corrigés : documents, règles, agents, skills, `.gitignore`, garde-fou `.claude/hooks/garde-sources.sh`. Reportés : réglages Unity (packages, Player Settings, télémétrie) et provenance imposée au chargement. Questions Q18 à Q21 tranchées (ADR-031).
- **Réglages Unity et provenance imposée** (2026-11-29, ADR-032) : points A3, A4, A8 et C2 de la revue faits.
  - Packages : cinq retirés (Unity Version Control, Multiplayer Center, module Unity Analytics, Visual Scripting, AI Navigation) ; restent 43 dépendances directes, 10 packages et 33 modules, à élaguer avant le premier build (BACKLOG P1 n°13).
  - Collecte vers Unity : valeur par défaut des diagnostics du moteur à 0 (sans projet Unity Cloud lié, l'éditeur les tenait déjà pour coupés) ; statistiques matérielles (`submitAnalytics`) laissées, faute d'interface dans l'éditeur 6000.3, quelle que soit la licence ; ce qu'un build envoie réellement n'est pas mesuré (BACKLOG P1 n°13).
  - Player Settings : `companyName` `EsportManager` (avec `productName`, dossier des sauvegardes), identifiant `com.esportmanager.game`, fenêtre redimensionnable de 1920 × 1080 en mode fenêtré ; le jeu démarre toujours en plein écran fenêtré à la résolution native (BACKLOG P2 n°7).
  - Provenance : `ProvenanceStatus.Unknown = 0` ; chaque `Validate()` signale une provenance absente ou sans statut, et `GameDataCatalog.Errors` le rapporte ; une énumération ne se lit que par le nom d'une seule valeur ; 87 tests verts dans Unity et hors Unity.
  - Revue adversariale du changement : 27 constats, 22 confirmés et corrigés, 5 réfutés (`Docs/QA/2026-11-29-revue-reglages-provenance.md`).
  - Pièges : `package remove --wait true` répond « the Editor closed the connection » alors que le retrait a eu lieu (vérifier par `package status` et le manifeste). Une revue de huit agents a épuisé la fenêtre de 5 h du plan Pro : pas plus de quatre agents par workflow.

## Prochaine action

### Phase 4 : schéma de données version 1 (2026-12-01, commité)

- Décisions de l'utilisateur : jeu personnel aux vrais noms par pack local, équipe à soi, menu de triche F1 (ADR-033) ; personnalités des vrais joueurs d'après les sources publiques, trait par trait, sinon tirées au hasard dans une bande autour du neutre (ADR-035, ADR-037) ; départ depuis les effectifs actuels (ADR-036) ; note de collectif à la manière de FIFA (ADR-037, conception, recherche `Research/genre/chimie-collective.md`).
- Schéma version 1 (ADR-034, `Docs/DATA_SCHEMA.md`) : lecture stricte (version, clés en double, entiers et dates exacts, champs obligatoirement écrits), dates partielles, origine et préfixes réservés, provenance par bloc et preuve par trait, `Player`, `StaffMember`, `Organization`, `Tournament`, `WorldParams`, `TacticalTechnology`, packs chargés à la demande (fiche fautive écartée sans bloquer), `Tools/migrations`. Relu avant et après le code (`Docs/QA/2026-11-30-revue-conception-schema-v1.md`, relecture du 2026-12-01 corrigée).
- Vérifié : 277 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement, runner sur 3 ans et 5 graines (code 0).
- Validateurs entre fichiers (ADR-038, commité le 2026-12-05) : relus (28 constats, 21 confirmés), corrigés, puis revérifiés ; 366 tests verts hors Unity et dans l'éditeur, console propre, `Tools/validators` code 0 sur `Data/`. Rapport : `Docs/QA/2026-12-05-revue-validateurs.md`. La garde des noms réels reste incomplète (prochaine action n°1).
- `.claude/` aligné sur l'ADR-038 par la session principale le 2026-12-08 : `.claude/rules/data.md` (fiches de pack écartées ou gardées, outil à 0 avant tout commit qui touche `Data/`, garde des noms réels), étape 5 du skill `ajouter-entite`, agent `ingenieur-donnees`. Hook de commit installé le même jour : `.claude/hooks/garde-commit.sh`, déclaré dans `.claude/settings.json` (essai 45 sur 45) ; il ne s'applique qu'aux sessions lancées après l'installation.
- `EM_LIQUIPEDIA_CONTACT` (ADR-048, Q22 tranchée le 2026-12-23) : l'agent la passe en préfixe d'une seule commande réseau lancée par l'outil Bash, avec l'adresse que l'utilisateur a donnée, après son accord pour chaque exécution ; jamais `export`, jamais dans un onglet du Terminal ni dans un fichier.

## Prochaine action

0. **ADR-039 appliqué dans le code le 2026-12-09** (vrais noms dans `Data/`, dépôt public) :
   - le chargeur admet les entités `Fictional` et `Real` dans `Data/` (`Generated`, `Custom` et `Unknown` y restent refusés) ;
   - `PublicDataRules` refuse tout contenu privé d'une entité réelle de `Data/` : personnalité, tempérament, défauts, attributs, contrats, instantanés de structure, occupation et langues du profil, notes et doutes sur une personne, blocs non `Sourced`, date de naissance complète. Une fiche fictive qui porte un identifiant externe est aussi refusée ;
   - une classification par réflexion fige chaque propriété des types contrôlés, et le lecteur JSON refuse une clé qui vise une propriété en lecture seule ;
   - la garde des noms réels est retirée, avec l'option `--no-local-packs` de l'outil ; `Data/LICENSES.md` est créé ;
   - vérifié : 368 tests verts hors Unity et dans l'éditeur, console propre, outil code 0 ; quatre tours de relecture par mutations.
   - Session principale, fait le 2026-12-13 : `.claude/rules/data.md` (chargeur, `--packs`, `PublicDataRules` à la place de la garde, notes des structures et tournois réels, compléments de pack et bloc `details` de l'ADR-040, `nameProvenance` de l'ADR-041), `CLAUDE.md` §5, §8 et carte, agent `ingenieur-donnees`, skill `ajouter-entite` ; hook de commit recopié depuis son projet.
   - Pas encore fait : tests de garde mineurs (BACKLOG P0 n°8 et n°12).
   - Utilisateur : le pack local `UserData/packs/noms-reels` est sans objet depuis l'ADR-041 ; il peut le supprimer.
0 bis. **Complément de pack implémenté le 2026-12-11 (ADR-040)** :
   - un pack `Real` de `UserData/packs/` porte, dans `complements/players|staff|teams/`, les blocs privés d'une entité réelle de `Data/` (personnalité, tempérament, attributs, `details`, contrats, instantanés de structure) ; jamais de `flaws` ;
   - `occupation` et `languages` quittent le profil pour un bloc `details`, interdit dans `Data/` pour un réel (schéma v1 changé sur place : aucune fiche de joueur ni de staff n'existait) ;
   - fusion après les packs et avant les validateurs : provenance propre exigée pour chaque bloc, contrats rattachés à précision égale, annulation du complément si la cible devient invalide, tout dans `PackIssues` sans valeur privée ; garde à l'écriture (`DataJsonWriter.WriteEntity`, `ComplementGuard`) ; `Tools/validators --packs` donne des comptes, le détail avec `--details`, et sort avec 1 pour un complément ou un contrat sans cible ;
   - vérifié : 426 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement, outil code 0 ; deux relectures par mutations (100 mutations au second tour, 85 tuées ; survivantes : gardes inaccessibles par fichier, documentées, et BACKLOG P0 n°12).
1. Historique : le nom réel cité autrefois par `Docs/BACKLOG.md` reste dans l'historique publié (depuis 0cf1a90) ; l'utilisateur a choisi de ne pas réécrire l'historique (2026-12-08). Le cinquième tour de la garde est abandonné (garde retirée par l'ADR-039).
0 ter. **Noms réels sourcés le 2026-12-13 (ADR-041)** :
   - chaque palier et circuit des trois écosystèmes porte `nameProvenance` (`Sourced` ou `Design` seulement) ; 55 noms écrits, dont ESEA Open, Intermediate, Main et Advanced, FACEIT (niveaux 1 à 10), Regional Major Rankings (RMR), Major Regional Qualifiers (MRQ) et Counter-Strike Major ; des libellés `Design` pour les regroupements (Tier 1, Tier 2-3) ; le jeu s'appelle « Counter-Strike » ;
   - recherche bornée et revérifiée source par source : `Research/ecosysteme/noms-des-circuits.md` (47 confirmés, 9 corrigés, aucun refusé ; CCT écarté faute de page lue ; ESEA Open incertain depuis janvier 2026) ;
   - un nom `Design` de `Data/` a une source et des notes, contrôlé par `DataValidator` ;
   - vérifié : 502 tests verts hors Unity et dans l'éditeur, console propre, outil code 0 ; trois tours de relecture par mutations.
0 quater. **Niveau global `RatingModel` (ADR-042), fait le 2026-12-13** :
   - conception : trois propositions indépendantes notées par un juge, synthèse dans `Docs/QA/2026-12-13-conception-rating-model.md` ; ADR-042 (et note à l'ADR-037 : un dossier par type) ;
   - code : `Assets/_Project/Scripts/Sim/Core/Ratings/` (modèle, calcul du niveau et du niveau dans un rôle, explications au `DecisionLog`, budget d'attributs), `Data/world/rating-models/cs-moderne.json` (`Design`), branchement dans `GameDataCatalog`, `DataValidator` (un modèle par jeu et par date ; `Design` exigé), `DataJsonWriter`, `DataMigrator`, rapport du runner ; `Docs/DATA_SCHEMA.md` ;
   - relecture (`Docs/QA/2026-12-13-revue-rating-model.md`) : 3 importants et 9 mineurs, corrigés ; les 8 mutations survivantes et 8 nouvelles, toutes tuées ;
   - vérifié : 581 tests verts hors Unity et dans l'éditeur, console propre, outil code 0 ;
   - reste avec l'import : l'estimateur d'un joueur réel (fenêtre glissante, ancre `TierParams.averageLevel`, `Estimate<T>`), montants de `WorldParams` nullables (P1 n°9).
0 quinquies. **Date d'état de `Data/` (ADR-043), faite le 2026-12-13** :
   - `DataState` (`Data/world/data-state/etat-cs.json`, null tant qu'aucun import) ; règles dans `DataValidator` ; départ de carrière par `GameDataCatalog.CareerStartIssue` (exactement la date d'état, sinon la `referenceDate` du pack réel) ; constat pour un pack réel d'une autre date ; runner ;
   - relecture par mutations corrigée ; 611 tests verts hors Unity et dans l'éditeur ;
   - session principale, fait le 2026-12-23 : `CLAUDE.md` §1 et `.claude/rules/data.md` (date d'état, règle de départ) alignés ;
   - l'import écrira `stateDate` (jour de l'import, `Sourced`, source « consulté le AAAA-MM-JJ »).
0 sexies. **Outil d'ingestion Liquipedia, hors ligne, fait le 2026-12-13** :
   - `Tools/ingestion` : API `action=query` seulement, gzip, un client, 2 s entre requêtes même d'une exécution à l'autre, verrou, cache dans `Data/_cache/liquipedia/`, arrêt sur 429 et 5xx, commande `--pages "A|B|C"` (trois titres au plus) ; `Docs/TOOLS.md` ;
   - relu par mutations et corrigé ; 72 tests (faux serveur), aucun appel réel ;
   - reste avant l'import complet : expiration du cache et vérification des révisions (BACKLOG P0 n°2).
   - **Essai réel fait le 2026-12-14**, avec l'accord de l'utilisateur : ZywOo, Team Vitality, BLAST/Major/2025/Austin, une requête, code 0 ; compte rendu `Research/ecosysteme/essai-liquipedia-wikitext.md`. La variable était propre au seul processus lancé (préfixe de la commande dans l'outil Bash, aucune écriture dans un fichier ni dans l'historique d'un shell interactif).
   - Constat : joueurs (`Infobox player`, `{{TH}}` datés) et équipes (`Infobox team`, `Squad`/`Person` datés) se lisent dans le wikitext ; le classement final d'un tournoi récent n'y est pas (calculé par Lua depuis les sous-pages des phases). Second essai le même jour (trois sous-pages du Major, une requête) : les matchs y sont complets ; **ADR-044** : résultats lus dans le wikitext des sous-pages, classement calculé par l'import et contrôlé par la dotation, codes d'équipe résolus par les pages de modèles ; ni `action=parse` ni clé LiquipediaDB pour la v0.1.
0 septies. **Lecteur de résultats de tournoi (ADR-044), fait le 2026-12-14** :
   - `Tools/ingestion` : `WikiParser`, `MatchReader`, `PhaseStandings` (tableau `Bracket/N`, phase suisse), `TournamentResults` (composition, contrôle par la dotation) ; commande hors ligne `--results "<page>"` ;
   - relu par mutations et corrigé ; 126 tests (extraits fictifs) ;
   - sur le Major d'Austin : refus de classer, comme voulu (Stage 2 absente du cache ; plusieurs codes pour une même équipe dans une même page) ;
   - formats non couverts listés dans `Docs/TOOLS.md` et BACKLOG P0 n°2 (dotation ancienne, 3e place, double élimination, poules, forfait).
   - troisième essai (deux requêtes) : phase 2 du Major en cache, classée ; les codes d'équipe ne se résolvent ni par une page de modèle (`Template:TeamTemplate/vit`, `Template:Team/vit` manquantes) ni par `prop=templates` (commande `--templates` ajoutée, 153 tests) : stockage propre à Liquipedia. Voie recommandée : `action=expandtemplates` par lots, réservé aux codes (à décider en amendant l'ADR-044).
   - **ADR-045** : codes résolus par `action=expandtemplates` par lots (30 s) ; `--teamcodes` écrit (203 tests, 8 mutations tuées), sans relecture adversariale ni appel réel ; `--results` fusionne les codes d'une même équipe. Essai : `EM_LIQUIPEDIA_CONTACT='…' dotnet run --project Tools/ingestion -- --teamcodes "BLAST/Major/2025/Austin"`, puis `--results` sur la même page.
   - **Essai fait le 2026-12-15** (accord de l'utilisateur, une requête) : 37 codes résolus, alias fusionnés ; `--results` sur le Major d'Austin donne le classement complet de 32 équipes, contrôlé par la dotation (code 0). Six requêtes en tout depuis le premier essai.
   - Relecture QA 14 (2026-12-15) : aucun bloquant avant écriture dans `Data/` ; importants : lien rouge non détecté en `prop=wikitext` (vérifier par `prop=info` et `redirects=1`), normalisation des codes différente entre collecteur et lecteur de matchs, jour de consultation des codes (2026-12-15) non comparé à celui des pages (2026-12-14). Détail au BACKLOG P0 n°2.
   - Corrections faites le 2026-12-15 (263 tests, 6 mutations tuées) : le Major d'Austin n'est plus classé tant que ses pages et ses codes ne sont pas relus le même jour et les pages d'équipe vérifiées ; il faut d'abord le rafraîchissement du cache.
   - Rafraîchissement du cache fait le 2026-12-15 : `--refresh "<page>"` (révisions par lots de 50 sans contenu, relecture des pages changées ou lues un autre jour), cache négatif daté ; 286 tests, 4 mutations tuées ; pas encore de relecture adversariale ni d'appel réel. Essai suivant (accord de l'utilisateur) : `--refresh "BLAST/Major/2025/Austin"`, `--teamcodes "BLAST/Major/2025/Austin" --refresh-codes`, `--results "BLAST/Major/2025/Austin"`, le même jour ; environ cinq requêtes (une légère, une ou deux de contenu, un `expandtemplates`, un `prop=info`).
   - Relecture QA 17 de `--refresh` (2026-12-15) : aucun bloquant, 4 importants à corriger **avant** l'essai réel (fiche périmée lue par `--results`, code 0 sur découverte en échec et redirections, retéléchargement d'une page inchangée, mutations survivantes) ; détail au BACKLOG P0 n°2.
   - Corrigé le 2026-12-17 (ADR-043 précisé : jour de vérification, page manquante qui l'emporte, garde fermée), relu (QA 18, `Docs/QA/2026-12-17-revue-corrections-refresh.md`) et corrigé encore : 351 tests, 28 mutations tuées. Session principale, fait le 2026-12-23 : `.claude/rules/data.md` décrit la requête légère de révision.
   - **Cinquième essai fait le 2026-12-17** (accord de l'utilisateur, trois requêtes, code 0) : pages vérifiées le jour même sans relecture, 36 codes vérifiés sur 37 (`stream team` : page inexistante ; `team usa blast` : redirection ; tous deux hors classement), classement complet de 32 équipes avec pages et codes du même jour. Neuf requêtes en tout.
   - **ADR-046 (2026-12-17)** : `ImportMap` (`Data/world/import-maps/liquipedia-cs.json`, `Design`), `--teams`, `--import --out` (essai à blanc hors dépôt), `--apply`, liste des licences générée dans `Data/LICENSES.md` et contrôlée par `Tools/validators` ; 469 tests d'ingestion, 645 SimHarness, validateurs à 0 ; essai à blanc sur le cache réel refusé comme prévu (31 pages d'équipe absentes). **Ne pas lancer `--apply` réel** avant les corrections de QA 19 (`Docs/QA/2026-12-17-revue-import-data.md`). Passage dans Unity (compilation, EditMode, `.meta` écrits à la main) non fait.
   - Corrections de QA 19 faites le 2026-12-17 et relues (QA 20, `Docs/QA/2026-12-17-revue-corrections-import.md`) : aucun bloquant ; restent I-A (une sous-page renommée d'un tournoi déjà importé bloque tout, même son réimport), I-B (9 mutations survivantes, sondes prêtes), et des mineurs de sûreté du journal (`../`, écriture non vidée sur disque, chemins `\\.\` et `\\localhost\`). Hypothèse « Qualifier » de `ImportMap` à vérifier par un essai borné (questions ouvertes I1 à I3).
   - Corrections de QA 20 faites le 2026-12-17 (pas de relecture adversariale de ce tour ; 37 mutations tuées, simulation d'import réel S1 à S6 verte) : I-A, I-B, chemins `--out` résolus, journal borné à `Data/`, écritures vidées sur disque, licences contrôlées par révision et jour, journal inachevé refusé par `--teams`, `--refresh` et `GameDataCatalog`, résultat d'une structure dissoute refusé. Restes mineurs au BACKLOG P0 n°2.
   - **2026-12-23** : passage dans Unity fait (compilation, 663 tests EditMode verts, console sans erreur ni avertissement, `.meta` écrits à la main acceptés ; m-i réglé, `ValidatorCli` noté dans `ARCHITECTURE.md`). Relecture adversariale QA 21 des corrections de QA 20 (deux relecteurs, deux vérificateurs ; `Docs/QA/2026-12-23-revue-corrections-qa20.md`) : 13 constats confirmés, aucun bloquant pour la première écriture (un seul tournoi). À corriger avant le deuxième import : A-I1 (deux tournois de `Data/` en défaut se bloquent l'un l'autre ; décidé : `--import "A|B"` régénère plusieurs tournois en un passage), A-m3 (test manquant, mutation survivante), et 11 mineurs listés au BACKLOG P0 n°2 (dont B21-5 : `disbanded` complet écrit `+ 1 jour`). Coût : la relecture a pris environ 70 points de la fenêtre de 5 h ; prévoir les corrections en deux workflows séparés.
   - Q22 tranchée le 2026-12-23 (ADR-048) : l'agent passe `EM_LIQUIPEDIA_CONTACT` en préfixe de chaque commande réseau, après l'accord de l'utilisateur pour cette exécution ; la première écriture réelle peut se faire avec cet accord. Message de `ContactProvider` et aide de `Cli.cs` à aligner (BACKLOG P0 n°2).
   - Première écriture réelle (accord de l'utilisateur, 2 requêtes) : `--refresh`, `--teamcodes --refresh-codes` si un autre jour, `--teams "BLAST/Major/2025/Austin"`, puis `--import "BLAST/Major/2025/Austin" --out <dossier hors dépôt>`, relecture du résultat, `--apply`, `dotnet run --project Tools/validators`.
2. Import Liquipedia (P0 n°2), complément de pack et noms sourcés faits ; préalables faits (date d'état de `Data/`, ADR-043) : essai borné de trois pages, puis identités, équipes et résultats sourcés dans `Data/` (liste de `Data/LICENSES.md` à tenir), blocs privés dans un pack ; `RatingModel` et méthode d'estimation faits (ADR-042), l'estimateur s'écrit avec l'import.
3. Personnalités sourcées des joueurs les plus connus (P0 n°3) ; note de collectif et tirage des traits de fiction (P0 n°4, ADR-037).
4. Utilisateur : activer « Keep my email private » dans GitHub (ADR-031).
5. Session principale : relecture indépendante de l'alignement des consignes (f512d8d) et de l'ADR-048, reportée : la fenêtre de 5 h était à 79 % le 2026-12-23.

## Commandes utiles

- Tests hors Unity : `dotnet test Tools/SimHarness/EM.Sim.Tests`.
- Tests de l'ingestion (faux serveur, aucun réseau) : `dotnet test Tools/ingestion/EM.Ingestion.Tests`.
- Runner : `dotnet run --project Tools/runner -- --from 2026-01-05 --years 3 --seeds 1-5 --name <sujet>` (aide : `--help`).
- Ouvrir l'éditeur depuis un onglet du Terminal (la licence est liée à la session de l'utilisateur) : `unity open D:\JEUX\CLAUDE --batchmode --until-ready` ; état : `unity status --project-path D:\JEUX\CLAUDE` ; fermer : `unity close D:\JEUX\CLAUDE`.
- Tests dans Unity, éditeur ouvert : `unity command test run --mode editor --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli` (valeurs documentées de `--mode` : editor, playmode, all).
- C# dans l'éditeur ouvert : `unity command script eval --file <fichier.cs> --project-path D:\JEUX\CLAUDE --caller plugin --skill unity-cli`.

## Pas encore fait

- Contenu des scènes (amorce, `UIDocument`, `PanelSettings`), menu F1 et choix d'inclure `EM.DebugTools` dans les builds publiés (phase 7).
- Moteur de saison, moteur de round (duels, utilitaires), générateur de joueurs, modèle de joueur complet (phase 5).
- Noms neutres par défaut des armes et des cartes (ADR-012 ; avant le premier build distribué, ADR-031) ; provenance par valeur des règles datées (toutes `Unverified`).
- Données non embarquées dans un build (`Docs/BACKLOG.md`, P1 n°12).
- Recherche ouverte : questions non résolues de `Research/questions-ouvertes.md` ; cibles « à sourcer » des critères de calibration.
