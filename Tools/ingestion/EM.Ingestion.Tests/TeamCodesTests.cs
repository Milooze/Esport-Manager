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
        [TestCase("[[Equipe Alpha#Histoire|Alpha]]", "Equipe Alpha")]
        [TestCase("[[Equipe Alpha/Academy|Alpha]]", "Equipe Alpha/Academy")]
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

        [TestCase("[[:Template:TeamTemplate/zzz]]")]
        [TestCase("[[:Equipe Alpha#Histoire|Alpha]]")]
        [TestCase("[[Template:Team/zzz|zzz]]")]
        [TestCase("[[template:Team/zzz|zzz]]")]
        [TestCase("[[Special:EditPage/Zzz|zzz]]")]
        [TestCase("[[Liquipedia:Team Templates|zzz]]")]
        [TestCase("[[User:Quelqu'un|zzz]]")]
        [TestCase("[[Help:Aide|zzz]]")]
        [TestCase("[[Module:Team|zzz]]")]
        [TestCase("[[Talk:Equipe Alpha|zzz]]")]
        [TestCase("[[Template talk:Team|zzz]]")]
        [TestCase("[[User_talk:Quelqu'un|zzz]]")]
        [TestCase("[[MediaWiki:Sidebar|zzz]]")]
        [TestCase("[[/Roster|zzz]]")]
        [TestCase("[[../Equipe Alpha|zzz]]")]
        [TestCase("[[File:a.png]] [[Template:Team/zzz|zzz]]")]
        [TestCase("<a href=\"https://exemple.invalid/x\" title=\"Equipe Alpha\">Alpha</a>")]
        [TestCase("<a href=\"/x/Template:Team\" title=\"Template:Team/zzz\">Alpha</a>")]
        public void LinkOutsideTheMainNamespaceOrRelativeIsNotATeamPage(string line)
        {
            var (page, reason) = TeamCodeExpansion.ReadLine(line);
            Assert.That(page, Is.Null, "lu comme page d'équipe : « " + page + " »");
            Assert.That(reason, Does.Contain("espace principal").Or.Contain("relatif").Or.Contain("externe"), "la raison nomme le refus d'origine");
        }

        [Test]
        public void HtmlAnchorWithATitleIsReadWhenNotRed()
        {
            var (page, _) = TeamCodeExpansion.ReadLine("<a href=\"/counterstrike/Equipe_Alpha\" title=\"Equipe Alpha\">Alpha</a>");
            Assert.That(page, Is.EqualTo("Equipe Alpha"));
            Assert.That(TeamCodeExpansion.ReadLine("<a href=\"/counterstrike/Equipe_Alpha\">Alpha</a>").page, Is.Null);
            Assert.That(TeamCodeExpansion.ReadLine("<a href=\"https://exemple.invalid/x\" title=\"Equipe Alpha\">Alpha</a>").page, Is.Null, "lien externe");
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
        private Func<List<string>, string> _info;
        private List<List<string>> _infoTitles;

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
            _info = null;
            _infoTitles = new List<List<string>>();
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
            if (r.RequestUri.Query.Contains("prop=info"))
            {
                string raw = r.RequestUri.Query.Split('&').First(q => q.StartsWith("titles=", StringComparison.Ordinal)).Substring(7);
                var titles = Uri.UnescapeDataString(raw).Split('|').ToList();
                _infoTitles.Add(titles);
                if (_info != null) return Json(_info(titles));
                return Json(InfoJson(titles.Select(t => (t, "exists", (string)null))));
            }
            if (_other != null) return _other(r);
            return Json("{\"query\":{\"pages\":[{\"pageid\":1,\"ns\":0,\"title\":\"Alpha\",\"revisions\":[{\"revid\":5,\"timestamp\":\"2026-01-02T03:04:05Z\",\"slots\":{\"main\":{\"content\":\"{{Foo}}\"}}}]}]}}");
        }

        /// <summary>Réponse prop=info : « exists », « missing », « invalid », « ns:N » ou « redirect » (la cible est le troisième élément).</summary>
        private static string InfoJson(IEnumerable<(string title, string kind, string target)> items)
        {
            var pages = new List<string>();
            var redirects = new List<string>();
            foreach (var (title, kind, target) in items)
            {
                string t = JsonSerializer.Serialize(title);
                if (kind == "exists") pages.Add("{\"pageid\":1,\"ns\":0,\"title\":" + t + "}");
                else if (kind == "missing") pages.Add("{\"ns\":0,\"title\":" + t + ",\"missing\":true}");
                else if (kind == "invalid") pages.Add("{\"title\":" + t + ",\"invalidreason\":\"x\",\"invalid\":true}");
                else if (kind.StartsWith("ns:", StringComparison.Ordinal)) pages.Add("{\"pageid\":1,\"ns\":" + kind.Substring(3) + ",\"title\":" + t + "}");
                else if (kind == "redirect")
                {
                    redirects.Add("{\"from\":" + t + ",\"to\":" + JsonSerializer.Serialize(target) + "}");
                    pages.Add("{\"pageid\":2,\"ns\":0,\"title\":" + JsonSerializer.Serialize(target) + "}");
                }
            }
            return "{\"query\":{" + (redirects.Count > 0 ? "\"redirects\":[" + string.Join(",", redirects) + "]," : "") + "\"pages\":[" + string.Join(",", pages) + "]}}";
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
            Assert.That(_handler.Requests.Count, Is.EqualTo(2), "une requête expandtemplates puis une requête prop=info");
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
            string info = _handler.Requests[1].RequestUri.ToString();
            Assert.That(_handler.Requests[1].Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(info, Does.StartWith(LiquipediaClient.ApiUrl + "?action=query&prop=info&redirects=1&format=json&formatversion=2&titles="));
            Assert.That(info, Does.Not.Contain("parse"));
            Assert.That(_infoTitles.Single(), Is.EqualTo(new[] { "Equipe T01", "Equipe T02", "Equipe T03", "Equipe T04" }));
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
            Assert.That(f.Codes["t03"].State, Is.EqualTo(TeamCodeEntry.Verified));
            Assert.That(f.Codes["t03"].VerifiedLocalDay, Is.EqualTo("2026-12-14"));
            Assert.That(f.Codes["t03"].VerifiedAt, Is.EqualTo("2026-12-14T10:00:02Z"), "vérifié 2 s après le rendu");
            Assert.That(f.Codes.Keys.OrderBy(k => k).ToArray(), Is.EqualTo(new[] { "t01", "t03", "t04" }));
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
            // 2 s avant l'expandtemplates (après --pages), 2 s avant la vérification prop=info (après l'expandtemplates).
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2) }));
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
            Assert.That(_infoTitles.Single().Count, Is.EqualTo(50));
            Assert.That(first.output, Does.Contain("Plafond de 50").And.Contain("10 restent"));
            Assert.That(ReadCodes().Codes.Count, Is.EqualTo(50));
            Assert.That(ReadCodes().Codes.ContainsKey("c51"), Is.False);

            var second = await Run(new[] { "--teamcodes", "Grande" });
            Assert.That(second.code, Is.EqualTo(0));
            Assert.That(_forms[1]["text"].Split('\n').Select(l => l.Split('\t')[0]), Is.EqualTo(Enumerable.Range(51, 10).Select(i => "c" + i)));
            // 30 s depuis l'expandtemplates de la première exécution, dont 2 s déjà écoulées avant sa vérification prop=info.
            Assert.That(_clock.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(28), TimeSpan.FromSeconds(2) }));
            Assert.That(ReadCodes().Codes.Count, Is.EqualTo(60));
            Assert.That(ReadCodes().Codes.Values.All(e => e.IsVerified), Is.True);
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
            Assert.That(_handler.Requests.Count, Is.EqualTo(2), "rendu puis vérification");
            _handler.Respond = _ => throw new InvalidOperationException("aucune requête attendue");
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0));
            Assert.That(output, Does.Contain("Rien à demander"));
            Assert.That(_handler.Requests.Count, Is.EqualTo(2));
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
        public async Task MissingSubpageSendsNothingAtAllAndExitsOne()
        {
            Cache(Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=#Absente", 4)
                + "{{TeamOpponent|zz}}"),
                Fixtures.Page("Mini/Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _)));
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("sous-page manquante : Mini/Absente").And.Contain("Rien n'est envoyé"));
            Assert.That(_handler.Requests, Is.Empty, "ni expandtemplates ni prop=info tant qu'une page manque");
            Assert.That(File.Exists(Path.Combine(CacheDir, TeamCodeCache.FileName)), Is.False);
        }

        [Test]
        public async Task MissingMainPageSendsNothing()
        {
            var (code, output, _) = await Run(new[] { "--teamcodes", "Rien" });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("page du tournoi absente"));
            Assert.That(_handler.Requests, Is.Empty);
        }

        // ---------- vérification d'existence (I1) ----------

        [Test]
        public async Task MissingPageMakesTheCodeUnresolvedWithAWrittenReason()
        {
            MiniTournament();
            _info = titles => InfoJson(titles.Select(t => (t, t == "Equipe T02" ? "missing" : "exists", (string)null)));
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0));
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes.ContainsKey("t02"), Is.False);
            Assert.That(f.Unresolved["t02"].Reason, Does.Contain("page manquante : Equipe T02"));
            Assert.That(output, Does.Contain("t02 : non résolu (vérification : page manquante"));
            Assert.That(f.Codes.Keys.OrderBy(k => k).ToArray(), Is.EqualTo(new[] { "t01", "t03", "t04" }));
        }

        [Test]
        public async Task RedirectIsFollowedAndTheRenderedTitleIsKept()
        {
            MiniTournament();
            _info = titles => InfoJson(titles.Select(t => t == "Equipe T03" ? (t, "redirect", "Equipe Trois") : (t, "exists", (string)null)));
            await Run(new[] { "--teamcodes", "Mini" });
            TeamCodeEntry e = ReadCodes().Codes["t03"];
            Assert.That(e.Page, Is.EqualTo("Equipe Trois"));
            Assert.That(e.RedirectedFrom, Is.EqualTo("Equipe T03"));
            Assert.That(e.IsVerified, Is.True);
            Assert.That(ReadCodes().Codes["t01"].RedirectedFrom, Is.Null);
        }

        [TestCase("invalid")]
        [TestCase("ns:10")]
        public async Task InvalidTitleOrOtherNamespaceMakesTheCodeUnresolved(string kind)
        {
            MiniTournament();
            _info = titles => InfoJson(titles.Select(t => (t, t == "Equipe T01" ? kind : "exists", (string)null)));
            await Run(new[] { "--teamcodes", "Mini" });
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes.ContainsKey("t01"), Is.False);
            Assert.That(f.Unresolved["t01"].Reason, Does.Contain("vérification"));
        }

        [Test]
        public async Task PageAbsentFromTheInfoAnswerStaysUnresolved()
        {
            MiniTournament();
            _info = titles => InfoJson(titles.Where(t => t != "Equipe T04").Select(t => (t, "exists", (string)null)));
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(ReadCodes().Unresolved["t04"].Reason, Does.Contain("absente de la réponse"));
        }

        [Test]
        public async Task CachedButUnverifiedCodesOnlySendTheInfoRequest()
        {
            MiniTournament();
            var file = new TeamCodeFile();
            foreach (string c in new[] { "t01", "t02", "t03", "t04" })
                file.Codes[c] = new TeamCodeEntry { Page = "Equipe " + c.ToUpperInvariant(), RetrievedLocalDay = "2026-12-14", RetrievedAt = "2026-12-14T09:00:00Z" };
            new TeamCodeCache(CacheDir).Save(file);
            var (code, output, _) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(0));
            Assert.That(_forms, Is.Empty, "aucun expandtemplates");
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
            Assert.That(_handler.Requests[0].Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(output, Does.Contain("résolus non vérifiés : 4"));
            Assert.That(ReadCodes().Codes.Values.All(e => e.IsVerified && e.RetrievedAt == "2026-12-14T09:00:00Z"), Is.True, "le rendu d'origine est gardé");
        }

        [TestCase("{}")]
        [TestCase("{\"query\":{}}")]
        [TestCase("{\"query\":{\"pages\":[1]}}")]
        [TestCase("{\"query\":{\"pages\":[{\"title\":\"Equipe T01\"}]}}")]
        [TestCase("{\"continue\":{\"x\":1},\"query\":{\"pages\":[]}}")]
        [TestCase("{\"error\":{\"code\":\"x\"}}")]
        [TestCase("pas du json")]
        public async Task UnexpectedInfoAnswerExitsOneAndKeepsTheRenderedCodesUnverified(string body)
        {
            MiniTournament();
            _info = _ => body;
            var (code, _, error) = await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(code, Is.EqualTo(1), error);
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes.Count, Is.EqualTo(4));
            Assert.That(f.Codes.Values.Any(e => e.IsVerified), Is.False);
        }

        [Test]
        public async Task InfoRequestIsCappedAtFiftyTitlesAndTheRestIsAskedNextTime()
        {
            var sb = new StringBuilder("{{Infobox league|name=Grande}}\n");
            for (int i = 1; i <= 60; i++) sb.Append("{{TeamOpponent|c").Append(i.ToString("00")).Append("}}\n");
            Cache(Fixtures.Page("Grande", sb.ToString()));
            _render = c => "[[Equipe " + c.ToUpperInvariant() + "]]";
            await Run(new[] { "--teamcodes", "Grande" });
            Assert.That(_infoTitles.Single().Count, Is.EqualTo(50));
            _clock.Now += TimeSpan.FromSeconds(60);
            var second = await Run(new[] { "--teamcodes", "Grande" });
            Assert.That(second.code, Is.EqualTo(0));
            Assert.That(_infoTitles.Count, Is.EqualTo(2), "vérification des 10 derniers codes rendus");
            Assert.That(_infoTitles[1].Count, Is.EqualTo(10));
            Assert.That(ReadCodes().Codes.Values.All(e => e.IsVerified), Is.True);
        }

        // ---------- --refresh-codes (m6) ----------

        [Test]
        public async Task RefreshCodesRendersAndVerifiesEverythingAgain()
        {
            MiniTournament();
            await Run(new[] { "--teamcodes", "Mini" });
            _render = c => "[[Equipe " + c.ToUpperInvariant() + " Bis]]";
            _clock.Now += TimeSpan.FromSeconds(60);
            var (code, _, error) = await Run(new[] { "--teamcodes", "Mini", "--refresh-codes" });
            Assert.That(code, Is.EqualTo(0), error);
            Assert.That(_forms.Count, Is.EqualTo(2));
            Assert.That(_forms[1]["text"].Split('\n').Length, Is.EqualTo(4));
            TeamCodeFile f = ReadCodes();
            Assert.That(f.Codes["t01"].Page, Is.EqualTo("Equipe T01 Bis"));
            Assert.That(f.Codes.Values.All(e => e.IsVerified), Is.True);
        }

        [Test]
        public async Task RefreshCodesIsRefusedWithoutTeamcodes()
        {
            Assert.That((await Run(new[] { "--results", "Mini", "--refresh-codes" })).code, Is.EqualTo(2));
            Assert.That((await Run(new[] { "--refresh-codes" })).code, Is.EqualTo(2));
            Assert.That(_handler.Requests, Is.Empty);
        }

        // ---------- cadence : état illisible (m8) ----------

        [Test]
        public async Task UnreadableExpandCadenceStateMeansAFullThirtySecondWait()
        {
            MiniTournament();
            File.WriteAllText(Path.Combine(CacheDir, PageCache.ExpandCadenceFileName), "pas une date");
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_clock.Delays.First(), Is.EqualTo(TimeSpan.FromSeconds(30)));
        }

        // ---------- la casse du code côté collecteur (m1) ----------

        [Test]
        public async Task CollectorLowercasesCodesLikeTheMatchReader()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _)
                .Replace("{{TeamOpponent|t01}}", "{{TeamOpponent| T01 }}");
            Cache(Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)), Fixtures.Page("Mini/Finale", bracket));
            await Run(new[] { "--teamcodes", "Mini" });
            Assert.That(_forms.Single()["text"], Does.StartWith("t01\t{{Team|t01}}\n"));
            Assert.That(ReadCodes().Codes.Keys.OrderBy(k => k).ToArray(), Is.EqualTo(new[] { "t01", "t02", "t03", "t04" }));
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
            foreach (PageRecord p in pages)
            {
                p.RetrievedLocalDay ??= "2026-12-14";
                cache.Write(p);
            }
        }

        private static TeamCodeEntry Ok(string page, string day = "2026-12-14") =>
            new TeamCodeEntry { Page = page, RetrievedLocalDay = day, RetrievedAt = day + "T10:00:00Z", State = TeamCodeEntry.Verified, VerifiedLocalDay = day, VerifiedAt = day + "T10:05:00Z" };

        private void WriteCodes(PageRecord[] pages, string alias, string real, params string[] unresolved)
        {
            var file = new TeamCodeFile();
            foreach (string c in TeamCodeCollector.Collect(pages))
            {
                if (unresolved.Contains(c)) { file.Unresolved[c] = new TeamCodeMiss { Reason = "pas de lien", RetrievedLocalDay = "2026-12-14", RetrievedAt = "2026-12-14T10:00:00Z" }; continue; }
                string page = c == alias ? "Equipe " + real.ToUpperInvariant() : "Equipe " + c.ToUpperInvariant();
                file.Codes[c] = Ok(page);
            }
            new TeamCodeCache(CacheDir).Save(file);
        }

        [Test]
        public void AliasesAreMergedUpToACompleteRankingByTeamPage()
        {
            PageRecord[] pages = MajorWithAlias(out string alias, out string real);
            CacheAll(pages);

            var without = Run("--results", "Major/2030");
            Assert.That(without.code, Is.EqualTo(1), "sans cache de codes, code 1");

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
        public void WithoutTheCodeCacheTheRangesAreShownByCodeButTheExitIsOne()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            CacheAll(new[] { Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)), Fixtures.Page("Mini/Finale", bracket) });
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1), "m5 : sans cache de codes, code 1");
            Assert.That(output, Does.Contain("   1 : t01").And.Contain("   3-4 : t03, t04").And.Contain("Codes non résolus : lancer --teamcodes"));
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

        // ---------- I1, I2, I3, m1 à m4 ----------

        private PageRecord[] Mini(string bracket, string day = "2026-12-14") => new[]
        {
            Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4), day),
            Fixtures.Page("Mini/Finale", bracket, day)
        };

        private void MiniCodes(Action<TeamCodeFile> edit = null)
        {
            var f = new TeamCodeFile();
            f.Codes["t01"] = Ok("Equipe Un"); f.Codes["t02"] = Ok("Equipe Deux"); f.Codes["t03"] = Ok("Equipe Trois"); f.Codes["t04"] = Ok("Equipe Quatre");
            edit?.Invoke(f);
            new TeamCodeCache(CacheDir).Save(f);
        }

        private static string MiniBracket() => Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);

        [Test]
        public void AnUnverifiedCodeBlocksLikeAnUnresolvedOne()
        {
            CacheAll(Mini(MiniBracket()));
            MiniCodes(f => f.Codes["t02"].State = TeamCodeEntry.Unverified);
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("code d'équipe non vérifié : t02").And.Contain("lance --teamcodes"));
            Assert.That(output, Does.Not.Contain("   1 : "));
        }

        [Test]
        public void AFileFromBeforeTheVerificationHasNoStateAndEverythingBlocks()
        {
            CacheAll(Mini(MiniBracket()));
            File.WriteAllText(Path.Combine(CacheDir, TeamCodeCache.FileName),
                "{\"source\":\"x\",\"codes\":{\"t01\":{\"page\":\"Equipe Un\",\"retrievedLocalDay\":\"2026-12-14\",\"retrievedAt\":\"2026-12-14T10:00:00Z\"},"
                + "\"t02\":{\"page\":\"Equipe Deux\"},\"t03\":{\"page\":\"Equipe Trois\"},\"t04\":{\"page\":\"Equipe Quatre\"}},\"unresolved\":{}}");
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("code d'équipe non vérifié : t01"));
        }

        [TestCase("[[t01]]")]
        [TestCase("{{lc:T01}}")]
        public void ACodeTheCollectorCannotNormaliseBlocksTheRanking(string odd)
        {
            CacheAll(Mini(MiniBracket().Replace("{{TeamOpponent|t01}}", "{{TeamOpponent|" + odd + "}}")));
            MiniCodes(f => f.Codes.Remove("t01"));
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1), output);
            Assert.That(output, Does.Not.Contain("   1 : "));
            Assert.That(output, Does.Contain("code d'équipe illisible, refusé"));
        }

        [Test]
        public void CaseAndSpacesOfACodeAreNormalisedTheSameWayEverywhere()
        {
            CacheAll(Mini(MiniBracket().Replace("{{TeamOpponent|t01}}", "{{TeamOpponent| T01 }}")));
            MiniCodes();
            var (code, output, error) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(output, Does.Contain("   1 : Equipe Un"));
        }

        [Test]
        public void TeamCodeRulesAreOneFunction()
        {
            Assert.That(TeamCodeRules.Normalize("  VIT "), Is.EqualTo("vit"));
            foreach (string bad in new[] { "[[x]]", "{{x}}", "a|b", "a\tb", "a\nb", "a]" })
            {
                Assert.That(TeamCodeRules.Normalize(bad), Is.Null, bad);
                Assert.That(TeamCodeRules.IsRejected(bad), Is.True, bad);
            }
            Assert.That(TeamCodeRules.IsRejected("  "), Is.False);
            Assert.That(MatchReader.TeamCode("{{TeamOpponent|{{lc:X}}}}"), Is.Null);
            Assert.That(MatchReader.TeamCode("{{TeamOpponent| VIT }}"), Is.EqualTo("vit"));
        }

        [Test]
        public void PostconditionRefusesATeamThatIsNotAVerifiedPage()
        {
            var result = new TournamentResults();
            result.Placements.Add(new Placement { Team = "Equipe Un", From = 1, To = 1 });
            result.Placements.Add(new Placement { Team = "t02", From = 2, To = 2 });
            var codes = new TeamCodeFile();
            codes.Codes["t01"] = Ok("Equipe Un");
            codes.Codes["t03"] = new TeamCodeEntry { Page = "t02" }; // non vérifiée : ne compte pas
            TournamentResultsReader.EnsureTeamsAreVerifiedPages(result, codes);
            Assert.That(result.Issues.Single(), Does.Contain("« t02 »").And.Contain("pas une page"));
            Assert.That(result.Placements, Is.Empty);
            Assert.That(result.Complete, Is.False);
        }

        [Test]
        public void PostconditionAcceptsVerifiedPages()
        {
            var result = new TournamentResults();
            result.Placements.Add(new Placement { Team = "Equipe Un", From = 1, To = 1 });
            var codes = new TeamCodeFile();
            codes.Codes["t01"] = Ok("Equipe Un");
            TournamentResultsReader.EnsureTeamsAreVerifiedPages(result, codes);
            Assert.That(result.Issues, Is.Empty);
            Assert.That(result.Placements.Count, Is.EqualTo(1));
        }

        [Test]
        public void CodesReadOnAnotherDayThanThePagesBlockAndTheDaysAreShown()
        {
            CacheAll(Mini(MiniBracket(), "2026-12-14"));
            var f = new TeamCodeFile();
            foreach (var kv in new[] { ("t01", "Equipe Un"), ("t02", "Equipe Deux"), ("t03", "Equipe Trois"), ("t04", "Equipe Quatre") })
                f.Codes[kv.Item1] = Ok(kv.Item2, "2026-12-15");
            new TeamCodeCache(CacheDir).Save(f);
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1), "même sévérité que les pages : un constat bloquant");
            Assert.That(output, Does.Contain("Codes lus : codes d'équipe rendus : consulté le 2026-12-15"));
            Assert.That(output, Does.Contain("Codes lus : codes d'équipe vérifiés : consulté le 2026-12-15"));
            Assert.That(output, Does.Contain("pages lues des jours différents").And.Contain("codes d'équipe vérifiés : 2026-12-15"));
        }

        [Test]
        public void CodesAndPagesOfTheSameDayGiveNoFindingAndTheDayIsShown()
        {
            CacheAll(Mini(MiniBracket(), "2026-12-14"));
            MiniCodes();
            var (code, output, error) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(0), error + output);
            Assert.That(output, Does.Contain("Codes lus : codes d'équipe rendus : consulté le 2026-12-14"));
            Assert.That(output, Does.Not.Contain("jours différents"));
        }

        [Test]
        public void AnUnresolvedCodeOfTheFirstPhaseBlocksWithItsOwnFinding()
        {
            PageRecord[] pages = MajorWithAlias(out string alias, out string real);
            CacheAll(pages);
            WriteCodes(pages, alias, real, unresolved: "t16"); // t16 n'est que dans la phase 1 (éliminée)
            var (code, output, _) = Run("--results", "Major/2030");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("code d'équipe non résolu : t16 (pas de lien)"));
        }

        [Test]
        public void ATableThatListsTheSameTeamTwiceIsAFinding()
        {
            PageRecord[] pages = MajorWithAlias(out string alias, out string real);
            // team2 prend le code de team1 : la table liste deux fois la même équipe.
            string swiss = pages[1].Wikitext;
            int i1 = swiss.IndexOf("|team1=", StringComparison.Ordinal);
            string first = swiss.Substring(i1 + 7, 3);
            int i2 = swiss.IndexOf("|team2=", StringComparison.Ordinal);
            pages[1].Wikitext = swiss.Substring(0, i2 + 7) + first + swiss.Substring(i2 + 10);
            CacheAll(pages);
            WriteCodes(pages, alias, real);
            var (code, output, _) = Run("--results", "Major/2030");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("équipe listée deux fois dans le tableau suisse"));
        }

        [Test]
        public void TwoAliasesOfOneTeamInTheTableAreReportedAsListedTwice()
        {
            PageRecord[] pages = MajorWithAlias(out _, out _);
            CacheAll(pages);
            var f = new TeamCodeFile();
            foreach (string c in TeamCodeCollector.Collect(pages)) f.Codes[c] = Ok(c == "t02" ? "Equipe T01" : "Equipe " + c.ToUpperInvariant());
            new TeamCodeCache(CacheDir).Save(f);
            var (code, output, _) = Run("--results", "Major/2030");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Equipe T01"));
        }

        [TestCase("{\"codes\":{\"T01\":{\"page\":\"Equipe Un\"}},\"unresolved\":{}}", "non normalisé")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"[[Equipe Un]]\"}},\"unresolved\":{}}", "page illisible")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"Template:Team\"}},\"unresolved\":{}}", "page illisible")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"/Roster\"}},\"unresolved\":{}}", "page illisible")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"equipe un\"}},\"unresolved\":{}}", "page illisible")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"Equipe Un\",\"state\":\"maybe\"}},\"unresolved\":{}}", "état inconnu")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"Equipe Un\",\"state\":null}},\"unresolved\":{}}", "état inconnu")]
        [TestCase("{\"codes\":{\"t01\":{\"page\":\"Equipe Un\",\"state\":\"verified\"}},\"unresolved\":{}}", "sans jour")]
        [TestCase("{\"codes\":{},\"unresolved\":{\"T01\":{\"reason\":\"x\"}}}", "non résolu non normalisé")]
        [TestCase("{\"codes\":{},\"unresolved\":{\"t01\":null}}", "incomplet")]
        public void InvalidValuesInTheCodeFileGiveAFindingAndCodeOne(string body, string part)
        {
            CacheAll(Mini(MiniBracket()));
            Directory.CreateDirectory(CacheDir);
            File.WriteAllText(Path.Combine(CacheDir, TeamCodeCache.FileName), body);
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("cache de codes d'équipe").And.Contain(part));
        }

        private TeamCodeFile ReadFile()
        {
            Assert.That(new TeamCodeCache(CacheDir).TryLoad(out TeamCodeFile f, out _), Is.True);
            return f;
        }
    }
}
