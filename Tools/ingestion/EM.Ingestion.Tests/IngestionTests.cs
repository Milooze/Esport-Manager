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
    internal sealed class FakeClock : IClock
    {
        public DateTimeOffset Now = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        public List<TimeSpan> Delays = new List<TimeSpan>();
        public TimeSpan LocalOffset = TimeSpan.FromHours(1);
        public DateTimeOffset UtcNow => Now;
        public DateTimeOffset LocalNow => Now.ToOffset(LocalOffset);

        public Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken)
        {
            Delays.Add(duration);
            Now += duration;
            return Task.CompletedTask;
        }
    }

    internal sealed class FakeHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests = new List<HttpRequestMessage>();
        public List<DateTimeOffset> Times = new List<DateTimeOffset>();
        public Func<HttpRequestMessage, HttpResponseMessage> Respond;
        public FakeClock Clock;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Respond == null) throw new InvalidOperationException("Aucune réponse factice prévue : un test ne doit jamais ouvrir de connexion.");
            Requests.Add(request);
            Times.Add(Clock.UtcNow);
            return Task.FromResult(Respond(request));
        }
    }

    /// <summary>Garde-fou : le proxy par défaut pointe vers une adresse morte, donc aucun test n'atteint un vrai serveur par oubli.</summary>
    [SetUpFixture]
    public class NoNetworkGuard
    {
        [OneTimeSetUp]
        public void DeadProxy() => HttpClient.DefaultProxy = new WebProxy("http://127.0.0.1:9");
    }

    [TestFixture]
    public class IngestionTests
    {
        private const string Contact = "contact-de-test";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;
        private int _handlerCreations;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-ingestion-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère de racine\n");
            _clock = new FakeClock();
            _handler = new FakeHandler { Clock = _clock, Respond = r => Json(Pages(("Alpha", 11, 101, "{{Infobox player|id=a}}\n{{Foo}}"))) };
            _handlerCreations = 0;
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_root, true); } catch (IOException) { }
        }

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private static string Pages(params (string title, long pageId, long rev, string text)[] pages)
        {
            var list = pages.Select(p => new Dictionary<string, object>
            {
                ["pageid"] = p.pageId, ["ns"] = 0, ["title"] = p.title,
                ["revisions"] = new[] { new Dictionary<string, object>
                {
                    ["revid"] = p.rev, ["parentid"] = 1, ["timestamp"] = "2026-01-02T03:04:05Z",
                    ["slots"] = new Dictionary<string, object> { ["main"] = new Dictionary<string, object>
                        { ["contentmodel"] = "wikitext", ["contentformat"] = "text/x-wiki", ["content"] = p.text } }
                } }
            }).ToList<object>();
            return JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["batchcomplete"] = true,
                ["query"] = new Dictionary<string, object> { ["pages"] = list }
            });
        }

        private async Task<(int code, string output, string error)> Run(string[] args, string contact = Contact)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, name => name == ContactProvider.VariableName ? contact : null,
                () => { _handlerCreations++; return _handler; }, _clock, () => _root, o, e, CancellationToken.None);
            return (code, o.ToString(), e.ToString());
        }

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");

        [Test]
        public async Task UserAgentIsExact()
        {
            var r = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(0, r.code, r.error);
            Assert.AreEqual("EsportManager/0.1 (contact-de-test)", _handler.Requests[0].Headers.UserAgent.ToString());
        }

        [Test]
        public void DefaultHandlerRequestsGzip()
        {
            var handler = (SocketsHttpHandler)LiquipediaClient.CreateDefaultHandler();
            Assert.IsTrue(handler.AutomaticDecompression.HasFlag(DecompressionMethods.GZip));
        }

        [Test]
        public async Task QueryParametersAreCorrectAndNeverParse()
        {
            await Run(new[] { "--pages", "Alpha" });
            Uri uri = _handler.Requests[0].RequestUri;
            Assert.AreEqual("liquipedia.net", uri.Host);
            Assert.AreEqual("/counterstrike/api.php", uri.AbsolutePath);
            StringAssert.Contains("action=query", uri.Query);
            StringAssert.Contains("prop=revisions", uri.Query);
            StringAssert.Contains("rvslots=main", uri.Query);
            StringAssert.Contains("formatversion=2", uri.Query);
            StringAssert.Contains("format=json", uri.Query);
            StringAssert.DoesNotContain("action=parse", uri.Query);
            StringAssert.DoesNotContain("parse", uri.AbsolutePath);
            Assert.AreEqual(HttpMethod.Get, _handler.Requests[0].Method);
        }

        [Test]
        public async Task SeveralTitlesShareOneRequest()
        {
            _handler.Respond = r => Json(Pages(("Alpha", 1, 10, "{{A}}"), ("Beta", 2, 20, "{{B}}"), ("Gamma", 3, 30, "{{C}}")));
            var r1 = await Run(new[] { "--pages", "Alpha|Beta|Gamma" });
            Assert.AreEqual(0, r1.code, r1.error);
            Assert.AreEqual(1, _handler.Requests.Count);
            Assert.AreEqual(1, _handlerCreations);
            Assert.AreEqual(3, Directory.GetFiles(CacheDir, "*.json").Length);
        }

        [Test]
        public async Task ThrottleWaitsTwoSecondsBetweenRequests()
        {
            var throttle = new RequestThrottle(_clock);
            await throttle.WaitTurnAsync(CancellationToken.None);
            DateTimeOffset first = _clock.Now;
            await throttle.WaitTurnAsync(CancellationToken.None);
            Assert.GreaterOrEqual((_clock.Now - first).TotalSeconds, 2);
            _clock.Now += TimeSpan.FromSeconds(5);
            int before = _clock.Delays.Count;
            await throttle.WaitTurnAsync(CancellationToken.None);
            Assert.AreEqual(before, _clock.Delays.Count, "pas d'attente superflue");
        }

        [Test]
        public async Task ClientSpacesRequestsByTwoSeconds()
        {
            var cache = new PageCache(CacheDir);
            using var client = new LiquipediaClient(_handler, Contact, _clock, cache);
            await client.FetchAsync(new[] { "Alpha" }, CancellationToken.None);
            await client.FetchAsync(new[] { "Beta" }, CancellationToken.None);
            Assert.AreEqual(2, _handler.Times.Count);
            Assert.GreaterOrEqual((_handler.Times[1] - _handler.Times[0]).TotalSeconds, 2);
        }

        [Test]
        public async Task CachedPageIsNotRequestedAgain()
        {
            await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, _handler.Requests.Count);
            var r = await Run(new[] { "--pages", "alpha" });
            Assert.AreEqual(0, r.code, r.error);
            Assert.AreEqual(1, _handler.Requests.Count);
            StringAssert.Contains("cache", r.output);
            StringAssert.Contains("Infobox player", r.output);
        }

        [Test]
        public async Task RefusesWithoutVariableAndNeverPrintsValue()
        {
            foreach (string value in new[] { null, "", "   " })
            {
                var r = await Run(new[] { "--pages", "Alpha" }, value);
                Assert.AreEqual(2, r.code);
                StringAssert.Contains(ContactProvider.VariableName, r.error);
            }
            Assert.AreEqual(0, _handler.Requests.Count);
            Assert.AreEqual(0, _handlerCreations);
        }

        [Test]
        public async Task ControlCharactersInContactAreRefused()
        {
            var r = await Run(new[] { "--pages", "Alpha" }, "a\r\nX-Evil: 1");
            Assert.AreEqual(2, r.code);
            StringAssert.DoesNotContain("X-Evil", r.error);
        }

        [Test]
        public async Task ContactAppearsNowhereInOutputsOrCache()
        {
            string secret = "contact-secret-xyz";
            var r = await Run(new[] { "--pages", "Alpha" }, secret);
            StringAssert.DoesNotContain(secret, r.output);
            StringAssert.DoesNotContain(secret, r.error);
            foreach (string f in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
                StringAssert.DoesNotContain(secret, File.ReadAllText(f));
            _handler.Respond = x => Json("{}", HttpStatusCode.TooManyRequests);
            var bad = await Run(new[] { "--pages", "Zeta" }, secret);
            StringAssert.DoesNotContain(secret, bad.output + bad.error);
        }

        [TestCase(HttpStatusCode.TooManyRequests)]
        [TestCase(HttpStatusCode.InternalServerError)]
        [TestCase(HttpStatusCode.ServiceUnavailable)]
        public async Task TooManyRequestsAndServerErrorsStopWithoutRetry(HttpStatusCode code)
        {
            _handler.Respond = r => Json("{}", code);
            var r1 = await Run(new[] { "--pages", "Alpha|Beta" });
            Assert.AreEqual(1, r1.code);
            Assert.AreEqual(1, _handler.Requests.Count);
            Assert.AreEqual(0, _clock.Delays.Count);
            Assert.IsFalse(Directory.Exists(CacheDir) && Directory.GetFiles(CacheDir, "*.json").Length > 0);
        }

        [Test]
        public async Task MissingPageIsReportedAndNotCached()
        {
            _handler.Respond = r => Json("{\"batchcomplete\":true,\"query\":{\"pages\":[{\"title\":\"Nope\",\"missing\":true}]}}");
            var r1 = await Run(new[] { "--pages", "Nope" });
            Assert.AreEqual(0, r1.code, r1.error);
            StringAssert.Contains("manquante", r1.output);
            Assert.IsFalse(Directory.Exists(CacheDir) && Directory.GetFiles(CacheDir, "*.json").Any(f => Path.GetFileName(f) != PageCache.MissingFileName), "aucune fiche de page");
            Assert.IsTrue(File.Exists(Path.Combine(CacheDir, PageCache.MissingFileName)), "le cache négatif note la page");
        }

        [Test]
        public async Task RedirectIsFlagged()
        {
            _handler.Respond = r => Json(Pages(("Old", 5, 50, "#REDIRECT [[New]]")));
            var r1 = await Run(new[] { "--pages", "Old" });
            Assert.AreEqual(0, r1.code, r1.error);
            StringAssert.Contains("REDIRECTION", r1.output);
        }

        [Test]
        public async Task NormalizedTitleIsMatched()
        {
            _handler.Respond = r => Json("{\"query\":{\"normalized\":[{\"from\":\"team liquid\",\"to\":\"Team liquid\"}],\"pages\":[" +
                JsonSerializer.Serialize(JsonDocument.Parse(Pages(("Team liquid", 7, 70, "{{Infobox team}}"))).RootElement.GetProperty("query").GetProperty("pages")[0]) + "]}}");
            var r1 = await Run(new[] { "--pages", "team liquid" });
            Assert.AreEqual(0, r1.code, r1.error);
            StringAssert.Contains("Infobox team", r1.output);
        }

        [Test]
        public async Task ApiErrorStops()
        {
            _handler.Respond = r => Json("{\"error\":{\"code\":\"maxlag\",\"info\":\"x\"}}");
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r1.code);
        }

        [Test]
        public async Task MoreThanThreeTitlesAreRefused()
        {
            var r = await Run(new[] { "--pages", "A|B|C|D" });
            Assert.AreEqual(2, r.code);
            Assert.AreEqual(0, _handler.Requests.Count);
        }

        [Test]
        public async Task PermalinkAndCacheRecord()
        {
            _handler.Respond = r => Json(Pages(("Team Liquid", 9, 4242, "{{Infobox team}}")));
            var r1 = await Run(new[] { "--pages", "Team Liquid" });
            StringAssert.Contains("index.php?title=Team_Liquid&oldid=4242", r1.output);
            string file = Directory.GetFiles(CacheDir, "*.json").Single();
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            JsonElement root = doc.RootElement;
            Assert.AreEqual("Team Liquid", root.GetProperty("title").GetString());
            Assert.AreEqual(9, root.GetProperty("pageId").GetInt64());
            Assert.AreEqual(4242, root.GetProperty("revisionId").GetInt64());
            Assert.AreEqual("2026-12-14T10:00:00Z", root.GetProperty("retrievedAt").GetString());
            Assert.AreEqual("{{Infobox team}}", root.GetProperty("wikitext").GetString());
            byte[] bytes = File.ReadAllBytes(file);
            Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "pas de BOM");
            Assert.IsFalse(File.ReadAllText(file).Contains("\r"), "LF");
        }

        [TestCase("Team Liquid")]
        [TestCase("../../etc/passwd")]
        [TestCase("A:B*C?\"<>|")]
        [TestCase("CON")]
        [TestCase("Élite/Équipe")]
        public void FileNamesAreSafe(string title)
        {
            string name = PageCache.FileNameFor(title);
            Assert.AreEqual(name, Path.GetFileName(name));
            Assert.IsTrue(name.All(c => char.IsAsciiLetterOrDigit(c) || "-_~(),.".Contains(c)), name);
            Assert.LessOrEqual(name.Length, 100);
            Assert.IsFalse(name.StartsWith("."));
        }

        [Test]
        public void FileNamesDifferByCaseAndAreStable()
        {
            Assert.AreNotEqual(PageCache.FileNameFor("Foo bar").ToLowerInvariant(), PageCache.FileNameFor("Foo Bar").ToLowerInvariant());
            Assert.AreEqual(PageCache.FileNameFor("foo_bar"), PageCache.FileNameFor("Foo bar"));
        }

        [Test]
        public void TopLevelTemplatesIgnoreNestedAndComments()
        {
            var names = WikitextTemplates.TopLevelNames("{{Infobox player\n|a={{Flag|fr}}\n}}\n<!-- {{Hidden}} -->\n{{Box|start}}{{Box|end}}");
            CollectionAssert.AreEqual(new[] { "Infobox player", "Box", "Box" }, names);
        }

        [Test]
        public async Task HelpIsInFrenchAndNeedsNoVariable()
        {
            var r = await Run(new[] { "--help" }, null);
            Assert.AreEqual(0, r.code);
            StringAssert.Contains("Usage", r.output);
            StringAssert.Contains("Cadence", r.output);
        }

        [Test]
        public void CacheDirectoryIsIgnoredByGit()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "PROMPT_MAITRE.md"))) dir = Path.GetDirectoryName(dir);
            Assert.NotNull(dir);
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("git", "check-ignore -q Data/_cache/liquipedia/x.json")
                {
                    WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                using var process = System.Diagnostics.Process.Start(psi);
                process.WaitForExit(20000);
                if (process.ExitCode == 0) return;
                if (process.ExitCode == 1) Assert.Fail("git check-ignore : le chemin du cache n'est pas ignoré");
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // git absent : repli sur une ligne exacte du .gitignore.
            }
            Assert.Contains("/Data/_cache/", File.ReadAllLines(Path.Combine(dir, ".gitignore")).Select(l => l.Trim()).ToList());
        }
    }
}
