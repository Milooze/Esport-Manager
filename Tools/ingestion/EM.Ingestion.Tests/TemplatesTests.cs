using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace EM.Ingestion.Tests
{
    [TestFixture]
    public class TemplatesTests
    {
        private const string Contact = "contact-de-test";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;

        private const string Good =
            "{\"batchcomplete\":true,\"query\":{\"pages\":[{\"pageid\":5,\"ns\":0,\"title\":\"Match:X\",\"templates\":[" +
            "{\"ns\":10,\"title\":\"Template:Match\"},{\"ns\":10,\"title\":\"Template:TeamCard\"},{\"ns\":10,\"title\":\"Template:Flag\"},{\"ns\":10,\"title\":\"Template:teamtemplate/x\"}]}]}}";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-tpl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère de racine\n");
            _clock = new FakeClock();
            _handler = new FakeHandler { Clock = _clock, Respond = r => Json(Good) };
        }

        [TearDown]
        public void TearDown() { try { Directory.Delete(_root, true); } catch (IOException) { } }

        private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
            new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private async Task<(int code, string output, string error)> Run(params string[] args)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, n => n == ContactProvider.VariableName ? Contact : null,
                () => _handler, _clock, () => _root, o, e, CancellationToken.None);
            return (code, o.ToString(), e.ToString());
        }

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");

        private string[] TemplateFiles => Directory.Exists(CacheDir) ? Directory.GetFiles(CacheDir, "templates~*.json") : new string[0];

        [Test]
        public async Task QueryParametersAreExactAndNeverParse()
        {
            var r = await Run("--templates", "Match:X");
            Assert.AreEqual(0, r.code, r.error);
            Assert.AreEqual(1, _handler.Requests.Count);
            string url = _handler.Requests[0].RequestUri.AbsoluteUri;
            StringAssert.StartsWith("https://liquipedia.net/counterstrike/api.php?", url);
            foreach (string part in new[] { "action=query", "prop=templates", "tlnamespace=10", "tllimit=max", "format=json", "formatversion=2", "titles=Match%3AX" })
                StringAssert.Contains(part, url);
            StringAssert.DoesNotContain("action=parse", url);
            StringAssert.DoesNotContain("prop=revisions", url);
            Assert.AreEqual("EsportManager/0.1 (contact-de-test)", _handler.Requests[0].Headers.UserAgent.ToString());
            Assert.AreEqual(HttpMethod.Get, _handler.Requests[0].Method);
        }

        [Test]
        public async Task OutputCountsTeamTemplatesAndSamplesOthers()
        {
            var r = await Run("--templates", "Match:X");
            StringAssert.Contains("Nombre de modèles : 4", r.output);
            StringAssert.Contains("« Team » (2) : Template:TeamCard, Template:teamtemplate/x", r.output);
            StringAssert.Contains("(2 sur 2) : Template:Match, Template:Flag", r.output);
            Assert.AreEqual(1, TemplateFiles.Length);
        }

        [Test]
        public async Task CachedListIsNotRequestedAgain()
        {
            await Run("--templates", "Match:X");
            var r2 = await Run("--templates", "Match:X");
            Assert.AreEqual(0, r2.code, r2.error);
            Assert.AreEqual(1, _handler.Requests.Count);
            StringAssert.Contains("cache (aucune requête)", r2.output);
            StringAssert.Contains("Nombre de modèles : 4", r2.output);
        }

        [Test]
        public async Task CadenceIsKeptAcrossRuns()
        {
            await Run("--templates", "Match:X");
            await Run("--templates", "Match:Y");
            Assert.AreEqual(2, _handler.Requests.Count);
            Assert.GreaterOrEqual((_handler.Times[1] - _handler.Times[0]).TotalSeconds, 2.0);
            Assert.IsTrue(File.Exists(Path.Combine(CacheDir, PageCache.CadenceFileName)));
        }

        [Test]
        public async Task ContinueGivesCodeOneAndCachesNothing()
        {
            _handler.Respond = r => Json("{\"continue\":{\"tlcontinue\":\"5|10|Foo\",\"continue\":\"||\"},\"query\":{\"pages\":[{\"pageid\":5,\"title\":\"Match:X\",\"templates\":[{\"ns\":10,\"title\":\"Template:A\"}]}]}}");
            var r = await Run("--templates", "Match:X");
            Assert.AreEqual(1, r.code);
            StringAssert.Contains("incomplète", r.error);
            Assert.AreEqual(1, _handler.Requests.Count, "pas de seconde requête");
            Assert.AreEqual(0, TemplateFiles.Length);
        }

        [Test]
        public async Task MissingPageIsReportedWithCodeZeroAndNoCache()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[{\"title\":\"Nope\",\"missing\":true}]}}");
            var r = await Run("--templates", "Nope");
            Assert.AreEqual(0, r.code, r.error);
            StringAssert.Contains("page manquante", r.output);
            Assert.AreEqual(0, TemplateFiles.Length);
        }

        [Test]
        public async Task PageWithoutTemplatesGivesEmptyList()
        {
            _handler.Respond = r => Json("{\"query\":{\"pages\":[{\"pageid\":9,\"ns\":0,\"title\":\"Empty\"}]}}");
            var r = await Run("--templates", "Empty");
            Assert.AreEqual(0, r.code, r.error);
            StringAssert.Contains("Nombre de modèles : 0", r.output);
        }

        [TestCase("{\"query\":{\"pages\":[1,2]}}", TestName = "T1_PagesNotObjects")]
        [TestCase("{\"query\":{\"pages\":[{\"pageid\":1,\"title\":\"A\",\"templates\":{}}]}}", TestName = "T2_TemplatesNotArray")]
        [TestCase("{\"query\":{\"pages\":[{\"pageid\":1,\"title\":\"A\",\"templates\":[5]}]}}", TestName = "T3_TemplateNotObject")]
        [TestCase("{\"query\":{\"pages\":[{\"pageid\":1,\"title\":\"A\",\"templates\":[{\"title\":3}]}]}}", TestName = "T4_TemplateTitleNotString")]
        [TestCase("{\"query\":{\"pages\":[{\"pageid\":1,\"title\":7}]}}", TestName = "T5_TitleNotString")]
        [TestCase("{\"query\":[]}", TestName = "T6_QueryNotObject")]
        [TestCase("{\"query\":{\"pages\":{}}}", TestName = "T7_PagesNotArray")]
        [TestCase("<html>Bot check</html>", TestName = "T8_Html")]
        [TestCase("[]", TestName = "T9_ArrayRoot")]
        [TestCase("{\"error\":\"oops\"}", TestName = "T10_ErrorString")]
        [TestCase("", TestName = "T11_Empty")]
        public async Task UnexpectedShapeGivesCodeOneWithoutException(string body)
        {
            _handler.Respond = r => Json(body);
            var r = await Run("--templates", "A");
            Assert.AreEqual(1, r.code, r.output + r.error);
            StringAssert.DoesNotContain("Exception", r.error);
            Assert.AreEqual(0, TemplateFiles.Length);
        }

        [TestCase(429)]
        [TestCase(503)]
        public async Task StopsOnRateLimitOrServerError(int status)
        {
            _handler.Respond = r => Json("{}", (HttpStatusCode)status);
            var r = await Run("--templates", "A");
            Assert.AreEqual(1, r.code);
            StringAssert.Contains(status.ToString(), r.error);
            Assert.AreEqual(1, _handler.Requests.Count);
        }

        [Test]
        public async Task LockHeldStopsBeforeAnyRequest()
        {
            Directory.CreateDirectory(CacheDir);
            using var held = new FileStream(Path.Combine(CacheDir, PageCache.LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var r = await Run("--templates", "A");
            Assert.AreEqual(1, r.code);
            Assert.AreEqual(0, _handler.Requests.Count);
        }

        [Test]
        public async Task MissingContactRefusesToStart()
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--templates", "A" }, n => null, () => _handler, _clock, () => _root, o, e, CancellationToken.None);
            Assert.AreEqual(2, code);
            Assert.AreEqual(0, _handler.Requests.Count);
        }

        [Test]
        public async Task ArgumentsAreChecked()
        {
            Assert.AreEqual(2, (await Run("--templates")).code);
            Assert.AreEqual(2, (await Run("--templates", "  ")).code);
            Assert.AreEqual(2, (await Run("--templates", "A|B")).code);
            Assert.AreEqual(2, (await Run("--templates", "A", "--pages", "B")).code);
            Assert.AreEqual(0, _handler.Requests.Count);
        }

        [Test]
        public async Task ContactIsNeverInOutputsOrCache()
        {
            var r = await Run("--templates", "Match:X");
            StringAssert.DoesNotContain(Contact, r.output + r.error);
            foreach (string file in Directory.GetFiles(CacheDir, "*", SearchOption.AllDirectories))
                StringAssert.DoesNotContain(Contact, File.ReadAllText(file), file);
        }

        [Test]
        public async Task NormalizedTitleIsFoundInCacheUnderRequestedName()
        {
            _handler.Respond = r => Json("{\"query\":{\"normalized\":[{\"from\":\"match:x\",\"to\":\"Match:x\"}],\"pages\":[{\"pageid\":5,\"title\":\"Match:x\",\"templates\":[{\"ns\":10,\"title\":\"Template:A\"}]}]}}");
            await Run("--templates", "match:x");
            var r2 = await Run("--templates", "match:x");
            Assert.AreEqual(0, r2.code, r2.error);
            Assert.AreEqual(1, _handler.Requests.Count);
        }

        [Test]
        public async Task PageCacheFilesAreNotConfusedWithTemplateLists()
        {
            await Run("--templates", "Match:X");
            Assert.IsNull(new PageCache(CacheDir).TryRead("Match:X"));
            Assert.NotNull(new PageCache(CacheDir).TryReadTemplates("Match:X"));
        }

        [Test]
        public async Task HelpMentionsTemplates()
        {
            var r = await Run("--help");
            StringAssert.Contains("--templates", r.output);
        }
    }
}
