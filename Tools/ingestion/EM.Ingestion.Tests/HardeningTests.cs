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
    /// <summary>Flux en mémoire pour lire ce que le gestionnaire réel écrit sur le fil, sans aucun socket.</summary>
    internal sealed class MemoryDuplex : Stream
    {
        public readonly MemoryStream Written = new MemoryStream();
        private readonly MemoryStream _response;
        public MemoryDuplex(string response) { _response = new MemoryStream(Encoding.ASCII.GetBytes(response)); }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => _response.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => Written.Write(buffer, offset, count);
    }

    /// <summary>Réécrit https vers http pour que le gestionnaire réel n'ouvre pas de TLS sur le flux en mémoire.</summary>
    internal sealed class HttpRewriteHandler : DelegatingHandler
    {
        public HttpRewriteHandler(HttpMessageHandler inner) : base(inner) { }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.RequestUri = new UriBuilder(request.RequestUri) { Scheme = "http", Port = 80 }.Uri;
            return base.SendAsync(request, cancellationToken);
        }
    }

    [TestFixture]
    public class HardeningTests
    {
        private const string Secret = "contact-secret-xyz";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-hard-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère de racine\n");
            _clock = new FakeClock();
            _handler = new FakeHandler { Clock = _clock };
        }

        [TearDown]
        public void TearDown() { try { Directory.Delete(_root, true); } catch (IOException) { } }

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private static string Page(string title, long pageId, long rev, string text) =>
            "{\"pageid\":" + pageId + ",\"ns\":0,\"title\":" + JsonSerializer.Serialize(title) +
            ",\"revisions\":[{\"revid\":" + rev + ",\"timestamp\":\"2026-01-02T03:04:05Z\",\"slots\":{\"main\":{\"content\":" + JsonSerializer.Serialize(text) + "}}}]}";

        private async Task<(int code, string output, string error)> Run(string[] args, string contact = Secret)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, n => n == ContactProvider.VariableName ? contact : null,
                () => _handler, _clock, () => _root, o, e, CancellationToken.None);
            return (code, o.ToString(), e.ToString());
        }

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");
        private int JsonFiles => Directory.Exists(CacheDir) ? Directory.GetFiles(CacheDir, "*.json").Length : 0;

        // --- I1 : réponses de forme inattendue et erreurs d'écriture ---

        [TestCase("{\"query\":{\"pages\":[1,2]}}", TestName = "P06_PagesNotObjects")]
        [TestCase("{\"query\":{\"pages\":[{\"title\":\"Alpha\",\"pageid\":\"12\",\"revisions\":[]}]}}", TestName = "P07_PageIdString")]
        [TestCase("{\"query\":{\"normalized\":[\"x\"],\"pages\":[]}}", TestName = "P08_NormalizedNotObjects")]
        [TestCase("{\"query\":{\"normalized\":[{\"from\":1,\"to\":2}],\"pages\":[]}}", TestName = "P09_NormalizedNotStrings")]
        [TestCase("{\"query\":{\"pages\":[{\"title\":\"Alpha\",\"pageid\":1,\"revisions\":[5]}]}}", TestName = "P10_RevisionNotObject")]
        [TestCase("{\"query\":{\"pages\":[{\"title\":\"Alpha\",\"pageid\":1,\"revisions\":[{\"revid\":2,\"slots\":[]}]}]}}", TestName = "P11_SlotsArray")]
        [TestCase("{\"query\":{\"pages\":[{\"title\":\"Alpha\",\"pageid\":1,\"revisions\":[{\"revid\":2,\"slots\":{\"main\":\"x\"}}]}]}}", TestName = "P12_MainString")]
        [TestCase("{\"query\":[]}", TestName = "P12b_QueryNotObject")]
        [TestCase("<html><body>Bot check</body></html>", TestName = "P13_HtmlBody")]
        [TestCase("", TestName = "P14_EmptyBody")]
        [TestCase("[]", TestName = "P15_ArrayRoot")]
        [TestCase("{\"error\":\"oops\"}", TestName = "P16_ErrorString")]
        public async Task UnexpectedJsonStopsCleanly(string body)
        {
            _handler.Respond = r => Json(body);
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.IsTrue(r1.code == 1 || r1.output.Contains("illisible") || r1.output.Contains("absente"), "arrêt propre ou page signalée : " + r1.code + r1.output + r1.error);
            StringAssert.DoesNotContain("Exception", r1.error);
            Assert.AreEqual(0, JsonFiles, "rien en cache");
        }

        [Test]
        public async Task P24_CachePathOccupiedByDirectoryStopsCleanly()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            Directory.CreateDirectory(new PageCache(CacheDir).PathFor("Alpha"));
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r1.code, r1.error);
            StringAssert.Contains("cache", r1.error);
            StringAssert.DoesNotContain(Secret, r1.output + r1.error);
        }

        [Test]
        public async Task UnexpectedExceptionGivesCodeOneWithoutValues()
        {
            _handler.Respond = r => throw new InvalidOperationException("détail avec " + r.Headers.UserAgent);
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r1.code);
            StringAssert.Contains("InvalidOperationException", r1.error);
            StringAssert.DoesNotContain(Secret, r1.output + r1.error);
        }

        // --- I2, m4, m5 : cache ---

        [Test]
        public async Task P03_NamespaceNormalizationIsNotRefetched()
        {
            _handler.Respond = r => Json("{\"query\":{\"normalized\":[{\"from\":\"category:foo\",\"to\":\"Category:Foo\"}],\"pages\":[" + Page("Category:Foo", 1, 10, "{{A}}") + "]}}");
            var r1 = await Run(new[] { "--pages", "category:foo" });
            Assert.AreEqual(0, r1.code, r1.error);
            var r2 = await Run(new[] { "--pages", "category:foo" });
            Assert.AreEqual(0, r2.code, r2.error);
            Assert.AreEqual(1, _handler.Requests.Count, "titre normalisé redemandé");
            StringAssert.Contains("cache (aucune requête)", r2.output);
        }

        [Test]
        public async Task P04_FragmentNormalizationIsNotRefetched()
        {
            _handler.Respond = r => Json("{\"query\":{\"normalized\":[{\"from\":\"Foo#bar\",\"to\":\"Foo\"}],\"pages\":[" + Page("Foo", 1, 10, "{{A}}") + "]}}");
            await Run(new[] { "--pages", "Foo#bar" });
            await Run(new[] { "--pages", "Foo#bar" });
            Assert.AreEqual(1, _handler.Requests.Count);
            var direct = await Run(new[] { "--pages", "Foo" });
            Assert.AreEqual(0, direct.code, direct.error);
            Assert.AreEqual(1, _handler.Requests.Count, "la fiche principale reste servie");
        }

        [Test]
        public async Task P22_CorruptedCacheIsSignalledThenReplaced()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            Directory.CreateDirectory(CacheDir);
            string path = new PageCache(CacheDir).PathFor("Alpha");
            foreach (string junk in new[] { "{not json", "", "null", "{\"title\":\"Alpha\",\"revisionId\":0,\"wikitext\":\"x\"}",
                "{\"title\":\"Alpha\",\"revisionId\":5,\"wikitext\":\"\"}", "{\"revisionId\":\"abc\"}" })
            {
                File.WriteAllText(path, junk);
                int before = _handler.Requests.Count;
                var r1 = await Run(new[] { "--pages", "Alpha" });
                Assert.AreEqual(0, r1.code, junk + r1.error);
                Assert.AreEqual(before + 1, _handler.Requests.Count, junk);
                StringAssert.Contains("Cache illisible", r1.error, junk);
                StringAssert.Contains("\"revisionId\": 10", File.ReadAllText(path));
            }
        }

        [Test]
        public async Task P22b_IncompleteCacheRecordIsNeverServed()
        {
            var cache = new PageCache(CacheDir);
            Directory.CreateDirectory(CacheDir);
            File.WriteAllText(cache.PathFor("Alpha"), "{\"title\":\"Alpha\",\"revisionId\":0,\"wikitext\":\"x\"}");
            Assert.IsNull(cache.TryRead("Alpha"));
            File.WriteAllText(cache.PathFor("Alpha"), "{\"title\":\"Alpha\",\"revisionId\":3,\"wikitext\":\"\"}");
            Assert.IsNull(cache.TryRead("Alpha"));
            File.WriteAllText(cache.PathFor("Alpha"), "{\"title\":\"Alpha\",\"revisionId\":3,\"wikitext\":\"{{A}}\"}");
            Assert.IsNotNull(cache.TryRead("Alpha"));
        }

        [Test]
        public async Task P23_CacheRecordForAnotherTitleIsNotServed()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            Directory.CreateDirectory(CacheDir);
            string path = new PageCache(CacheDir).PathFor("Alpha");
            File.WriteAllText(path, "{\"title\":\"Zulu\",\"pageId\":9,\"revisionId\":99,\"wikitext\":\"{{Z}}\",\"permalink\":\"x\"}");
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, _handler.Requests.Count, "fiche d'un autre titre servie");
            StringAssert.Contains("titre différent", r1.error);
        }

        // --- m1, m2 : contact et racine ---

        [TestCase("Jos\u00e9 <jose@exemple.invalid>")]
        [TestCase("qz\u007f9k")]
        [TestCase("qz\t9k")]
        public async Task NonAsciiOrControlContactIsRefusedWithoutEcho(string contact)
        {
            var r1 = await Run(new[] { "--pages", "Alpha" }, contact);
            Assert.AreEqual(2, r1.code);
            StringAssert.DoesNotContain(contact, r1.output + r1.error);
            StringAssert.DoesNotContain("jose", r1.output + r1.error);
            Assert.AreEqual(0, _handler.Requests.Count);
        }

        [Test]
        public async Task P20_LongContactRefusedWithoutEcho()
        {
            string c = "x" + new string('y', 250) + Secret;
            var r1 = await Run(new[] { "--pages", "Alpha" }, c);
            Assert.AreEqual(2, r1.code);
            StringAssert.DoesNotContain(Secret, r1.output + r1.error);
            Assert.AreEqual(0, _handler.Requests.Count);
        }

        [Test]
        public async Task P25_RootWithoutMarkerIsRefused()
        {
            string bare = Path.Combine(_root, "autre");
            Directory.CreateDirectory(bare);
            var r1 = await Run(new[] { "--pages", "Alpha", "--root", bare });
            Assert.AreEqual(2, r1.code);
            StringAssert.Contains("PROMPT_MAITRE.md", r1.error);
            Assert.IsFalse(Directory.Exists(Path.Combine(bare, "Data")));
        }

        // --- Fuite du contact ---

        [TestCase(301)]
        [TestCase(403)]
        [TestCase(404)]
        [TestCase(429)]
        [TestCase(500)]
        [TestCase(502)]
        [TestCase(503)]
        public async Task P18_HttpErrorsStopOnceAndNeverLeak(int status)
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[]}}", (HttpStatusCode)status);
            var r1 = await Run(new[] { "--pages", "Alpha|Beta" });
            Assert.AreEqual(1, r1.code);
            Assert.AreEqual(1, _handler.Requests.Count);
            Assert.AreEqual(0, _clock.Delays.Count);
            StringAssert.DoesNotContain(Secret, r1.output + r1.error);
            StringAssert.DoesNotContain("EsportManager", r1.output + r1.error);
        }

        [Test]
        public async Task P19_NetworkFailureAndTimeoutNeverLeak()
        {
            _handler.Respond = r => throw new HttpRequestException("boom " + r.Headers.UserAgent);
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r1.code);
            StringAssert.DoesNotContain(Secret, r1.output + r1.error);

            _handler.Respond = r => throw new TaskCanceledException("timeout " + r.Headers.UserAgent);
            var r2 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r2.code);
            StringAssert.DoesNotContain(Secret, r2.output + r2.error);
        }

        [Test]
        public async Task TooManyRequestsShowsRetryAfter()
        {
            _handler.Respond = r =>
            {
                var response = Json("{}", HttpStatusCode.TooManyRequests);
                response.Headers.TryAddWithoutValidation("Retry-After", "120");
                return response;
            };
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r1.code);
            StringAssert.Contains("Retry-After : 120", r1.error);
        }

        // --- m3 : réponse incomplète ---

        [Test]
        public async Task P17_ContinueIsAnIncompleteResponse()
        {
            _handler.Respond = r => Json("{\"continue\":{\"rvcontinue\":\"2|20\",\"continue\":\"||\"},\"query\":{\"pages\":[" +
                Page("Alpha", 1, 10, "{{A}}") + ",{\"pageid\":2,\"ns\":0,\"title\":\"Beta\"}]}}");
            var r1 = await Run(new[] { "--pages", "Alpha|Beta" });
            Assert.AreEqual(1, r1.code);
            StringAssert.Contains("incomplète", r1.error);
            Assert.AreEqual(0, JsonFiles);
        }

        [Test]
        public async Task WarningsAreSignalledWithoutStopping()
        {
            _handler.Respond = r => Json("{\"warnings\":{\"main\":{\"warnings\":\"x\"}},\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(0, r1.code, r1.error);
            StringAssert.Contains("Avertissement", r1.error);
        }

        // --- m7 : jour local de consultation ---

        [Test]
        public async Task LocalDayOfConsultationIsKeptBesideUtcInstant()
        {
            _clock.Now = new DateTimeOffset(2026, 12, 14, 23, 30, 0, TimeSpan.Zero);
            _clock.LocalOffset = TimeSpan.FromHours(2);
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            var r1 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(0, r1.code, r1.error);
            StringAssert.Contains("consulté le 2026-12-15", r1.output);
            string file = Directory.GetFiles(CacheDir, "*.json").Single();
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            Assert.AreEqual("2026-12-14T23:30:00Z", doc.RootElement.GetProperty("retrievedAt").GetString());
            Assert.AreEqual("2026-12-15", doc.RootElement.GetProperty("retrievedLocalDay").GetString());
            var r2 = await Run(new[] { "--pages", "Alpha" });
            StringAssert.Contains("consulté le 2026-12-15", r2.output);
        }

        // --- Cadence ---

        [Test]
        public async Task P26_ThreeRequestsInOneClientAreEachTwoSecondsApart()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            using var client = new LiquipediaClient(_handler, "contact-de-test", _clock, new PageCache(CacheDir));
            await client.FetchAsync(new[] { "A1" }, CancellationToken.None);
            await client.FetchAsync(new[] { "A2" }, CancellationToken.None);
            await client.FetchAsync(new[] { "A3" }, CancellationToken.None);
            await client.FetchAsync(new[] { "A4" }, CancellationToken.None);
            Assert.AreEqual(4, _handler.Times.Count);
            for (int i = 1; i < 4; i++)
                Assert.GreaterOrEqual((_handler.Times[i] - _handler.Times[i - 1]).TotalSeconds, 2, "écart " + i);
        }

        [Test]
        public async Task P27_TwoRunsBackToBackAreSpacedByTheStateFile()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            await Run(new[] { "--pages", "Alpha" });
            await Run(new[] { "--pages", "Beta" });
            Assert.AreEqual(2, _handler.Times.Count);
            Assert.GreaterOrEqual((_handler.Times[1] - _handler.Times[0]).TotalSeconds, 2, "aucune cadence entre deux exécutions");
            Assert.IsTrue(File.Exists(Path.Combine(CacheDir, PageCache.CadenceFileName)));
            StringAssert.DoesNotContain(Secret, File.ReadAllText(Path.Combine(CacheDir, PageCache.CadenceFileName)));
        }

        [Test]
        public async Task OldStateFileCausesNoWaitAndFutureStateIsClamped()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            Directory.CreateDirectory(CacheDir);
            string state = Path.Combine(CacheDir, PageCache.CadenceFileName);
            File.WriteAllText(state, _clock.Now.AddSeconds(-30).UtcDateTime.ToString("O") + "\n");
            await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(0, _clock.Delays.Count);

            File.WriteAllText(state, _clock.Now.AddHours(1).UtcDateTime.ToString("O") + "\n");
            await Run(new[] { "--pages", "Beta" });
            Assert.AreEqual(1, _clock.Delays.Count);
            Assert.LessOrEqual(_clock.Delays[0].TotalSeconds, 2);

            File.WriteAllText(state, "pas une date");
            var r = await Run(new[] { "--pages", "Gamma" });
            Assert.AreEqual(0, r.code, r.error);
        }

        [Test]
        public async Task SecondInstanceIsRefusedWhileTheLockIsHeld()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[" + Page("Alpha", 1, 10, "{{A}}") + "]}}");
            Directory.CreateDirectory(CacheDir);
            using (var held = new FileStream(Path.Combine(CacheDir, PageCache.LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                var r1 = await Run(new[] { "--pages", "Alpha" });
                Assert.AreEqual(1, r1.code);
                StringAssert.Contains("autre exécution", r1.error);
                Assert.AreEqual(0, _handler.Requests.Count);
            }
            var r2 = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(0, r2.code, r2.error);
            var r3 = await Run(new[] { "--pages", "Beta" });
            Assert.AreEqual(0, r3.code, "le verrou est rendu à la fin de l'exécution");
        }

        // --- Entrées réelles : gestionnaire de Program, redirections ---

        [Test]
        public void P28_DefaultHandlerSettings()
        {
            var h = (SocketsHttpHandler)Cli.DefaultHandlerFactory();
            Assert.IsFalse(h.AllowAutoRedirect, "redirection suivie hors cadence");
            Assert.IsTrue(h.AutomaticDecompression.HasFlag(DecompressionMethods.GZip));
        }

        [Test]
        public async Task ProgramFactoryWritesGzipAndExactUserAgentOnTheWire()
        {
            var factoryHandler = Cli.DefaultHandlerFactory();
            Assert.IsInstanceOf<SocketsHttpHandler>(factoryHandler);
            var real = (SocketsHttpHandler)factoryHandler;
            string body = "{\"query\":{\"pages\":[]}}";
            var stream = new MemoryDuplex("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n" + body);
            real.UseProxy = false;
            real.ConnectCallback = (ctx, ct) => new ValueTask<Stream>(stream);
            using var client = new LiquipediaClient(new HttpRewriteHandler(real), "contact-de-test", _clock, new PageCache(CacheDir));
            await client.FetchAsync(new[] { "Alpha" }, CancellationToken.None);
            string wire = Encoding.ASCII.GetString(stream.Written.ToArray());
            StringAssert.Contains("User-Agent: EsportManager/0.1 (contact-de-test)\r\n", wire);
            StringAssert.Contains("Accept-Encoding: gzip, deflate", wire);
            StringAssert.Contains("/counterstrike/api.php?action=query", wire);
        }

        [Test]
        public async Task RedirectResponseIsNotFollowed()
        {
            var stream = new MemoryDuplex("HTTP/1.1 302 Found\r\nLocation: http://em-test.invalid/elsewhere\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            var real = (SocketsHttpHandler)Cli.DefaultHandlerFactory();
            real.UseProxy = false;
            int connections = 0;
            real.ConnectCallback = (ctx, ct) => { connections++; return new ValueTask<Stream>(stream); };
            using var client = new LiquipediaClient(new HttpRewriteHandler(real), "contact-de-test", _clock, new PageCache(CacheDir));
            Assert.ThrowsAsync<IngestionException>(async () => await client.FetchAsync(new[] { "Alpha" }, CancellationToken.None));
            Assert.AreEqual(1, client.RequestCount);
            Assert.AreEqual(1, connections);
        }

        [Test]
        public async Task FakeHandlerWithoutResponseRefusesToConnect()
        {
            var r = await Run(new[] { "--pages", "Alpha" });
            Assert.AreEqual(1, r.code);
            Assert.AreEqual(0, _handler.Requests.Count);
        }
    }
}
