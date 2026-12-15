# QA 17 : relecture de `--refresh` (commit 60c0c91)

Date : 2026-12-15. Relecteur : critique-qa (n'a pas écrit le code).
Périmètre : `Tools/ingestion/Cli.cs` (`RunRefreshAsync`), `LiquipediaClient.cs` (`BuildRevisionsQuery`, `CheckRevisionsAsync`, `ParseRevisions`, `FetchFreshAsync`, cache négatif dans `FetchAsync` et `ParseBatch`), `PageCache.cs` (`missing-pages.json`), `EM.Ingestion.Tests/RefreshTests.cs`.
Règles : `CLAUDE.md` §5, `.claude/rules/data.md`.

## Méthode et preuves

- Copie de travail : (copie de travail locale, hors dépôt) (code d'ingestion, SimHarness, `Data/` sans `_cache`, `.gitignore`). Code d'ingestion de la copie identique octet par octet à celui du dépôt (vérifié par `cmp`) ; seul ajout : `Tools/ingestion/EM.Ingestion.Tests/Qa17Probes.cs` (22 sondes).
- Aucune requête réseau : faux serveur (`FakeHandler`), proxy mort (`NoNetworkGuard`), contact factice `qa17-contact-sentinelle`. `EM_LIQUIPEDIA_CONTACT` n'a jamais été définie (`env -u`).
- Répétition hors ligne de l'essai réel : copie des fiches du cache réel dans `qa17/realcache`, servies par le faux serveur (sonde P14).
- Journal des sondes : `qa17/probe-out.log` ; mutations : `qa17/mutations.log`, `qa17/mutations-probes2.log`.
- Fin de revue : `git status --porcelain` vide avant et après ; les 12 fichiers de `Data/_cache/` ont la même empreinte SHA-256 avant et après (`.cadence` et `.lock` aux dates d'origine, aucun `missing-pages.json` créé).

## Vérifications relancées

| Commande (sur la copie) | Résultat |
|---|---|
| `dotnet build Tools/ingestion/EM.Ingestion.csproj` | 0 avertissement, 0 erreur |
| `dotnet test Tools/ingestion/EM.Ingestion.Tests` (dépôt tel quel) | 286 verts |
| idem avec les sondes QA 17 | 308 (307 verts, P14 ignorée sans `QA17_REALCACHE`) ; avec la variable : 22 sur 22 |
| `dotnet test Tools/SimHarness/EM.Sim.Tests` | 611 verts |

## Conformité (point 1 de la demande)

- Requête légère : `action=query&prop=revisions&rvprop=ids|timestamp&format=json&formatversion=2&titles=…`, sans `rvslots`, sans contenu, jamais `action=parse` (test existant, et `grep` : aucun `action=parse` émis). Conforme.
- Lots de 50 : légers et de contenu (tests existants : 55 titres donnent 50 + 5). Conforme.
- Cadence de 2 s : tous les envois passent par `SendForBodyAsync` et le même `_throttle`, dont l'état est lu dans `.cadence`. P11 : deux exécutions de suite (légère, contenu, légère, contenu) donnent des écarts de 2 s, 2 s et 2 s. Conforme.
- Un client, gzip, verrou, arrêts sur 429 et 5xx sans nouvel essai : conformes (un `LiquipediaClient` par exécution, `CreateDefaultHandler`, `RunLock` pris avant la lecture de la cadence ; tests existants à 1 requête puis code 1).
- Boucle de découverte : 5 passes au plus. Seule la page du tournoi définit les sous-pages, et elle n'est traitée qu'une fois, donc 3 passes suffisent toujours. Le nombre de pages (paramètres `tournamentN`) n'a pas de plafond. Le nombre de requêtes n'est pas annoncé avant l'envoi, seulement compté à la fin (voir m6).
- Essai réel répété hors ligne (P14, Major d'Austin, cache réel copié, deux jours plus tard) : 1 requête légère de 5 titres, puis 1 requête de contenu de 5 titres, code 0. Une seconde exécution le même jour envoie 1 requête légère et sort avec 0. C'est cohérent avec les « environ cinq requêtes » annoncées dans `Docs/STATUS.md`.
- Contact (P12) : absent des sorties, des URL et de tous les fichiers sous la racine (recherche récursive) ; présent seulement dans le User-Agent.

## Constats

### Bloquant

Aucun. Les garde-fous de requêtes tiennent, et la répétition hors ligne de l'essai réel (P14) se passe comme prévu.

### Important

**I1. `--results` classe un tournoi avec une page que `--refresh` vient de déclarer manquante.**
- Où : `Cli.cs:502-507` (la fiche périmée reste en cache) ; `Cli.cs:574-594` et `TournamentResults.cs:49-167` (`--results` ne lit pas `missing-pages.json`).
- Scénario (P05) : le matin, l'enchaînement `--refresh`, `--teamcodes --refresh-codes`, `--results` sort avec 0. Quatre heures plus tard, la sous-page est supprimée du wiki. `--refresh` sort avec 1 (« page manquante (notée pour ce jour ; la fiche du cache, périmée, n'est pas relue) »), mais `--results` sort encore avec 0 : « Classement complet et contrôlé », permalien `oldid=7`, « consulté le 2026-12-14 ». Le constat des jours différents ne protège pas ici, car la fiche périmée porte le jour courant.
- Correction : quand la requête légère dit `missing` ou `invalid`, `--refresh` écarte la fiche du cache (renommage en `.stale` ou suppression, sous verrou). À défaut, `--results` refuse toute page notée manquante à un jour égal ou postérieur à son `retrievedLocalDay`. Ajouter P05 aux tests.

**I2. `--refresh` sort avec 0 alors que la découverte du tournoi a échoué : redirection, page renommée, dotation illisible.**
- Où : `Cli.cs:477-482` (le résultat de `TournamentResultsReader.Read` est jeté, constats compris) ; `Cli.cs:518-529` (`PageRecord.IsRedirect` n'est pas regardé) ; `LiquipediaClient.cs:135-147` (ni `redirects` ni `prop=info`).
- Scénario P03 : une sous-page devient `#REDIRECT [[Mini/Final]]`. `--refresh` sort avec 0 (« relue (révision changée et autre jour) », aucune mention de la redirection). `--results` sort avec 1 et ne dit que « format inconnu (0 SwissTableLeague, 0 Bracket) ».
- Scénario P03b : la page du tournoi est renommée. Sa bonne fiche en cache est écrasée par `#REDIRECT [[Coupe Mini]]`, puis « Toutes les pages du tournoi sont en cache (code 0) ».
- Scénario P17 : la page du tournoi n'a pas de `TeamPrizePool`. Code 0 avec une seule page, et la sous-page reste ignorée.
- Correction :
  - si une fiche relue est une redirection, l'état devient « redirection vers X (non suivie) », la bonne fiche n'est pas remplacée (ou bien elle l'est, mais le code est 1 avec le titre cible à relancer) ;
  - le code 0 exige aussi que la lecture de la page du tournoi soit sans constat de structure (« Infobox league », « TeamPrizePool », « page du tournoi mal formée ») ;
  - autre voie : `prop=info|revisions` dans la requête légère, qui renvoie `redirect: true` sans contenu.

**I3. D'un jour à l'autre, la requête légère n'évite aucune relecture : toute page d'un autre jour est retéléchargée en entier, même inchangée.**
- Où : `Cli.cs:509-515` ; règle `.claude/rules/data.md:29` (« le script garde la révision … pour sauter les pages inchangées ») et `:44` (« une page déjà en cache n'est pas redemandée »).
- Scénario P14 : deux jours après la lecture du Major d'Austin, les 5 révisions sont inchangées. On envoie pourtant 1 requête légère puis le contenu des 5 pages (environ 180 000 caractères de wikitexte). La requête légère n'est utile que si les pages ont déjà été lues le même jour. Le scénario principal (rafraîchir un autre jour) coûte donc une requête de plus qu'une relecture directe.
- Correction (à trancher par un amendement de l'ADR-043) :
  - pour une révision identique, noter un jour de vérification (`verifiedLocalDay`) au lieu de relire le contenu. Le permalien `oldid` fige le texte, et « consulté le » devient le jour où la révision a été constatée courante. `--results` et le constat des jours différents lisent ce jour-là ;
  - à défaut, envoyer directement en relecture les pages d'un autre jour, sans requête légère, et réserver celle-ci aux pages du jour ;
  - dans les deux cas, aligner `data.md` (session principale : ce relecteur ne touche pas `.claude/`).

**I4. Les huit mutations appliquées aux gardes nouvelles survivent aux 286 tests.**
- Voir le tableau ci-dessous. Exemple : le cas « continue » de `RefreshTests.cs:266` échoue pour une autre raison (« Mini/Finale » est absente de la réponse, ce qui lève déjà une exception), donc il ne prouve pas la garde `LiquipediaClient.cs:182-183`.
- Ne sont pas testés : la normalisation dans la requête légère, la comparaison du jour dans `allToday`, la branche « page en cache devenue manquante », la normalisation à la lecture du cache négatif, un fichier `missing-pages.json` illisible, et le jour local face au jour UTC.
- Correction : reprendre les sondes P01, P02, P05, P06, P08, P09 et P13 de `Qa17Probes.cs` (chacune tue au moins une mutation).

### Mineur

**m1. Une page manquante qui est créée plus tard dans la journée ne peut plus être redemandée ce jour-là.**
- Où : `Cli.cs:493` et `LiquipediaClient.cs:91-92`.
- Scénario (P07) : la page est absente à 10 h, créée à 11 h ; le second `--refresh` sort encore avec 1 (« non redemandée ») et aucune option ni consigne documentée ne permet de la redemander. C'est gênant pour un tournoi en cours, dont les sous-pages sont annoncées avant d'exister.
- Correction : redemander la page si la page du tournoi a changé de révision depuis la note, ou ajouter `--retry-missing`, ou au moins documenter la suppression de `missing-pages.json`.

**m2. Le message « notée pour ce jour » est faux pour une page en cache.**
- Où : `Cli.cs:502-507`.
- Scénario (P13) : une page en cache constatée manquante repart en requête légère à chaque exécution du jour. Pour une page en cache, la note ne sert à rien : `--pages` rend la fiche périmée sans consulter la note.
- Correction : consulter la note avant la requête légère, ou corriger le message (et traiter la fiche comme en I1).

**m3. Une sous-page retirée de la page du tournoi est encore traitée au premier passage.**
- Où : `Cli.cs:477-495`. Elle est découverte depuis l'ancienne page du tournoi en cache, à la passe 0.
- Scénario P10b : si la sous-page existe encore, son contenu est relu pour rien.
- Scénario P10 : si elle a été supprimée, le code vaut 1 (« Pages : 3 », « page manquante ») alors que le tournoi actuel est complet ; une seconde exécution sort avec 0.
- La fiche reste en cache sans effet : `--results` redécouvre depuis la page du tournoi et ne la lit plus (P10b vérifié).
- Correction : pour le verdict et le décompte, ne retenir que les pages découvertes depuis la dernière version de la page du tournoi.

**m4. Le jour courant est figé avant la première attente de cadence.**
- Où : `Cli.cs:466`.
- Scénario (P06b) : la requête légère part à 00:00:01 le lendemain, mais la sortie dit « inchangée … lue le 2026-12-14 » et « en cache au 2026-12-14 (code 0) ». Le `--teamcodes` suivant tombe le lendemain, et `--results` refuse, donc l'échec reste sans danger.
- Le franchissement de minuit entre deux requêtes donne bien le code 1 (P06, correct).
- Correction : comparer le jour local à la fin de l'exécution avec `today`, et sortir avec 1 et un message « minuit franchi ».

**m5. Un « continue » dans le second lot de contenu affiche un message faux.**
- Où : `LiquipediaClient.cs:525` et `Cli.cs:532-533`.
- Scénario (P16) : le message dit « Rien n'a été mis en cache » alors que les 50 fiches du premier lot sont écrites. Sur tout arrêt, l'état page par page est perdu, car il n'est affiché qu'après la boucle.
- Correction : dire combien de fiches ont été écrites, et afficher l'état partiel dans le `catch`.

**m6. Le nombre de pages n'a pas de plafond et le nombre de requêtes n'est pas annoncé d'avance.**
- Où : `Cli.cs:434`, `Cli.cs:474` et `Cli.cs:541-545`.
- La branche « découverte instable » ne peut pas être atteinte (3 passes au plus) et n'est pas testée. `Docs/TOOLS.md` annonce « jusqu'à 5 passes ».
- Correction : plafonner le nombre de pages d'un tournoi (refus au-delà) et afficher le maximum de requêtes avant le premier envoi.

**m7. La documentation contredit `--refresh`.**
- `Cli.cs:12` : « 0 (fait, y compris pages manquantes) ».
- `Cli.cs:56` : « Une page déjà en cache n'est pas redemandée ».
- La section `--pages` de l'aide ne dit pas que `--pages` écrit maintenant `missing-pages.json` et ne redemande plus une page le même jour. C'est un changement de comportement de `--pages`, que seul `Docs/TOOLS.md` mentionne.

**m8. Défauts mineurs du cache négatif.**
- Fichier illisible : deux avertissements par exécution ; le fichier est remplacé et toutes ses notes sont perdues. L'échec reste ouvert, ce qui est acceptable (P08).
- La note d'un titre demandé que l'API normalise n'est jamais effacée : `PageCache.cs:145-149` n'appelle `ForgetMissing` que sur `record.Title`, et `WriteAlias` n'oublie rien.
- Le fichier n'est jamais élagué.

## Mutations (8, sur la copie, restaurées et vérifiées par `cmp` contre le dépôt)

Contrôle préalable : retirer `ForgetMissing` de `PageCache.Write` est bien tué (1 échec), ce qui prouve que les mutants sont recompilés. Le filtre `FullyQualifiedName!~Qa17Probes` laisse 285 tests sur 286 : le cas `NonAsciiOrControlContactIsRefusedWithoutEcho("qz\u007f9k")` est exclu par le filtre de vstest. Aucune des mutations ne touche ce code.

| # | Mutation | Fichier:ligne | Suite existante (285) | Test qui manque (sonde qui la tue) |
|---|---|---|---|---|
| M1 | garde « continue » de la requête légère retirée | LiquipediaClient.cs:182-183 | survit | P01 : réponse légère complète avec `continue`, code 1, aucune relecture |
| M2 | `normalized` ignoré dans `ParseRevisions` | LiquipediaClient.cs:198 | survit | P02 : titre normalisé par l'API (`&amp;`), seconde exécution du jour à 0 sans relecture |
| M3 | `allToday` sans comparaison du jour | Cli.cs:537 | survit | P06 : minuit franchi pendant l'exécution, code 1 |
| M4 | page en cache devenue manquante non comptée (`missing.Add` retiré) | Cli.cs:506 | survit | P05 (code 1 attendu de `--refresh`) et P13 |
| M5 | `NoteMissing` retiré dans la branche légère | Cli.cs:504 | survit | P13 : note présente dans `missing-pages.json` |
| M6 | recherche du cache négatif sans `NormalizeTitle` | PageCache.cs:170 | survit | P09 : `mini/Finale` et `Mini/Grande_Finale` retrouvés |
| M7 | `catch (JsonException)` retiré de `ReadMissing` | PageCache.cs:162 | survit | P08 (`{oops`, `[]`, `{"Mini/Finale": 5}`) : échec ouvert, page redemandée |
| M8 | jour courant pris en UTC au lieu du jour local | Cli.cs:466 | survit | P06 : seconde exécution après minuit local à 0 |

Bilan : 8 survivantes sur 8 face à la suite livrée ; 8 tuées sur 8 par les sondes de `Qa17Probes.cs`.

## Fichiers utiles

- Sondes : (copie de travail locale, hors dépôt). Elles affirment le comportement actuel ; les sondes notées « CONSTAT » (P03, P03b, P05, P07, P10, P13, P16) sont à inverser une fois les constats corrigés.
- Journal : (copie de travail locale, hors dépôt).
- Mutations : (copie de travail locale, hors dépôt), (copie de travail locale, hors dépôt), (copie de travail locale, hors dépôt).
