# CHANGELOG

Format : une section par jalon, du plus récent au plus ancien.

## Non publié — corrections de `--refresh` (2026-12-17, QA 17 et QA 18, ADR-043 précisé)

- Jour de vérification : une révision constatée inchangée par la requête légère (`redirects=1`) note `verifiedLocalDay` sans relire le contenu ; `--results`, le constat des jours différents et « À citer » lisent ce jour.
- Redirections suivies (fiche de la cible sous le titre demandé, alias noté, jamais de fiche écrasée par `#REDIRECT`) ; `--refresh` sort avec 1 quand la découverte échoue ; plafond de 200 pages par tournoi ; annonce du nombre maximal de requêtes.
- Pages manquantes : la note l'emporte sur la fiche en cache ; elle est aussi gardée dans la fiche ; un fichier `missing-pages.json` illisible bloque le classement ; `--retry-missing`.
- 351 tests (`EM.Ingestion.Tests`), 28 mutations tuées ; aucun appel réel.

## Non publié — rafraîchissement du cache (2026-12-15, QA 11 I3)

- `Tools/ingestion --refresh "<page du tournoi>"` : découvre la page et ses sous-pages, compare les révisions par une requête légère (`prop=revisions`, `rvprop=ids|timestamp`, sans contenu, 50 titres par requête, 2 s), puis relit les pages changées, absentes ou lues un autre jour, pour que tout le tournoi soit lu le même jour ; sortie par page (inchangée, relue, manquante) ; code 0 si tout le tournoi est en cache au jour courant.
- Cache négatif daté (`missing-pages.json`) : une page manquante n'est pas redemandée le même jour.
- Enchaînement documenté et testé : `--refresh`, puis `--teamcodes --refresh-codes`, puis `--results`.
- 286 tests (`EM.Ingestion.Tests`), 4 mutations tuées ; aucun appel réel, pas encore de relecture adversariale.

## Non publié — codes d'équipe vérifiés (2026-12-15, ADR-045 précisé)

- Relecture QA 14 corrigée : seuls les liens de l'espace de noms principal sont retenus ; chaque page est vérifiée par `action=query&prop=info&redirects=1` (50 titres, 2 s) ; page manquante = code non résolu, redirection suivie ; `--results` n'utilise que des codes vérifiés et exige que chaque équipe classée soit une page de la table.
- Une seule normalisation des codes pour le collecteur et `MatchReader` ; codes contenant `[[`, `{{` ou `|` refusés ; équipe listée deux fois signalée ; `teamcodes.json` validé à la lecture ; `--refresh-codes` ; rien n'est envoyé si une sous-page manque ; `.cadence-expand` illisible impose 30 s.
- Le jour des codes entre dans le constat « pages lues des jours différents » (bloquant, comme pour les pages, ADR-043).
- 263 tests (`EM.Ingestion.Tests`) ; 6 mutations tuées. Aucun appel réel.

## Non publié — résolution des codes d'équipe (2026-12-14, ADR-045)

