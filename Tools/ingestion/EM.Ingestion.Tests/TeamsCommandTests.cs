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
    /// <summary>--teams (ADR-046) : faux serveur, racine fictive, aucun réseau.</summary>
    [TestFixture]
    public class TeamsCommandTests
    {
        private const string Contact = "contact-factice";
        private const string Main = "Grande Coupe Fictive";
        private ImportWorld _w;
        private FakeClock _clock;
        private FakeHandler _handler;
        private Dictionary<string, (long rev, string text)> _wiki;
        private readonly List<List<string>> _light = new List<List<string>>();
        private readonly List<List<string>> _content = new List<List<string>>();
        private int _failOnContentCall = -1;
        private int _contentCalls;

        [SetUp]
        public void SetUp()
        {
            _w = new ImportWorld();
            _clock = new FakeClock();
            _wiki = new Dictionary<string, (long, string)>(StringComparer.Ordinal);
            _light.Clear();
            _content.Clear();
            _failOnContentCall = -1;
            _contentCalls = 0;
            _handler = new FakeHandler { Clock = _clock, Respond = Respond };
        }

        [TearDown]
        public void TearDown() => _w.Dispose();

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private HttpResponseMessage Respond(HttpRequestMessage r)
        {
            var q = new Dictionary<string, string>();
            foreach (string part in r.RequestUri.Query.TrimStart('?').Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0) q[Uri.UnescapeDataString(part.Substring(0, eq))] = Uri.UnescapeDataString(part.Substring(eq + 1));
            }

            var titles = q["titles"].Split('|').ToList();
            bool withContent = q["rvprop"].Contains("content");
            (withContent ? _content : _light).Add(titles);
            if (withContent && ++_contentCalls == _failOnContentCall) return Json("{}", (HttpStatusCode)429);
            var pages = new List<object>();
            var redirects = new List<object>();
            foreach (string t0 in titles)
            {
                string t = t0;
                if (q.ContainsKey("redirects") && _wiki.TryGetValue(t, out var rw) && rw.text.StartsWith("#REDIRECT [[", StringComparison.Ordinal))
                {
                    string to = rw.text.Substring("#REDIRECT [[".Length).TrimEnd(']', ' ');
                    redirects.Add(new Dictionary<string, object> { ["from"] = t, ["to"] = to });
                    _wiki.TryAdd(to, (3, "Texte de la cible"));
                    t = to;
                }

                if (!_wiki.TryGetValue(t, out var w)) { pages.Add(new Dictionary<string, object> { ["ns"] = 0, ["title"] = t, ["missing"] = true }); continue; }
                var rev = new Dictionary<string, object> { ["revid"] = w.rev, ["parentid"] = 1, ["timestamp"] = "2026-01-02T03:04:05Z" };
                if (withContent) rev["slots"] = new Dictionary<string, object> { ["main"] = new Dictionary<string, object> { ["contentmodel"] = "wikitext", ["content"] = w.text } };
                pages.Add(new Dictionary<string, object> { ["pageid"] = 1, ["ns"] = 0, ["title"] = t, ["revisions"] = new[] { rev } });
            }

            var query = new Dictionary<string, object> { ["pages"] = pages };
            if (redirects.Count > 0) query["redirects"] = redirects;
            return Json(JsonSerializer.Serialize(new Dictionary<string, object> { ["batchcomplete"] = true, ["query"] = query }));
        }

        private async Task<(int code, string output, string error)> Run(string contact = Contact)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--teams", Main, "--root", _w.Root }, n => n == ContactProvider.VariableName ? contact : null,
                () => _handler, _clock, () => _w.Root, o, e, CancellationToken.None);
            TestContext.Out.WriteLine(code + "\n" + o + e);
            Assert.That(o.ToString() + e, Does.Not.Contain(Contact));
            return (code, o.ToString(), e.ToString());
        }

        private static string Name(int i) => "Equipe " + i.ToString("00");

        /// <summary>Tournoi fictif de n équipes (codes t01…), pages de tournoi en cache, aucune page d'équipe en cache.</summary>
        private void Prepare(int n, int cachedTeams = 0, string cachedDay = null)
        {
            var codes = Enumerable.Range(1, n).Select(i => "t" + i.ToString("00")).ToList();
            string main = Fixtures.MainPage("1", "|tournament1=#Finale", n).Replace("{{Infobox league|name=Coupe fictive|team_number=" + n + "}}", ImportWorld.LeagueBox());
            _w.Put(Main, main);
            _w.Put(Main + "/Finale", Fixtures.Bracket(codes, out _));
            _w.WriteCodes(codes.Select((c, i) => (c, Name(i + 1))).ToArray());
            for (int i = 1; i <= n; i++)
            {
                _wiki[Name(i)] = (7, ImportWorld.TeamBox(Name(i)));
                if (i <= cachedTeams) _w.Put(Name(i), ImportWorld.TeamBox(Name(i)), cachedDay ?? _w.Day);
            }
        }

        [Test]
        public async Task SixtyFourMissingPagesGoInTwoContentRequestsOfAtMost50()
        {
            Prepare(64);
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(0), r.output + r.error);
            Assert.That(_content.Select(c => c.Count).ToList(), Is.EqualTo(new[] { 50, 14 }));
            Assert.That(_light, Is.Empty);
            Assert.That(_w.Cache.TryRead(Name(64)).ConsultedLocalDay, Is.EqualTo("2026-12-14"));
        }

        [Test]
        public async Task PagesAlreadyConsultedTodayAreNotAskedAgain()
        {
            Prepare(64, cachedTeams: 14);
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(0), r.output + r.error);
            Assert.That(_content.Select(c => c.Count).ToList(), Is.EqualTo(new[] { 50 }));
            Assert.That(_content.SelectMany(x => x), Does.Not.Contain(Name(1)));
            Assert.That(r.output, Does.Contain("à jour : 14"));
        }

        [Test]
        public async Task NothingToDoSendsNoRequest()
        {
            Prepare(8, cachedTeams: 8);
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(0));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task RequestsRespectTheTwoSecondCadence()
        {
            Prepare(64);
            await Run();
            Assert.That(_handler.Requests.Count, Is.EqualTo(2));
            Assert.That(_handler.Times[1] - _handler.Times[0], Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(2)));
            Assert.That(_handler.Requests[0].Headers.UserAgent.ToString(), Is.EqualTo("EsportManager/0.1 (" + Contact + ")"));
            Assert.That(_handler.Requests[0].RequestUri.ToString(), Does.Not.Contain("action=parse"));
        }

        [Test]
        public async Task A429StopsAfterTheFirstBatchWithCode1()
        {
            Prepare(64);
            _failOnContentCall = 2;
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_handler.Requests.Count, Is.EqualTo(2), "aucune nouvelle tentative");
        }

        [Test]
        public async Task A5xxStopsWithCode1()
        {
            Prepare(8);
            _handler.Respond = _ => Json("{}", HttpStatusCode.ServiceUnavailable);
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task AnUnverifiedCodeSendsNothing()
        {
            Prepare(4);
            new TeamCodeCache(_w.CacheDir).TryLoad(out TeamCodeFile file, out _);
            file.Codes["t02"].State = TeamCodeEntry.Unverified;
            new TeamCodeCache(_w.CacheDir).Save(file);
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(r.output, Does.Contain("t02"));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task AMissingTournamentSubPageSendsNothing()
        {
            Prepare(4);
            File.Delete(_w.Cache.PathFor(Main + "/Finale"));
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task NoCodeCacheSendsNothing()
        {
            Prepare(4);
            File.Delete(Path.Combine(_w.CacheDir, TeamCodeCache.FileName));
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task AMissingContactIsRefusedBeforeAnyRequest()
        {
            Prepare(4);
            var r = await Run(contact: null);
            Assert.That(r.code, Is.EqualTo(2));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task AnOlderPageWithTheSameRevisionIsOnlyVerifiedByALightRequest()
        {
            Prepare(4, cachedTeams: 4, cachedDay: "2026-12-13");
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(0), r.output + r.error);
            Assert.That(_light.Count, Is.EqualTo(1));
            Assert.That(_content, Is.Empty, "aucune relecture de contenu");
            PageRecord rec = _w.Cache.TryRead(Name(1));
            Assert.That(rec.VerifiedLocalDay, Is.EqualTo("2026-12-14"));
            Assert.That(rec.RetrievedLocalDay, Is.EqualTo("2026-12-13"));
        }

        [Test]
        public async Task OnlyAChangedRevisionIsReadAgain()
        {
            Prepare(4, cachedTeams: 4, cachedDay: "2026-12-13");
            _wiki[Name(2)] = (9, ImportWorld.TeamBox("Nouveau nom"));
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(0), r.output + r.error);
            Assert.That(_content.Single(), Is.EqualTo(new[] { Name(2) }));
            Assert.That(_w.Cache.TryRead(Name(2)).RevisionId, Is.EqualTo(9));
        }

        [Test]
        public async Task AMissingTeamPageIsNotedAndTheRunFails()
        {
            Prepare(4);
            _wiki.Remove(Name(3));
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_w.Cache.MissingDay(Name(3)), Is.EqualTo("2026-12-14"));
        }

        [Test]
        public async Task ARenamedPageSinceLastTimeIsReportedNotFollowed()
        {
            Prepare(4, cachedTeams: 4, cachedDay: "2026-12-13");
            _wiki[Name(1)] = (11, "#REDIRECT [[Autre Page]]");
            var r = await Run();
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(_w.Cache.TryRead(Name(1)).Wikitext, Does.Contain("Infobox team"), "la fiche du cache reste telle quelle");
        }

        [Test]
        public async Task FichesAlreadyInDataAreRevalidatedToo()
        {
            // import d'abord, puis le jour suivant : les pages (équipes et tournoi) passent par une seule requête légère
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            foreach (string t in ImportWorld.Teams.Concat(new[] { ImportWorld.Main }))
            {
                PageRecord rec = _w.Cache.TryRead(t);
                rec.RetrievedLocalDay = "2026-12-13";
                _w.Cache.Write(rec);
                _wiki[t] = (7, rec.Wikitext);
            }

            var o = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--teams", ImportWorld.Main, "--root", _w.Root }, n => n == ContactProvider.VariableName ? Contact : null,
                () => _handler, _clock, () => _w.Root, o, new StringWriter(), CancellationToken.None);
            Assert.That(code, Is.EqualTo(0), o.ToString());
            Assert.That(_light.Count, Is.EqualTo(1));
            CollectionAssert.AreEquivalent(ImportWorld.Teams.Concat(new[] { ImportWorld.Main }), _light.Single());
        }

        [Test]
        public async Task TheFichesOfDataAreRevalidatedButNotTheOldSubPagesOfThePreparedTournament()
        {
            // Q9 puis QA 21 (A-m4) : les fiches de Data/ lues un autre jour sont revérifiées ; les sous-pages que cite la fiche du
            // tournoi préparé ne le sont pas (sa nouvelle lecture les remplace, --refresh vérifie ses pages actuelles), comme à l'import.
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            foreach (string t in ImportWorld.Teams.Concat(new[] { ImportWorld.Main, ImportWorld.Phase }))
            {
                PageRecord rec = _w.Cache.TryRead(t);
                rec.RetrievedLocalDay = "2026-12-13";
                _w.Cache.Write(rec);
                _wiki[t] = (7, rec.Wikitext);
            }

            var o = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--teams", ImportWorld.Main, "--root", _w.Root }, n => n == ContactProvider.VariableName ? Contact : null,
                () => _handler, _clock, () => _w.Root, o, new StringWriter(), CancellationToken.None);
            Assert.That(code, Is.EqualTo(0), o.ToString());
            Assert.That(_light.Count, Is.EqualTo(1));
            Assert.That(_light.Single(), Does.Not.Contain(ImportWorld.Phase), "ancienne source du tournoi préparé : remplacée par sa nouvelle lecture");
            CollectionAssert.AreEquivalent(ImportWorld.Teams.Concat(new[] { ImportWorld.Main }), _light.Single());
        }

        [Test]
        public async Task TeamsAndPagesOptionsExcludeEachOther()
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--teams", Main, "--pages", "A", "--root", _w.Root }, n => Contact, () => _handler, _clock, () => _w.Root, o, e, CancellationToken.None);
            Assert.That(code, Is.EqualTo(2));
            Assert.That(_handler.Requests, Is.Empty);
        }
    }
}
