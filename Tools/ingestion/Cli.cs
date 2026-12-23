using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace EM.Ingestion
{
    /// <summary>
    /// Ligne de commande. Codes de sortie : 0 (fait ; --pages : y compris pages manquantes, --refresh : voir RunRefreshAsync), 1 (arrêt : 429, 5xx, réseau, réponse
    /// illisible ou incomplète, erreur d'écriture du cache, autre instance en cours), 2 (arguments invalides, racine
    /// sans PROMPT_MAITRE.md, contact absent ou refusé). Rien n'est écrit hors du cache.
    /// </summary>
    public static class Cli
    {
        public const int MaxTrialPages = 3;

        public const string Usage =
            "Usage : dotnet run --project Tools/ingestion -- --pages \"Titre 1|Titre 2|Titre 3\" [--root <dossier>]\n" +
            "Essai borné (ADR-024, ADR-026) : lit trois pages au plus par l'API MediaWiki de Liquipedia Counter-Strike\n" +
            "(action=query, jamais action=parse, jamais de HTML), les met en cache dans Data/_cache/liquipedia/ (ignoré par git)\n" +
            "et résume chaque page : révision, taille, modèles de premier niveau, permalien à citer comme source.\n" +
            "  --pages  titres séparés par | (trois au plus)\n" +
            "  --results \"<page du tournoi>\"  commande hors ligne (ADR-044) : lit la page et ses sous-pages dans le cache, sans\n" +
            "           contact ni requête, et affiche les plages finales par page d'équipe et les constats ; code 0 si le\n" +
            "           classement est complet et contrôlé (Slot, team_number) avec des codes vérifiés, 1 sinon (y compris sans\n" +
            "           cache de codes, code non résolu ou non vérifié)\n" +
            "  --templates \"<titre de page>\"  un seul titre : une requête (prop=templates, espace de noms 10, jamais action=parse)\n" +
            "           qui liste les modèles utilisés par la page ; affiche le nombre, ceux dont le titre contient « Team », puis un\n" +
            "           échantillon des autres ; mise en cache (fichier templates~…) ; une réponse avec « continue » est incomplète : code 1\n" +
            "  --teamcodes \"<page du tournoi>\"  (ADR-045) rassemble les codes d'équipe de la page et de ses sous-pages en cache, retire ceux\n" +
            "           déjà résolus (Data/_cache/liquipedia/teamcodes.json), puis envoie UNE requête action=expandtemplates (POST, jamais\n" +
            "           action=parse) pour au plus 50 codes ; 30 s au moins entre deux expandtemplates, en plus des 2 s générales ;\n" +
            "           puis UNE requête action=query&prop=info&redirects=1 (50 pages au plus, 2 s) qui vérifie l'existence des pages\n" +
            "           rendues (et de celles déjà en cache mais non vérifiées) : page manquante = non résolu, redirection = cible ;\n" +
            "           rien n'est envoyé si la page du tournoi ou une sous-page manque en cache ; --results n'utilise que les codes vérifiés\n" +
            "  --refresh-codes  avec --teamcodes : oublie les codes du tournoi, les rend et les vérifie à nouveau\n" +
            "  --refresh \"<page du tournoi>\"  (QA 11 I3, QA 17) rafraîchit le cache d'un tournoi pour qu'il soit consulté en un seul jour :\n" +
            "           découvre la page et ses sous-pages (la page du tournoi d'abord : une sous-page qu'elle ne cite plus n'est ni\n" +
            "           traitée ni comptée), envoie une requête légère par lot de 50 titres au plus (action=query, prop=revisions,\n" +
            "           rvprop=ids|timestamp, redirects=1, sans contenu, 2 s entre requêtes) et compare les révisions au cache. Révision\n" +
            "           identique : le jour de vérification (verifiedLocalDay) est noté dans la fiche, sans relire le contenu (ADR-043).\n" +
            "           Révision différente, page absente du cache : relecture (contenu, 50 titres par requête). Une redirection est\n" +
            "           suivie vers sa cible (alias noté, jamais une fiche écrasée par un texte #REDIRECT). Une page manquante est notée\n" +
            "           (titre, jour) dans missing-pages.json : elle n'est pas redemandée le même jour (sauf avec --retry-missing) et\n" +
            "           --results refuse un tournoi dont une page est notée manquante. Plafond : 200 pages (code 1 au-delà,\n" +
            "           rien n'est envoyé). Sortie : par page, inchangée, relue ou manquante ; code 0 si toutes les pages sont en cache,\n" +
            "           consultées le jour courant, et si la page du tournoi se lit sans constat de structure ; 1 sinon (page manquante,\n" +
            "           redirection non suivie, pas de TeamPrizePool, minuit franchi, plafond)\n" +
            "  --retry-missing  avec --refresh : redemande aussi les pages notées manquantes le jour courant (page créée plus tard dans la journée)\n" +
            "  Enchaînement d'un tournoi, le même jour : 1) --refresh \"<page>\" (pages) ; 2) --teamcodes \"<page>\" --refresh-codes (codes,\n" +
            "           rendus et vérifiés le même jour) ; 3) --results \"<page>\" (hors ligne : refuse un état mêlé de plusieurs jours)\n" +
            "  --teams \"<page du tournoi>\"  (ADR-046) contenu des pages d'équipe des codes vérifiés du tournoi et des fiches réelles de Data/ : absentes\n" +
            "           du cache, lues (50 titres par requête, même cadence, même verrou) ; lues un autre jour, revérifiées par une requête\n" +
            "           légère (révision) puis relues si elles ont changé. Rien n'est envoyé si une page du tournoi manque en cache ou si un\n" +
            "           code utilisé n'est pas vérifié. Code 0 : toutes en cache, consultées le jour courant\n" +
            "  --import \"<page du tournoi>\" --out <dossier>  (ADR-046) essai à blanc, cache seul (aucune requête, pas de contact) : construit les\n" +
            "           structures classées, le tournoi, ses résultats et la date d'état, les écrit dans <dossier> (hors du dépôt, copie de\n" +
            "           Data/), les recharge et refuse tout à la moindre erreur ; rapport sans contenu de page. Code 0 fait, 1 refus\n" +
            "  --import \"<page du tournoi>\" --apply  mêmes contrôles, puis écrit dans Data/ les seuls fichiers créés ou modifiés (LICENSES.md,\n" +
            "           puis la date d'état en dernier) ; jamais d'écrasement d'une fiche que l'outil n'a pas importée ; sans requête\n" +
            "  Enchaînement complet, le même jour : --refresh, --teamcodes --refresh-codes, --teams, --import --out, --import --apply,\n" +
            "           puis dotnet run --project Tools/validators\n" +
            "  --root   racine du projet (par défaut : retrouvée depuis le dossier courant par PROMPT_MAITRE.md)\n" +
            "  --help   cette aide\n" +
            "Contact : les commandes réseau (--pages, --templates, --teamcodes, --refresh, --teams) lisent la variable\n" +
            ContactProvider.VariableName + " (contact du User-Agent) et refusent de démarrer sans elle ; --results et --import s'en\n" +
            "passent (cache seul). L'agent la passe au début d'une seule commande lancée par l'outil Bash, après l'accord de\n" +
            "l'utilisateur (ADR-048) ; jamais d'export, ni dans un onglet du Terminal, ni dans un fichier.\n" +
            "Cadence : une requête toutes les 2 s au plus, même d'une exécution à l'autre (état dans le cache) ; une seule\n" +
            "instance à la fois (verrou du cache) ; un code 429 ou 5xx arrête l'outil sans nouvelle tentative.\n" +
            "--pages : une page déjà en cache n'est pas redemandée, ni une page notée manquante le jour courant (missing-pages.json).\n" +
            "Attribution CC-BY-SA 3.0 : Data/LICENSES.md.\n" +
            "Codes : 0 fait ; 1 arrêt (429, 5xx, réseau, réponse illisible ou incomplète, écriture du cache impossible,\n" +
            "autre instance en cours) ; 2 arguments invalides, racine sans PROMPT_MAITRE.md, contact absent ou refusé.\n";

        /// <summary>Fabrique du gestionnaire réel, celle de Program : gzip, sans redirection automatique.</summary>
        public static Func<HttpMessageHandler> DefaultHandlerFactory { get; } = LiquipediaClient.CreateDefaultHandler;

        /// <summary>Exécution réelle (horloge système, variable d'environnement, racine retrouvée par PROMPT_MAITRE.md).</summary>
        public static Task<int> RunDefaultAsync(string[] args, Func<string> findRoot, TextWriter output, TextWriter error, CancellationToken ct) =>
            RunAsync(args, Environment.GetEnvironmentVariable, DefaultHandlerFactory, new SystemClock(), findRoot, output, error, ct);

        public static async Task<int> RunAsync(
            string[] args,
            Func<string, string> getVariable,
            Func<HttpMessageHandler> handlerFactory,
            IClock clock,
            Func<string> findRoot,
            TextWriter output,
            TextWriter error,
            CancellationToken ct)
        {
            string pagesArg = null;
            string resultsArg = null;
            string templatesArg = null;
            string teamCodesArg = null;
            string refreshArg = null;
            string teamsArg = null;
            string importArg = null;
            string outArg = null;
            bool apply = false;
            string root = null;
            bool refreshCodes = false;
            bool retryMissing = false;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--help":
                    case "-h":
                        output.Write(Usage);
                        return 0;
                    case "--pages":
                        if (i + 1 >= args.Length) { error.WriteLine("--pages attend une valeur."); return 2; }
                        pagesArg = args[++i];
                        break;
                    case "--results":
                        if (i + 1 >= args.Length) { error.WriteLine("--results attend une valeur."); return 2; }
                        resultsArg = args[++i];
                        break;
                    case "--templates":
                        if (i + 1 >= args.Length) { error.WriteLine("--templates attend une valeur."); return 2; }
                        templatesArg = args[++i];
                        break;
                    case "--teamcodes":
                        if (i + 1 >= args.Length) { error.WriteLine("--teamcodes attend une valeur."); return 2; }
                        teamCodesArg = args[++i];
                        break;
                    case "--refresh":
                        if (i + 1 >= args.Length) { error.WriteLine("--refresh attend une valeur."); return 2; }
                        refreshArg = args[++i];
                        break;
                    case "--teams":
                        if (i + 1 >= args.Length) { error.WriteLine("--teams attend une valeur."); return 2; }
                        teamsArg = args[++i];
                        break;
                    case "--import":
                        if (i + 1 >= args.Length) { error.WriteLine("--import attend une valeur."); return 2; }
                        importArg = args[++i];
                        break;
                    case "--out":
                        if (i + 1 >= args.Length) { error.WriteLine("--out attend une valeur."); return 2; }
                        outArg = args[++i];
                        break;
                    case "--apply":
                        apply = true;
                        break;
                    case "--refresh-codes":
                        refreshCodes = true;
                        break;
                    case "--retry-missing":
                        retryMissing = true;
                        break;
                    case "--root":
                        if (i + 1 >= args.Length) { error.WriteLine("--root attend une valeur."); return 2; }
                        root = args[++i];
                        break;
                    default:
                        error.WriteLine("Option inconnue : " + args[i]);
                        error.Write(Usage);
                        return 2;
                }
            }
            if (teamsArg != null || importArg != null || outArg != null || apply)
            {
                bool others = pagesArg != null || resultsArg != null || templatesArg != null || teamCodesArg != null || refreshArg != null || refreshCodes || retryMissing;
                if (teamsArg != null && importArg != null) { error.WriteLine("--teams et --import s'excluent."); return 2; }
                if (others) { error.WriteLine("--teams et --import s'utilisent seuls (sans --pages, --results, --templates, --teamcodes, --refresh, --refresh-codes ni --retry-missing)."); return 2; }
                if ((outArg != null || apply) && importArg == null) { error.WriteLine("--out et --apply s'utilisent avec --import."); return 2; }
                if (teamsArg != null)
                    return await ImportCommands.RunTeamsAsync(teamsArg, root, getVariable, handlerFactory, clock, findRoot, output, error, ct).ConfigureAwait(false);
                return ImportCommands.RunImport(importArg, outArg, apply, root, findRoot, output, error);
            }
            if (templatesArg != null && (pagesArg != null || resultsArg != null))
            {
                error.WriteLine("--templates s'utilise seul (sans --pages ni --results).");
                return 2;
            }
            if (teamCodesArg != null && (pagesArg != null || resultsArg != null || templatesArg != null))
            {
                error.WriteLine("--teamcodes s'utilise seul (sans --pages, --results ni --templates).");
                return 2;
            }
            if (refreshArg != null && (pagesArg != null || resultsArg != null || templatesArg != null || teamCodesArg != null || refreshCodes))
            {
                error.WriteLine("--refresh s'utilise seul (sans --pages, --results, --templates, --teamcodes ni --refresh-codes ; seul --retry-missing l'accompagne).");
                return 2;
            }
            if (retryMissing && refreshArg == null)
            {
                error.WriteLine("--retry-missing s'utilise avec --refresh.");
                return 2;
            }
            if (refreshArg != null)
                return await RunRefreshAsync(refreshArg, retryMissing, root, getVariable, handlerFactory, clock, findRoot, output, error, ct).ConfigureAwait(false);
            if (refreshCodes && teamCodesArg == null)
            {
                error.WriteLine("--refresh-codes s'utilise avec --teamcodes.");
                return 2;
            }
            if (teamCodesArg != null)
                return await RunTeamCodesAsync(teamCodesArg, refreshCodes, root, getVariable, handlerFactory, clock, findRoot, output, error, ct).ConfigureAwait(false);
            if (resultsArg != null)
            {
                if (pagesArg != null) { error.WriteLine("--results et --pages s'excluent."); return 2; }
                return RunResults(resultsArg, root, findRoot, output, error);
            }
            if (templatesArg != null)
                return await RunTemplatesAsync(templatesArg, root, getVariable, handlerFactory, clock, findRoot, output, error, ct).ConfigureAwait(false);
            if (pagesArg == null)
            {
                error.Write(Usage);
                return 2;
            }

            var titles = pagesArg.Split('|').Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
            if (titles.Count == 0) { error.WriteLine("--pages ne contient aucun titre."); return 2; }
            if (titles.Count > MaxTrialPages)
            {
                error.WriteLine("L'essai borné accepte " + MaxTrialPages + " titres au plus (reçu : " + titles.Count + ").");
                return 2;
            }
            if (titles.Select(PageCache.NormalizeTitle).Distinct(StringComparer.Ordinal).Count() != titles.Count)
            {
                error.WriteLine("Un titre est répété.");
                return 2;
            }

            string contact;
            try { contact = ContactProvider.Read(getVariable); }
            catch (IngestionException ex) { error.WriteLine(ex.Message); return 2; }

            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            var cache = new PageCache(cacheDir, message => error.WriteLine(message));
            var cadence = new CadenceState(Path.Combine(cacheDir, PageCache.CadenceFileName));

            try
            {
                using RunLock runLock = RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName));
                using var client = new LiquipediaClient(handlerFactory(), contact, clock, cache, cadence);
                List<PageResult> results = await client.FetchAsync(titles, ct).ConfigureAwait(false);
                foreach (string warning in client.Warnings) error.WriteLine("Avertissement : " + warning);
                foreach (PageResult r in results) Summarize(r, output, cache.MissingDay(r.RequestedTitle));
                output.WriteLine("Requêtes envoyées : " + client.RequestCount + ". Cache : " + cache.Directory);
                output.WriteLine("Rien n'a été écrit dans Data/ hors de _cache. Attribution : Liquipedia, CC-BY-SA 3.0.");
                return 0;
            }
            catch (IngestionException ex)
            {
                error.WriteLine(ex.Message);
                return 1;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Jamais le message de l'exception : il pourrait citer un en-tête, donc le contact.
                error.WriteLine("Arrêt : erreur inattendue (" + ex.GetType().Name + "). Rien d'autre n'a été fait.");
                return 1;
            }
        }

        public const int TemplateSampleSize = 20;

        /// <summary>
        /// Liste des modèles qu'utilise une page (prop=templates, une requête, jamais de suite). Mêmes garde-fous que --pages.
        /// Code 0 : liste complète (ou page manquante) ; 1 : arrêt ou liste incomplète ; 2 : arguments, racine ou contact.
        /// </summary>
        private static async Task<int> RunTemplatesAsync(string titleArg, string root, Func<string, string> getVariable,
            Func<HttpMessageHandler> handlerFactory, IClock clock, Func<string> findRoot, TextWriter output, TextWriter error, CancellationToken ct)
        {
            string title = (titleArg ?? "").Trim();
            if (title.Length == 0) { error.WriteLine("--templates attend le titre d'une page."); return 2; }
            if (title.Contains('|')) { error.WriteLine("--templates n'accepte qu'un seul titre."); return 2; }

            string contact;
            try { contact = ContactProvider.Read(getVariable); }
            catch (IngestionException ex) { error.WriteLine(ex.Message); return 2; }

            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            var cache = new PageCache(cacheDir, message => error.WriteLine(message));
            var cadence = new CadenceState(Path.Combine(cacheDir, PageCache.CadenceFileName));
            try
            {
                using RunLock runLock = RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName));
                using var client = new LiquipediaClient(handlerFactory(), contact, clock, cache, cadence);
                TemplateListResult r = await client.FetchTemplatesAsync(title, ct).ConfigureAwait(false);
                foreach (string warning in client.Warnings) error.WriteLine("Avertissement : " + warning);
                output.WriteLine("== Modèles utilisés par : " + r.RequestedTitle);
                if (r.Record == null)
                    output.WriteLine("   " + (r.Note ?? "page manquante") + " : rien en cache.");
                else
                {
                    TemplateListRecord rec = r.Record;
                    output.WriteLine("   Source : " + (r.FromCache ? "cache (aucune requête)" : "API (requête de cette exécution)"));
                    output.WriteLine("   Page : " + rec.Title + " ; lue le " + rec.RetrievedAt + " (consulté le " + (string.IsNullOrEmpty(rec.RetrievedLocalDay) ? "jour local non gardé" : rec.RetrievedLocalDay) + ")");
                    output.WriteLine("   Nombre de modèles : " + rec.Templates.Count);
                    var team = rec.Templates.Where(t => t.IndexOf("Team", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                    var others = rec.Templates.Except(team).ToList();
                    output.WriteLine("   Titres contenant « Team » (" + team.Count + ") : " + (team.Count == 0 ? "aucun" : string.Join(", ", team)));
                    output.WriteLine("   Échantillon des autres (" + Math.Min(TemplateSampleSize, others.Count) + " sur " + others.Count + ") : "
                        + (others.Count == 0 ? "aucun" : string.Join(", ", others.Take(TemplateSampleSize))));
                }
                output.WriteLine("Requêtes envoyées : " + client.RequestCount + ". Cache : " + cache.Directory);
                output.WriteLine("Rien n'a été écrit dans Data/ hors de _cache. Attribution : Liquipedia, CC-BY-SA 3.0.");
                return 0;
            }
            catch (IngestionException ex)
            {
                error.WriteLine(ex.Message);
                return 1;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                error.WriteLine("Arrêt : erreur inattendue (" + ex.GetType().Name + "). Rien d'autre n'a été fait.");
                return 1;
            }
        }

        /// <summary>
        /// Codes d'équipe d'un tournoi (ADR-045) : codes de la page et de ses sous-pages en cache, moins ceux déjà résolus ;
        /// une requête expandtemplates au plus (50 codes au plus). Code 0 : fait ; 1 : arrêt (429, 5xx, réseau, réponse de forme
        /// inattendue, écriture du cache, autre instance) ou page du tournoi ou sous-page absente du cache ; 2 : arguments, racine, contact.
        /// </summary>
        private static async Task<int> RunTeamCodesAsync(string titleArg, bool refresh, string root, Func<string, string> getVariable,
            Func<HttpMessageHandler> handlerFactory, IClock clock, Func<string> findRoot, TextWriter output, TextWriter error, CancellationToken ct)
        {
            string title = (titleArg ?? "").Trim();
            if (title.Length == 0) { error.WriteLine("--teamcodes attend le titre de la page du tournoi."); return 2; }
            if (title.Contains('|')) { error.WriteLine("--teamcodes n'accepte qu'un seul titre."); return 2; }

            string contact;
            try { contact = ContactProvider.Read(getVariable); }
            catch (IngestionException ex) { error.WriteLine(ex.Message); return 2; }

            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            var cache = new PageCache(cacheDir, message => error.WriteLine(message)) { Offline = true };
            try
            {
                using RunLock runLock = RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName));
                output.WriteLine("== Codes d'équipe : " + title);
                string missingProblem = cache.MissingProblem;
                if (missingProblem != null)
                {
                    output.WriteLine("   Constat : " + MissingFileIssue(missingProblem));
                    output.WriteLine("Rien n'est envoyé : la garde des pages manquantes ne se vérifie pas (code 1).");
                    return 1;
                }
                TournamentResults r = TournamentResultsReader.Read(cache.TryRead, title, null, cache.MissingDay);
                var missing = r.Issues.Where(i => i.StartsWith("page du tournoi absente", StringComparison.Ordinal)
                    || i.StartsWith("sous-page manquante", StringComparison.Ordinal)).Distinct().ToList();
                foreach (string m in missing) output.WriteLine("   Constat : " + m + " (lance --pages pour la mettre en cache)");
                int others = r.Issues.Distinct().Count() - missing.Count;
                if (others > 0) output.WriteLine("   " + others + " autre(s) constat(s) de lecture : voir --results.");

                if (missing.Count > 0)
                {
                    output.WriteLine("Rien n'est envoyé : toutes les pages du tournoi doivent d'abord être en cache (code 1).");
                    return 1;
                }

                SortedSet<string> found = TeamCodeCollector.Collect(r.AllPages, null);
                var codeCache = new TeamCodeCache(cacheDir);
                if (!codeCache.TryLoad(out TeamCodeFile file, out string problem))
                {
                    if (problem != null) error.WriteLine(problem + " : fichier remplacé.");
                    file = new TeamCodeFile();
                }
                if (refresh)
                    foreach (string c in found) { file.Codes.Remove(c); file.Unresolved.Remove(c); }
                var todo = found.Where(c => !file.Codes.ContainsKey(c)).ToList();
                var toVerify = found.Where(c => file.Codes.TryGetValue(c, out TeamCodeEntry e) && !e.IsVerified).ToList();
                output.WriteLine("   Codes trouvés : " + found.Count + " ; déjà résolus : " + (found.Count - todo.Count) + " ; à résoudre : " + todo.Count
                    + " ; résolus non vérifiés : " + toVerify.Count);
                if (todo.Count == 0 && toVerify.Count == 0)
                {
                    output.WriteLine("Rien à demander (aucune requête). Cache : " + codeCache.FilePath);
                    return 0;
                }
                string at = clock.UtcNow.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
                string day = clock.LocalNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

                using var client = new LiquipediaClient(handlerFactory(), contact, clock, new PageCache(cacheDir, message => error.WriteLine(message)),
                    new CadenceState(Path.Combine(cacheDir, PageCache.CadenceFileName)),
                    new CadenceState(Path.Combine(cacheDir, PageCache.ExpandCadenceFileName), unreadableMeansNow: true));

                if (todo.Count > 0)
                {
                    List<string> batch = todo.Take(LiquipediaClient.MaxCodesPerRequest).ToList();
                    if (todo.Count > batch.Count)
                        output.WriteLine("   Plafond de " + LiquipediaClient.MaxCodesPerRequest + " codes par requête : seule la première tranche part (" + batch.Count + " codes) ; " + (todo.Count - batch.Count) + " restent à résoudre, relance après 30 s" + (refresh ? " sans --refresh-codes" : "") + ".");
                    var issues = new List<string>();
                    var answers = await client.ExpandTeamCodesAsync(title, batch, issues, ct).ConfigureAwait(false);
                    foreach (string warning in client.Warnings) error.WriteLine("Avertissement : " + warning);
                    foreach (string issue in issues.Distinct()) output.WriteLine("   Constat : " + issue);
                    foreach (string c in batch)
                    {
                        var (page, reason) = answers[c];
                        if (page != null)
                        {
                            file.Codes[c] = new TeamCodeEntry { Page = page, RetrievedLocalDay = day, RetrievedAt = at, State = TeamCodeEntry.Unverified };
                            file.Unresolved.Remove(c);
                            output.WriteLine("   " + c + " -> " + page + " (rendu, existence à vérifier)");
                        }
                        else
                        {
                            file.Codes.Remove(c);
                            file.Unresolved[c] = new TeamCodeMiss { Reason = reason, RetrievedLocalDay = day, RetrievedAt = at };
                            output.WriteLine("   " + c + " : non résolu (" + reason + ")");
                        }
                    }
                    codeCache.Save(file); // le rendu est payé : on le garde même si la vérification échoue
                    toVerify = found.Where(c => file.Codes.TryGetValue(c, out TeamCodeEntry e) && !e.IsVerified).ToList();
                }

                if (toVerify.Count > 0)
                {
                    List<string> pages = toVerify.Select(c => file.Codes[c].Page).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList();
                    if (pages.Count > LiquipediaClient.MaxTitlesPerRequest)
                    {
                        output.WriteLine("   Plafond de " + LiquipediaClient.MaxTitlesPerRequest + " pages par vérification : " + (pages.Count - LiquipediaClient.MaxTitlesPerRequest) + " pages restent à vérifier, relance.");
                        pages = pages.Take(LiquipediaClient.MaxTitlesPerRequest).ToList();
                    }
                    var checks = await client.VerifyPagesAsync(pages, ct).ConfigureAwait(false);
                    foreach (string warning in client.Warnings.Distinct()) error.WriteLine("Avertissement : " + warning);
                    string vat = clock.UtcNow.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
                    string vday = clock.LocalNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    foreach (string c in toVerify)
                    {
                        TeamCodeEntry e = file.Codes[c];
                        if (!checks.TryGetValue(e.Page, out LiquipediaClient.PageCheck check)) continue; // au-delà du plafond
                        if (check.Ok)
                        {
                            if (check.Status == LiquipediaClient.PageStatus.Redirect) e.RedirectedFrom = e.Page;
                            e.Page = check.Page;
                            e.State = TeamCodeEntry.Verified;
                            e.VerifiedLocalDay = vday;
                            e.VerifiedAt = vat;
                            output.WriteLine("   " + c + " : vérifié (" + check.Detail + ")");
                        }
                        else
                        {
                            file.Codes.Remove(c);
                            file.Unresolved[c] = new TeamCodeMiss { Reason = "vérification : " + check.Detail, RetrievedLocalDay = vday, RetrievedAt = vat };
                            output.WriteLine("   " + c + " : non résolu (vérification : " + check.Detail + ")");
                        }
                    }
                    codeCache.Save(file);
                }
                output.WriteLine("Requêtes envoyées : " + client.RequestCount + ". Non résolus au total : " + file.Unresolved.Count + ". Cache : " + codeCache.FilePath);
                output.WriteLine("Rien n'a été écrit dans Data/ hors de _cache. Attribution : Liquipedia, CC-BY-SA 3.0.");
                return 0;
            }
            catch (IngestionException ex)
            {
                error.WriteLine(ex.Message);
                return 1;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                error.WriteLine("Arrêt : erreur inattendue (" + ex.GetType().Name + "). Rien d'autre n'a été fait.");
                return 1;
            }
        }

        /// <summary>
        /// Plafond du nombre de pages d'un tournoi (page du tournoi comprise) : au-delà, --refresh refuse (code 1) sans rien envoyer.
        /// </summary>
        public const int MaxTournamentPages = 200;

        /// <summary>
        /// Rafraîchissement d'un tournoi (QA 11 I3, QA 17) : la page du tournoi puis ses sous-pages ; une requête légère par lot de
        /// 50 titres (révisions, redirections suivies) ; une révision identique note seulement le jour de vérification dans la fiche
        /// (ADR-043, précision du 2026-12-17), une révision différente fait relire le contenu ; une redirection est suivie vers sa
        /// cible (alias noté) ; une page manquante est notée (titre, jour) et l'emporte sur sa fiche en cache pour --results.
        /// Code 0 : toutes les pages du tournoi sont en cache, consultées le jour courant, et la page du tournoi se lit sans constat
        /// de structure ; 1 : page manquante ou redirection non suivie, structure de la page du tournoi en défaut, plus de
        /// <see cref="MaxTournamentPages"/> pages, minuit franchi, ou arrêt (429, 5xx, réseau, réponse inattendue, écriture du
        /// cache, autre instance) ; 2 : arguments, racine, contact.
        /// </summary>
        private static async Task<int> RunRefreshAsync(string titleArg, bool retryMissing, string root, Func<string, string> getVariable,
            Func<HttpMessageHandler> handlerFactory, IClock clock, Func<string> findRoot, TextWriter output, TextWriter error, CancellationToken ct)
        {
            string title = (titleArg ?? "").Trim();
            if (title.Length == 0) { error.WriteLine("--refresh attend le titre de la page du tournoi."); return 2; }
            if (title.Contains('|')) { error.WriteLine("--refresh n'accepte qu'un seul titre."); return 2; }

            string contact;
            try { contact = ContactProvider.Read(getVariable); }
            catch (IngestionException ex) { error.WriteLine(ex.Message); return 2; }

            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            var cache = new PageCache(cacheDir, message => error.WriteLine(message));
            var cadence = new CadenceState(Path.Combine(cacheDir, PageCache.CadenceFileName));
            var order = new List<string>();
            var state = new Dictionary<string, string>(StringComparer.Ordinal);
            string today = null;
            string startAt = Iso(clock.UtcNow);
            if (ImportCommands.PendingImportRefusal(root, output)) return 1;
            try
            {
                using RunLock runLock = RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName));
                if (ImportCommands.PendingImportRefusal(root, output)) return 1; // revérifié sous le verrou (QA 21, A-m5)
                using var client = new LiquipediaClient(handlerFactory(), contact, clock, cache, cadence);
                today = clock.LocalNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                output.WriteLine("== Rafraîchissement : " + title + " (jour courant : " + today + ")");

                var missing = new HashSet<string>(StringComparer.Ordinal);
                var processed = new HashSet<string>(StringComparer.Ordinal);
                string mainKey = PageCache.NormalizeTitle(title);
                TournamentResults last;
                string NowDay() => clock.LocalNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                string vday = today; // jour de vérification : pris au retour de la requête légère

                List<string> Discover(out TournamentResults read)
                {
                    var found = new List<string>();
                    read = TournamentResultsReader.Read(t =>
                    {
                        string n = PageCache.NormalizeTitle(t);
                        if (!found.Contains(n)) found.Add(n);
                        return cache.TryRead(t);
                    }, title);
                    return found;
                }

                while (true)
                {
                    List<string> seen = Discover(out last);
                    if (seen.Count > MaxTournamentPages) return TooManyPages(seen.Count, output, client.RequestCount, order, state);
                    List<string> pending = seen.Where(t => !processed.Contains(t)).ToList();
                    if (pending.Count == 0) break;

                    var records = new Dictionary<string, PageRecord>(StringComparer.Ordinal);
                    var noted = new HashSet<string>(StringComparer.Ordinal);
                    var toCheck = new List<string>();
                    foreach (string t in pending)
                    {
                        if (!retryMissing && cache.IsKnownMissingOn(t, NowDay())) { noted.Add(t); continue; }
                        PageRecord r = cache.TryRead(t);
                        if (r == null) continue;
                        records[t] = r;
                        toCheck.Add(t);
                    }
                    int batchSize = LiquipediaClient.MaxTitlesPerRequest;
                    int maxRequests = (toCheck.Count + batchSize - 1) / batchSize + (pending.Count + batchSize - 1) / batchSize + (pending.Contains(mainKey) ? 1 : 0);
                    if (maxRequests > 0)
                        output.WriteLine("   Requêtes prévues pour " + pending.Count + " page(s) : " + maxRequests + " au plus (une légère par lot de " + batchSize
                            + " titres, une de contenu par lot de pages changées, la page du tournoi seule d'abord) ; les sous-pages découvertes ensuite s'ajoutent.");
                    Dictionary<string, LiquipediaClient.RevisionCheck> checks = toCheck.Count > 0
                        ? await client.CheckRevisionsAsync(toCheck, ct).ConfigureAwait(false)
                        : new Dictionary<string, LiquipediaClient.RevisionCheck>(StringComparer.Ordinal);
                    vday = NowDay();

                    async Task ProcessAsync(List<string> titles)
                    {
                        var plan = new List<(string requested, string fetch, string reason)>();
                        foreach (string t in titles)
                        {
                            processed.Add(t);
                            order.Add(t);
                            if (noted.Contains(t))
                            {
                                state[t] = "manquante (constatée aujourd'hui, non redemandée ; --retry-missing la redemande)";
                                missing.Add(t);
                                continue;
                            }
                            if (!records.TryGetValue(t, out PageRecord r)) { plan.Add((t, t, "absente du cache")); continue; }
                            LiquipediaClient.RevisionCheck check = checks[t];
                            if (check.Status != LiquipediaClient.RevisionStatus.Exists)
                            {
                                cache.NoteMissing(t, vday);
                                state[t] = check.Detail + " (notée le " + vday + " ; la fiche du cache est gardée mais --results la refuse)";
                                missing.Add(t);
                                continue;
                            }
                            string target = check.Target;
                            PageRecord have = target == null ? r : cache.TryRead(target);
                            if (have == null || have.RevisionId != check.RevisionId || have.IsRedirect)
                            {
                                plan.Add((t, target ?? t, target == null ? "révision changée" : "redirection vers " + target));
                                continue;
                            }
                            string how;
                            if (have.ConsultedLocalDay == vday) how = "vérifiée le " + vday;
                            else
                            {
                                cache.MarkVerified(target ?? t, have, vday, Iso(clock.UtcNow));
                                how = "vérifiée le " + vday + ", lue le " + (string.IsNullOrEmpty(have.RetrievedLocalDay) ? "jour non gardé" : have.RetrievedLocalDay);
                            }
                            if (target != null) cache.WriteAlias(have, t);
                            else cache.ForgetMissing(t);
                            state[t] = "inchangée (" + (target == null ? "" : "redirection vers " + target + ", ") + "révision " + have.RevisionId + ", " + how + ")";
                        }
                        if (plan.Count == 0) return;
                        List<PageResult> fetched = await client.FetchFreshAsync(plan.Select(p => p.fetch).Distinct(StringComparer.Ordinal).ToList(), ct).ConfigureAwait(false);
                        string fetchDay = NowDay();
                        foreach (var (requested, fetch, reason) in plan)
                        {
                            PageResult f = fetched.First(x => x.RequestedTitle == fetch);
                            if (f.Record == null)
                            {
                                if (fetch != requested) cache.NoteMissing(requested, fetchDay);
                                state[requested] = "manquante (" + (f.Note ?? "page manquante") + ")";
                                missing.Add(requested);
                            }
                            else if (f.Record.IsRedirect)
                            {
                                state[requested] = "redirection non suivie (le texte de la page est une redirection ; relance --refresh pour la suivre)";
                                missing.Add(requested);
                            }
                            else
                            {
                                if (fetch != requested) cache.WriteAlias(f.Record, requested);
                                state[requested] = "relue (" + reason + ")";
                            }
                        }
                    }

                    if (pending.Contains(mainKey))
                    {
                        // La page du tournoi d'abord : elle seule définit les sous-pages. Une sous-page qu'elle ne cite plus n'est ni traitée ni comptée.
                        await ProcessAsync(new List<string> { mainKey }).ConfigureAwait(false);
                        List<string> now = Discover(out last);
                        if (now.Count > MaxTournamentPages) return TooManyPages(now.Count, output, client.RequestCount, order, state);
                        await ProcessAsync(pending.Where(t => t != mainKey && now.Contains(t)).ToList()).ConfigureAwait(false);
                    }
                    else await ProcessAsync(pending).ConfigureAwait(false);
                }
                foreach (string warning in client.Warnings.Distinct()) error.WriteLine("Avertissement : " + warning);
                foreach (string t in order) output.WriteLine("   " + t + " : " + state[t]);
                if (cache.RepairMissingFile())
                    output.WriteLine("   " + PageCache.MissingFileName + " était illisible : réécrit avec les notes de cette exécution, toutes les pages du tournoi ayant été revérifiées.");

                int unchanged = order.Count(t => state[t].StartsWith("inchangée", StringComparison.Ordinal));
                int reread = order.Count(t => state[t].StartsWith("relue", StringComparison.Ordinal));
                var structure = last.StructureIssues.Where(i => !i.StartsWith("page du tournoi absente", StringComparison.Ordinal)).Distinct().ToList();
                bool allToday = order.All(t => !missing.Contains(t) && cache.TryRead(t)?.ConsultedLocalDay == today);
                output.WriteLine("Pages : " + order.Count + " ; inchangées : " + unchanged + " ; relues : " + reread + " ; manquantes ou bloquées : " + missing.Count
                    + ". Requêtes envoyées : " + client.RequestCount + ". Cache : " + cache.Directory);
                output.WriteLine("Rien n'a été écrit dans Data/ hors de _cache. Attribution : Liquipedia, CC-BY-SA 3.0.");
                foreach (string issue in structure) output.WriteLine("   Constat : " + issue);
                if (structure.Count > 0)
                {
                    output.WriteLine("La page du tournoi ne se lit pas : les sous-pages ne peuvent pas être découvertes avec certitude (code 1).");
                    return 1;
                }
                string endDay = NowDay();
                bool midnight = endDay != today;
                if (!allToday)
                    output.WriteLine("Le tournoi n'est pas entièrement en cache au " + today + " (code 1).");
                if (midnight)
                    output.WriteLine("Minuit franchi pendant l'exécution (début le " + today + ", fin le " + endDay + ") : relance --refresh (code 1).");
                if (!allToday || midnight) return 1;
                output.WriteLine("Toutes les pages du tournoi sont en cache au " + today + " (code 0). Suite : --teamcodes \"" + title + "\" --refresh-codes, puis --results.");
                return 0;
            }
            catch (IngestionException ex)
            {
                error.WriteLine(ex.Message);
                if (order.Count > 0)
                {
                    output.WriteLine("État partiel à l'arrêt (" + order.Count + " page(s) entamée(s)) :");
                    foreach (string t in order)
                    {
                        PageRecord r = state.ContainsKey(t) ? null : cache.TryRead(t);
                        output.WriteLine("   " + t + " : " + (state.TryGetValue(t, out string s) ? s
                            : r != null && string.CompareOrdinal(r.RetrievedAt ?? "", startAt) >= 0 ? "relue avant l'arrêt" : "non traitée"));
                    }
                }
                return 1;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                error.WriteLine("Arrêt : erreur inattendue (" + ex.GetType().Name + "). Rien d'autre n'a été fait.");
                return 1;
            }
        }

        /// <summary>Constat bloquant (échec fermé) : sans le fichier des pages manquantes lisible, une page disparue ne se détecte plus.</summary>
        private static string MissingFileIssue(string problem) =>
            PageCache.MissingFileName + " illisible (" + problem + ") : la garde des pages manquantes ne peut pas se vérifier ; lance --refresh, qui revérifie toutes les pages et le réécrit.";

        private static string Iso(DateTimeOffset utc) =>
            utc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);

        private static int TooManyPages(int count, TextWriter output, int requests, List<string> order, Dictionary<string, string> state)
        {
            if (requests == 0)
            {
                output.WriteLine("Le tournoi cite " + count + " pages : plafond de " + MaxTournamentPages + " dépassé, rien n'est envoyé (code 1).");
                return 1;
            }
            output.WriteLine("Le tournoi cite " + count + " pages : plafond de " + MaxTournamentPages + " dépassé après l'envoi de " + requests
                + " requête(s) ; état par page ci-dessous, rien d'autre n'est envoyé (code 1).");
            foreach (string t in order) output.WriteLine("   " + t + " : " + (state.TryGetValue(t, out string st) ? st : "non traitée"));
            return 1;
        }

        /// <summary>
        /// Commande hors ligne : lit le cache seulement (aucun contact, aucune requête, aucun verrou), affiche les plages par
        /// code d'équipe et les constats. Code 0 : classement complet et contrôlé ; 1 : incomplet ou incohérent ; 2 : racine introuvable.
        /// </summary>
        private static int RunResults(string title, string root, Func<string> findRoot, TextWriter output, TextWriter error)
        {
            title = (title ?? "").Trim();
            if (title.Length == 0) { error.WriteLine("--results attend le titre de la page du tournoi."); return 2; }
            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }
            var cache = new PageCache(Path.Combine(root, "Data", "_cache", "liquipedia"), message => error.WriteLine(message)) { Offline = true };
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            TeamCodeFile codes = null;
            if (!new TeamCodeCache(cacheDir).TryLoad(out codes, out string codeProblem) && codeProblem != null)
            {
                output.WriteLine("== Résultats : " + title + " (cache seulement, aucune requête)");
                output.WriteLine("   Constat : " + codeProblem + " ; supprime-le ou relance --teamcodes.");
                output.WriteLine("Classement incomplet ou incohérent : aucune plage écrite (code 1).");
                return 1;
            }
            string missingProblem = cache.MissingProblem;
            if (missingProblem != null)
            {
                output.WriteLine("== Résultats : " + title + " (cache seulement, aucune requête)");
                output.WriteLine("   Constat : " + MissingFileIssue(missingProblem));
                output.WriteLine("Classement incomplet ou incohérent : aucune plage écrite (code 1).");
                return 1;
            }
            TournamentResults r = TournamentResultsReader.Read(cache.TryRead, title, codes, cache.MissingDay);

            output.WriteLine("== Résultats : " + title + " (cache seulement, aucune requête)");
            if (codes != null)
                output.WriteLine("   Codes d'équipe : remplacés par les pages d'équipe vérifiées (" + TeamCodeCache.FileName + ", " + codes.Codes.Values.Count(e => e.IsVerified) + " codes vérifiés sur " + codes.Codes.Count + " résolus)");
            foreach (var cd in r.CodeDays)
                output.WriteLine("   Codes lus : " + cd.Key + " : consulté le " + (string.IsNullOrEmpty(cd.Value) ? "jour non gardé" : cd.Value));
            for (int i = 0; i < r.PagesRead.Count; i++)
            {
                string day = i < r.PageDays.Count ? r.PageDays[i].Value : "";
                PageRecord rec = i < r.AllPages.Count ? r.AllPages[i] : null;
                string kind = rec == null || string.IsNullOrEmpty(day) ? ""
                    : !string.IsNullOrEmpty(rec.VerifiedLocalDay) ? " ; jour de vérification, lue le " + (string.IsNullOrEmpty(rec.RetrievedLocalDay) ? "jour non gardé" : rec.RetrievedLocalDay)
                    : " ; jour de lecture";
                output.WriteLine("   Page lue : " + r.PagesRead[i].Key + " : " + r.PagesRead[i].Value + " (consulté le " + (string.IsNullOrEmpty(day) ? "jour non gardé" : day) + kind + ")");
            }
            foreach (PhaseOutcome ph in r.Phases)
                output.WriteLine("   Phase : " + ph.Title + " : " + (ph.Kind == PhaseKind.Unknown ? "format inconnu" : ph.Kind.ToString()) + ", " + ph.Teams.Count + " équipes" + (ph.Ok ? "" : ", non classée"));
            foreach (string issue in r.Issues.Distinct()) output.WriteLine("   Constat : " + issue);
            if (r.Complete)
            {
                foreach (var group in r.Placements.GroupBy(p => (p.From, p.To)).OrderBy(g => g.Key.From))
                    output.WriteLine("   " + (group.Key.From == group.Key.To ? group.Key.From.ToString() : group.Key.From + "-" + group.Key.To) + " : " + string.Join(", ", group.Select(p => p.Team)));
                output.WriteLine("Attribution : Liquipedia, CC-BY-SA 3.0.");
                if (r.TeamsResolved)
                {
                    output.WriteLine("Classement complet et contrôlé (code 0), par page d'équipe vérifiée.");
                    return 0;
                }
                output.WriteLine("Codes non résolus : lancer --teamcodes. Les plages ci-dessus portent des codes d'équipe, pas des pages d'équipe (code 1).");
                return 1;
            }
            output.WriteLine("Classement incomplet ou incohérent : aucune plage écrite (code 1).");
            return 1;
        }

        private static void Summarize(PageResult r, TextWriter output, string missingNote)
        {
            output.WriteLine("== " + r.RequestedTitle);
            if (r.Record == null)
            {
                output.WriteLine("   " + (r.Note ?? "page manquante") + " : rien en cache.");
                return;
            }
            PageRecord p = r.Record;
            output.WriteLine("   Source : " + (r.FromCache ? "cache (aucune requête)" : "API (requête de cette exécution)"));
            output.WriteLine("   Titre : " + p.Title + " (identifiant de page " + p.PageId + ")");
            output.WriteLine("   Révision : " + p.RevisionId + " du " + p.RevisionTimestamp + " ; lue le " + p.RetrievedAt);
            string consulted = p.ConsultedLocalDay;
            string how = string.IsNullOrEmpty(p.VerifiedLocalDay) ? "" : " [jour de vérification ; lue le " + (string.IsNullOrEmpty(p.RetrievedLocalDay) ? "jour non gardé" : p.RetrievedLocalDay) + "]";
            output.WriteLine("   À citer : consulté le " + (consulted.Length == 0 ? "(jour local non gardé)" : consulted) + how + " (jour local ; l'instant de lecture est en UTC)");
            string note = missingNote;
            if (!string.IsNullOrEmpty(p.MissingLocalDay) && (note == null || string.CompareOrdinal(p.MissingLocalDay, note) > 0)) note = p.MissingLocalDay;
            if (note != null)
                output.WriteLine("   ATTENTION : page notée manquante le " + note + (consulted.Length == 0 || string.CompareOrdinal(note, consulted) >= 0
                    ? " : cette fiche ne se cite pas, --results la refuse." : " (note plus ancienne que la fiche)."));
            output.WriteLine("   Taille du wikitexte : " + p.Wikitext.Length + " caractères");
            if (p.IsRedirect) output.WriteLine("   REDIRECTION : cette page renvoie vers une autre ; demande la cible.");
            output.WriteLine("   Modèles de premier niveau : " + WikitextTemplates.Summarize(WikitextTemplates.TopLevelNames(p.Wikitext)));
            output.WriteLine("   Permalien à citer : " + p.Permalink);
        }
    }
}
