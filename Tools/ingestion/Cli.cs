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
    /// Ligne de commande. Codes de sortie : 0 (fait, y compris pages manquantes), 1 (arrêt : 429, 5xx, réseau, réponse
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
            "  --refresh \"<page du tournoi>\"  (QA 11, I3) rafraîchit le cache d'un tournoi pour qu'il soit lu en un seul jour : découvre la\n" +
            "           page et ses sous-pages (comme --results), envoie une requête légère par lot de 50 titres au plus (action=query,\n" +
            "           prop=revisions, rvprop=ids|timestamp, sans contenu, 2 s entre requêtes) et compare les révisions au cache ; relit\n" +
            "           (contenu, 50 titres par requête) les pages dont la révision a changé, celles dont le jour de consultation n'est pas\n" +
            "           le jour courant (même inchangées) et celles absentes du cache ; une sous-page nouvelle est découverte après la\n" +
            "           relecture de la page du tournoi. Une page manquante est notée (titre, jour) dans missing-pages.json et n'est pas\n" +
            "           redemandée le même jour. Sortie : par page, inchangée, relue ou manquante ; code 0 si toutes les pages du\n" +
            "           tournoi sont en cache au jour courant, 1 sinon\n" +
            "  Enchaînement d'un tournoi, le même jour : 1) --refresh \"<page>\" (pages) ; 2) --teamcodes \"<page>\" --refresh-codes (codes,\n" +
            "           rendus et vérifiés le même jour) ; 3) --results \"<page>\" (hors ligne : refuse un état mêlé de plusieurs jours)\n" +
            "  --root   racine du projet (par défaut : retrouvée depuis le dossier courant par PROMPT_MAITRE.md)\n" +
            "  --help   cette aide\n" +
            "Préalable : la variable d'environnement " + ContactProvider.VariableName + " (contact du User-Agent), définie dans\n" +
            "l'onglet du Terminal qui lance l'outil, pour cette session seulement. Sans elle, l'outil refuse de démarrer.\n" +
            "Cadence : une requête toutes les 2 s au plus, même d'une exécution à l'autre (état dans le cache) ; une seule\n" +
            "instance à la fois (verrou du cache) ; un code 429 ou 5xx arrête l'outil sans nouvelle tentative.\n" +
            "Une page déjà en cache n'est pas redemandée. Attribution CC-BY-SA 3.0 : Data/LICENSES.md.\n" +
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
            string root = null;
            bool refreshCodes = false;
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
                    case "--refresh-codes":
                        refreshCodes = true;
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
                error.WriteLine("--refresh s'utilise seul (sans --pages, --results, --templates, --teamcodes ni --refresh-codes).");
                return 2;
            }
            if (refreshArg != null)
                return await RunRefreshAsync(refreshArg, root, getVariable, handlerFactory, clock, findRoot, output, error, ct).ConfigureAwait(false);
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
                foreach (PageResult r in results) Summarize(r, output);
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
                TournamentResults r = TournamentResultsReader.Read(cache.TryRead, title);
                output.WriteLine("== Codes d'équipe : " + title);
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

        /// <summary>Nombre de passes de découverte au plus (page du tournoi, puis sous-pages nouvelles).</summary>
        public const int MaxRefreshPasses = 5;

        /// <summary>
        /// Rafraîchissement d'un tournoi (QA 11, I3) : révisions comparées par requêtes légères, relecture des pages changées, d'un
        /// autre jour ou absentes, cache négatif daté. Code 0 : toutes les pages du tournoi sont en cache au jour courant ;
        /// 1 : page manquante, arrêt (429, 5xx, réseau, réponse inattendue, écriture du cache, autre instance) ou découverte instable ;
        /// 2 : arguments, racine, contact.
        /// </summary>
        private static async Task<int> RunRefreshAsync(string titleArg, string root, Func<string, string> getVariable,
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
            try
            {
                using RunLock runLock = RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName));
                using var client = new LiquipediaClient(handlerFactory(), contact, clock, cache, cadence);
                string today = clock.LocalNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                output.WriteLine("== Rafraîchissement : " + title + " (jour courant : " + today + ")");

                var order = new List<string>();
                var state = new Dictionary<string, string>(StringComparer.Ordinal);
                var missing = new HashSet<string>(StringComparer.Ordinal);
                var processed = new HashSet<string>(StringComparer.Ordinal);
                bool stable = false;
                for (int pass = 0; pass < MaxRefreshPasses && !stable; pass++)
                {
                    var seen = new List<string>();
                    TournamentResultsReader.Read(t =>
                    {
                        string n = PageCache.NormalizeTitle(t);
                        if (!seen.Contains(n)) seen.Add(n);
                        return cache.TryRead(t);
                    }, title);
                    List<string> pending = seen.Where(t => !processed.Contains(t)).ToList();
                    if (pending.Count == 0) { stable = true; break; }

                    var toCheck = new List<string>();
                    var toFetch = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (string t in pending)
                    {
                        processed.Add(t);
                        order.Add(t);
                        if (cache.TryRead(t) != null) toCheck.Add(t);
                        else if (cache.IsKnownMissingOn(t, today)) { state[t] = "manquante (constatée aujourd'hui, non redemandée)"; missing.Add(t); }
                        else toFetch[t] = "absente du cache";
                    }
                    if (toCheck.Count > 0)
                    {
                        var checks = await client.CheckRevisionsAsync(toCheck, ct).ConfigureAwait(false);
                        foreach (string t in toCheck)
                        {
                            LiquipediaClient.RevisionCheck check = checks[t];
                            if (check.Status != LiquipediaClient.RevisionStatus.Exists)
                            {
                                cache.NoteMissing(t, today);
                                state[t] = check.Detail + " (notée pour ce jour ; la fiche du cache, périmée, n'est pas relue)";
                                missing.Add(t);
                                continue;
                            }
                            PageRecord r = cache.TryRead(t);
                            bool changed = r == null || r.RevisionId != check.RevisionId;
                            bool otherDay = r == null || r.RetrievedLocalDay != today;
                            if (!changed && !otherDay) state[t] = "inchangée (révision " + r.RevisionId + ", lue le " + today + ")";
                            else if (changed && otherDay) toFetch[t] = "révision changée et autre jour";
                            else if (changed) toFetch[t] = "révision changée";
                            else toFetch[t] = "révision inchangée, lue le " + (string.IsNullOrEmpty(r.RetrievedLocalDay) ? "jour non gardé" : r.RetrievedLocalDay);
                        }
                    }
                    if (toFetch.Count > 0)
                    {
                        List<PageResult> fetched = await client.FetchFreshAsync(toFetch.Keys.ToList(), ct).ConfigureAwait(false);
                        foreach (PageResult f in fetched)
                        {
                            if (f.Record != null) state[f.RequestedTitle] = "relue (" + toFetch[f.RequestedTitle] + ")";
                            else
                            {
                                state[f.RequestedTitle] = "manquante (" + (f.Note ?? "page manquante") + ")";
                                missing.Add(f.RequestedTitle);
                            }
                        }
                    }
                }
                foreach (string warning in client.Warnings.Distinct()) error.WriteLine("Avertissement : " + warning);
                foreach (string t in order) output.WriteLine("   " + t + " : " + state[t]);

                int unchanged = order.Count(t => state[t].StartsWith("inchangée", StringComparison.Ordinal));
                int reread = order.Count(t => state[t].StartsWith("relue", StringComparison.Ordinal));
                bool allToday = order.All(t => !missing.Contains(t) && cache.TryRead(t)?.RetrievedLocalDay == today);
                output.WriteLine("Pages : " + order.Count + " ; inchangées : " + unchanged + " ; relues : " + reread + " ; manquantes : " + missing.Count
                    + ". Requêtes envoyées : " + client.RequestCount + ". Cache : " + cache.Directory);
                output.WriteLine("Rien n'a été écrit dans Data/ hors de _cache. Attribution : Liquipedia, CC-BY-SA 3.0.");
                if (!stable)
                {
                    output.WriteLine("Découverte instable : de nouvelles sous-pages apparaissent encore après " + MaxRefreshPasses + " passes (code 1).");
                    return 1;
                }
                if (!allToday)
                {
                    output.WriteLine("Le tournoi n'est pas entièrement en cache au " + today + " (code 1).");
                    return 1;
                }
                output.WriteLine("Toutes les pages du tournoi sont en cache au " + today + " (code 0). Suite : --teamcodes \"" + title + "\" --refresh-codes, puis --results.");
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
            TournamentResults r = TournamentResultsReader.Read(cache.TryRead, title, codes);

            output.WriteLine("== Résultats : " + title + " (cache seulement, aucune requête)");
            if (codes != null)
                output.WriteLine("   Codes d'équipe : remplacés par les pages d'équipe vérifiées (" + TeamCodeCache.FileName + ", " + codes.Codes.Values.Count(e => e.IsVerified) + " codes vérifiés sur " + codes.Codes.Count + " résolus)");
            foreach (var cd in r.CodeDays)
                output.WriteLine("   Codes lus : " + cd.Key + " : consulté le " + (string.IsNullOrEmpty(cd.Value) ? "jour non gardé" : cd.Value));
            for (int i = 0; i < r.PagesRead.Count; i++)
            {
                string day = i < r.PageDays.Count ? r.PageDays[i].Value : "";
                output.WriteLine("   Page lue : " + r.PagesRead[i].Key + " : " + r.PagesRead[i].Value + " (consulté le " + (string.IsNullOrEmpty(day) ? "jour non gardé" : day) + ")");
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

        private static void Summarize(PageResult r, TextWriter output)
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
            output.WriteLine("   À citer : consulté le " + (string.IsNullOrEmpty(p.RetrievedLocalDay) ? "(jour local non gardé)" : p.RetrievedLocalDay) + " (jour local ; l'instant de lecture est en UTC)");
            output.WriteLine("   Taille du wikitexte : " + p.Wikitext.Length + " caractères");
            if (p.IsRedirect) output.WriteLine("   REDIRECTION : cette page renvoie vers une autre ; demande la cible.");
            output.WriteLine("   Modèles de premier niveau : " + WikitextTemplates.Summarize(WikitextTemplates.TopLevelNames(p.Wikitext)));
            output.WriteLine("   Permalien à citer : " + p.Permalink);
        }
    }
}
