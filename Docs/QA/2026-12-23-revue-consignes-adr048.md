# Relecture des consignes alignées et de l'ADR-048 (2026-12-23)

- **Objet** : commits f512d8d (consignes alignées sur les ADR-035 à 046) et f10d480 (ADR-048, contact du User-Agent Liquipedia).
- **Méthode** : un relecteur `critique-qa` (workflow wf_494b7430-9e9), en lecture seule, code lu à HEAD, sans build, test ni réseau (une autre session éditait `Tools/ingestion`). Contre-vérification par la session principale : constats 1 et 3 vérifiés dans leurs sources (`Docs/TOOLS.md` l. 79 ; ADR-042, « Refusé par la méthode ») ; constat 2 accepté d'après `.claude/rules/data.md` (`DataFilesTests` charge tout `Data/`).
- **Coût** : environ 183 000 jetons pour le relecteur ; fenêtre de 5 h de 82 à 91 %.
- **Résultat** : 12 constats, 3 importants, tous retenus.

| N° | Sévérité | Fichier | État |
| --- | --- | --- | --- |
| 1 | important | `Docs/STATUS.md:96` | À faire : `Docs/STATUS.md` en cours d'édition par la session Phase 3, à qui le point est confié. |
| 2 | important | `.claude/rules/sim.md:46` | Corrigé. |
| 3 | important | `.claude/rules/sim.md:36` | Corrigé. |
| 4 | mineur | `Docs/memory/DECISIONS.md:477` | Corrigé dans `CLAUDE.md` §3 et `.claude/rules/data.md` (sans option « choisis ») ; texte de l'ADR-048 à reprendre. |
| 5 | mineur | `Docs/memory/DECISIONS.md:478` | Corrigé dans `.claude/rules/data.md` et `Docs/TOOLS.md` ; texte de l'ADR-048 à reprendre. |
| 6 | mineur | `Docs/memory/DECISIONS.md:475` | Corrigé dans `.claude/rules/data.md` et `Docs/TOOLS.md` ; ADR-048 à reprendre ; message de l'outil confié à la session Phase 3. |
| 7 | mineur | `Docs/memory/DECISIONS.md:473` | À reprendre dans l'ADR-048 (`Docs/memory/DECISIONS.md` en cours d'édition par la session Phase 3). |
| 8 | mineur | `.claude/agents/ingenieur-donnees.md:16` | Corrigé dans `.claude/rules/data.md` et l'agent `ingenieur-donnees` ; ADR-048 à reprendre. |
| 9 | mineur | `.claude/rules/data.md:47` | Corrigé. |
| 10 | mineur | `.claude/rules/ui.md:24` | Corrigé. |
| 11 | mineur | `CLAUDE.md:36` | Corrigé. |
| 12 | mineur | `Docs/STATUS.md:97` | À reprendre : `Docs/STATUS.md` en cours d'édition par la session Phase 3. |

## Détail

### 1. important — `Docs/STATUS.md:96`