- ADR-045 (amende l'ADR-044) : les codes d'équipe des matchs se résolvent par une requête `action=expandtemplates` par lot (`{{Team|code}}`, premier lien vers une page d'équipe), au plus une toutes les 30 s, jamais pour les résultats.
- `Tools/ingestion --teamcodes "<page>"` : codes de la page et de ses sous-pages en cache, POST d'au plus 50 codes, liens rouges et absence de lien non résolus, cache `teamcodes.json` (jour et instant de lecture) ; `--results` fusionne les codes d'une même équipe avant de classer et bloque sur un code non résolu.
- 50 tests sur faux serveur (203 en tout) ; 8 mutations sur les gardes nouvelles, toutes tuées. Aucun appel réel : l'essai attend l'accord de l'utilisateur.

## Non publié — liste des modèles d'une page (2026-12-14)

- `Tools/ingestion --templates "<page>"` : une requête `action=query&prop=templates` (espace 10, `tllimit=max`), mêmes client, cadence, verrou et arrêts que `--pages` ; réponse tronquée (`continue`) : code 1 ; liste mise en cache (`templates~…`). 27 tests sur faux serveur (153 en tout).
- Troisième essai : aucun modèle d'équipe n'est transclus par une phase du Major ; la résolution des codes d'équipe demande une autre voie (`Research/ecosysteme/essai-liquipedia-wikitext.md`).

## Non publié — lecteur de résultats de tournoi, hors ligne (2026-12-14, ADR-044)

- Deux essais réels Liquipedia (accord de l'utilisateur, deux requêtes) : `Research/ecosysteme/essai-liquipedia-wikitext.md` ; ADR-044 (résultats lus dans le wikitext des sous-pages, classement calculé par l'import).
- `Tools/ingestion` : analyseur de wikitext sans exception (`WikiParser` : modèles imbriqués, refs, commentaires, `abbr`, `nowiki`, `pre`, `noinclude`), lecture des matchs (`MatchReader` : vainqueur à la majorité des cartes prévues, prolongations, cartes `skip`), classement d'un tableau `Bracket/N` (N borné) et d'une phase suisse par les bilans (`PhaseStandings`, l'ordre affiché n'est jamais lu), composition des phases et contrôle par les `Slot` de la dotation et `team_number` (`TournamentResults` : équipe classée une fois, plages contiguës).
- Commande hors ligne `--results "<page>"` : lit le cache, aucune requête ni contact ; code 0 seulement pour un classement complet et contrôlé. Sur le Major d'Austin : code 1 (sous-page Stage 2 absente, codes d'équipe en double dans une même page), comme attendu.
- Relecture par mutations corrigée : 126 tests (`EM.Ingestion.Tests`, extraits fictifs) ; les 8 survivantes et 2 nouvelles mutations tuées.

## Non publié — outil d'ingestion Liquipedia, hors ligne (2026-12-13, P0 n°2)

- `Tools/ingestion` (`EM.Ingestion`) : API MediaWiki `action=query` seulement (jamais `action=parse` ni HTML), plusieurs titres par requête, un seul client HTTP en gzip, User-Agent `EsportManager/0.1 (<contact>)` lu dans `EM_LIQUIPEDIA_CONTACT` (refus de démarrer sans elle ; valeur jamais affichée ni écrite ; ASCII imprimable seulement).
- Cadence : 2 s au moins entre deux requêtes, aussi d'une exécution à l'autre (`Data/_cache/liquipedia/.cadence`) ; verrou exclusif contre deux instances ; arrêt sans nouvelle tentative sur 429 (avec `Retry-After`) et 5xx ; réponse inattendue ou incomplète (`continue`) : code 1, rien en cache.
- Cache systématique dans `Data/_cache/liquipedia/` (ignoré par git) : une fiche par page (révision, horodatage, instant UTC et jour local de consultation, wikitext), alias des titres normalisés, fiche illisible ou d'un autre titre signalée puis remplacée.
- Commande d'essai `--pages "A|B|C"` (trois titres au plus) : résumé par page (révision, taille, modèles de premier niveau, permalien `oldid` à citer). Rien n'est écrit dans `Data/` hors du cache.
- Relecture par mutations : aucun bloquant, 5 importants et 10 mineurs ; corrigés sauf l'expiration du cache et la vérification des révisions (BACKLOG, avant l'import complet). Les 6 survivantes et 3 nouvelles mutations sont tuées ; 72 tests (`EM.Ingestion.Tests`, faux serveur, aucune requête réelle).

## Non publié — date d'état de `Data/` (2026-12-13, ADR-043)

