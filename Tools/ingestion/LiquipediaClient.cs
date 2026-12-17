using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace EM.Ingestion
{
    /// <summary>
    /// Client de l'API MediaWiki de Liquipedia Counter-Strike (action=query, et action=expandtemplates pour les seuls codes d'équipe, ADR-045 ; jamais action=parse, jamais de HTML).
    /// Un seul HttpClient pour toute l'exécution, cadence d'au moins 2 s, aucun nouvel essai sur 429 ou 5xx.
    /// </summary>
    public sealed class LiquipediaClient : IDisposable
    {
        public const string ApiUrl = "https://liquipedia.net/counterstrike/api.php";
        public const string IndexUrl = "https://liquipedia.net/counterstrike/index.php";
        public const string SourceName = "Liquipedia Counter-Strike (API MediaWiki, CC-BY-SA 3.0)";
        public const int MaxTitlesPerRequest = 50;

        private readonly HttpClient _http;
        private readonly RequestThrottle _throttle;
        private readonly IClock _clock;
        private readonly PageCache _cache;

        public int RequestCount { get; private set; }

        /// <summary>Avertissements de l'API (champ « warnings ») rencontrés pendant l'exécution.</summary>
        public List<string> Warnings { get; } = new List<string>();

        public const string ExpandSourceName = "Liquipedia Counter-Strike (API MediaWiki, expandtemplates, CC-BY-SA 3.0)";

        /// <summary>Plafond de codes par requête expandtemplates ; au-delà, seule la première tranche part.</summary>
        public const int MaxCodesPerRequest = 50;

        /// <summary>Intervalle minimal entre deux requêtes expandtemplates (comme action=parse, CLAUDE.md §5), en plus des 2 s générales.</summary>
        public static readonly TimeSpan ExpandInterval = TimeSpan.FromSeconds(30);

        private readonly RequestThrottle _expandThrottle;

        public LiquipediaClient(HttpMessageHandler handler, string contact, IClock clock, PageCache cache, CadenceState cadence = null, CadenceState expandCadence = null)
        {
            _clock = clock;
            _cache = cache;
            _throttle = new RequestThrottle(clock, cadence);
            _expandThrottle = new RequestThrottle(clock, expandCadence, ExpandInterval);
            _http = new HttpClient(handler, true) { Timeout = TimeSpan.FromSeconds(60) };
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", ContactProvider.UserAgent(contact));
            _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
        }

        /// <summary>Gestionnaire réel : décompression gzip (l'en-tête Accept-Encoding est alors envoyé par le gestionnaire).</summary>
        public static HttpMessageHandler CreateDefaultHandler() => new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            AllowAutoRedirect = false
        };

        public static string Permalink(string title, long revisionId) =>
            IndexUrl + "?title=" + Uri.EscapeDataString(title.Replace(' ', '_')) + "&oldid=" + revisionId.ToString(CultureInfo.InvariantCulture);

        public static string BuildQuery(IReadOnlyList<string> titles)
        {
            var parts = new List<string>
            {
                "action=query",
                "prop=revisions",
                "rvprop=" + Uri.EscapeDataString("ids|timestamp|content"),
                "rvslots=main",
                "format=json",
                "formatversion=2",
                "titles=" + Uri.EscapeDataString(string.Join("|", titles))
            };
            return ApiUrl + "?" + string.Join("&", parts);
        }

        /// <summary>Renvoie un résultat par titre demandé, dans l'ordre. Les pages en cache ne sont pas redemandées.</summary>
        public async Task<List<PageResult>> FetchAsync(IReadOnlyList<string> titles, CancellationToken ct)
        {
            var results = new List<PageResult>();
            var toFetch = new List<string>();
            foreach (string raw in titles)
            {
                string title = raw.Trim();
                PageRecord cached = _cache.TryRead(title);
                if (cached != null)
                    results.Add(new PageResult { RequestedTitle = title, Record = cached, FromCache = true });
                else if (_cache.IsKnownMissingOn(title, LocalDay()))
                    results.Add(new PageResult { RequestedTitle = title, Missing = true, Note = KnownMissingNote });
                else
                {
                    results.Add(new PageResult { RequestedTitle = title });
                    toFetch.Add(title);
                }
            }
            for (int offset = 0; offset < toFetch.Count; offset += MaxTitlesPerRequest)
            {
                var batch = toFetch.Skip(offset).Take(MaxTitlesPerRequest).ToList();
                await FetchBatchAsync(batch, results, ct).ConfigureAwait(false);
            }
            return results;
        }

        public const string KnownMissingNote = "page manquante (constatée aujourd'hui, non redemandée)";

        private string LocalDay() => _clock.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// Relecture du contenu sans consulter le cache (--refresh) : 50 titres au plus par requête, un résultat par titre dans
        /// l'ordre. Le cache négatif du jour n'est pas consulté ici (l'appelant a tranché) ; une page trouvée l'efface.
        /// </summary>
        public async Task<List<PageResult>> FetchFreshAsync(IReadOnlyList<string> titles, CancellationToken ct)
        {
            var results = titles.Select(t => new PageResult { RequestedTitle = t.Trim() }).ToList();
            var list = results.Select(r => r.RequestedTitle).ToList();
            for (int offset = 0; offset < list.Count; offset += MaxTitlesPerRequest)
                await FetchBatchAsync(list.Skip(offset).Take(MaxTitlesPerRequest).ToList(), results, ct).ConfigureAwait(false);
            return results;
        }

        public enum RevisionStatus { Exists, Missing, Invalid }

        public sealed class RevisionCheck
        {
            public string Requested { get; set; }
            public RevisionStatus Status { get; set; }
            public long RevisionId { get; set; }
            public string Detail { get; set; }

            /// <summary>Titre de la cible quand la page demandée est une redirection suivie par l'API (redirects=1) ; sinon null. La révision est celle de la cible.</summary>
            public string Target { get; set; }
        }

        /// <summary>Requête légère : révisions seulement (aucun contenu, aucun rvslots), redirections suivies (redirects=1), pour comparer au cache.</summary>
        public static string BuildRevisionsQuery(IReadOnlyList<string> titles)
        {
            var parts = new List<string>
            {
                "action=query",
                "prop=revisions",
                "rvprop=" + Uri.EscapeDataString("ids|timestamp"),
                "redirects=1",
                "format=json",
                "formatversion=2",
                "titles=" + Uri.EscapeDataString(string.Join("|", titles))
            };
            return ApiUrl + "?" + string.Join("&", parts);
        }

        /// <summary>
        /// Compare les révisions : une requête légère (prop=revisions, rvprop=ids|timestamp, jamais de contenu ni action=parse) par
        /// lot de <see cref="MaxTitlesPerRequest"/> titres. Réponse de forme inattendue ou avec « continue » : IngestionException.
        /// </summary>
        public async Task<Dictionary<string, RevisionCheck>> CheckRevisionsAsync(IReadOnlyList<string> titles, CancellationToken ct)
        {
            var all = new Dictionary<string, RevisionCheck>(StringComparer.Ordinal);
            var list = titles.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            for (int offset = 0; offset < list.Count; offset += MaxTitlesPerRequest)
            {
                var batch = list.Skip(offset).Take(MaxTitlesPerRequest).ToList();
                string body = await GetBodyAsync(BuildRevisionsQuery(batch), ct).ConfigureAwait(false);
                ParseRevisions(body, batch, all);
            }
            return all;
        }

        private void ParseRevisions(string body, List<string> batch, Dictionary<string, RevisionCheck> into)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(body); }
            catch (JsonException) { throw new IngestionException("Arrêt : la réponse n'est pas du JSON."); }
            using (doc)
            {
                JsonElement root = doc.RootElement;
                if (TryProp(root, "error", out JsonElement err))
                {
                    string info = TryProp(err, "code", out JsonElement c) ? c.ToString() : "inconnue";
                    throw new IngestionException("Arrêt : l'API renvoie une erreur (code " + info + ").");
                }
                if (!TryProp(root, "query", out JsonElement query) || !TryProp(query, "pages", out JsonElement pages)
                    || pages.ValueKind != JsonValueKind.Array)
                    throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (query.pages).");
                if (TryProp(root, "continue", out _))
                    throw new IngestionException("Arrêt : réponse incomplète (champ « continue »). Aucune relecture n'a été faite.");
                if (TryProp(root, "warnings", out _))
                    Warnings.Add("l'API signale des avertissements (champ « warnings ») ; relis la réponse avant de t'y fier.");

                Dictionary<string, string> normalized = ReadFromTo(query, "normalized");
                Dictionary<string, string> redirects = ReadFromTo(query, "redirects");
                var byTitle = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                foreach (JsonElement page in pages.EnumerateArray())
                {
                    if (page.ValueKind != JsonValueKind.Object) throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (page).");
                    if (TryProp(page, "title", out JsonElement t) && t.ValueKind == JsonValueKind.String) byTitle[t.GetString()] = page;
                }
                foreach (string requested in batch)
                {
                    var check = new RevisionCheck { Requested = requested };
                    into[requested] = check;
                    string key = normalized.TryGetValue(requested, out string n) ? n : requested;
                    bool followed = false;
                    for (int hops = 0; hops < 10 && redirects.TryGetValue(key, out string to); hops++) { key = to; followed = true; }
                    if (followed) check.Target = PageCache.NormalizeTitle(key);
                    string via = followed ? "redirection vers " + check.Target + " : " : "";
                    if (!byTitle.TryGetValue(key, out JsonElement pg)) throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (« " + requested + " » absente de la réponse).");
                    if (TryProp(pg, "missing", out JsonElement m) && m.ValueKind == JsonValueKind.True) { check.Status = RevisionStatus.Missing; check.Detail = via + "page manquante"; continue; }
                    if (TryProp(pg, "invalid", out JsonElement inv) && inv.ValueKind == JsonValueKind.True) { check.Status = RevisionStatus.Invalid; check.Detail = via + "titre invalide"; continue; }
                    if (!TryProp(pg, "revisions", out JsonElement revs) || revs.ValueKind != JsonValueKind.Array || revs.GetArrayLength() == 0
                        || !TryProp(revs[0], "revid", out JsonElement rid) || !TryInt(rid, out long revId))
                        throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (révision de « " + requested + " »).");
                    check.Status = RevisionStatus.Exists;
                    check.RevisionId = revId;
                    check.Detail = "révision " + revId.ToString(CultureInfo.InvariantCulture);
                }
            }
        }

        private async Task FetchBatchAsync(List<string> batch, List<PageResult> results, CancellationToken ct)
        {
            string body = await GetBodyAsync(BuildQuery(batch), ct).ConfigureAwait(false);
            ParseBatch(body, batch, results);
        }

        public static string BuildTemplatesQuery(string title)
        {
            var parts = new List<string>
            {
                "action=query",
                "prop=templates",
                "tlnamespace=10",
                "tllimit=max",
                "format=json",
                "formatversion=2",
                "titles=" + Uri.EscapeDataString(title)
            };
            return ApiUrl + "?" + string.Join("&", parts);
        }

        /// <summary>
        /// Liste des modèles (espace 10) qu'utilise une page : une seule requête, jamais de suite automatique.
        /// Une réponse avec « continue » est incomplète : arrêt, rien en cache. Page absente : résultat sans fiche.
        /// </summary>
        public async Task<TemplateListResult> FetchTemplatesAsync(string title, CancellationToken ct)
        {
            title = title.Trim();
            TemplateListRecord cached = _cache.TryReadTemplates(title);
            if (cached != null) return new TemplateListResult { RequestedTitle = title, Record = cached, FromCache = true };

            string body = await GetBodyAsync(BuildTemplatesQuery(title), ct).ConfigureAwait(false);
            JsonDocument doc;
            try { doc = JsonDocument.Parse(body); }
            catch (JsonException) { throw new IngestionException("Arrêt : la réponse n'est pas du JSON."); }
            using (doc)
            {
                JsonElement root = doc.RootElement;
                if (TryProp(root, "error", out JsonElement err))
                {
                    string info = TryProp(err, "code", out JsonElement c) ? c.ToString() : "inconnue";
                    throw new IngestionException("Arrêt : l'API renvoie une erreur (code " + info + ").");
                }
                if (!TryProp(root, "query", out JsonElement query) || !TryProp(query, "pages", out JsonElement pages)
                    || pages.ValueKind != JsonValueKind.Array)
                    throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (query.pages).");
                if (TryProp(root, "continue", out _))
                    throw new IngestionException("Arrêt : liste de modèles incomplète (champ « continue » : l'API a tronqué le résultat). Aucune seconde requête automatique ; rien n'a été mis en cache.");
                if (TryProp(root, "warnings", out _))
                    Warnings.Add("l'API signale des avertissements (champ « warnings ») ; relis la réponse avant de t'y fier.");

                JsonElement? page = null;
                foreach (JsonElement p in pages.EnumerateArray())
                {
                    if (p.ValueKind != JsonValueKind.Object)
                        throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (page).");
                    if (page == null) page = p;
                }
                if (page == null) return new TemplateListResult { RequestedTitle = title, Note = "absente de la réponse" };
                JsonElement pg = page.Value;
                if (TryProp(pg, "missing", out JsonElement m) && m.ValueKind == JsonValueKind.True)
                    return new TemplateListResult { RequestedTitle = title, Note = "page manquante" };
                if (TryProp(pg, "invalid", out JsonElement inv) && inv.ValueKind == JsonValueKind.True)
                    return new TemplateListResult { RequestedTitle = title, Note = "titre invalide" };
                if (!TryProp(pg, "title", out JsonElement t) || t.ValueKind != JsonValueKind.String)
                    throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (titre de la page).");

                var names = new List<string>();
                if (TryProp(pg, "templates", out JsonElement tpls))
                {
                    if (tpls.ValueKind != JsonValueKind.Array)
                        throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (templates).");
                    foreach (JsonElement e in tpls.EnumerateArray())
                    {
                        if (!TryProp(e, "title", out JsonElement et) || et.ValueKind != JsonValueKind.String)
                            throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (titre d'un modèle).");
                        names.Add(et.GetString());
                    }
                }
                var record = new TemplateListRecord
                {
                    Title = t.GetString(),
                    RetrievedAt = _clock.UtcNow.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                    RetrievedLocalDay = _clock.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Source = SourceName,
                    Templates = names
                };
                _cache.WriteTemplates(record, title);
                return new TemplateListResult { RequestedTitle = title, Record = record };
            }
        }

        /// <summary>
        /// Une requête action=expandtemplates (POST, format=json, formatversion=2, prop=wikitext, title = page du tournoi, text = une
        /// ligne par code). Jamais action=parse. Au plus <see cref="MaxCodesPerRequest"/> codes : l'appelant tranche avant.
        /// Réponse de forme inattendue : IngestionException, rien d'écrit.
        /// </summary>
        public async Task<Dictionary<string, (string page, string reason)>> ExpandTeamCodesAsync(string title, IReadOnlyList<string> codes, List<string> issues, CancellationToken ct)
        {
            if (codes.Count == 0 || codes.Count > MaxCodesPerRequest)
                throw new IngestionException("Arrêt : nombre de codes invalide pour une requête (" + codes.Count + ").");
            string text = TeamCodeExpansion.BuildText(codes);
            string body = await SendForBodyAsync(() => new HttpRequestMessage(HttpMethod.Post, ApiUrl)
            {
                Content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("action", "expandtemplates"),
                    new KeyValuePair<string, string>("format", "json"),
                    new KeyValuePair<string, string>("formatversion", "2"),
                    new KeyValuePair<string, string>("prop", "wikitext"),
                    new KeyValuePair<string, string>("title", title),
                    new KeyValuePair<string, string>("text", text)
                })
            }, ct, _expandThrottle).ConfigureAwait(false);

            JsonDocument doc;
            try { doc = JsonDocument.Parse(body); }
            catch (JsonException) { throw new IngestionException("Arrêt : la réponse n'est pas du JSON."); }
            using (doc)
            {
                JsonElement root = doc.RootElement;
                if (TryProp(root, "error", out JsonElement err))
                {
                    string info = TryProp(err, "code", out JsonElement c) ? c.ToString() : "inconnue";
                    throw new IngestionException("Arrêt : l'API renvoie une erreur (code " + info + ").");
                }
                if (!TryProp(root, "expandtemplates", out JsonElement exp) || !TryProp(exp, "wikitext", out JsonElement wt)
                    || wt.ValueKind != JsonValueKind.String)
                    throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (expandtemplates.wikitext).");
                if (TryProp(root, "warnings", out _))
                    Warnings.Add("l'API signale des avertissements (champ « warnings ») ; relis la réponse avant de t'y fier.");
                return TeamCodeExpansion.Parse(codes, wt.GetString(), issues);
            }
        }

        /// <summary>État d'une page d'équipe contrôlée par prop=info.</summary>
        public enum PageStatus { Exists, Redirect, Missing, Invalid, OtherNamespace, Absent }

        public sealed class PageCheck
        {
            public string Requested { get; set; }
            public PageStatus Status { get; set; }

            /// <summary>Titre final (page ou cible de la redirection) pour Exists et Redirect.</summary>
            public string Page { get; set; }

            public string Detail { get; set; }
            public bool Ok => Status == PageStatus.Exists || Status == PageStatus.Redirect;
        }

        public static string BuildInfoQuery(IReadOnlyList<string> titles)
        {
            var parts = new List<string>
            {
                "action=query",
                "prop=info",
                "redirects=1",
                "format=json",
                "formatversion=2",
                "titles=" + Uri.EscapeDataString(string.Join("|", titles))
            };
            return ApiUrl + "?" + string.Join("&", parts);
        }

        /// <summary>
        /// Contrôle d'existence (I1) : une requête action=query&amp;prop=info&amp;redirects=1 pour 50 titres au plus (cadence de 2 s,
        /// jamais action=parse). Une page manquante, un titre invalide ou un autre espace de noms rendent le code non résolu ;
        /// une redirection est suivie vers sa cible. Réponse de forme inattendue ou avec « continue » : IngestionException.
        /// </summary>
        public async Task<Dictionary<string, PageCheck>> VerifyPagesAsync(IReadOnlyList<string> titles, CancellationToken ct)
        {
            if (titles.Count == 0 || titles.Count > MaxTitlesPerRequest)
                throw new IngestionException("Arrêt : nombre de titres invalide pour une requête (" + titles.Count + ").");
            string body = await GetBodyAsync(BuildInfoQuery(titles), ct).ConfigureAwait(false);
            JsonDocument doc;
            try { doc = JsonDocument.Parse(body); }
            catch (JsonException) { throw new IngestionException("Arrêt : la réponse n'est pas du JSON."); }
            using (doc)
            {
                JsonElement root = doc.RootElement;
                if (TryProp(root, "error", out JsonElement err))
                {
                    string info = TryProp(err, "code", out JsonElement c) ? c.ToString() : "inconnue";
                    throw new IngestionException("Arrêt : l'API renvoie une erreur (code " + info + ").");
                }
                if (!TryProp(root, "query", out JsonElement query) || !TryProp(query, "pages", out JsonElement pages)
                    || pages.ValueKind != JsonValueKind.Array)
                    throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (query.pages).");
                if (TryProp(root, "continue", out _))
                    throw new IngestionException("Arrêt : réponse incomplète (champ « continue »). Rien n'a été mis en cache.");
                if (TryProp(root, "warnings", out _))
                    Warnings.Add("l'API signale des avertissements (champ « warnings ») ; relis la réponse avant de t'y fier.");

                Dictionary<string, string> normalized = ReadFromTo(query, "normalized");
                Dictionary<string, string> redirects = ReadFromTo(query, "redirects");
                var byTitle = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                foreach (JsonElement page in pages.EnumerateArray())
                {
                    if (page.ValueKind != JsonValueKind.Object) throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (page).");
                    if (TryProp(page, "title", out JsonElement t) && t.ValueKind == JsonValueKind.String) byTitle[t.GetString()] = page;
                }

                var result = new Dictionary<string, PageCheck>(StringComparer.Ordinal);
                foreach (string requested in titles)
                {
                    var check = new PageCheck { Requested = requested };
                    result[requested] = check;
                    string key = normalized.TryGetValue(requested, out string n) ? n : requested;
                    bool followed = false;
                    for (int hops = 0; hops < 10 && redirects.TryGetValue(key, out string to); hops++) { key = to; followed = true; }
                    if (!byTitle.TryGetValue(key, out JsonElement pg))
                    {
                        check.Status = PageStatus.Absent;
                        check.Detail = "absente de la réponse";
                        continue;
                    }
                    if (TryProp(pg, "missing", out JsonElement m) && m.ValueKind == JsonValueKind.True)
                    {
                        check.Status = PageStatus.Missing;
                        check.Detail = "page manquante : " + key;
                        continue;
                    }
                    if (TryProp(pg, "invalid", out JsonElement inv) && inv.ValueKind == JsonValueKind.True)
                    {
                        check.Status = PageStatus.Invalid;
                        check.Detail = "titre invalide : " + key;
                        continue;
                    }
                    if (!TryProp(pg, "ns", out JsonElement ns) || !TryInt(ns, out long nsValue))
                        throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (ns).");
                    if (nsValue != 0)
                    {
                        check.Status = PageStatus.OtherNamespace;
                        check.Detail = "page hors de l'espace principal : " + key;
                        continue;
                    }
                    check.Status = followed ? PageStatus.Redirect : PageStatus.Exists;
                    check.Page = PageCache.NormalizeTitle(key);
                    check.Detail = followed ? "redirection vers " + check.Page : "page existante";
                }
                return result;
            }
        }

        private static Dictionary<string, string> ReadFromTo(JsonElement query, string name)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (TryProp(query, name, out JsonElement arr) && arr.ValueKind == JsonValueKind.Array)
                foreach (JsonElement n in arr.EnumerateArray())
                    if (TryProp(n, "from", out JsonElement f) && f.ValueKind == JsonValueKind.String
                        && TryProp(n, "to", out JsonElement t) && t.ValueKind == JsonValueKind.String)
                        map[f.GetString()] = t.GetString();
            return map;
        }

        /// <summary>Une requête GET : cadence, erreurs 429, 5xx, réseau ; renvoie le corps.</summary>
        private Task<string> GetBodyAsync(string url, CancellationToken ct) =>
            SendForBodyAsync(() => new HttpRequestMessage(HttpMethod.Get, url), ct, null);

        /// <summary>Cadence générale de 2 s, puis (s'il y en a une) cadence propre ; envoi ; erreurs 429, 5xx, réseau ; renvoie le corps.</summary>
        private async Task<string> SendForBodyAsync(Func<HttpRequestMessage> build, CancellationToken ct, RequestThrottle extra)
        {
            if (extra != null) await extra.WaitTurnAsync(ct).ConfigureAwait(false);
            await _throttle.WaitTurnAsync(ct).ConfigureAwait(false);
            extra?.Touch(); // l'instant noté est celui de l'envoi : 30 s pleines entre deux envois
            string body;
            try
            {
                using HttpRequestMessage request = build();
                RequestCount++;
                using HttpResponseMessage response = await _http.SendAsync(request, ct).ConfigureAwait(false);
                int code = (int)response.StatusCode;
                if (code == 429)
                {
                    string retry = response.Headers.TryGetValues("Retry-After", out IEnumerable<string> values)
                        ? " Retry-After : " + string.Join(",", values).Trim() + "."
                        : "";
                    throw new IngestionException("Arrêt : le serveur répond 429 (trop de requêtes)." + retry + " Aucune nouvelle tentative ; attends avant de relancer.");
                }
                if (code >= 500)
                    throw new IngestionException("Arrêt : le serveur répond " + code + ". Aucune nouvelle tentative ; relance plus tard.");
                if (!response.IsSuccessStatusCode)
                    throw new IngestionException("Arrêt : réponse HTTP inattendue " + code + ".");
                body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                throw new IngestionException("Arrêt : échec réseau (" + ex.GetType().Name + ").");
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new IngestionException("Arrêt : délai dépassé.");
            }
            return body;
        }

        private void ParseBatch(string body, List<string> batch, List<PageResult> results)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(body); }
            catch (JsonException) { throw new IngestionException("Arrêt : la réponse n'est pas du JSON."); }
            using (doc)
            {
                JsonElement root = doc.RootElement;
                if (TryProp(root, "error", out JsonElement err))
                {
                    string info = TryProp(err, "code", out JsonElement c) ? c.ToString() : "inconnue";
                    throw new IngestionException("Arrêt : l'API renvoie une erreur (code " + info + ").");
                }
                if (!TryProp(root, "query", out JsonElement query) || !TryProp(query, "pages", out JsonElement pages)
                    || pages.ValueKind != JsonValueKind.Array)
                    throw new IngestionException("Arrêt : la réponse n'a pas la forme attendue (query.pages).");
                if (TryProp(root, "continue", out _))
                    throw new IngestionException("Arrêt : réponse incomplète (champ « continue » : l'API a tronqué le résultat). Ce lot n'a pas été mis en cache ; les lots précédents de cette exécution, s'il y en a, l'ont été.");
                if (TryProp(root, "warnings", out _))
                    Warnings.Add("l'API signale des avertissements (champ « warnings ») ; relis la réponse avant de t'y fier.");

                var normalized = new Dictionary<string, string>(StringComparer.Ordinal);
                if (TryProp(query, "normalized", out JsonElement norm) && norm.ValueKind == JsonValueKind.Array)
                    foreach (JsonElement n in norm.EnumerateArray())
                        if (TryProp(n, "from", out JsonElement f) && f.ValueKind == JsonValueKind.String
                            && TryProp(n, "to", out JsonElement t) && t.ValueKind == JsonValueKind.String)
                            normalized[f.GetString()] = t.GetString();

                var byTitle = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                foreach (JsonElement page in pages.EnumerateArray())
                    if (TryProp(page, "title", out JsonElement title) && title.ValueKind == JsonValueKind.String)
                        byTitle[title.GetString()] = page;

                string now = _clock.UtcNow.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
                string localDay = _clock.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                foreach (string requested in batch)
                {
                    PageResult result = results.First(r => r.Record == null && !r.Missing && r.RequestedTitle == requested);
                    string key = normalized.TryGetValue(requested, out string to) ? to : requested;
                    if (!byTitle.TryGetValue(key, out JsonElement page))
                    {
                        result.Missing = true;
                        result.Note = "absente de la réponse";
                        continue;
                    }
                    if (TryProp(page, "missing", out JsonElement m) && m.ValueKind == JsonValueKind.True)
                    {
                        result.Missing = true;
                        result.Note = "page manquante";
                        _cache.NoteMissing(requested, localDay);
                        continue;
                    }
                    if (TryProp(page, "invalid", out JsonElement inv) && inv.ValueKind == JsonValueKind.True)
                    {
                        result.Missing = true;
                        result.Note = "titre invalide";
                        continue;
                    }
                    if (!TryReadRevision(page, out long pageId, out long revId, out string stamp, out string content))
                    {
                        result.Missing = true;
                        result.Note = "révision illisible (forme inattendue)";
                        continue;
                    }
                    var record = new PageRecord
                    {
                        Title = key,
                        PageId = pageId,
                        RevisionId = revId,
                        RevisionTimestamp = stamp,
                        RetrievedAt = now,
                        RetrievedLocalDay = localDay,
                        Source = SourceName,
                        Permalink = Permalink(key, revId),
                        Wikitext = content
                    };
                    _cache.Write(record);
                    _cache.WriteAlias(record, requested);
                    result.Record = record;
                }
            }
        }

        private static bool TryProp(JsonElement element, string name, out JsonElement value)
        {
            value = default;
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value);
        }

        private static bool TryInt(JsonElement element, out long value)
        {
            value = 0;
            return element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out value);
        }

        private static bool TryReadRevision(JsonElement page, out long pageId, out long revId, out string stamp, out string content)
        {
            pageId = 0; revId = 0; stamp = null; content = null;
            if (!TryProp(page, "pageid", out JsonElement pid) || !TryInt(pid, out pageId)) return false;
            if (!TryProp(page, "revisions", out JsonElement revs) || revs.ValueKind != JsonValueKind.Array || revs.GetArrayLength() == 0) return false;
            JsonElement rev = revs[0];
            if (!TryProp(rev, "revid", out JsonElement rid) || !TryInt(rid, out revId)) return false;
            if (TryProp(rev, "timestamp", out JsonElement ts) && ts.ValueKind == JsonValueKind.String) stamp = ts.GetString();
            if (!TryProp(rev, "slots", out JsonElement slots) || !TryProp(slots, "main", out JsonElement main)) return false;
            if (!TryProp(main, "content", out JsonElement c) || c.ValueKind != JsonValueKind.String) return false;
            content = c.GetString();
            return !string.IsNullOrEmpty(content);
        }

        public void Dispose() => _http.Dispose();
    }
}