- **Consigne** : « Première écriture réelle (accord de l'utilisateur, 2 requêtes) : --refresh, --teamcodes --refresh-codes si un autre jour, --teams… » ; l. 95 : « la première écriture réelle peut se faire avec cet accord »
- **Problème** : L'ADR-048 lie l'accord aux commandes et au nombre de requêtes annoncés. Or la chaîne prévue envoie au moins 4 requêtes : 1 requête légère pour --refresh, expandtemplates + prop=info pour --teamcodes (forcément « un autre jour »), au moins 1 lot de contenu pour --teams avec 31 pages d'équipe absentes. Un accord demandé avec « 2 requêtes » ne couvre donc pas ce qui part. La l. 95 mélange aussi l'accord par exécution réseau (ADR-048) et l'accord distinct de la première écriture (ADR-046 ; --apply est hors ligne). Ligne écrite en 6d8f043 et laissée telle quelle par f512d8d et f10d480, qui ont pourtant réécrit la ligne voisine.
- **Preuve** : DECISIONS.md:466 (ADR-046, précision QA 19 : « 5 à 6 requêtes deviennent 4 à 5 ») ; TOOLS.md, enchaînement d'un premier import : « Environ 4 à 5 requêtes pour 32 équipes » ; DECISIONS.md:477 (ADR-048 : accord « demandé avec les commandes et le nombre de requêtes prévus »)
- **Correction proposée** : « Première écriture réelle : accord de l'utilisateur pour les trois commandes réseau, environ 4 à 5 requêtes (--refresh, --teamcodes --refresh-codes, --teams, le même jour), puis accord distinct pour --import --apply après relecture de l'essai à blanc (ADR-046) ; enfin dotnet run --project Tools/validators. » Et à la l. 95, retirer « la première écriture réelle peut se faire avec cet accord ».
- **État** : À faire : `Docs/STATUS.md` en cours d'édition par la session Phase 3, à qui le point est confié.

### 2. important — `.claude/rules/sim.md:46`

- **Consigne** : « Aucun test ne dépend d'une fiche d'origine Real de Data/ : un test lit au plus la structure du dépôt (règles, écosystèmes, table d'import, entités fictives) ou une racine fictive »
- **Problème** : Cette règle contredit data.md:66 et le code. DataFilesTests charge tout Data/, fiches réelles comprises, et c'est lui qui applique PublicDataRules à chaque entité réelle (garde du dépôt public). Lue à la lettre, la règle pousse à exclure les fiches réelles de ce test, donc à supprimer le seul test qui vérifie qu'aucune fiche importée ne porte rien de privé. L'ADR-046 (B2) ne visait que « les tests de l'import et de ses voisins ».
- **Preuve** : data.md:66 « dotnet test Tools/SimHarness/EM.Sim.Tests charge tout Data/ (DataFilesTests) » ; DataFilesTests.cs:190-196 (AssertPublic : PublicDataRules.Check sur chaque entité de Data/) ; DECISIONS.md, ADR-046, B2 : « les tests de l'import et de ses voisins »
- **Correction proposée** : « Aucun test n'attend une fiche Real précise de Data/ : les tests de l'import et de ses voisins n'utilisent que la structure du dépôt (règles, écosystèmes, table d'import, entités fictives) ou une racine fictive, si bien qu'un import réel ne change aucun de leurs résultats (ADR-046). Exception voulue : DataFilesTests charge tout Data/ et exige que chaque fiche, réelle comprise, reste valide et sans contenu privé. »
- **État** : Corrigé.

### 3. important — `.claude/rules/sim.md:36`

- **Consigne** : « Estimation d'un joueur réel : recalculée à la création de partie depuis les seules données sourcées de Data/ … Jamais de statistique individuelle (HLTV ou autre), de nationalité ni de renommée parmi ses entrées. »
- **Problème** : La liste des entrées refusées est plus courte que celle de l'ADR-042 : il manque la langue, l'audience, l'âge comme niveau et le caractère. Un développeur qui suit sim.md pourrait faire dépendre le niveau d'un joueur réel de traits tirés ou de son âge, ce que l'ADR exclut (« le niveau d'un réel ne dépend jamais d'un tirage de caractère »). « Les seules données sourcées de Data/ » oublie aussi que les ratings d'un complément de pack l'emportent sur l'estimation.
- **Preuve** : DECISIONS.md, ADR-042 : « Refusé par la méthode : toute statistique individuelle (HLTV ou autre), la nationalité, la langue, la renommée, l'audience, l'âge comme niveau, le caractère » ; « des ratings de complément (ADR-040), jugement de l'utilisateur, l'emportent » ; « Exclus du niveau : … tempérament et personnalité »
- **Correction proposée** : « … Jamais parmi ses entrées : statistique individuelle (HLTV ou autre), nationalité, langue, renommée, audience, âge comme niveau, caractère (personnalité, tempérament, traits de fiction compris) (ADR-042). Les ratings d'un complément de pack (ADR-040) l'emportent sur l'estimation. »
- **État** : Corrigé.

### 4. mineur — `Docs/memory/DECISIONS.md:477`

- **Consigne** : ADR-048 : « Accord de l'utilisateur avant chaque exécution réseau, demandé avec les commandes et le nombre de requêtes prévus ; il ne vaut que pour cette exécution. » ; CLAUDE.md:30 : chaque question « avec ta recommandation et une option « choisis » »
- **Problème** : Deux ambiguïtés sur la forme de l'accord. (1) « chaque exécution » (singulier) contre « les commandes » (pluriel) : on ne sait pas si un seul accord peut couvrir la chaîne --refresh, --teamcodes, --teams du même jour, alors que STATUS:96 le suppose. (2) La règle générale de CLAUDE.md §3 impose une option « choisis » à chaque question. Pour un envoi d'adresse, cette option revient à un consentement délégué, alors que l'ADR-048 exige un accord explicite et que Q22 était posée « sans option « choisis » ».
- **Preuve** : DECISIONS.md:477 ; CLAUDE.md:30 ; QUESTIONS.md, Q22 dans f512d8d : « confidentialité, sans option « choisis » » ; STATUS.md:96 (un accord pour une chaîne)
- **Correction proposée** : ADR-048 : « Un accord explicite, demandé sans option « choisis », avant chaque exécution réseau ou pour une liste nommée de commandes lancées le même jour, avec le nombre de requêtes prévu ; il ne vaut que pour ces commandes. » Et dans CLAUDE.md §3 : « … chaque exécution qui interroge Liquipedia (ADR-048, sans option « choisis ») ».
- **État** : Corrigé dans `CLAUDE.md` §3 et `.claude/rules/data.md` (sans option « choisis ») ; texte de l'ADR-048 à reprendre.

### 5. mineur — `Docs/memory/DECISIONS.md:478`

- **Consigne** : ADR-048 : « jamais écrite dans un fichier (du dépôt ou non) … un journal ou un rapport » ; l. 480 : « la commande, adresse comprise, reste dans la transcription locale de la session Claude Code »
- **Problème** : Contradiction interne : la transcription locale est un fichier hors dépôt (JSONL sous le profil de l'utilisateur). L'argument retenu contre l'onglet du Terminal (« peut finir dans un fichier d'historique ») vaut donc aussi pour la voie choisie. TOOLS.md:64 (« reste propre au seul processus ») et data.md:48 présentent le préfixe comme sans trace sur disque.
- **Preuve** : DECISIONS.md:478 et 480 ; TOOLS.md:64 ; data.md:48 « La commande reste dans la transcription locale de la session, hors du dépôt »
- **Correction proposée** : « Jamais écrite par l'agent dans un fichier (du dépôt ou non), un script, … un rapport ; seule trace connue : la transcription locale de Claude Code, hors dépôt, que l'agent ne recopie jamais. » Dans TOOLS.md:64, remplacer « reste propre au seul processus » par « n'entre dans aucun historique de shell, mais reste dans la transcription locale de la session ».
- **État** : Corrigé dans `.claude/rules/data.md` et `Docs/TOOLS.md` ; texte de l'ADR-048 à reprendre.

### 6. mineur — `Docs/memory/DECISIONS.md:475`

- **Consigne** : ADR-048 : « EM_LIQUIPEDIA_CONTACT='<adresse>' dotnet run --project Tools/ingestion -- <commande> … La variable n'existe que dans ce processus. »
- **Problème** : dotnet run compile d'abord si le projet a changé. Les processus enfants qu'il lance (nœuds MSBuild réutilisables, serveur de compilation VBCSCompiler) héritent de l'environnement et peuvent rester actifs plusieurs minutes après la commande. La variable vit alors en mémoire hors du seul processus annoncé. Le risque est faible (pas de disque), mais l'affirmation est trop forte.
- **Preuve** : DECISIONS.md:475 ; TOOLS.md:63-64 (même exemple avec dotnet run)
- **Correction proposée** : « Compiler d'abord sans la variable (dotnet build Tools/ingestion), puis : EM_LIQUIPEDIA_CONTACT='<adresse>' dotnet run --no-build --project Tools/ingestion -- <commande>. La variable n'existe que dans ce processus et ses enfants. »
- **État** : Corrigé dans `.claude/rules/data.md` et `Docs/TOOLS.md` ; ADR-048 à reprendre ; message de l'outil confié à la session Phase 3.

### 7. mineur — `Docs/memory/DECISIONS.md:473`

- **Consigne** : ADR-048, contexte : « l'ADR-026 voulait que l'utilisateur définisse lui-même EM_LIQUIPEDIA_CONTACT, car le garde-fou de confidentialité de Claude Code interdit à l'agent d'envoyer l'adresse de l'utilisateur à un service extérieur sans son accord explicite »
- **Problème** : Le motif prêté à l'ADR-026 n'est pas le sien. L'ADR-026 dit que le garde-fou « interdit à l'agent d'écrire l'adresse à côté d'une identification de logiciel ». La reformulation fait paraître l'amendement plus compatible avec l'ADR amendé qu'il ne l'est.
- **Preuve** : DECISIONS.md:120 (ADR-026) : « le garde-fou de confidentialité de Claude Code interdit à l'agent d'écrire l'adresse à côté d'une identification de logiciel »
- **Correction proposée** : « L'ADR-026 voulait que l'utilisateur la définisse lui-même, au motif que le garde-fou de confidentialité interdisait à l'agent d'écrire l'adresse à côté d'une identification de logiciel. Lecture retenue ici : l'agent peut transmettre l'adresse à un service extérieur sur demande explicite de l'utilisateur. »
- **État** : À reprendre dans l'ADR-048 (`Docs/memory/DECISIONS.md` en cours d'édition par la session Phase 3).

