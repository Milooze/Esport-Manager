using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace EM.Ingestion.Tests
{
    /// <summary>Tests issus des sondes de QA 18 (corrections de --refresh) : la garde des pages manquantes échoue fermée, jour de vérification, plafond, annonce.</summary>
    [TestFixture]
    public class RefreshQa18Tests
    {
        private const string Contact = "contact-factice";
        private const string Today = "2026-12-14";
        private const string Yesterday = "2026-12-13";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;
        private Dictionary<string, (long rev, string text)> _wiki;
        private List<string> _light;
        private List<string> _content;
        private Func<string, string> _normalize;
        private int _status429OnContentCall = -1;
        private int _contentCalls;
        private readonly List<string> _allOut = new List<string>();

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");
        private string MissingFile => Path.Combine(CacheDir, PageCache.MissingFileName);

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-refresh18-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère\n");
            _clock = new FakeClock();
            _wiki = new Dictionary<string, (long, string)>(StringComparer.Ordinal);
            _light = new List<string>();
            _content = new List<string>();
            _normalize = null;
            _status429OnContentCall = -1;
            _contentCalls = 0;
            _allOut.Clear();
            _handler = new FakeHandler { Clock = _clock, Respond = Respond };
        }

        [TearDown]
        public void TearDown()
        {
            // Contact : jamais dans une sortie, une URL ni un fichier (toutes sondes confondues).
            foreach (string s in _allOut) Assert.That(s, Does.Not.Contain(Contact));
            foreach (HttpRequestMessage m in _handler.Requests) Assert.That(m.RequestUri.ToString(), Does.Not.Contain(Contact));
            if (Directory.Exists(_root))
                foreach (string f in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
                    Assert.That(File.ReadAllText(f), Does.Not.Contain(Contact), f);
            try { Directory.Delete(_root, true); } catch (IOException) { }
        }

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private static Dictionary<string, string> ParseQuery(string query)
        {
            var map = new Dictionary<string, string>();
            foreach (string part in query.TrimStart('?').Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0) continue;
                map[Uri.UnescapeDataString(part.Substring(0, eq))] = Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return map;
        }

        private HttpResponseMessage Respond(HttpRequestMessage r)
        {
            if (r.Method == HttpMethod.Post)
            {
                var form = new Dictionary<string, string>();
                foreach (string part in r.Content.ReadAsStringAsync().GetAwaiter().GetResult().Split('&'))
                {
                    int eq = part.IndexOf('=');
                    form[Uri.UnescapeDataString(part.Substring(0, eq).Replace('+', ' '))] = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
                }
                var lines = form["text"].Split('\n').Select(l => l.Split('\t')[0] + "\t[[Equipe " + l.Split('\t')[0].ToUpperInvariant() + "]]");
                return Json(JsonSerializer.Serialize(new { expandtemplates = new { wikitext = string.Join("\n", lines) } }));
            }
            var q = ParseQuery(r.RequestUri.Query);
            var titles = q["titles"].Split('|').ToList();
            if (q.TryGetValue("prop", out string prop) && prop == "info")
                return Json("{\"query\":{\"pages\":[" + string.Join(",", titles.Select(t => "{\"pageid\":1,\"ns\":0,\"title\":" + JsonSerializer.Serialize(t) + "}")) + "]}}");
            bool withContent = q["rvprop"].Contains("content");
            bool followRedirects = q.ContainsKey("redirects");
            (withContent ? _content : _light).Add(string.Join("|", titles));
            if (withContent) { _contentCalls++; if (_contentCalls == _status429OnContentCall) return Json("{}", (HttpStatusCode)429); }
            var normalized = new List<object>();
            var redirects = new List<object>();
            var pages = new List<object>();
            var shown = new HashSet<string>(StringComparer.Ordinal);
            foreach (string t0 in titles)
            {
                string t = _normalize?.Invoke(t0) ?? t0;
                if (t != t0) normalized.Add(new Dictionary<string, object> { ["fromencoded"] = false, ["from"] = t0, ["to"] = t });
                if (followRedirects)
                    for (int hops = 0; hops < 10 && _wiki.TryGetValue(t, out var rw) && rw.text.StartsWith("#REDIRECT [[", StringComparison.Ordinal); hops++)
                    {
                        string to = rw.text.Substring("#REDIRECT [[".Length).TrimEnd(']', ' ');
                        redirects.Add(new Dictionary<string, object> { ["from"] = t, ["to"] = to });
                        t = to;
                    }
                if (!shown.Add(t)) continue;
                if (!_wiki.TryGetValue(t, out var w)) { pages.Add(new Dictionary<string, object> { ["ns"] = 0, ["title"] = t, ["missing"] = true }); continue; }
                var rev = new Dictionary<string, object> { ["revid"] = w.rev, ["parentid"] = 1, ["timestamp"] = "2026-01-02T03:04:05Z" };
                if (withContent) rev["slots"] = new Dictionary<string, object> { ["main"] = new Dictionary<string, object> { ["contentmodel"] = "wikitext", ["content"] = w.text } };
                pages.Add(new Dictionary<string, object> { ["pageid"] = 1, ["ns"] = 0, ["title"] = t, ["revisions"] = new[] { rev } });
            }
            var queryObj = new Dictionary<string, object> { ["pages"] = pages };
            if (normalized.Count > 0) queryObj["normalized"] = normalized;
            if (redirects.Count > 0) queryObj["redirects"] = redirects;
            return Json(JsonSerializer.Serialize(new Dictionary<string, object> { ["batchcomplete"] = true, ["query"] = queryObj }));
        }

        private async Task<(int code, string output, string error)> Run(params string[] args)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, name => name == ContactProvider.VariableName ? Contact : null,
                () => _handler, _clock, () => _root, o, e, CancellationToken.None);
            _allOut.Add(o.ToString());
            _allOut.Add(e.ToString());
            TestContext.Out.WriteLine("$ " + string.Join(" ", args) + " -> " + code + "\n" + o + e);
            return (code, o.ToString(), e.ToString());
        }

        private static string MiniMain => Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4);
        private static string MiniBracket => Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);

        private void Page(string title, string text, long wikiRev, string cachedDay)
        {
            _wiki[title] = (wikiRev, text);
            if (cachedDay != null)
            {
                PageRecord p = Fixtures.Page(title, text, cachedDay);
                p.RevisionId = 7;
                new PageCache(CacheDir).Write(p);
            }
        }

        private PageRecord Cached(string title) => new PageCache(CacheDir).TryRead(title);


        // ---------- I-1 : la garde des pages manquantes échoue fermée ----------
        private async Task PrepareRefreshedTournamentWithMissingSubPage()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromHours(4);
            _wiki.Remove("Mini/Finale");
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(1));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(1), "garde I1 active");
        }

        [TestCase("{oops")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("{\"Mini/Finale\": 5}")]
        [TestCase("{\"Mini/Finale\": \"hier\"}")]
        public async Task Q1_UnreadableMissingFileBlocksResultsAndTeamcodesWithOneClearMessage(string corruption)
        {
            await PrepareRefreshedTournamentWithMissingSubPage();
            File.WriteAllText(MissingFile, corruption);
            int requests = _handler.Requests.Count;

            var res = await Run("--results", "Mini");
            Assert.That(res.code, Is.EqualTo(1));
            Assert.That(res.output, Does.Contain(PageCache.MissingFileName + " illisible"));
            Assert.That(res.output, Does.Not.Contain("Classement complet"));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(res.output + res.error, "illisible").Count, Is.EqualTo(1), "un seul message");
            Assert.That(res.error, Does.Not.Contain("remplacé à la prochaine écriture"), "rien n'est écrit en lecture seule");
            Assert.That(File.ReadAllText(MissingFile), Is.EqualTo(corruption), "--results ne remplace pas le fichier");

            var codes = await Run("--teamcodes", "Mini");
            Assert.That(codes.code, Is.EqualTo(1));
            Assert.That(codes.output, Does.Contain(PageCache.MissingFileName + " illisible"));
            Assert.That(codes.output, Does.Contain("Rien n'est envoyé"));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(codes.output + codes.error, "illisible").Count, Is.EqualTo(1));
            Assert.That(_handler.Requests.Count, Is.EqualTo(requests), "aucune requête");
            Assert.That(File.ReadAllText(MissingFile), Is.EqualTo(corruption));
        }

        [Test]
        public async Task Q1_TheFileGuardDoesNotRelyOnTheRecordCopyOfTheNote()
        {
            await PrepareRefreshedTournamentWithMissingSubPage();
            PageCache cache = new PageCache(CacheDir);
            PageRecord record = cache.TryRead("Mini/Finale");
            record.MissingLocalDay = null; // fiche d'une exécution plus ancienne : seule la note du fichier existe
            File.WriteAllText(cache.PathFor("Mini/Finale"), System.Text.Json.JsonSerializer.Serialize(record));
            Assert.That(cache.MissingDay("Mini/Finale"), Is.EqualTo(Today));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(1), "la note du fichier suffit");
            File.WriteAllText(MissingFile, "{oops");
            int requests = _handler.Requests.Count;
            var res = await Run("--results", "Mini");
            Assert.That(res.code, Is.EqualTo(1), "fichier illisible et aucune copie dans la fiche : échec fermé");
            Assert.That(res.output, Does.Contain(PageCache.MissingFileName + " illisible"));
            Assert.That(res.output, Does.Not.Contain("Classement complet"));
            var codes = await Run("--teamcodes", "Mini");
            Assert.That(codes.code, Is.EqualTo(1));
            Assert.That(codes.output, Does.Contain("Rien n'est envoyé : la garde des pages manquantes"));
            Assert.That(_handler.Requests.Count, Is.EqualTo(requests));
        }

        [Test]
        public async Task Q1_DeletedMissingFileStillBlocksResultsThroughTheRecord()
        {
            await PrepareRefreshedTournamentWithMissingSubPage();
            Assert.That(Cached("Mini/Finale").MissingLocalDay, Is.EqualTo(Today), "l'état manquante est aussi dans la fiche");
            File.Delete(MissingFile);
            var res = await Run("--results", "Mini");
            Assert.That(res.code, Is.EqualTo(1));
            Assert.That(res.output, Does.Contain("sous-page manquante (notée manquante le " + Today));
        }

        [Test]
        public async Task Q1_RefreshRewritesAnUnreadableMissingFileAfterRecheckingEverything()
        {
            await PrepareRefreshedTournamentWithMissingSubPage();
            File.WriteAllText(MissingFile, "{oops");
            var r = await Run("--refresh", "Mini");
            Assert.That(r.code, Is.EqualTo(1), "la page manque toujours");
            Assert.That(r.output, Does.Contain("réécrit"));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(r.error, "Cache négatif illisible").Count, Is.EqualTo(1));
            Assert.That(new PageCache(CacheDir).MissingProblem, Is.Null);
            Assert.That(new PageCache(CacheDir).MissingDay("Mini/Finale"), Is.EqualTo(Today), "la note est revenue");
            Assert.That((await Run("--results", "Mini")).output, Does.Contain("sous-page manquante (notée manquante le " + Today));
            // la page revient : --refresh --retry-missing efface la note, le fichier reste valide, --results classe
            _wiki["Mini/Finale"] = (7, MiniBracket);
            _clock.Now += TimeSpan.FromHours(1);
            Assert.That((await Run("--refresh", "Mini", "--retry-missing")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(0));
        }

        [Test]
        public async Task Q1_RefreshStoppedBy429LeavesTheUnreadableFileAsItWasSoResultsStaysBlocked()
        {
            await PrepareRefreshedTournamentWithMissingSubPage();
            _wiki["Mini/Finale"] = (7, MiniBracket);
            _wiki["Mini"] = (8, MiniMain); // la page du tournoi change : une relecture, qui échoue
            File.WriteAllText(MissingFile, "{oops");
            _status429OnContentCall = 1;
            Assert.That((await Run("--refresh", "Mini", "--retry-missing")).code, Is.EqualTo(1));
            Assert.That(File.ReadAllText(MissingFile), Is.EqualTo("{oops"));
            var res = await Run("--results", "Mini");
            Assert.That(res.code, Is.EqualTo(1));
            Assert.That(res.output, Does.Contain(PageCache.MissingFileName + " illisible"));
        }

        // ---------- N10 / Q7 : page revenue le jour même, fiche déjà consultée ce jour-là ----------
        [Test]
        public async Task Q7_PageBackSameDayWithRecordConsultedTodayErasesTheNote()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Today);
            _wiki.Remove("Mini/Finale");
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(1));
            Assert.That(new PageCache(CacheDir).MissingDay("Mini/Finale"), Is.EqualTo(Today));
            _wiki["Mini/Finale"] = (7, MiniBracket); // restaurée (même révision, comme une restauration MediaWiki)
            _clock.Now += TimeSpan.FromHours(1);
            var again = await Run("--refresh", "Mini", "--retry-missing");
            Assert.That(again.code, Is.EqualTo(0));
            Assert.That(new PageCache(CacheDir).MissingDay("Mini/Finale"), Is.Null, "note du fichier effacée");
            Assert.That(Cached("Mini/Finale").MissingLocalDay, Is.Null, "note de la fiche effacée");
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(0));
        }

        // ---------- m-1 : jour de vérification pris au retour de la requête légère ----------
        [Test]
        public async Task Q2d_VerificationDayIsTheDayOfTheLightRequestNotTheStartOfTheRun()
        {
            _clock.Now = new DateTimeOffset(2026, 12, 14, 22, 59, 59, 500, TimeSpan.Zero); // 23:59:59.5 local
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Directory.CreateDirectory(CacheDir);
            new CadenceState(Path.Combine(CacheDir, PageCache.CadenceFileName)).Write(_clock.Now - TimeSpan.FromMilliseconds(500));
            var r = await Run("--refresh", "Mini");
            Assert.That(r.code, Is.EqualTo(1), "minuit franchi");
            PageRecord p = Cached("Mini/Finale");
            Assert.That(p.VerifiedLocalDay, Is.EqualTo("2026-12-15"));
            Assert.That(DateTimeOffset.Parse(p.VerifiedAt).ToOffset(TimeSpan.FromHours(1)).ToString("yyyy-MM-dd"), Is.EqualTo("2026-12-15"));
        }

        // ---------- m-2 : plafond franchi après des requêtes déjà parties ----------
        [Test]
        public async Task Q6_CapExceededAfterTheTournamentPageIsRereadCountsTheRequestsAndShowsTheState()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            string subs = string.Join("", Enumerable.Range(1, Cli.MaxTournamentPages).Select(i => "|tournament" + i + "=Mini/P" + i));
            _wiki["Mini"] = (8, Fixtures.MainPage("1", subs, 4));
            var r = await Run("--refresh", "Mini");
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_handler.Requests.Count, Is.EqualTo(2));
            Assert.That(r.output, Does.Contain("après l'envoi de 2 requête(s)"));
            Assert.That(r.output, Does.Contain("   Mini : relue (révision changée)"));
            Assert.That(r.output, Does.Not.Contain("rien n'est envoyé"));
        }

        // ---------- m-4 : un seul avertissement pour un cache négatif illisible ----------
        [Test]
        public async Task Q8_AnUnreadableNegativeCacheWarnsOnce()
        {
            string subs = string.Join("", Enumerable.Range(1, 4).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, Yesterday);
            for (int i = 1; i <= 4; i++) Page("Mini/P" + i, "{{Foo}}", 7, Yesterday);
            Directory.CreateDirectory(CacheDir);
            File.WriteAllText(MissingFile, "{oops");
            var r = await Run("--refresh", "Mini");
            Assert.That(System.Text.RegularExpressions.Regex.Matches(r.error, "Cache négatif illisible").Count, Is.EqualTo(1));
            Assert.That(r.error, Does.Not.Contain("remplacé à la prochaine écriture"));
            Assert.That(r.code, Is.EqualTo(0));
            Assert.That(new PageCache(CacheDir).MissingProblem, Is.Null, "réécrit après revérification");
        }

        // ---------- m-5 : « À citer » de --pages ----------
        [Test]
        public async Task PagesCiteTheVerificationDayAndWarnAboutAMissingNote()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            var cited = await Run("--pages", "Mini/Finale");
            Assert.That(cited.output, Does.Contain("À citer : consulté le " + Today + " [jour de vérification ; lue le " + Yesterday + "]"));
            Assert.That(cited.output, Does.Not.Contain("ATTENTION"));
            _clock.Now += TimeSpan.FromHours(1);
            _wiki.Remove("Mini/Finale");
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(1));
            var warned = await Run("--pages", "Mini/Finale");
            Assert.That(warned.output, Does.Contain("ATTENTION : page notée manquante le " + Today));
            Assert.That(warned.output, Does.Contain("--results la refuse"));
        }

        // ---------- m-10 : nombre maximal de requêtes annoncé avant l'envoi ----------
        [Test]
        public async Task RefreshAnnouncesTheMaximumNumberOfRequestsBeforeTheFirstSend()
        {
            string subs = string.Join("", Enumerable.Range(1, 4).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, Yesterday);
            for (int i = 1; i <= 4; i++) Page("Mini/P" + i, "{{Foo}}", 7, Yesterday);
            _wiki["Mini/P1"] = (8, "{{Foo}}");
            var r = await Run("--refresh", "Mini");
            var m = System.Text.RegularExpressions.Regex.Match(r.output, @"Requêtes prévues pour 5 page\(s\) : (\d+) au plus");
            Assert.That(m.Success, Is.True, r.output);
            Assert.That(int.Parse(m.Groups[1].Value), Is.GreaterThanOrEqualTo(_handler.Requests.Count));
            Assert.That(r.output.IndexOf("Requêtes prévues", StringComparison.Ordinal), Is.LessThan(r.output.IndexOf("Requêtes envoyées", StringComparison.Ordinal)));
        }

        // ---------- sondes QA 18 reprises (comportement déjà correct) ----------
        [Test]
        public async Task Q2a_NormalizedTitleVerifiedOnAnotherDay()
        {
            _normalize = t => t.Replace("&amp;", "&");
            _wiki["Mini"] = (7, Fixtures.MainPage("1,1,2", "|tournament1=Mini/A&amp;B", 4));
            _wiki["Mini/A&B"] = (7, MiniBracket);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromDays(1);
            _light.Clear(); _content.Clear();
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            Assert.That(_content, Is.Empty);
            Assert.That(Cached("Mini/A&amp;B").VerifiedLocalDay, Is.EqualTo("2026-12-15"));
            Assert.That(Cached("Mini/A&amp;B").Aliases, Is.EqualTo(new[] { "Mini/A&amp;B" }));
            Assert.That(Cached("Mini/A&B").VerifiedLocalDay, Is.Null);
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(0));
        }

        [Test]
        public async Task Q2b_RedirectedSinceAndTargetCachedAtAnotherRevision()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Page("Mini/Final", MiniBracket, 7, Yesterday);
            _wiki["Mini/Finale"] = (9, "#REDIRECT [[Mini/Final]]");
            _wiki["Mini/Final"] = (12, MiniBracket);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Final" }));
            Assert.That(Cached("Mini/Finale").RevisionId, Is.EqualTo(12));
            Assert.That(Cached("Mini/Finale").VerifiedLocalDay, Is.Null);
            Assert.That(Cached("Mini/Finale").RetrievedLocalDay, Is.EqualTo(Today));
        }

        [Test]
        public async Task Q2c_VerifiedThenRevisionChanged()
        {
            Page("Mini", MiniMain, 7, "2026-12-10");
            Page("Mini/Finale", MiniBracket, 7, "2026-12-10");
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            Assert.That(Cached("Mini/Finale").VerifiedLocalDay, Is.EqualTo(Today));
            _clock.Now += TimeSpan.FromDays(1);
            _wiki["Mini/Finale"] = (8, MiniBracket);
            _status429OnContentCall = 1;
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(1));
            Assert.That(Cached("Mini/Finale").RevisionId, Is.EqualTo(7));
            var res = await Run("--results", "Mini");
            Assert.That(res.code, Is.EqualTo(1));
            Assert.That(res.output, Does.Contain("jours différents"));
            _status429OnContentCall = -1;
            _clock.Now += TimeSpan.FromSeconds(10);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            Assert.That(Cached("Mini/Finale").VerifiedLocalDay, Is.Null);
            Assert.That(Cached("Mini/Finale").RevisionId, Is.EqualTo(8));
        }

        [Test]
        public async Task Q3_RetryMissingRepeatedCostsOneContentRequestPerRunAtTheCadence()
        {
            Page("Mini", MiniMain, 7, Today);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(1));
            int before = _handler.Requests.Count;
            for (int i = 0; i < 3; i++) Assert.That((await Run("--refresh", "Mini", "--retry-missing")).code, Is.EqualTo(1));
            Assert.That(_content.Count(c => c == "Mini/Finale"), Is.EqualTo(4));
            Assert.That(_handler.Requests.Count - before, Is.EqualTo(6));
            for (int i = 1; i < _handler.Times.Count; i++)
                Assert.That((_handler.Times[i] - _handler.Times[i - 1]).TotalSeconds, Is.GreaterThanOrEqualTo(2.0));
            Assert.That((await Run("--pages", "Mini/Finale", "--retry-missing")).code, Is.EqualTo(2));
        }

        private void FivePages(string day)
        {
            string subs = string.Join("", Enumerable.Range(1, 4).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, day);
            for (int i = 1; i <= 4; i++) Page("Mini/P" + i, "{{Foo}}", 7, day);
        }

        [TestCase("aucune", 1)]
        [TestCase("sous-page", 2)]
        [TestCase("page du tournoi", 2)]
        [TestCase("page du tournoi et sous-page", 3)]
        [TestCase("page du tournoi avec une sous-page nouvelle", 3)]
        [TestCase("deux sous-pages", 2)]
        public async Task Q4_RequestCount(string changed, int expected)
        {
            FivePages(Yesterday);
            if (changed.Contains("page du tournoi"))
            {
                string subs = string.Join("", Enumerable.Range(1, changed.Contains("nouvelle") ? 5 : 4).Select(i => "|tournament" + i + "=Mini/P" + i));
                _wiki["Mini"] = (8, Fixtures.MainPage("1", subs, 4));
                if (changed.Contains("nouvelle")) _wiki["Mini/P5"] = (3, "{{Foo}}");
            }
            if (changed.Contains("sous-page") && !changed.Contains("nouvelle")) _wiki["Mini/P1"] = (8, "{{Foo}}");
            if (changed.Contains("deux")) _wiki["Mini/P2"] = (8, "{{Foo}}");
            var r = await Run("--refresh", "Mini");
            Assert.That(_handler.Requests.Count, Is.EqualTo(expected), r.output);
        }

        [Test]
        public async Task Q9_CodesKeepTheStricterRuleRenderedAndVerifiedTheSameDay()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromDays(1);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            var stale = await Run("--results", "Mini");
            Assert.That(stale.code, Is.EqualTo(1));
            Assert.That(stale.output, Does.Contain("codes d'équipe rendus : " + Today));
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini")).code, Is.EqualTo(0));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(1));
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(0));
        }

        [Test]
        public async Task Q11_TwoTitlesForOneTargetAreReadOnce()
        {
            Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=Mini/Final", 4), 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Page("Mini/Final", MiniBracket, 7, Yesterday);
            _wiki["Mini/Finale"] = (9, "#REDIRECT [[Mini/Final]]");
            _wiki["Mini/Final"] = (12, MiniBracket);
            var r = await Run("--refresh", "Mini");
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Final" }));
            Assert.That(r.output, Does.Contain("Mini/Finale : relue (redirection vers Mini/Final)"));
        }
    }
}
