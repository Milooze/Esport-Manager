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
    /// <summary>Lecture d'une ligne rendue par expandtemplates (ADR-045), sur des lignes fictives.</summary>
    [TestFixture]
    public class TeamCodeExpansionTests
    {
        [TestCase("[[Equipe Alpha]]", "Equipe Alpha")]
        [TestCase("[[Equipe_Alpha|Alpha]]", "Equipe Alpha")]
        [TestCase("<span>[[equipe alpha | Alpha ]] et [[Autre]]</span>", "Equipe alpha")]
        [TestCase("[[File:alpha.png|20px|link=Equipe Alpha]] [[Equipe Alpha]]", "Equipe Alpha")]
        [TestCase("[[:Equipe Alpha#Histoire|Alpha]]", "Equipe Alpha")]
        public void FirstPageLinkGivesTheTeamPage(string line, string expected)
        {
            var (page, reason) = TeamCodeExpansion.ReadLine(line);
            Assert.That(page, Is.EqualTo(expected), reason);
        }

        [TestCase("Alpha", "pas de lien")]
        [TestCase("", "pas de lien")]
        [TestCase("<a href=\"/x/index.php?title=Beta&amp;action=edit&amp;redlink=1\" class=\"new\" title=\"Beta (page inexistante)\">Beta</a>", "lien rouge")]
        [TestCase("<a href=\"/x/Beta\" class=\"mw-redirect new\" title=\"Beta\">Beta</a>", "lien rouge")]
        [TestCase("[//exemple.invalid/index.php?title=Beta&action=edit&redlink=1 Beta]", "lien rouge")]
        [TestCase("[[File:alpha.png|20px]] sans autre lien", "pas de lien")]
        [TestCase("[[|libellé seul]]", "lien sans cible")]
        public void RedLinkOrNoLinkIsUnresolved(string line, string reasonPart)
        {
            var (page, reason) = TeamCodeExpansion.ReadLine(line);
            Assert.That(page, Is.Null);
            Assert.That(reason, Does.Contain(reasonPart));
        }

        [Test]
        public void HtmlAnchorWithATitleIsReadWhenNotRed()
        {
            var (page, _) = TeamCodeExpansion.ReadLine("<a href=\"/counterstrike/Equipe_Alpha\" title=\"Equipe Alpha\">Alpha</a>");
            Assert.That(page, Is.EqualTo("Equipe Alpha"));
            Assert.That(TeamCodeExpansion.ReadLine("<a href=\"/counterstrike/Equipe_Alpha\">Alpha</a>").page, Is.Null);
        }

        [Test]
        public void ParseAttachesEachLineToItsCodeAndReportsOddLines()
        {
            var issues = new List<string>();
            string text = "a\t[[Equipe A]]\n\nz\t[[Intrus]]\nligne sans tabulation [[Autre]]\nb\tsans lien\na\t[[Equipe A2]]";
            var result = TeamCodeExpansion.Parse(new[] { "a", "b", "c" }, text, issues);
            Assert.That(result["a"].page, Is.EqualTo("Equipe A"), "la première ligne d'un code compte, la répétition est ignorée");
            Assert.That(result["b"].page, Is.Null);
            Assert.That(result["b"].reason, Does.Contain("pas de lien"));
            Assert.That(result["c"].page, Is.Null);
            Assert.That(result["c"].reason, Does.Contain("absente"));
            Assert.That(issues.Count(i => i.Contains("ligne inattendue")), Is.EqualTo(2));
            Assert.That(issues.Any(i => i.Contains("répété")));
            Assert.That(result.ContainsKey("z"), Is.False, "jamais un code qui n'a pas été demandé");
        }

        [Test]
        public void BuildTextIsOneLinePerCodeWithATab()
        {
            Assert.That(TeamCodeExpansion.BuildText(new[] { "a", "bb" }), Is.EqualTo("a\t{{Team|a}}\nbb\t{{Team|bb}}"));
        }
    }

    [TestFixture]
    public class TeamCodesCommandTests
    {
        private const string Contact = "contact-de-test";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;
        private List<Dictionary<string, string>> _forms;
        private Func<string, string> _render;
        private Func<HttpRequestMessage, HttpResponseMessage> _other;

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-teamcodes-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère\n");
            _clock = new FakeClock();
            _forms = new List<Dictionary<string, string>>();
            _render = c => "[[File:" + c + ".png|20px]] [[Equipe " + c.ToUpperInvariant() + "]]";
            _other = null;
            _handler = new FakeHandler { Clock = _clock, Respond = Respond };
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_root, true); } catch (IOException) { }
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
                _forms.Add(form);
                if (!form.TryGetValue("text", out string text)) return Json("{}");
                var lines = text.Split('\n').Select(l => l.Split('\t')[0] + "\t" + _render(l.Split('\t')[0]));
                return Json(JsonSerializer.Serialize(new { expandtemplates = new { wikitext = string.Join("\n", lines) } }));
            }
            if (_other != null) return _other(r);
            return Json("{\"query\":{\"pages\":[{\"pageid\":1,\"ns\":0,\"title\":\"Alpha\",\"revisions\":[{\"revid\":5,\"timestamp\":\"2026-01-02T03:04:05Z\",\"slots\":{\"main\":{\"content\":\"{{Foo}}\"}}}]}]}}");
        }

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private async Task<(int code, string output, string error)> Run(string[] args, string contact = Contact)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, name => name == ContactProvider.VariableName ? contact : null,
                () => _handler, _clock, () => _root, o, e, CancellationToken.None);
            return (code, o.ToString(), e.ToString());
        }

        private void Cache(params PageRecord[] pages)
        {
            var cache = new PageCache(CacheDir);
            foreach (PageRecord p in pages) cache.Write(p);
        }

        private void MiniTournament()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            Cache(Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)), Fixtures.Page("Mini/Finale", bracket));
        }

        private TeamCodeFile ReadCodes()
        {
            Assert.That(new TeamCodeCache(CacheDir).TryLoad(out TeamCodeFile f, out string problem), Is.True, problem);
            return f;
        }

        // ---------- la requête ----------

        [Test]
        public async Task RequestHasTheExactParametersAndNeverUsesParse()
        {
            MiniTournament();
            var (code, output, error) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
            HttpRequestMessage req = _handler.Requests[0];
            Assert.That(req.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(req.RequestUri.ToString(), Is.EqualTo(LiquipediaClient.ApiUrl));
            Assert.That(req.Headers.UserAgent.ToString(), Is.EqualTo("EsportManager/0.1 (contact-de-test)"));
            Dictionary<string, string> form = _forms.Single();
            Assert.That(form["action"], Is.EqualTo("expandtemplates"));
            Assert.That(form["prop"], Is.EqualTo("wikitext"));
            Assert.That(form["format"], Is.EqualTo("json"));
            Assert.That(form["formatversion"], Is.EqualTo("2"));
            Assert.That(form["title"], Is.EqualTo("Mini"));
            Assert.That(form["text"], Is.EqualTo("t01\t{{Team|t01}}\nt02\t{{Team|t02}}\nt03\t{{Team|t03}}\nt04\t{{Team|t04}}"));
            Assert.That(form.Values.Concat(new[] { req.RequestUri.ToString() }).Any(v => v.Contains("parse")), Is.False);
            Assert.That(form.Keys.OrderBy(k => k), Is.EqualTo(new[] { "action", "format", "formatversion", "prop", "text", "title" }));
        }

        [Test]
        public async Task ResultIsReadAndCachedWithPageDayAndInstant()
        {
            MiniTournament();
            _render = c => c == "t02" ? "Rien" : "[[File:x.png]] [[Equipe_" + c.ToUpperInvariant() + "|" + c + "]]";
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0));
            Assert.That(output, Does.Contain("t01 -> Equipe T01").And.Contain("t02 : non résolu"));
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes.Keys.OrderBy(k => k), Is.EqualTo(new[] { "t01", "t03", "t04" }));
            Assert.That(f.Codes["t03"].Page, Is.EqualTo("Equipe T03"));
            Assert.That(f.Codes["t03"].RetrievedLocalDay, Is.EqualTo("2026-12-14"));
            Assert.That(f.Codes["t03"].RetrievedAt, Is.EqualTo("2026-12-14T10:00:00Z"));
            Assert.That(f.Unresolved.Keys, Is.EqualTo(new[] { "t02" }));
            Assert.That(f.Unresolved["t02"].RetrievedLocalDay, Is.EqualTo("2026-12-14"));
            Assert.That(f.Unresolved["t02"].Reason, Does.Contain("pas de lien"));
        }

        [Test]
        public async Task RedLinkStaysUnresolved()
        {
            MiniTournament();
            _render = c => c == "t01"
                ? "<a href=\"/x/index.php?title=T01&amp;action=edit&amp;redlink=1\" class=\"new\" title=\"T01 (page inexistante)\">T01</a>"
                : "[[Equipe " + c + "]]";
            await Run(new[] { "--teamcodes", "Mini" });
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes.ContainsKey("t01"), Is.False);
            Assert.That(f.Unresolved["t01"].Reason, Does.Contain("lien rouge"));
        }

        // ---------- la cadence ----------

        [Test]
        public async Task TwoExpandTemplatesAreThirtySecondsApartWithoutStackingTheTwoSecondRule()
        {
            MiniTournament();
            _render = c => "sans lien"; // tout reste non résolu : le second lancement redemande
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_clock.Delays, Is.Empty, "première requête : rien à attendre");
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(30) }), "30 s, pas 30 + 2");
            Assert.That(_handler.Times[1] - _handler.Times[0], Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(File.Exists(Path.Combine(CacheDir, PageCache.ExpandCadenceFileName)), Is.True);
        }

        [Test]
        public async Task NoWaitWhenThirtySecondsHaveAlreadyPassed()
        {
            MiniTournament();
            _render = c => "sans lien";
            await Run(new[] { "--teamcodes", "Mini" });
            _clock.Now += TimeSpan.FromSeconds(31);
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_clock.Delays, Is.Empty);
            _clock.Now += TimeSpan.FromSeconds(10);
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(20) }));
        }

        [Test]
        public async Task AnotherRequestKindOnlyCostsTheTwoSecondRule()
        {
            MiniTournament();
            var pages = await Run(new[] { "--pages", "Alpha" });
            Assert.That(pages.code, Is.EqualTo(0), pages.error);
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(2) }));
            Assert.That(_forms.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task AnExpandTemplatesAlsoPushesBackTheNextPagesRequestByTwoSeconds()
        {
            MiniTournament();
            await Run(new[] { "--teamcodes", "Mini" });
            _clock.Delays.Clear();
            await Run(new[] { "--pages", "Alpha" });
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(2) }));
        }

        // ---------- le plafond ----------

        [Test]
        public async Task OnlyTheFirstSliceOfCodesLeavesAndTheOutputSaysSo()
        {
            var sb = new StringBuilder("{{Infobox league|name=Grande}}\n");
            for (int i = 1; i <= 60; i++) sb.Append("{{TeamOpponent|c").Append(i.ToString("00")).Append("}}\n");
            Cache(Fixtures.Page("Grande", sb.ToString()));
            Assert.That(LiquipediaClient.MaxCodesPerRequest, Is.EqualTo(50));
            var first = await Run(new[] { "--teamcodes", "Grande" });
            Assert.That(first.code, Is.EqualTo(0), first.error + first.output);
            Assert.That(_forms.Single()["text"].Split('\n').Length, Is.EqualTo(50));
            Assert.That(first.output, Does.Contain("Plafond de 50").And.Contain("10 restent"));
            Assert.That(ReadCodes().Codes.Count, Is.EqualTo(50));
            Assert.That(ReadCodes().Codes.ContainsKey("c51"), Is.False);

            var second = await Run(new[] { "--teamcodes", "Grande" });
            Assert.That(second.code, Is.EqualTo(0));
            Assert.That(_forms[1]["text"].Split('\n').Select(l => l.Split('\t')[0]), Is.EqualTo(Enumerable.Range(51, 10).Select(i => "c" + i)));
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(30) }));
            Assert.That(ReadCodes().Codes.Count, Is.EqualTo(60));
        }

        [Test]
        public void ClientRefusesMoreThanTheCapEvenIfCalledDirectly()
        {
            using var client = new LiquipediaClient(_handler, Contact, _clock, new PageCache(CacheDir));
            var codes = Enumerable.Range(0, 51).Select(i => "c" + i).ToList();
            Assert.ThrowsAsync<IngestionException>(() => client.ExpandTeamCodesAsync("T", codes, new List<string>(), CancellationToken.None));
            Assert.That(_handler.Requests, Is.Empty);
        }

        // ---------- le cache ----------

        [Test]
        public async Task ResolvedCodesAreNotAskedAgainAndTheCacheIsReadWithoutRequest()
        {
            MiniTournament();
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
            _handler.Respond = _ => throw new InvalidOperationException("aucune requête attendue");
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0));
            Assert.That(output, Does.Contain("Rien à demander"));
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task OnlyMissingCodesAreAsked()
        {
            MiniTournament();
            new TeamCodeCache(CacheDir).Save(new TeamCodeFile
            {
                Codes = new Dictionary<string, TeamCodeEntry>
                {
                    ["t01"] = new TeamCodeEntry { Page = "Equipe Un", RetrievedLocalDay = "2026-12-01", RetrievedAt = "2026-12-01T00:00:00Z" },
                    ["t03"] = new TeamCodeEntry { Page = "Equipe Trois", RetrievedLocalDay = "2026-12-01", RetrievedAt = "2026-12-01T00:00:00Z" }
                }
            });
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_forms.Single()["text"], Is.EqualTo("t02\t{{Team|t02}}\nt04\t{{Team|t04}}"));
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes["t01"].Page, Is.EqualTo("Equipe Un"), "une entrée déjà résolue n'est pas touchée");
            Assert.That(f.Codes["t02"].Page, Is.EqualTo("Equipe T02"));
        }

        [Test]
        public async Task SwissTableTeamParametersAreCollectedToo()
        {
            string swiss = Fixtures.Swiss(out _, out _);
            string noMatches = swiss.Substring(0, swiss.IndexOf("}}", StringComparison.Ordinal) + 2);
            Cache(Fixtures.Page("Sw", noMatches));
            await Run(new[] { "--teamcodes", "Sw" });
            Assert.That(_forms.Single()["text"].Split('\n').Length, Is.EqualTo(16));
        }

        [Test]
        public async Task MissingSubpageIsAFindingButTheOtherCodesAreStillResolved()
        {
            Cache(Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=#Absente", 4)
                + "{{TeamOpponent|zz}}"),
                Fixtures.Page("Mini/Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _)));
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("sous-page manquante : Mini/Absente"));
            Assert.That(_forms.Single()["text"].Split('\n').Length, Is.EqualTo(5));
        }

        [Test]
        public async Task MissingMainPageSendsNothing()
        {
            var (code, output, _) = await Run(new[] { "--teamcodes", "Rien" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("page du tournoi absente"));
            Assert.That(_handler.Requests, Is.Empty);
        }

        // ---------- arrêts et robustesse ----------

        [TestCase("{}")]
        [TestCase("{\"expandtemplates\":{}}")]
        [TestCase("{\"expandtemplates\":{\"wikitext\":5}}")]
        [TestCase("{\"expandtemplates\":[]}")]
        [TestCase("[]")]
        [TestCase("pas du json")]
        [TestCase("{\"error\":{\"code\":\"badtitle\"}}")]
        public async Task UnexpectedResponseShapeExitsOneAndWritesNothing(string body)
        {
            MiniTournament();
            _handler.Respond = _ => Json(body);
            var (code, output, error) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(1), output + error);
            Assert.That(error, Does.Contain("Arrêt"));
            Assert.That(File.Exists(Path.Combine(CacheDir, TeamCodeCache.FileName)), Is.False);
        }

        [TestCase(HttpStatusCode.TooManyRequests)]
        [TestCase(HttpStatusCode.InternalServerError)]
        [TestCase(HttpStatusCode.BadGateway)]
        [TestCase(HttpStatusCode.Forbidden)]
        public async Task StatusErrorsStopWithoutRetryAndWithoutCache(HttpStatusCode status)
        {
            MiniTournament();
            _handler.Respond = _ => Json("{}", status);
            var (code, _, error) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
            Assert.That(File.Exists(Path.Combine(CacheDir, TeamCodeCache.FileName)), Is.False);
            Assert.That(error, Does.Not.Contain(Contact));
        }

        [Test]
        public async Task NetworkFailureExitsOne()
        {
            MiniTournament();
            _handler.Respond = _ => throw new HttpRequestException("échec factice avec contact-de-test");
            var (code, output, error) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output + error, Does.Not.Contain(Contact));
        }

        [Test]
        public async Task ArgumentsContactAndRootAreChecked()
        {
            MiniTournament();
            Assert.That((await Run(new[] { "--teamcodes", "A", "--results", "B" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--teamcodes", "A", "--pages", "B" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--teamcodes", "A", "--templates", "B" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--teamcodes" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--teamcodes", "  " })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--teamcodes", "A|B" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--teamcodes", "Mini" }, contact: null)).code, Is.EqualTo(2), "contact exigé");
            Assert.That((await Run(new[] { "--teamcodes", "Mini", "--root", Path.Combine(_root, "absent") })).code, Is.EqualTo(2));
            Assert.That(_handler.Requests, Is.Empty);
            Assert.That((await Run(new[] { "--help" })).output, Does.Contain("--teamcodes"));
        }

        [Test]
        public async Task ContactNeverAppearsInOutputsOrInTheCache()
        {
            MiniTournament();
            var (code, output, error) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0));
            Assert.That(output + error, Does.Not.Contain(Contact));
            foreach (string path in Directory.GetFiles(CacheDir, "*", SearchOption.AllDirectories))
                Assert.That(File.ReadAllText(path), Does.Not.Contain(Contact), path);
        }

        [Test]
        public async Task SecondInstanceIsRefusedByTheLock()
        {
            MiniTournament();
            using (RunLock.Acquire(Path.Combine(CacheDir, PageCache.LockFileName)))
            {
                var (code, _, error) = await Run(new[] { "--teamcodes", "Mini" });
                Assert.That(code, Is.EqualTo(1));
                Assert.That(error, Does.Contain("autre exécution"));
            }
            Assert.That(_handler.Requests, Is.Empty);
        }
    }

    /// <summary>--results avec le cache de codes (ADR-045) : fusion des alias, code non résolu bloquant.</summary>
    [TestFixture]
    public class ResultsWithTeamCodesTests
    {
        private string _root;

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-rescodes-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère\n");
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_root, true); } catch (IOException) { }
        }

        private (int code, string output, string error) Run(params string[] args)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = Cli.RunAsync(args, _ => null, () => throw new InvalidOperationException("requête réseau interdite"),
                new FakeClock(), () => _root, o, e, CancellationToken.None).GetAwaiter().GetResult();
            return (code, o.ToString(), e.ToString());
        }

        private static List<string> ElimSizes(Dictionary<string, int> wins, Dictionary<string, int> losses) =>
            wins.Keys.Where(t => losses[t] == 3).GroupBy(t => wins[t]).OrderByDescending(g => g.Key).Select(g => g.Count().ToString()).ToList();

        /// <summary>Deux phases suisses puis un tableau de huit ; dans le tableau, une qualifiée porte un autre code (alias).</summary>
        private PageRecord[] MajorWithAlias(out string aliasCode, out string realCode)
        {
            string swissA = Fixtures.Swiss(out var winsA, out var lossesA);
            var qualA = winsA.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var teamsB = qualA.Concat(Enumerable.Range(1, 8).Select(i => "u" + i.ToString("00"))).ToList();
            string swissB = Fixtures.Swiss(out var winsB, out var lossesB, teamCodes: teamsB);
            var qualB = winsB.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var order = new[] { 0, 7, 3, 4, 1, 6, 2, 5 }.Select(i => qualB[i]).ToList();
            string bracket = Fixtures.Bracket(order, out _);
            realCode = qualB[0];
            aliasCode = realCode + "x";
            bracket = bracket.Replace("{{TeamOpponent|" + realCode + "}}", "{{TeamOpponent|" + aliasCode + "}}");
            string slots = "1,1,2,4," + string.Join(",", ElimSizes(winsB, lossesB)) + "," + string.Join(",", ElimSizes(winsA, lossesA));
            return new[]
            {
                Fixtures.Page("Major/2030", Fixtures.MainPage(slots, "|tournament1=#Stage 1|tournament2=#Stage 2|tournament3=#Playoffs", 24)),
                Fixtures.Page("Major/2030/Stage 1", swissA),
                Fixtures.Page("Major/2030/Stage 2", swissB),
                Fixtures.Page("Major/2030/Playoffs", bracket)
            };
        }

        private void CacheAll(PageRecord[] pages)
        {
            var cache = new PageCache(CacheDir);
            foreach (PageRecord p in pages) cache.Write(p);
        }

        private void WriteCodes(PageRecord[] pages, string alias, string real, params string[] unresolved)
        {
            var file = new TeamCodeFile();
            foreach (string c in TeamCodeCollector.Collect(pages))
            {
                if (unresolved.Contains(c)) { file.Unresolved[c] = new TeamCodeMiss { Reason = "pas de lien", RetrievedLocalDay = "2026-12-14", RetrievedAt = "2026-12-14T10:00:00Z" }; continue; }
                string page = c == alias ? "Equipe " + real.ToUpperInvariant() : "Equipe " + c.ToUpperInvariant();
                file.Codes[c] = new TeamCodeEntry { Page = page, RetrievedLocalDay = "2026-12-14", RetrievedAt = "2026-12-14T10:00:00Z" };
            }
            new TeamCodeCache(CacheDir).Save(file);
        }

        [Test]
        public void AliasesAreMergedUpToACompleteRankingByTeamPage()
        {
            PageRecord[] pages = MajorWithAlias(out string alias, out string real);
            CacheAll(pages);

            var without = Run("--results", "Major/2030");
            Assert.That(without.code, Is.EqualTo(1), "sans cache de codes, l'alias bloque comme avant");

            WriteCodes(pages, alias, real);
            var (code, output, error) = Run("--results", "Major/2030");
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(output, Does.Contain("par page d'équipe"));
            Assert.That(output, Does.Contain("Equipe " + real.ToUpperInvariant()));
            Assert.That(output, Does.Not.Contain(alias.ToUpperInvariant()));
            Assert.That(output, Does.Not.Contain("Equipe " + alias.ToUpperInvariant()));
            Assert.That(output, Does.Match(@"(?m)^   1 : Equipe \w+\r?$"));
            // Les 24 équipes sont données par page : 24 noms « Equipe … » dans les plages.
            Assert.That(System.Text.RegularExpressions.Regex.Matches(output, "Equipe [TU]\\d\\d").Count, Is.EqualTo(24));
        }

        [Test]
        public void WithoutTheCodeCacheTheBehaviourIsUnchanged()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            CacheAll(new[] { Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)), Fixtures.Page("Mini/Finale", bracket) });
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(0));
            Assert.That(output, Does.Contain("   1 : t01").And.Contain("   3-4 : t03, t04"));
            Assert.That(output, Does.Not.Contain("Codes d'équipe : remplacés"));
        }

        [Test]
        public void AnUnresolvedCodeBlocksTheRanking()
        {
            PageRecord[] pages = MajorWithAlias(out string alias, out string real);
            CacheAll(pages);
            WriteCodes(pages, alias, real, unresolved: "u03");
            var (code, output, _) = Run("--results", "Major/2030");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("code d'équipe non résolu : u03 (pas de lien)"));
            Assert.That(output, Does.Contain("aucune plage écrite"));
            Assert.That(output, Does.Not.Contain("   1 : "));
        }

        [Test]
        public void ACodeNeverAskedBlocksTheRankingToo()
        {
            PageRecord[] pages = MajorWithAlias(out string alias, out string real);
            CacheAll(pages);
            WriteCodes(pages, alias, real);
            var file = ReadFile();
            file.Codes.Remove("u05");
            new TeamCodeCache(CacheDir).Save(file);
            var (code, output, _) = Run("--results", "Major/2030");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("code d'équipe absent du cache de codes : u05"));
        }

        [Test]
        public void ACodeOnlyInThePrizePoolDoesNotBlock()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            PageRecord main = Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4));
            PageRecord fin = Fixtures.Page("Mini/Finale", bracket);
            CacheAll(new[] { main, fin });
            WriteCodes(new[] { fin }, "-", "-");
            main.Wikitext += "{{TeamOpponent|horsmatch}}";
            CacheAll(new[] { main });
            var (code, output, error) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(output, Does.Contain("   1 : Equipe T01"));
        }

        [Test]
        public void UnreadableCodeCacheGivesAFindingAndCodeOneWithoutException()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            CacheAll(new[] { Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)), Fixtures.Page("Mini/Finale", bracket) });
            Directory.CreateDirectory(CacheDir);
            foreach (string body in new[] { "{ pas du json", "null", "{\"codes\":{\"t01\":null}}", "{\"codes\":{\"t01\":{\"page\":\"\"}}}" })
            {
                File.WriteAllText(Path.Combine(CacheDir, TeamCodeCache.FileName), body);
                var (code, output, _) = Run("--results", "Mini");
                Assert.That(code, Is.EqualTo(1), body);
                Assert.That(output, Does.Contain("cache de codes d'équipe"));
            }
        }

        private TeamCodeFile ReadFile()
        {
            Assert.That(new TeamCodeCache(CacheDir).TryLoad(out TeamCodeFile f, out _), Is.True);
            return f;
        }
    }
}
