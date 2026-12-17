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
    /// <summary>--refresh (QA 11, I3) : faux serveur, horloge factice, aucun réseau. Jour courant du faux horloge : 2026-12-14.</summary>
    [TestFixture]
    public class RefreshTests
    {
        private const string Contact = "contact-de-test";
        private const string Today = "2026-12-14";
        private const string Yesterday = "2026-12-13";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;
        private Dictionary<string, (long rev, string text)> _wiki;
        private List<string> _light;     // titres de chaque requête légère
        private List<string> _content;   // titres de chaque requête de contenu
        private Func<HttpRequestMessage, HttpResponseMessage> _override;

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-refresh-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère\n");
            _clock = new FakeClock();
            _wiki = new Dictionary<string, (long, string)>(StringComparer.Ordinal);
            _light = new List<string>();
            _content = new List<string>();
            _override = null;
            _handler = new FakeHandler { Clock = _clock, Respond = Respond };
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_root, true); } catch (IOException) { }
        }

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private HttpResponseMessage Respond(HttpRequestMessage r)
        {
            if (_override != null) return _override(r);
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
            string query = Uri.UnescapeDataString(r.RequestUri.Query);
            string raw = query.Split('&').First(q => q.StartsWith("titles=", StringComparison.Ordinal)).Substring(7);
            var titles = raw.Split('|').ToList();
            if (query.Contains("prop=info"))
                return Json("{\"query\":{\"pages\":[" + string.Join(",", titles.Select(t => "{\"pageid\":1,\"ns\":0,\"title\":" + JsonSerializer.Serialize(t) + "}")) + "]}}");
            bool withContent = query.Contains("content");
            (withContent ? _content : _light).AddRange(new[] { string.Join("|", titles) });
            var pages = new List<object>();
            foreach (string t in titles)
            {
                if (!_wiki.TryGetValue(t, out var w)) { pages.Add(new Dictionary<string, object> { ["ns"] = 0, ["title"] = t, ["missing"] = true }); continue; }
                var rev = new Dictionary<string, object> { ["revid"] = w.rev, ["parentid"] = 1, ["timestamp"] = "2026-01-02T03:04:05Z" };
                if (withContent) rev["slots"] = new Dictionary<string, object> { ["main"] = new Dictionary<string, object> { ["contentmodel"] = "wikitext", ["content"] = w.text } };
                pages.Add(new Dictionary<string, object> { ["pageid"] = 1, ["ns"] = 0, ["title"] = t, ["revisions"] = new[] { rev } });
            }
            return Json(JsonSerializer.Serialize(new Dictionary<string, object> { ["batchcomplete"] = true, ["query"] = new Dictionary<string, object> { ["pages"] = pages } }));
        }

        private async Task<(int code, string output, string error)> Run(string[] args, string contact = Contact)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, name => name == ContactProvider.VariableName ? contact : null,
                () => _handler, _clock, () => _root, o, e, CancellationToken.None);
            return (code, o.ToString(), e.ToString());
        }

        private static string MiniMain => Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4);
        private static string MiniBracket => Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);

        /// <summary>Met la page au catalogue du faux serveur (révision) et, si un jour est donné, dans le cache (révision 7 en cache).</summary>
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

        [Test]
        public async Task LightRequestHasTheExactParametersAndNoContent()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Today);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_handler.Requests.Count, Is.EqualTo(1), "une requête légère, aucune relecture");
            HttpRequestMessage req = _handler.Requests[0];
            Assert.That(req.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(req.RequestUri.AbsolutePath, Is.EqualTo("/counterstrike/api.php"));
            Assert.That(req.Headers.UserAgent.ToString(), Is.EqualTo("EsportManager/0.1 (contact-de-test)"));
            string q = Uri.UnescapeDataString(req.RequestUri.Query);
            Assert.That(q, Does.Contain("action=query").And.Contain("prop=revisions").And.Contain("rvprop=ids|timestamp&")
                .And.Contain("format=json").And.Contain("formatversion=2").And.Contain("titles=Mini|Mini/Finale"));
            Assert.That(q, Does.Not.Contain("rvslots").And.Not.Contain("content").And.Not.Contain("parse").And.Not.Contain("rvlimit"));
            Assert.That(output, Does.Contain("Mini : inchangée").And.Contain("Mini/Finale : inchangée"));
            Assert.That(LiquipediaClient.BuildRevisionsQuery(new[] { "A" }), Does.Not.Contain("content").And.Not.Contain("rvslots"));
        }

        [Test]
        public async Task LightRequestsComeInBatchesOf50AndKeepTheCadence()
        {
            string subs = string.Join("", Enumerable.Range(1, 54).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, Today);
            for (int i = 1; i <= 54; i++) Page("Mini/P" + i, "{{Foo}}", 7, Today);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_light.Count, Is.EqualTo(2));
            Assert.That(_light[0].Split('|').Length, Is.EqualTo(LiquipediaClient.MaxTitlesPerRequest));
            Assert.That(_light[1].Split('|').Length, Is.EqualTo(5));
            Assert.That(_content, Is.Empty);
            Assert.That(_handler.Times[1] - _handler.Times[0], Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(2)));
        }

        [Test]
        public async Task ContentRequestsAlsoComeInBatchesOf50()
        {
            string subs = string.Join("", Enumerable.Range(1, 54).Select(i => "|tournament" + i + "=Mini/P" + i));
            // Révisions changées (une révision identique ne relit plus rien, I3) : la page du tournoi seule d'abord, puis 54 sous-pages (50 + 4).
            Page("Mini", Fixtures.MainPage("1", subs, 4), 8, Yesterday);
            for (int i = 1; i <= 54; i++) Page("Mini/P" + i, "{{Foo}}", 8, Yesterday);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_content.Select(c => c.Split('|').Length).ToArray(), Is.EqualTo(new[] { 1, 50, 4 }));
        }

        [Test]
        public async Task OnlyChangedPagesAreReread()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 8, Today);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Finale" }));
            Assert.That(output, Does.Contain("Mini : inchangée").And.Contain("Mini/Finale : relue (révision changée)"));
            Assert.That(Cached("Mini/Finale").RevisionId, Is.EqualTo(8));
        }

        [Test]
        public async Task UnchangedPageReadOnAnotherDayIsVerifiedWithoutRereadingTheContent()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_content, Is.Empty, "révision identique : le contenu n'est pas relu (ADR-043, jour de vérification)");
            Assert.That(output, Does.Contain("Mini/Finale : inchangée (révision 7, vérifiée le 2026-12-14, lue le 2026-12-13)"));
            Assert.That(Cached("Mini/Finale").RetrievedLocalDay, Is.EqualTo(Yesterday), "le jour de lecture ne change pas");
            Assert.That(Cached("Mini/Finale").VerifiedLocalDay, Is.EqualTo(Today));
            Assert.That(Cached("Mini/Finale").VerifiedAt, Does.StartWith("2026-12-14T"));
            Assert.That(Cached("Mini").VerifiedLocalDay, Is.Null, "déjà consultée le jour même : rien à écrire");
        }

        [Test]
        public async Task MissingPageIsNotedForTheDayAndNotAskedAgainThatDay()
        {
            Page("Mini", MiniMain, 7, Today); // « Mini/Finale » n'existe pas sur le faux serveur
            var first = await Run(new[] { "--refresh", "Mini" });
            Assert.That(first.code, Is.EqualTo(1), "page manquante : le tournoi n'est pas complet");
            Assert.That(first.output, Does.Contain("Mini/Finale : manquante"));
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Finale" }));
            string neg = File.ReadAllText(Path.Combine(CacheDir, PageCache.MissingFileName));
            Assert.That(JsonSerializer.Deserialize<Dictionary<string, string>>(neg)["Mini/Finale"], Is.EqualTo(Today));

            _content.Clear();
            _clock.Now += TimeSpan.FromHours(3);
            var second = await Run(new[] { "--refresh", "Mini" });
            Assert.That(second.code, Is.EqualTo(1));
            Assert.That(_content, Is.Empty, "pas redemandée le même jour");
            Assert.That(second.output, Does.Contain("Mini/Finale : manquante (constatée aujourd'hui, non redemandée ;"));
            // --pages respecte le même cache négatif
            _handler.Requests.Clear();
            var pages = await Run(new[] { "--pages", "Mini/Finale" });
            Assert.That(pages.code, Is.EqualTo(0));
            Assert.That(_handler.Requests, Is.Empty);
            Assert.That(pages.output, Does.Contain("non redemandée"));
        }

        [Test]
        public async Task MissingPageIsAskedAgainAnotherDayAndTheNoteIsErasedWhenItAppears()
        {
            Page("Mini", MiniMain, 7, Today);
            await Run(new[] { "--refresh", "Mini" });
            _content.Clear();
            _clock.Now += TimeSpan.FromDays(1);
            var next = await Run(new[] { "--refresh", "Mini" });
            Assert.That(next.code, Is.EqualTo(1));
            Assert.That(_content.Any(c => c.Split('|').Contains("Mini/Finale")), Is.True, "un autre jour, la page est redemandée");
            Assert.That(JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(CacheDir, PageCache.MissingFileName)))["Mini/Finale"], Is.EqualTo("2026-12-15"));

            _wiki["Mini/Finale"] = (9, MiniBracket);
            _clock.Now += TimeSpan.FromDays(1);
            var found = await Run(new[] { "--refresh", "Mini" });
            Assert.That(found.code, Is.EqualTo(0), found.error + found.output);
            Assert.That(JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(CacheDir, PageCache.MissingFileName))), Does.Not.ContainKey("Mini/Finale"));
        }

        [Test]
        public async Task SubpageNewlyDiscoveredAfterRereadingTheTournamentPageIsFetched()
        {
            Page("Mini", MiniMain, 8, Yesterday); // en cache : ancienne version (une seule phase)
            _wiki["Mini"] = (8, Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=Mini/Bonus", 4));
            Page("Mini/Finale", MiniBracket, 7, Today);
            Page("Mini/Bonus", "{{Foo}}", 3, null);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_content, Is.EqualTo(new[] { "Mini", "Mini/Bonus" }));
            Assert.That(output, Does.Contain("Mini/Bonus : relue (absente du cache)"));
            Assert.That(Cached("Mini/Bonus").RetrievedLocalDay, Is.EqualTo(Today));
        }

        [Test]
        public async Task ContactIsNeverInTheOutputOrTheCache()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 8, Yesterday);
            var (code, output, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(output + error, Does.Not.Contain(Contact));
            foreach (string f in Directory.GetFiles(CacheDir))
                Assert.That(File.ReadAllText(f), Does.Not.Contain(Contact), f);
        }

        [Test]
        public async Task WithoutContactNothingIsSent()
        {
            Page("Mini", MiniMain, 7, Today);
            var (code, _, error) = await Run(new[] { "--refresh", "Mini" }, contact: null);
            Assert.That(code, Is.EqualTo(2));
            Assert.That(error, Does.Contain(ContactProvider.VariableName));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [TestCase("{\"foo\":1}")]
        [TestCase("{\"query\":{\"pages\":[]}}")]
        [TestCase("{\"continue\":{\"x\":1},\"query\":{\"pages\":[{\"pageid\":1,\"ns\":0,\"title\":\"Mini\",\"revisions\":[{\"revid\":7}]}]}}")]
        [TestCase("{\"query\":{\"pages\":[{\"pageid\":1,\"ns\":0,\"title\":\"Mini\"}]}}")]
        [TestCase("pas du json")]
        public async Task UnexpectedLightResponseStopsWithCodeOneAndChangesNothing(string body)
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _override = r => Json(body);
            var (code, _, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(1), error);
            Assert.That(Cached("Mini").RetrievedLocalDay, Is.EqualTo(Yesterday));
            Assert.That(File.Exists(Path.Combine(CacheDir, PageCache.MissingFileName)), Is.False);
        }

        [TestCase(429)]
        [TestCase(503)]
        public async Task ErrorStatusStopsWithoutRetry(int status)
        {
            Page("Mini", MiniMain, 7, Today);
            _override = r => Json("{}", (HttpStatusCode)status);
            var (code, _, error) = await Run(new[] { "--refresh", "Mini" });
            Assert.That(code, Is.EqualTo(1), error);
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task SecondInstanceIsRefusedByTheLock()
        {
            Page("Mini", MiniMain, 7, Today);
            Directory.CreateDirectory(CacheDir);
            using (RunLock.Acquire(Path.Combine(CacheDir, PageCache.LockFileName)))
            {
                var (code, _, error) = await Run(new[] { "--refresh", "Mini" });
                Assert.That(code, Is.EqualTo(1));
                Assert.That(error, Does.Contain("autre exécution"));
            }
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task MissingTournamentPageIsReportedAndExitsOne()
        {
            var (code, output, _) = await Run(new[] { "--refresh", "Absent" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Absent : manquante"));
        }

        [Test]
        public async Task RefreshIsExclusiveAndNeedsAValue()
        {
            Assert.That((await Run(new[] { "--refresh" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--refresh", "Mini", "--teamcodes", "Mini" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--refresh", "Mini", "--refresh-codes" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--refresh", "A|B" })).code, Is.EqualTo(2));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task RefreshThenTeamcodesRefreshCodesThenResultsAreOneDay()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            await Run(new[] { "--teamcodes", "Mini" }); // codes d'un autre jour que celui du rafraîchissement
            var stale = JsonSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(CacheDir, TeamCodeCache.FileName)));
            Assert.That(stale, Is.Not.Null);
            _clock.Now += TimeSpan.FromDays(1);
            Assert.That((await Run(new[] { "--refresh", "Mini" })).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromSeconds(60);
            var codes = await Run(new[] { "--teamcodes", "Mini", "--refresh-codes" });
            Assert.That(codes.code, Is.EqualTo(0), codes.error + codes.output);
            var (code, output, error) = await Run(new[] { "--results", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(output, Does.Not.Contain("jours différents"));
        }

        [Test]
        public async Task WithoutTheChainTheCodesOfAnotherDayBlockResults()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            await Run(new[] { "--teamcodes", "Mini" });
            _clock.Now += TimeSpan.FromDays(1);
            await Run(new[] { "--refresh", "Mini" });
            var (code, output, _) = await Run(new[] { "--results", "Mini" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("jours différents"));
        }

        [Test]
        public void MainPageOfAnotherDayAloneGivesTheMixedStateFinding()
        {
            PageRecord main = Fixtures.Page("Mini", MiniMain, "2026-12-13");
            PageRecord sub = Fixtures.Page("Mini/Finale", MiniBracket, "2026-12-14");
            Func<string, PageRecord> source = t => t == "Mini" ? main : t == "Mini/Finale" ? sub : null;
            TournamentResults r = TournamentResultsReader.Read(source, "Mini");
            Assert.That(r.Complete, Is.False);
            Assert.That(r.Issues.Single(), Does.Contain("jours différents").And.Contain("Mini : 2026-12-13").And.Contain("Mini/Finale : 2026-12-14"));
            main.RetrievedLocalDay = "2026-12-14";
            Assert.That(TournamentResultsReader.Read(source, "Mini").Complete, Is.True);
        }
    }
}