### 8. mineur — `.claude/agents/ingenieur-donnees.md:16`

- **Consigne** : « User-Agent passé en préfixe d'une seule commande … aucune requête réelle ni première écriture réelle sans l'accord de l'utilisateur »
- **Problème** : Un sous-agent ne peut pas demander l'accord à l'utilisateur et ne connaît pas l'adresse. Pour qu'il lance une commande réseau, il faudrait lui passer l'adresse dans son prompt, ce qui la recopie dans une transcription de plus, voire dans un script de workflow. Ni l'ADR-048 ni l'agent ne disent qui peut lancer ces commandes.
- **Preuve** : DECISIONS.md:475-478 (« L'agent passe la variable … avec l'adresse que l'utilisateur a donnée » ; jamais dans « un script ») ; ingenieur-donnees.md:16
- **Correction proposée** : Ajouter à l'ADR-048 et à l'agent : « Seule la session principale lance une commande réseau de Tools/ingestion, après l'accord de l'utilisateur ; l'adresse n'est jamais transmise à un sous-agent ni écrite dans un prompt de workflow. L'ingenieur-donnees prépare les commandes hors ligne (--results, --import --out) et rend la liste des commandes réseau à lancer. »
- **État** : Corrigé dans `.claude/rules/data.md` et l'agent `ingenieur-donnees` ; ADR-048 à reprendre.

### 9. mineur — `.claude/rules/data.md:47`

- **Consigne** : « --pages ne redemande jamais une page en cache ; une page notée manquante n'est pas redemandée le même jour, sauf avec --retry-missing. »
- **Problème** : La phrase rattache --retry-missing à --pages. Or l'option ne s'emploie qu'avec --refresh : « --pages … --retry-missing » sort avec le code 2.
- **Preuve** : Cli.cs:52 « --retry-missing  avec --refresh : … » ; Cli.cs:190-192 « --retry-missing s'utilise avec --refresh. » ; Cli.cs:72 (--pages : page manquante du jour non redemandée, sans exception)
- **Correction proposée** : « --pages ne redemande jamais une page en cache ni une page notée manquante le jour courant ; seul --refresh --retry-missing redemande ces dernières. »
- **État** : Corrigé.

### 10. mineur — `.claude/rules/ui.md:24`

- **Consigne** : « le jeu affiche les vraies structures, joueurs, tournois et circuits de Data/, sous leur defaultName … qu'un NamePack personnel de l'utilisateur peut remplacer »
- **Problème** : Un joueur n'a pas de defaultName : il s'affiche par identity.nickname. Et NamePack.TryGet ne s'applique qu'à un defaultName (cibles GameModule, Tier, Circuit, Map, Item, Sponsor, ou sans cible). La phrase prête au joueur un champ qu'il n'a pas.
- **Preuve** : DATA_SCHEMA.md:260 (Player : identity.nickname) ; DATA_SCHEMA.md:293 (NamePack « remplace le defaultName à l'affichage ») ; NamePack.cs:7-17
- **Correction proposée** : « … sous leur defaultName (structures, tournois, circuits : vrai nom sourcé, ou libellé Design d'un regroupement) ou leur pseudo (identity.nickname, joueurs), qu'un NamePack personnel peut remplacer pour un defaultName. »
- **État** : Corrigé.

### 11. mineur — `CLAUDE.md:36`

- **Consigne** : « En cas de doute : "uncertain": true et une entrée dans Research/questions-ouvertes.md. »
- **Problème** : f512d8d a sorti les doutes sur une personne réelle de Research/ dans les agents, le skill et data.md, mais pas dans cette règle générale de CLAUDE.md. Seule la puce suivante donne l'exception : le texte le plus lu énonce donc d'abord une règle que l'ADR-035 et l'ADR-039 interdisent pour une personne réelle.
- **Preuve** : data.md, section Personnes : « ni doute sur une personne réelle (ils vont dans les notes du bloc du pack, pas dans Research/questions-ouvertes.md) » ; DECISIONS.md, ADR-035 : « Les notes de recherche sur des personnes réelles restent locales (UserData/) »
- **Correction proposée** : « En cas de doute : "uncertain": true et une entrée dans Research/questions-ouvertes.md, sauf sur une personne réelle (notes du bloc de son complément de pack, UserData/). »
- **État** : Corrigé.

### 12. mineur — `Docs/STATUS.md:97`

- **Consigne** : « identités, équipes et résultats sourcés dans Data/ (liste de Data/LICENSES.md à tenir) »
- **Problème** : Mention périmée, du même type que celles que f512d8d a retirées de CLAUDE.md et de data.md (« à tenir à jour à chaque import »). Depuis l'ADR-046, la liste est générée par --import --apply et jamais tenue à la main.
- **Preuve** : CLAUDE.md:43 « liste des fichiers tirés de Liquipedia écrite par l'import, jamais à la main, ADR-046 » ; data.md:51
- **Correction proposée** : « … dans Data/ (liste de Data/LICENSES.md écrite par l'import, ADR-046) ».
- **État** : À reprendre : `Docs/STATUS.md` en cours d'édition par la session Phase 3.

## Vérifié juste par le relecteur

J'ai relu f512d8d et f10d480 en lecture seule, contre les ADR-026, 035 à 037 et 039 à 048 et le code tel qu'il est à f10d480, sans build, sans test ni requête réseau. 12 constats résistent à mes tentatives de réfutation : 3 importants, 9 mineurs, aucun bloquant.

Les trois importants :
- **STATUS:95-96** annonce « 2 requêtes » pour la première écriture, alors que la chaîne en envoie 4 à 5 selon l'ADR-046 et TOOLS.md. Un accord demandé avec ce chiffre ne couvrirait pas ce qui part réellement, ce que l'ADR-048 exige.
- **sim.md:46** dit qu'aucun test ne lit de fiche réelle. Cela contredit data.md:66 et DataFilesTests, qui applique justement PublicDataRules à chaque fiche réelle de `Data/`. Prise à la lettre, la règle ferait retirer la garde du dépôt public.
- **sim.md:36** recopie incomplètement la liste des entrées interdites de l'estimation (ADR-042) : il manque la langue, l'audience, l'âge et le caractère, et la priorité des ratings de complément.

Ce qui est juste :
- **Chiffres** : lots de 50 titres pour `prop=revisions` (`LiquipediaClient.MaxTitlesPerRequest`), 50 codes au plus par `expandtemplates` (`MaxCodesPerRequest`), cadences de 2 s et de 30 s en plus des 2 s (`ExpandInterval`).
- **Commandes** : la liste des commandes réseau (`--pages`, `--templates`, `--teamcodes`, `--refresh`, `--teams` lisent le contact) et hors ligne (`--results`, `--import --out`, `--import --apply`, sans contact) est exacte.
- **Import interrompu** : `Data/.import-en-cours` est refusé par le jeu (`GameDataCatalog`), les validateurs, `--import --out` (`Importer.cs:230`), `--teams` et `--refresh` (`PendingImportRefusal`). Relancer `--apply` défait d'abord l'import interrompu, sinon il refuse le journal.
- **Validateurs** : ils sortent avec 1 pour la liste des licences (fiche absente, ligne différente de sa provenance, fichier supprimé) et pour un import interrompu.
- **Hook de commit** : il lit `git status --porcelain -- Data/` avant la commande. La limite décrite est réelle.
- **Date d'état** : ses règles (`Sourced` ou `Design`, entité réelle sans date refusée, tournoi refusé s'il finit le jour de la date d'état ou après) et le départ de carrière (`CareerStartIssue`, constat de pack) sont conformes au code.
- **Joueurs et staff réels** : une fiche réelle de joueur ou de staff bloque bien l'import (`UnindexedReal`).
- **Runner** : il n'a pas d'option de pack.
- **Cohérence de l'ADR-048** : il est cohérent avec CLAUDE.md §3 et §5, data.md, TOOLS.md, BACKLOG, QUESTIONS et l'agent `ingenieur-donnees`. Les seuls restes « onglet du Terminal » ou `export` sont dans `ContactProvider.cs` et `Cli.cs`, déjà notés comme reste à faire.
- **Confidentialité** : aucune adresse personnelle ni nom réel de personne dans les deux diffs et leurs messages. Seules l'adresse noreply de GitHub et celle de l'attribution y figurent.
- **Taille** : CLAUDE.md fait 118 lignes.