- Type `DataState` (`EM.Data`) et dossier `Data/world/data-state/` : `stateDate` (date complète, écrite, null = aucun état réel importé) par jeu ; premier fichier `etat-cs.json`, null et `Design`. Branché dans `GameDataCatalog` (`DataStates`, `StateDateOf`), `DataJsonWriter`, `DataMigrator`.
- `DataValidator` : une date d'état par jeu ; date écrite = `Sourced` avec une source qui cite la date ; null = `Design` ; une entité réelle de `Data/` exige une date d'état (une erreur par jeu) ; un tournoi réel de `Data/` avec résultats qui finit le jour de la date d'état ou après est refusé.
- Départ de carrière (amende l'ADR-036) : `GameDataCatalog.CareerStartIssue(jeu, date)` : exactement la date d'état, sinon la `referenceDate` du pack réel chargé, sinon toute date ; un départ avec une heure est refusé. Règle de la v0.1 : la remontée ère par ère demandera des états datés par ère (ADR à venir).
- Pack réel d'une autre `referenceDate` que la date d'état : un constat dans `PackIssues`, pack gardé.
- Rapport du runner : date d'état de chaque jeu, et un avertissement si `--from` en diffère.
- Relecture par mutations : aucun bloquant, 3 importants et 9 mineurs corrigés ; les 3 mutations survivantes et 3 nouvelles, tuées.
- Tests : `DataValidatorTests.DataState`, fixture `TestDataStates`, ajouts aux tests de données ; 611 tests verts hors Unity et dans l'éditeur.

## Non publié — niveau global `RatingModel` (2026-12-13, ADR-042)

- Espace de noms `EM.Sim.Core.Ratings` :
  - `RatingModel` (un vecteur de poids par rôle de position, couche IGL, familiarité, règles du budget ; `Validate()`) ;
  - `LevelAttribute` et `LevelAttributes` (neuf attributs du niveau, lecture et écriture d'un instantané), `AttributeVector`, `RoleKey` ;
  - `RatingCalculator` : `Level`, `Explain`, `Familiarity`, `FamiliarityPenalty`, `LevelInRole`, `ExplainInRole` (familiarité lue, origine, pénalité, plancher, au `DecisionLog`), `Overall` ;
  - `AttributeBudget` : `Fit` (cible atteinte exactement, attribut clé au-dessus de niveau − marge), `Typical`, `CheckProfile` (messages sans valeur).
- `Data/world/rating-models/cs-moderne.json` (`Design`, à calibrer en phase 5). Branché dans `GameDataCatalog` (`RatingModels`, `RatingModelAt(jeu, date)`), `DataValidator` (un modèle par jeu et par date de début ; provenance `Design` exigée), `DataJsonWriter`, `DataMigrator` ; rapport du runner (nombre de modèles).
- `Docs/DATA_SCHEMA.md` : section `RatingModel` ; ADR-042 (conception par trois propositions notées, `Docs/QA/2026-12-13-conception-rating-model.md`) ; note à l'ADR-037 (un dossier par type).
- Relecture adversariale (`Docs/QA/2026-12-13-revue-rating-model.md`) : 3 constats importants et 9 mineurs corrigés. Profil type toujours possible par construction ; tous les modèles de `Data/` contrôlés au pas de 0,25 ; correspondance attribut ↔ champ testée champ par champ ; profils types figés ; bornes de `Validate()` ; rôles voisins absents refusés ; dossiers du catalogue connus du migrateur et de l'écrivain. Les 8 mutations survivantes et 8 mutations du code ajouté sont tuées.
- Tests : `RatingModelTests`, `AttributeBudgetTests`, fixture `TestRatings`, ajouts à `DataFilesTests`, `DataValidationTests`, `DataValidatorTests`, `WriterAndMigrationTests` ; 581 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement.

## Non publié — noms réels des paliers, circuits et du jeu (2026-12-12, ADR-041)

- `TierDefinition` et `CircuitDefinition` : `NameProvenance` obligatoire (`[MustBeWritten]`, clé `nameProvenance`) ; `EcosystemDefinition.Validate()` refuse un nom sans provenance, un statut autre que `Sourced` ou `Design`, un `Sourced` sans source, un doute sans notes.
- `Data/world/ecosystems/` : les trois fichiers portent le vrai nom sourcé (ESEA Open à Advanced, FACEIT, RMR, Major Regional Qualifiers, Counter-Strike Major) ou un libellé `Design` pour une abstraction (Circuit Tier 1, ladders et coupes ouvertes, circuits Tier 2-3) ; le CCT est écarté faute de source lue. `league-open` et `tier-amateur-open` de `moderne-2025-vrs` sont `uncertain` (réforme ESEA de janvier 2026).
- `CounterStrikeModule.DefaultDisplayName` : « Counter-Strike » (source dans le commentaire).
- Migration v0 → v1 : un écosystème reçoit `nameProvenance` en `Design` sur chaque palier et circuit (`DataMigrator.EcosystemToVersion1`).
- Règles ajoutées à la relecture : un nom `Design` sans notes (« libellé Design sans notes ») et un `defaultName` vide (« nom manquant ») sont refusés ; chaque nom `Design` de `Data/` a une source.
- Tests : `EcosystemNameTests` (table des 55 noms, migration à blanc, nom sourcé conservé) ; fixture `TestWorld.DesignName()` ; 502 tests verts hors Unity et dans l'éditeur. Règle des noms `Design` de `Data/` (source et notes) contrôlée par `DataValidator`.

## Non publié — complément de pack (2026-12-11, ADR-040)

- Types `PlayerComplement`, `StaffComplement`, `OrganizationComplement` (`EM.Data`, `Assets/_Project/Scripts/Data/Complements/`) : un pack `Real` porte, sous `complements/players/`, `staff/` et `teams/`, les blocs privés d'une entité réelle de `Data/` (personnalité, tempérament, attributs, détails, contrats, instantanés), sans `flaws`, avec une provenance propre par bloc, jamais héritée.
- Schéma version 1 modifié sur place (aucune fiche de joueur ni de staff n'existait) : `occupation` et `languages` sortent de `PlayerProfile` pour `Player.Details` ; `StaffProfile` est remplacé par `StaffMember.Details` ; le bloc est interdit dans `Data/` pour un réel (`PublicDataRules.DetailsRefused`, remplace `OccupationRefused` et `LanguagesRefused`). La migration v0 vers v1 écrit `details` (`DataMigrator.PersonToVersion1`).
- Fusion (`GameDataCatalog.ApplyComplements`, après les packs, avant `DataValidator`) : cible réelle de `Data/` sans erreur, bloc visé vide, `Validate()` de la cible et contrôle circuit et écosystème des instantanés ensuite, tout annulé en cas d'erreur ; contrats rattachés par structure, début à précision égale (et statut, ou poste) ; tout dans `PackIssues`, sans valeur privée (`AttributeScale.Check` et `IsoCodes.CheckList` ne citent plus la valeur fautive). Orphelin : « cible renommée en Y » par `externalIds`, sans application automatique.
- Garde à l'écriture : `DataJsonWriter.WriteEntity(racine, entité)` (chemin déduit, tout `CheckEntity` appliqué), `ComplementGuard` (table faible) et refus de sérialiser une entité complétée.
- `Tools/validators` : sortie par `ValidatorReport` ; comptes par pack et par catégorie, détail avec `--details` sous l'en-tête « privé : ne pas recopier », code 1 pour un complément ou un contrat sans cible.
- Tests : `PackComplementTests` (fusion de chaque bloc, cible absente, fictive, d'un autre type, en erreur ou renommée, provenance absente, contrats sans correspondance, ambigus, hors monde, à date moins précise, poste double, annulation, instantané hors écosystème ou avant la fondation, dossiers, garde à l'écriture, outil, migration, `details`) ; test par réflexion des membres de chaque complément (`DataValidatorTests`). 426 tests verts hors Unity et dans l'éditeur.

## Non publié — vrais noms dans `Data/`, garde retirée (2026-12-09, ADR-039)

- Chargeur : `Data/` admet les entités `Fictional` et `Real` ; `Generated`, `Custom` et une origine absente y restent refusées.
- Contrôle « rien de privé dans `Data/` » (`PublicDataRules`, `EM.Data.Validation`) : une entité réelle de `Data/` est `Sourced` avec au moins une source (fichier et blocs), naissance à l'année, sans personnalité, tempérament, défaut, attributs, contrat, instantané de structure, note ni doute sur une personne ; liste blanche écrite dans `Docs/DATA_SCHEMA.md`.
- Garde des noms réels retirée (code, `LeakGuardIssues`, `GuardedNameCounts`, `--no-local-packs`, contrôle des packs locaux par `Tools/validators`) ; `DataValidator.Validate` ne prend plus la racine du projet. Les packs de `UserData/` ne se chargent que par `--packs`.
- `Data/LICENSES.md` : attribution Liquipedia (CC-BY-SA 3.0), liste des fichiers importés vide.
- `Tools/validators/garde-commit.projet.sh` : commentaires et message à jour (plus de noms réels).
- Tests : suppression des tests de la garde ; 358 tests verts hors Unity ; nouveaux tests du contrôle (entité propre acceptée, chaque bloc interdit refusé, bloc non `Sourced`, `Sourced` sans source, note et doute, naissance complète, `Generated` et `Custom`, pack `Real` qui garde sa personnalité, type inconnu).
- Pack local `noms-reels` non versé (provenance `Unverified`, sans source).
- Second tour (revue du vérificateur) : tests de chaque contrôle de bloc (identité du joueur, identité, naissance, profil et poste du staff) avec le message propre à `PublicDataRules` ; cas positif (structure et tournoi réels avec notes et doute acceptés) ; `HasSource` retiré de `PublicDataRules` (redondant avec `Provenance.ValidateRequired`, dit dans `Docs/DATA_SCHEMA.md`) ; test d'intégration rétabli (pack `Real` sur une copie du vrai `Data/`, `Errors` et `Warnings` vides) ; fil de détente : une entité `Fictional` de `Data/` avec un `externalIds` non vide est une erreur (`PublicDataRules.CheckFictional`, test) ; commentaires et documents corrigés ; BACKLOG P0 n°6 (complément de pack) et n°7 (provenance des noms de circuits, paliers et module) ajoutés, sans implémentation ; 361 tests verts hors Unity.

- Troisième tour (2026-12-09, décisions du directeur technique) :
  - Profil d'une personne réelle de `Data/` : les rôles seuls ; `occupation` non nulle et `languages` non vides (joueur), `languages` non vides (staff) sont refusées (`PublicDataRules.OccupationRefused`, `LanguagesRefused`), un cas de test par champ et un cas positif ; écrit dans `Docs/DATA_SCHEMA.md` et dans le complément de l'ADR-039.
  - Classification figée par réflexion (`DataValidatorTests`) : toutes les propriétés publiques lisibles et écrivables et tous les champs publics de `Player`, `StaffMember`, `Organization`, `Tournament` et de leurs blocs imbriqués sont rangés dans une table (admis, interdit, ou interdit sur une personne seulement) ; le test échoue pour une propriété non classée ou une entrée disparue ; un second test remplit chaque propriété interdite et vérifie son refus. Le mot « liste blanche » de `DATA_SCHEMA` est corrigé : liste blanche par type, liste noire de champs figée par ce test.
  - Test d'intégration `A_real_pack_on_a_copy_of_the_real_data_does_not_block_the_base_game` : la structure, le staff et le joueur du pack se chargent sur la copie du vrai `Data/` (aucun écart de `Errors`, `Warnings`, un seul constat attendu dans `PackIssues`, un doute de la fixture).
  - Documents : renvois au BACKLOG de `DATA_SCHEMA` (n°6 et n°7), BACKLOG n°1 et n°2, GDD, ARCHITECTURE, commentaire de `DataMigrator`, rapport du runner (« jeu de base versionné »).

- Quatrième tour (2026-12-09, décisions du directeur technique) :
  - Contrat de lecture aligné sur l'écrivain : `JsonDataLoader` retire du contrat les propriétés sans setter public ; une clé JSON qui en vise une est refusée comme un champ inconnu (test `A_key_aimed_at_a_read_only_property_is_refused_like_an_unknown_field`). Tout `Data/` se charge encore.
  - Classification figée : parcours des propriétés publiques en lecture seule de type référence, de chaque argument générique (Dictionary compris) et des struct du projet (`PartialDate` feuille) ; les cinq propriétés calculées de type valeur sont exclues explicitement et vérifiées.
  - Test `A_note_or_a_doubt_is_refused_on_every_provenance_of_a_real_person` : chaque provenance atteignable depuis `Player` et `StaffMember` (énumérée par réflexion), un cas de note et un cas de doute.
  - Test d'intégration : la structure du pack garde un instantané sur un circuit du vrai `Data/`, et le test vérifie qu'il est chargé.
  - Documents : `DATA_SCHEMA` (état cible du complément de pack, contrat du lecteur), `DECISIONS`, BACKLOG n°6 (occupation, langues, fusion par champ du profil).

## Non publié — garde des noms réels, troisième et quatrième tours (2026-12-08)

- Quatrième tour : un doublon de pack d'un identifiant de structure du jeu de base ne masque plus les contrôles de dates de cette structure ni son libellé (régression trouvée par le vérificateur, test ajouté) ; hook projet : lecture de `tool_input.command` par python3, python ou `py -3`, sinon sed. Restes connus (fichiers de pack hors des dossiers lus, hook qui lit `git status` avant la commande, filtre des formes de carte et d'objet trop large, mutations survivantes) : `Docs/QA/2026-12-05-revue-validateurs.md`, quatrième tour.

- Entrées d'un pack de noms sans cible : lues d'après leur identifiant dans le jeu de base (circuit, palier, sponsor ou inconnu : gardée ; carte, objet, module : ignorée). L'exclusion « nom égal au nom de base du même identifiant », calculée sur l'arbre de travail et donc contournable (un vrai nom recopié dans le `defaultName` du même circuit passait), est supprimée : une entrée égale (NFC, casse ignorée) à un nom de `Data/` produit en plus un constat distinct « entrée <id> : nom identique à un nom du jeu de base, à retirer du pack local » (sans le nom). Le constat ne dit pas si la redondance est inoffensive ou si c'est `Data/` qui fuit : il faut lire `Data/` avant de retirer l'entrée.
- Pack local `noms-reels` nettoyé (copie `.bak.txt` à côté du dossier du pack, hors dépôt) : deux entrées redondantes retirées ; 8 noms gardés, l'outil sort avec 0.
- `GameDataCatalog.LeakGuardIssues` : les constats de la garde ne sont plus dans `Errors` (non bloquants pour jouer) ; `Tools/validators` les compte comme des erreurs. `GameDataCatalog.GuardedNameCounts` : noms gardés par pack.
- Champs de `Data/` : « givenName familyName » comparé quand un objet porte les deux ; `label` n'est plus comparé (un libellé cite des cartes et des armes admises) ; un terme égal à une forme tirée d'un identifiant de carte, d'objet ou de module de jeu n'est jamais gardé (ADR-031 ; filtre trop large, à restreindre) ; les termes de moins de 4 caractères, de toute source (pseudo, alias, abréviation, nom de structure, de tournoi, de participant, entrée de noms), sont gardés en égalité exacte avec la valeur entière de `nickname`, `aliases`, `shortName`, `defaultName`, `organizationName` ; fiches réelles écartées dès la lecture gardées aussi.
- Fichier d'un pack `Real` ou `Names` illisible ou écarté à la lecture (lecture stricte, `Validate`, identifiant en double) : compté par pack, sans nom, comme constat de la garde (code 1) ; si son JSON se lit en souple, ses champs de nom sont gardés quand même.
- `Errors` sans id de structure de pack, même écartée à la lecture ou en cascade ; dates d'une structure de pack visée par une entité de base non contrôlées.
- `Tools/validators` : résumé après la garde (pack demandé non chargé compté), nombre de noms gardés par pack, pack `Real` ou `Names` sans nom gardé ou pack local illisible = code 1, une erreur par pack, aide à jour.
- Hook de commit (projet, non installé) : lit seulement `tool_input.command`, se déclenche dès que la commande contient le mot git puis le mot commit (casse ignorée, faux positifs acceptés) si `Data/` est modifié, exclut `commit-tree` et `--grep commit` ; `Tools/validators/garde-commit.essai.sh` rejoue 45 cas sur un dépôt jetable (45 sur 45 par sed, et par python).
- Tests : 402 (366 avant la garde des noms réels du 2026-12-08, plus 36) ; aucun test automatique pour `Program.cs` ; le script d'essai du hook est versionné.

## Non publié — validateurs entre fichiers (2026-12-01)

- `EM.Data.Validation.DataValidator`, appelé par `GameDataCatalog.Load` : références (organisations avec portée des packs et `dependsOn`, joueur du staff, circuit et cartes d'un tournoi, régions et paliers de `WorldParams`, prérequis de technologie sans cycle), circuit des instantanés d'organisation, dates impossibles, appartenances `Active` et postes qui se chevauchent, une année de `WorldParams` par jeu, garde contre la fuite de noms d'un pack réel dans `Data/`.
- `Tools/validators/` (`EM.Validators`) : `dotnet run --project Tools/validators -- [--root <dossier>] [--packs a,b] [--no-local-packs]`. Codes de sortie : 0 propre ; 1 erreurs, pack demandé introuvable ou écarté, données illisibles ; 2 arguments invalides (identifiant de pack vide, `--root` vide ou invalide, aussi dans `Tools/migrations`). Sans `--packs`, contrôle de chaque pack local `Real` ou `Names` pour la garde (« garde : N pack(s) local(aux) contrôlé(s) »).
- Revue adversariale corrigée (ADR-038, 2026-12-05) : la garde des noms réels compare les valeurs décodées des champs de nom (NFC, mot entier, sans provenance, clés ni identifiants), le prénom et le nom seulement ensemble, `organizationName`, les noms de circuits, paliers et sponsors des packs de noms, pour un pack `Real` ou `Names` ; `Errors` et `Warnings` ne citent plus d'entité de pack (détail dans `PackIssues`, doutes de pack préfixés « doute : ») ; une fiche de pack dont une référence est introuvable ou hors de portée est écartée, en cascade jusqu'au point fixe ; instantanés bornés par la vie de la structure, région d'organisation, écosystème en vigueur, paliers de `WorldParams` de l'année et circuit d'entrée du mode A contrôlés ; hook `garde-commit.sh` proposé, pas encore installé (projet : `Tools/validators/garde-commit.projet.sh`) ; 366 tests verts hors Unity et dans l'éditeur ; limites connues de la garde dans `Docs/QA/2026-12-05-revue-validateurs.md`.
- `DataValidatorTests` ; les tests existants qui chargeaient une fiche isolée reçoivent leur contexte (organisations, écosystème, technologie de base).

## Non publié — schéma de données version 1 (2026-12-01)

- Jeu personnel aux vrais noms (ADR-033) : le monde réel vient d'un pack local de `UserData/packs/`, jamais du dépôt public ; équipe à soi ; menu de triche F1 gardé dans les builds de l'utilisateur.
- Schéma de données version 1 (ADR-034), relu avant le code par trois agents (`Docs/QA/2026-11-30-revue-conception-schema-v1.md`) : `schemaVersion` et `Tools/migrations` ; champs obligatoirement écrits ; dates partielles ; origine des entités et préfixes `custom-` et `gen-` ; provenance par bloc ; `Player`, `StaffMember`, `Organization` (remplace `ClubProfile`), `Tournament`, `WorldParams`, `TacticalTechnology` ; packs en dossiers, chargés à la demande, problèmes non bloquants ; noms affichés typés et datés ; ADN scindé en identité et climat ; attributs décimaux ; neuf traits de personnalité.
- Personnalités des joueurs réels tirées de sources publiques, sinon traits de fiction par partie (ADR-035) ; départ depuis l'état le plus récent du pack réel (ADR-036).
- Données migrées : 31 fichiers de `Data/` en version 1, clubs fictifs dans `Data/teams/`.

## Non publié — réglages Unity et provenance imposée (2026-11-29)

### Ajouté
- `ProvenanceStatus.Unknown` (valeur 0) et `Provenance.ValidateRequired` : chaque `Validate()` (`CsRuleset`, `ClubProfile`, `ModeAProfile`, `EcosystemDefinition`, `BuyPolicy`) signale une provenance absente, sans `status` ou hors de l'énumération, et `GameDataCatalog.Errors` le rapporte au chargement ; ADR-032.
- `BuyPolicy.Validate()` (identifiant, `saveBelowWinChance` dans [0, 1], provenance), appelé par `GameDataCatalog`.
- `EcosystemDefinition.Validate()`, qui reprend la validation de `PyramidNavigator`.
- 27 tests EditMode (`DataValidationTests`) : fichier sans provenance ou sans statut dans chacun des cinq dossiers de `Data/`, statut écrit par un numéro, par une liste de noms ou par un nom inconnu, provenance de chaque type de données, seuil de save, ratios NaN.
- Rapport `Docs/QA/2026-11-29-revue-reglages-provenance.md` (27 constats, 22 confirmés, 5 réfutés).

### Modifié
- Statuts de provenance renumérotés de 1 à 4 (`Sourced`, `Estimated`, `Unverified`, `Design`) ; `JsonDataLoader` n'accepte une énumération que par le nom d'une seule valeur définie (ni numéro, ni liste de noms).
- Ratios de `ClubProfile`, `ModeAProfile` et `TeamDna` : NaN refusé, comme pour `BuyPolicy`.
- `EM.Tests.EditMode` référence `Newtonsoft.Json.dll`, pour écrire dans les tests des copies modifiées des fichiers de `Data/`. Fixtures : provenance `Design` pour l'écosystème, le profil du mode A, le club et le profil d'achat.
- Player Settings : `companyName` `EsportManager`, identifiant Standalone `com.esportmanager.game`, fenêtre redimensionnable de 1920 × 1080 en mode fenêtré ; le jeu démarre toujours en plein écran fenêtré à la résolution native.
- `UnityConnectSettings` : valeur par défaut des diagnostics du moteur mise à 0 (`m_EngineDiagnosticsEnabled`) ; sans projet Unity Cloud lié, l'éditeur les tenait déjà pour coupés.
- `Docs/DATA_SCHEMA.md` et `.claude/rules/data.md` (provenance des fichiers de `Data/`, énumérations), `Docs/BACKLOG.md`, `ARCHITECTURE.md`, rapport de revue de la phase 3 (A3, A4, A8, C2), `STATUS.md`.

### Retiré
- Packages `com.unity.collab-proxy`, `com.unity.multiplayer.center`, `com.unity.modules.unityanalytics`, `com.unity.visualscripting` et `com.unity.ai.navigation`. Restent 43 dépendances directes : `com.unity.cinemachine` 3.1.8, `com.unity.ide.rider` 3.1.0, `com.unity.ide.visualstudio` 2.0.26, `com.unity.inputsystem` 1.20.1, `com.unity.nuget.newtonsoft-json` 3.2.2, `com.unity.pipeline` 1.0.1, `com.unity.render-pipelines.universal` 17.3.0, `com.unity.test-framework` 1.6.0, `com.unity.timeline` 1.8.13, `com.unity.ugui` 2.0.0, et 33 modules moteur (`accessibility`, `adaptiveperformance`, `ai`, `androidjni`, `animation`, `assetbundle`, `audio`, `cloth`, `director`, `imageconversion`, `imgui`, `jsonserialize`, `particlesystem`, `physics`, `physics2d`, `screencapture`, `terrain`, `terrainphysics`, `tilemap`, `ui`, `uielements`, `umbra`, `unitywebrequest`, `unitywebrequestassetbundle`, `unitywebrequestaudio`, `unitywebrequesttexture`, `unitywebrequestwww`, `vectorgraphics`, `vehicles`, `video`, `vr`, `wind`, `xr`).
- `PyramidNavigator.Validate`, remplacé par `EcosystemDefinition.Validate()`.

### Vérifié
- `dotnet test Tools/SimHarness/EM.Sim.Tests` : 87 tests verts. Unity : compilation sans erreur ni avertissement, 87 tests EditMode verts dans l'éditeur. Runner sur 3 ans et 5 graines : code 0, aucune erreur de données.
- Revue adversariale (quatre critiques, quatre sceptiques) : les 22 constats confirmés sont corrigés.
- Non vérifié : ce qu'un build envoie réellement à Unity. Les statistiques matérielles (`submitAnalytics: 1`) restent dans les réglages : l'éditeur 6000.3 n'offre aucune interface pour les couper, quelle que soit la licence (ADR-032).

## Non publié — revue de la phase 3 (2026-11-29)

### Ajouté
- Rapport `Docs/QA/2026-11-29-revue-phase-3.md` (45 constats, 31 confirmés) et ADR-030 ; ADR-031 (arbitrages Q18 à Q21).
- Garde-fou `.claude/hooks/garde-sources.sh` (hook `PreToolUse` sur Bash et PowerShell) : refuse les requêtes réseau en ligne de commande vers `hltv.org` et `liquipedia.net` ; WebFetch refusé aussi sur `www.liquipedia.net`.
- Questions Q18 à Q21, tranchées le jour même (`QUESTIONS.md`).

### Modifié
- `CLAUDE.md` : ScriptableObjects réservés à la présentation, runner minimal depuis la phase 3, carte du dépôt (« à venir », `hooks/`), garde-fou cité.
- Agents `designer-ui` et `designer-simulation` : outil `Skill`. `ingenieur-donnees` renvoie à `data.md` pour Liquipedia. Skill `revue-realisme` : période projetée. Règle `sim.md` : runner et nom du rapport.
- `.gitignore` : exceptions génériques pour les projets .NET de `Tools/`.
- `Docs/GDD.md` : cibles à une borne, saison et intersaison définies, critères C3, C13, C14, C16 et C20 précisés, statut de l'écosystème de la v0.1.
- `Docs/DATA_SCHEMA.md` : borne `validUntil` exclue, `killRewards` et `killRewardOverride`, noms exacts de `MapBook` et des multiplicateurs de débauchage, provenance pas encore imposée.
- `Docs/BACKLOG.md` : provenance imposée (P0 n°2), `Data/LICENSES.md` (P0 n°3), données dans un build (P1 n°12), `LICENSES.md` des assets (P2 n°2), écosystèmes `Unverified`, sept types du schéma v1.
- `Docs/TOOLS.md` : chemins personnels retirés, chemins Unity, espace disque daté, contact Liquipedia, règles deny, identité git à trancher. `ARCHITECTURE.md`, `QUESTIONS.md` (Q12) et `STATUS.md` : passages périmés.

### Retiré
- « Esport Manager CS — Guide de mise en place.md » du suivi git : copie locale gardée, fichier ignoré (ADR-031).

### Vérifié
- Commit `5be3fbf` de la session « Fin de la phase 3 » : 60 tests verts hors Unity ; runner sur 3 ans et 5 graines, code 0.
- Hook : refuse curl, Invoke-WebRequest et requests vers les deux sites (code 2) ; laisse passer `git grep` et `dotnet test` (code 0).

## Non publié — fin de la phase 3 (2026-11-29)

### Ajouté
- Assemblies `EM.Game`, `EM.UI`, `EM.DebugTools` et `EM.Editor` (plateforme Editor), vides avec un fichier repère chacune ; références conformes à `Docs/memory/ARCHITECTURE.md` (ADR-029).
- Dossiers `Assets/_Project/UI/` (`UXML`, `USS`, `Themes`), `Art/`, `Audio/`, `Data/`, `ThirdParty/`, chacun avec un README qui dit ce qu'il accueille.
- Scènes vides `Boot`, `MainMenu`, `Game`, créées dans l'éditeur et inscrites dans cet ordre aux paramètres de build ; `ProjectSettings/SceneTemplateSettings.json` créé par Unity.
- Runner headless `Tools/runner` (`EM.Runner`, net10.0 sur `EM.Sim`) : options `--from`, `--years`, `--seeds`, `--out`, `--name`, `--date` ; charge `Data/`, parcourt le calendrier, écrit `Docs/Calibration/<date>-<sujet>.md` ; premier rapport `Docs/Calibration/2026-11-29-runner.md`.

### Modifié
- Skill `simuler-periode` : commande réelle du runner, options, codes de sortie et contenu actuel du rapport.
- `Docs/memory/ARCHITECTURE.md` : assemblies, scènes, runner, arborescence ; décompte des règles datées corrigé (22, dont douze patchs de CS:GO) et plafond du compteur de défaites noté comme fait (ADR-025).
- `.gitignore` : projet du runner versionné, ses sorties ignorées.

### Retiré
- Scène d'exemple `SampleScene` du modèle URP. `SampleSceneProfile` reste : c'est le profil de volume des deux assets URP.

### Vérifié
- `dotnet test Tools/SimHarness/EM.Sim.Tests` : 60 tests verts. Unity : compilation sans erreur ni avertissement, 60 tests EditMode verts dans l'éditeur, chaque fichier de `Assets/` a son `.meta`.
- Runner : arguments invalides (code 2), données invalides (rapport et code 1), données illisibles (aucun rapport, code 1), période antérieure aux données, rapports identiques d'une exécution à l'autre hors durée, Markdown contrôlé (tableaux, UTF-8 sans BOM, fins de ligne LF).

## Non publié — phase 3 « Projet et fondations » (2026-11-28)

### Ajouté
- Projet Unity 6.3 LTS (6000.3.29f1) à la racine du dépôt : URP, PC de bureau, espace linéaire, sérialisation texte, meta visibles, sans service en ligne.
- Packages : `com.unity.nuget.newtonsoft-json` 3.2.2, `com.unity.test-framework` 1.6.0, `com.unity.pipeline` 1.0.1, Cinemachine 3.1.8 (modèle et échafaudage de la CLI).
- Git avec Git LFS (png, psd, wav, ogg, fbx, glb et autres binaires), remote `origin`.
- `CLAUDE.md`, règles ciblées `.claude/rules/` (data, sim, ui, unity), sous-agents `historien`, `ingenieur-donnees`, `designer-simulation`, `designer-ui`, `critique-qa`, skills `ajouter-entite`, `simuler-periode`, `revue-realisme`, hook `SessionStart` (compaction) qui réinjecte `Docs/STATUS.md`.
- `Docs/GDD.md` (avec 21 critères de calibration), `Docs/DATA_SCHEMA.md`, `Docs/BACKLOG.md`, `Docs/JOURNAL.md`, ce fichier.

### Vérifié
- 60 tests EditMode verts dans Unity et hors Unity (`dotnet test Tools/SimHarness/EM.Sim.Tests`).

## Phases 0 à 2 (2026-11-27 et 2026-11-28)
- Noyau de simulation en C# pur : deux modes de carrière, pyramide compétitive, économie round par round datée par version (22 règles), trois écosystèmes datés, IGL virtuel, format MR15 ou MR12 et prolongations ; ADR-001 à 026.
