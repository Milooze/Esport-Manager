# QA 18 : relecture des corrections de QA 17 (`--refresh`, ADR-043 précision du 2026-12-17)

Date : 2026-12-17. Relecteur : critique-qa (n'a pas écrit le code). Changement relu : non commité (`git diff HEAD`), `Tools/ingestion/{Cli,LiquipediaClient,PageCache,PageRecord,TournamentResults}.cs`, `EM.Ingestion.Tests/{RefreshTests,RefreshQa17Tests}.cs`, `Docs/TOOLS.md`, `Docs/memory/DECISIONS.md`.

## Méthode et preuves

- Copie : (copie de travail locale, hors dépôt) (code d'ingestion et SimHarness sans bin/obj, `Assets/_Project/{Scripts,Tests}`, `Data/` sans `_cache`, `PROMPT_MAITRE.md`). Code d'ingestion identique au dépôt (`diff -r`, avant et après) ; seul ajout : `EM.Ingestion.Tests/Qa18Probes.cs` (21 sondes).
- Aucun réseau : faux serveur, proxy mort (`NoNetworkGuard`, plus `HTTP(S)_PROXY=127.0.0.1:9`), `EM_LIQUIPEDIA_CONTACT` jamais définie, contact factice `qa18-contact-sentinelle`. Le `TearDown` des sondes vérifie l'absence du contact dans toutes les sorties, URL et fichiers produits (21 sur 21).
- Journaux : `qa18r-tests.log`, `qa18r-probes.log`, `qa18r-mutations.log` (N1 à N10), `qa18r-mutations-m.log` (M1 à M8 rejouées) ; scripts `qa18r-mutate.py`, `qa18r-mutate-m.py`.
- Fin de revue : `git status --porcelain` identique avant et après ; les 12 fichiers de `Data/_cache/liquipedia/` ont la même empreinte SHA-256 (`.cadence` 00:06:17, `.lock` 23:20:47, aucun `missing-pages.json`).

## Vérifications relancées (sur la copie)

| Commande | Résultat |
|---|---|
| `dotnet build Tools/ingestion/EM.Ingestion.Tests --no-incremental` | 0 avertissement, 0 erreur |
| `dotnet test Tools/ingestion/EM.Ingestion.Tests` | 324 verts |
| idem, sondes QA 18 seules | 21 sur 21 (elles affirment le comportement observé, défauts compris) |
| `dotnet test Tools/SimHarness/EM.Sim.Tests` | 611 verts |

## 1. Constats de QA 17 : corrigés ?

| Constat | Verdict | Preuve |
|---|---|---|
| I1 fiche périmée lue par `--results` | Corrigé pour le cas nominal ; reste ouvert si `missing-pages.json` est illisible ou effacé (I-1 ci-dessous) | P05, P05b, P05c, P03c, P04 ; mutations N1, N2 tuées ; sonde Q1 |
| I2 redirections, structure de la page du tournoi | Corrigé | P03, P03b, P03c, P03d, P17, StructureFindings… ; N4, N5, N9 tuées ; Q2b, Q11 |
| I3 retéléchargement d'une page inchangée | Corrigé : 5 pages d'un autre jour, inchangées = 1 requête légère, aucun contenu | P14, Q4 ; N3 tuée |
| I4 mutations survivantes | Corrigé : M1 à M8 rejouées sur le code corrigé, 8 tuées sur 8 (`qa18r-mutations-m.log`) | — |
| m1 page créée plus tard | Corrigé (`--retry-missing`) | P07, P13, Q3 ; N7 tuée |
| m2 message faux | Corrigé (message) ; `--pages` montre toujours la fiche périmée comme « À citer » (m-5) | P13 |
| m3 sous-page retirée | Corrigé | P10, P10b |
| m4 minuit | Corrigé pour le code de sortie ; le jour de vérification porte le jour de début (m-1) | P06, P06b, Q2d |
| m5 message « continue » | Corrigé (lots de contenu, état partiel) | P16 |
| m6 plafond, annonce des requêtes | Plafond fait ; annonce du maximum de requêtes avant envoi non faite ; second contrôle du plafond après envoi (m-2) | Exactly/MoreThanTheCap ; N6 tuée ; Q6 |
| m7 documentation | Corrigé (aide, `TOOLS.md`) ; `data.md:44` reste à aligner (I-2) | lecture |
| m8 cache négatif | Note d'alias effacée (corrigé) ; avertissements multipliés, fichier jamais élagué ni remplacé (m-4) | TheNoteOfARequestedTitle… ; Q8 |

## 2. Jour de vérification : sûr ?

- **Révision identique, page redirigée entre-temps** : sûr. Avec `redirects=1`, la révision comparée est celle de la cible et la fiche comparée est celle de la cible (`have = cache.TryRead(target)`, `Cli.cs:556`), jamais l'ancienne fiche du titre redirigé. Cible en cache à la même révision : vérifiée et alias écrit (P03) ; à une autre révision : cible relue, alias écrit, `verifiedLocalDay` absent (Q2b). Deux pages distinctes ne partagent jamais un `revid` dans MediaWiki, et un renommage crée une révision nulle : pas de faux « inchangée ».
- **Titre normalisé différent** : sûr. La vérification s'écrit sur la fiche d'alias (celle que lit `--results`), la fiche principale n'est pas touchée, sans effet (Q2a : jour suivant, aucun contenu, chaîne complète à 0).
- **`verifiedLocalDay` > `retrievedLocalDay`, puis révision changée** : la relecture écrit une fiche neuve, sans `verifiedLocalDay` (effacé, Q2c). Si la relecture échoue (429), l'ancienne fiche garde son ancien jour de vérification, ce qui reste vrai ce jour-là, et `--results` bloque sur « jours différents » (Q2c).
- **Minuit pendant l'exécution** : code 1 dans tous les cas (P06, P06b, Q2d). Défaut mineur : `MarkVerified` écrit le jour de **début** (`today`, `Cli.cs:491`, `:566`) alors que `verifiedAt` est postérieur à minuit (Q2d). Ce n'est pas faux, car la révision était courante à la lecture et après minuit, donc aussi ce jour-là, mais la fiche se contredit (m-1).
- **Page absente du cache** : jamais « vérifiée » ; `MarkVerified` exige une fiche lisible à la même révision ; une fiche illisible part en relecture.
- **Codes d'équipe** : ils ne suivent pas la même règle, et c'est voulu : un code n'a pas de révision, donc le jour rendu et le jour vérifié entrent tous les deux dans « jours différents » (`TournamentResults.cs:178-181`). Le lendemain, `--refresh` vérifie les pages sans contenu, mais `--results` refuse tant que `--teamcodes --refresh-codes` n'est pas refait (Q9 ; `--teamcodes` sans l'option ne suffit pas). La règle est plus stricte, et la précision de l'ADR-043 ne le dit pas (m-6).

## 3. `--retry-missing`

Il ne multiplie pas les requêtes dans une exécution : une page est traitée une seule fois (`processed`), au plus une requête de contenu par lot de 50, à la cadence de 2 s (Q3 : 3 exécutions donnent 3 relectures de la page manquante et 6 requêtes, écarts de 2 s ou plus). Il respecte le plafond de 200, qui est contrôlé avant tout envoi, et ne s'emploie qu'avec `--refresh` (code 2 sinon). Il contourne bien le cache négatif, mais par choix explicite de l'opérateur. Rien ne borne des relances répétées ; mineur m-7.

## 4. Requêtes d'un `--refresh` typique (5 pages en cache d'un autre jour)

| Changement sur le wiki | Requêtes |
|---|---|
| aucun | **1** (légère, 5 titres) ; aucun contenu |
| une sous-page | **2** (légère, puis contenu de 1 page) |
| deux sous-pages | 2 |
| page du tournoi seule | 2 |
| page du tournoi et une sous-page | **3** (la page du tournoi est relue seule d'abord ; 2 avant la correction de m3) |
| page du tournoi avec une sous-page nouvelle | 3 |

Sonde Q4 (6 cas). Conforme à `data.md:29` (révision gardée pour sauter les pages inchangées) et à la cadence (2 s, 50 titres, jamais `action=parse`). Mais `data.md:44` dit qu'une page déjà en cache n'est pas redemandée, alors que `--refresh` interroge sa révision à chaque exécution (I-2).

## 5. Fuites et données réelles

- Contact : absent de toutes les sorties, URL et fichiers (P12 et `TearDown` des 21 sondes : redirections, `--retry-missing`, état partiel, `--teamcodes`, `--results`) ; présent seulement dans le User-Agent.
- Tests nouveaux : titres fictifs (`Mini`, `Coupe Mini`, `Mini/A&B`, codes `t01`…, pages « Equipe T01 ») ; aucun nom d'équipe ni de joueur réel, aucun wikitexte copié (recherche : Vitality, BLAST, Austin, ZywOo, FaZe, NAVI, G2, Spirit… : rien). L'essai de l'implémenteur sur le cache réel s'est fait dans une copie hors dépôt.

## Constats

### Bloquant

Aucun.

### Important

**I-1. La garde I1 échoue ouverte : un `missing-pages.json` illisible ou effacé rouvre `--results` sur un tournoi dont une page a disparu.**
- Où : `PageCache.cs:153-165` (`ReadMissing` : une erreur devient une carte vide et un avertissement) ; `PageCache.cs:173` (`MissingDay`) ; `TournamentResults.cs:66-73` (`note == null` : aucun constat) ; `Cli.cs:696` et `:326`.
- Scénario (sonde Q1, 4 cas) : le chemin nominal donne `--refresh` 0, `--teamcodes` 0 et `--results` 0. Quatre heures plus tard, la sous-page est supprimée : `--refresh` sort avec 1 et `--results` avec 1, comme voulu. Mais si `missing-pages.json` vaut ensuite `{oops`, `[]` ou `{"Mini/Finale": 5}`, ou s'il est supprimé (le geste habituel pour « redemander » un cache négatif), `--results` sort avec 0, « Classement complet et contrôlé ».
- Le message affiché en lecture seule (« remplacé à la prochaine écriture ») est faux : `--results` n'écrit rien, et `ForgetMissing` ne remplace jamais un fichier illisible.
- Ce comportement contredit le reste de l'outil, où un `teamcodes.json` illisible donne un constat et le code 1.
- Correction :
  - en lecture pour `--results` et `--teamcodes`, un fichier de notes illisible est un constat bloquant (échec fermé), sans changer l'échec ouvert de `--refresh` et `--pages` ;
  - mieux, inscrire l'état manquant dans la fiche elle-même (`missingLocalDay` dans `PageRecord`, ou fiche renommée en `.stale`, comme proposé par QA 17), pour que la perte du fichier annexe ne lève pas la garde ;
  - ajouter Q1 aux tests.

**I-2. Règle et décision pas encore alignées avec le comportement, à faire avant l'essai réel (session principale).**
- `.claude/rules/data.md:44` dit qu'« une page déjà en cache n'est pas redemandée ». Or `--refresh` envoie une requête légère sur toute page en cache à chaque exécution, y compris le jour même. Selon `CLAUDE.md` §15, c'est la règle la plus stricte qui s'applique, et elle interdirait `--refresh`.
- `Docs/memory/DECISIONS.md:404` (précision de l'ADR-043) écrit « une page notée manquante **le jour courant** l'emporte ». Le code applique « note datée du jour de consultation de la fiche ou après » (`TournamentResults.cs:71`), et `TOOLS.md` dit la même chose que le code.
- Correction :
  - `data.md:44` : « une page en cache n'est pas relue ; sa révision peut être vérifiée par une requête légère (`--refresh`, ADR-043) » ;
  - aligner la phrase de l'ADR sur la règle réelle ;
  - y ajouter la règle des codes (m-6).

### Mineur

- **m-1** (`Cli.cs:491`, `:566`) : jour de vérification = jour de début, même si la requête légère part après minuit (Q2d : `verifiedLocalDay` 2026-12-14, `verifiedAt` 2026-12-15 en heure locale). Le code 1 protège, et l'affirmation reste vraie. Correction : calculer le jour au retour de la requête légère, comme `ParseBatch`.
- **m-2** (`Cli.cs:602`, `TooManyPages` `:666-670`, `TOOLS.md:73`) : le second contrôle du plafond tombe après une requête légère et une relecture. La sortie dit « rien n'est envoyé », sans décompte ni état par page (Q6 : 2 requêtes). Correction : message « N requêtes envoyées », état partiel affiché ; corriger `TOOLS.md`.
- **m-3** (`Cli.cs:570`) : survivante N10. Quand une page notée manquante revient le jour même avec une fiche déjà consultée ce jour-là, seule cette ligne efface la note, et aucun test livré ne le couvre. Mutée, `--refresh` sort avec 0 mais `--results` refuse. Échec fermé, mais incohérent. Correction : reprendre la sonde Q7.
- **m-4** (`PageCache.cs:153-165`, `:197-203`) : avec un cache négatif illisible, un `--refresh` de 5 pages émet 15 avertissements identiques (QA 17 en comptait 2). Le fichier n'est remplacé que par un `NoteMissing`, et il n'est jamais élagué. Correction : lire le fichier une fois par exécution, un seul avertissement, élaguer les notes de plus de N jours.
- **m-5** (`Cli.cs:744`) : « À citer : consulté le » de `--pages` lit `RetrievedLocalDay`, sans le jour de vérification ni la note manquante. Il contredit la précision de l'ADR-043 (« la source consulté le … lit ce jour de vérification »). Correction : `ConsultedLocalDay`, et mention de la note.
- **m-6** (`DECISIONS.md:404`) : la règle plus stricte des codes (rendu et vérifié le jour des pages, donc `--refresh-codes` chaque jour) est justifiée, mais n'est pas écrite dans la précision.
- **m-7** (`Cli.cs:523`) : `--retry-missing` n'a pas de frein entre exécutions (une relecture par page manquante et par exécution). Correction possible : refuser si la note a moins de N minutes, ou si la page du tournoi n'a pas changé de révision depuis la note ; à défaut, afficher le nombre de pages redemandées avant l'envoi.
- **m-8** (`Cli.cs:521-531`) : page du tournoi notée manquante le jour même, fiche gardée : chaque relance vérifie encore ses sous-pages, soit une requête légère inutile, alors que le code 1 est acquis (Q10).
- **m-9** (`LiquipediaClient.cs:137-150`) : la vérification certifie le texte local sans contrôle d'intégrité. Une fiche altérée localement à la bonne révision est désormais re-certifiée « consultée aujourd'hui » sans fin, alors qu'avant elle était relue le lendemain. Correction sans requête de plus : `rvprop=ids|timestamp|sha1`, puis comparer au SHA-1 du wikitexte en cache.
- **m-10** (m6 de QA 17, deuxième moitié) : le maximum de requêtes n'est toujours pas annoncé avant le premier envoi.
- Coût accepté (information) : quand la page du tournoi et une sous-page changent, il faut 3 requêtes au lieu de 2, parce que la page du tournoi est relue seule d'abord (prix de m3, documenté).

## 7. Mutations (10, copie qa18r, restaurées et vérifiées par comparaison au dépôt)

| # | Mutation | Fichier:ligne | Suite livrée (324) | Test qui manque |
|---|---|---|---|---|
| N1 | note manquante ignorée (`NoteIssue` rend null) | TournamentResults.cs:69 | tuée (P05, P05c) | — |
| N2 | note du même jour que la fiche ne bloque plus (`<` devient `<=`) | TournamentResults.cs:71 | tuée (P05, P05c) | — |
| N3 | `verifiedLocalDay` non lu par `ConsultedLocalDay` | PageRecord.cs:35 | tuée (16) | — |
| N4 | `redirects=1` retiré de la requête légère | LiquipediaClient.cs:145 | tuée (5, P03…) | — |
| N5 | redirection non suivie (boucle à 0 saut) | LiquipediaClient.cs:205 | tuée (5) | — |
| N6 | plafond `>` devient `>=` | Cli.cs:514 | tuée (ExactlyTheCap…) | — |
| N7 | `--retry-missing` sans effet | Cli.cs:523 | tuée (P05b, P07, P13) | — |
| N8 | `MarkVerified` n'efface plus la note | PageCache.cs:185 | tuée (1 test unitaire seulement ; masquée dans le flux par Cli.cs:570) | — |
| N9 | constat de structure sans effet sur le code | Cli.cs:618 | tuée (P17, StructureFindings…) | — |
| N10 | `else cache.ForgetMissing(t)` retiré | Cli.cs:570 | **SURVIT** | Q7 : page restaurée le jour même, fiche consultée ce jour-là, `--retry-missing`, note effacée et `--results` à 0 (tue N10) |

Bilan : 9 sur 10 tuées par la suite livrée ; N10 tuée par la sonde Q7. M1 à M8 de QA 17 rejouées sur le code corrigé : 8 sur 8 tuées.


## Suite donnée (2026-12-17)

- I-1 corrigé : un fichier de pages manquantes illisible bloque `--results` et `--teamcodes` (code 1, un seul constat) ; la note est aussi recopiée dans la fiche de la page (`missingLocalDay`), ce qui couvre un fichier supprimé ; `--refresh` réécrit le fichier seulement après une passe complète.
- N10 tuée (test de la sonde Q7) ; mineurs corrigés : jour de vérification pris au retour de la requête légère, message du plafond, « À citer » de `--pages`, avertissement unique, annonce du nombre maximal de requêtes.
- 351 tests ; 28 mutations sur 28 tuées (N1 à N10, M1 à M8, G1 à G10).
- Non fait : frein de `--retry-missing` (m-7), requête légère inutile quand la page du tournoi est notée manquante (m-8), contrôle SHA-1 (m-9), élagage des vieilles notes.
- I-2 : `.claude/rules/data.md` ligne 44 à aligner par la session principale (une page en cache peut faire l'objet d'une requête légère de révision, sans contenu, par `--refresh`).
