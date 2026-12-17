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
    /// <summary>
    /// Relecture QA 17 de --refresh : les 22 sondes de la revue reprises comme tests, inversées là où le constat est corrigé
    /// (P03, P03b, P05, P07, P10, P13, P16, plus P06b et P17), et les gardes que huit mutations avaient laissées vivantes.
    /// Faux serveur (redirections, titres normalisés, « continue »), horloge factice, titres fictifs, aucun réseau.
    /// </summary>
    [TestFixture]
    public class RefreshQa17Tests
    {
        private const string Contact = "contact-de-test";
        private const string Today = "2026-12-14";
        private const string Yesterday = "2026-12-13";
        private string _root;
        private FakeClock _clock;
        private FakeHandler _handler;
        private Dictionary<string, (long rev, string text)> _wiki;
        private List<string> _light;
        private List<string> _content;
        private Func<HttpRequestMessage, bool, HttpResponseMessage> _override;
        private Func<string, string> _normalize;
        private bool _continueOnLight;
        private int _contentCalls;
        private int _continueOnContentCall = -1;

        private string CacheDir => Path.Combine(_root, "Data", "_cache", "liquipedia");
        private string MissingFile => Path.Combine(CacheDir, PageCache.MissingFileName);

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-qa17-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère\n");
            _clock = new FakeClock();
            _wiki = new Dictionary<string, (long, string)>(StringComparer.Ordinal);
            _light = new List<string>();
            _content = new List<string>();
            _override = null;
            _normalize = null;
            _continueOnLight = false;
            _contentCalls = 0;
            _continueOnContentCall = -1;
            _handler = new FakeHandler { Clock = _clock, Respond = Respond };
        }

        [TearDown]
        public void TearDown()
        {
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
            if (_override != null)
            {
                HttpResponseMessage o = _override(r, withContent);
                if (o != null) return o;
            }
            var normalized = new List<object>();
            var redirects = new List<object>();
            var pages = new List<object>();
            var shownTitles = new HashSet<string>(StringComparer.Ordinal);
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
                if (!shownTitles.Add(t)) continue;
                if (!_wiki.TryGetValue(t, out var w)) { pages.Add(new Dictionary<string, object> { ["ns"] = 0, ["title"] = t, ["missing"] = true }); continue; }
                var rev = new Dictionary<string, object> { ["revid"] = w.rev, ["parentid"] = 1, ["timestamp"] = "2026-01-02T03:04:05Z" };
                if (withContent) rev["slots"] = new Dictionary<string, object> { ["main"] = new Dictionary<string, object> { ["contentmodel"] = "wikitext", ["content"] = w.text } };
                pages.Add(new Dictionary<string, object> { ["pageid"] = 1, ["ns"] = 0, ["title"] = t, ["revisions"] = new[] { rev } });
            }
            var queryObj = new Dictionary<string, object> { ["pages"] = pages };
            if (normalized.Count > 0) queryObj["normalized"] = normalized;
            if (redirects.Count > 0) queryObj["redirects"] = redirects;
            var root = new Dictionary<string, object> { ["batchcomplete"] = true, ["query"] = queryObj };
            if (withContent) { _contentCalls++; if (_contentCalls == _continueOnContentCall) root["continue"] = new Dictionary<string, object> { ["rvcontinue"] = "1|2", ["continue"] = "||" }; }
            if (!withContent && _continueOnLight) root["continue"] = new Dictionary<string, object> { ["rvcontinue"] = "1|2", ["continue"] = "||" };
            return Json(JsonSerializer.Serialize(root));
        }

        private async Task<(int code, string output, string error)> Run(params string[] args)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, name => name == ContactProvider.VariableName ? Contact : null,
                () => _handler, _clock, () => _root, o, e, CancellationToken.None);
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

        private Dictionary<string, string> MissingNotes() =>
            File.Exists(MissingFile) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(MissingFile)) : new Dictionary<string, string>();

        // ---------- P01 (M1) : « continue » isolé dans la réponse légère ----------
        [Test]
        public async Task P01_ContinueAloneInLightResponseStops()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _continueOnLight = true;
            var (code, _, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(error, Does.Contain("continue"));
            Assert.That(_content, Is.Empty);
            Assert.That(Cached("Mini").VerifiedLocalDay, Is.Null, "aucune vérification notée sur une réponse incomplète");
        }

        // ---------- P02 (M2) : titres normalisés par l'API ----------
        [Test]
        public async Task P02_TitleNormalizedByTheApi()
        {
            _normalize = t => t.Replace("&amp;", "&");
            _wiki["Mini"] = (7, Fixtures.MainPage("1,1,2", "|tournament1=Mini/A&amp;B", 4));
            _wiki["Mini/A&B"] = (7, MiniBracket);
            var first = await Run("--refresh", "Mini");
            _light.Clear(); _content.Clear();
            var second = await Run("--refresh", "Mini");
            Assert.That(first.code, Is.EqualTo(0), first.output + first.error);
            Assert.That(second.code, Is.EqualTo(0), second.output + second.error);
            Assert.That(_light, Is.Not.Empty);
            Assert.That(_content, Is.Empty, "second passage le même jour : aucune relecture");
            Assert.That(second.output, Does.Contain("inchangée"));
        }

        // ---------- P03 (inversée) : sous-page devenue redirection, suivie vers sa cible ----------
        [Test]
        public async Task P03_SubpageBecameRedirectIsFollowedToItsTarget()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _wiki["Mini/Finale"] = (9, "#REDIRECT [[Mini/Final]]");
            _wiki["Mini/Final"] = (11, MiniBracket);
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            Assert.That(output, Does.Contain("Mini/Finale : relue (redirection vers Mini/Final)"));
            PageRecord finale = Cached("Mini/Finale");
            Assert.That(finale.IsRedirect, Is.False, "jamais une fiche écrasée par un texte #REDIRECT");
            Assert.That(finale.Title, Is.EqualTo("Mini/Final"));
            Assert.That(finale.RevisionId, Is.EqualTo(11));
            Assert.That(finale.Aliases, Is.EqualTo(new[] { "Mini/Finale" }), "l'alias est noté");
            Assert.That(Cached("Mini/Final").RevisionId, Is.EqualTo(11));
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Final" }), "la cible est demandée, pas le titre redirigé");
        }

        [Test]
        public async Task P03_RedirectTargetAlreadyInCacheAtTheSameRevisionIsOnlyVerified()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Page("Mini/Final", MiniBracket, 7, Yesterday);
            _wiki["Mini/Finale"] = (9, "#REDIRECT [[Mini/Final]]");
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            Assert.That(_content, Is.Empty);
            Assert.That(output, Does.Contain("Mini/Finale : inchangée (redirection vers Mini/Final, révision 7"));
            Assert.That(Cached("Mini/Finale").Title, Is.EqualTo("Mini/Final"));
            Assert.That(Cached("Mini/Finale").VerifiedLocalDay, Is.EqualTo(Today));
        }

        [Test]
        public async Task P03c_RedirectToAMissingTargetIsMissingAndRefusedByResults()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _wiki["Mini/Finale"] = (9, "#REDIRECT [[Mini/Final]]"); // « Mini/Final » n'existe pas
            var (code, output, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Mini/Finale : redirection vers Mini/Final : page manquante"));
            Assert.That(MissingNotes(), Does.ContainKey("Mini/Finale"));
            Assert.That(Cached("Mini/Finale").IsRedirect, Is.False, "la bonne fiche reste en cache");
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(1));
        }

        [Test]
        public async Task P03d_AbsentPageWhoseTextIsARedirectIsNotFollowedThenIsOnTheNextRun()
        {
            Page("Mini", MiniMain, 7, Today);
            _wiki["Mini/Finale"] = (9, "#REDIRECT [[Mini/Final]]");
            _wiki["Mini/Final"] = (11, MiniBracket);
            var first = await Run("--refresh", "Mini");
            Assert.That(first.code, Is.EqualTo(1), first.output + first.error);
            Assert.That(first.output, Does.Contain("Mini/Finale : redirection non suivie"));
            var second = await Run("--refresh", "Mini");
            Assert.That(second.code, Is.EqualTo(0), second.output + second.error);
            Assert.That(Cached("Mini/Finale").IsRedirect, Is.False);
            Assert.That(Cached("Mini/Finale").Title, Is.EqualTo("Mini/Final"));
        }

        // ---------- P03b (inversée) : page du tournoi renommée, suivie ----------
        [Test]
        public async Task P03b_TournamentPageRenamedIsFollowedAndTheGoodRecordIsNotOverwritten()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _wiki["Mini"] = (12, "#REDIRECT [[Coupe Mini]]");
            _wiki["Coupe Mini"] = (12, Fixtures.MainPage("1,1,2", "|tournament1=Coupe Mini/Finale", 4));
            _wiki["Coupe Mini/Finale"] = (3, MiniBracket);
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            PageRecord main = Cached("Mini");
            Assert.That(main.IsRedirect, Is.False);
            Assert.That(main.Title, Is.EqualTo("Coupe Mini"));
            Assert.That(main.Aliases, Is.EqualTo(new[] { "Mini" }));
            Assert.That(Cached("Coupe Mini/Finale"), Is.Not.Null, "la sous-page de la nouvelle page est découverte et lue");
            Assert.That(output, Does.Contain("Coupe Mini/Finale : relue (absente du cache)"));
            Assert.That(output, Does.Not.Contain("Mini/Finale : inchangée"), "l'ancienne sous-page n'est plus traitée");
        }

        // ---------- P04 : page supprimée entre la requête légère et la relecture ----------
        [Test]
        public async Task P04_DeletedBetweenLightAndContent()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 8, Yesterday);
            _override = (r, withContent) => !withContent ? null
                : Json("{\"batchcomplete\":true,\"query\":{\"pages\":[{\"ns\":0,\"title\":\"Mini/Finale\",\"missing\":true}]}}");
            var (code, output, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Mini/Finale : manquante"));
            Assert.That(MissingNotes()["Mini/Finale"], Is.EqualTo(Today));
            Assert.That((await Run("--results", "Mini")).code, Is.EqualTo(1));
        }

        // ---------- P05 (inversée, I1) : page supprimée le jour même ----------
        [Test]
        public async Task P05_DeletedSameDayTheStaleRecordIsRefusedByResults()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            var r1 = await Run("--refresh", "Mini");
            var c1 = await Run("--teamcodes", "Mini", "--refresh-codes");
            var res1 = await Run("--results", "Mini");
            Assert.That(r1.code, Is.EqualTo(0), r1.output + r1.error);
            Assert.That(c1.code, Is.EqualTo(0), c1.output + c1.error);
            Assert.That(res1.code, Is.EqualTo(0), res1.output + res1.error);
            _clock.Now += TimeSpan.FromHours(4);
            _wiki.Remove("Mini/Finale");
            var r2 = await Run("--refresh", "Mini");
            var res2 = await Run("--results", "Mini");
            Assert.That(r2.code, Is.EqualTo(1));
            Assert.That(res2.code, Is.EqualTo(1), "--results ne classe plus avec une page que --refresh vient de déclarer manquante");
            Assert.That(res2.output, Does.Contain("sous-page manquante (notée manquante le " + Today).And.Contain("Mini/Finale"));
            Assert.That(res2.output, Does.Not.Contain("Classement complet et contrôlé"));
            Assert.That((await Run("--teamcodes", "Mini")).output, Does.Contain("Rien n'est envoyé"), "--teamcodes lit la même note");
        }

        [Test]
        public async Task P05b_TheNoteIsErasedWhenThePageIsReadAgain()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _wiki.Remove("Mini/Finale");
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(1));
            Assert.That(MissingNotes(), Does.ContainKey("Mini/Finale"));
            _wiki["Mini/Finale"] = (7, MiniBracket); // la même révision revient
            _clock.Now += TimeSpan.FromHours(1);
            var again = await Run("--refresh", "Mini", "--retry-missing");
            Assert.That(again.code, Is.EqualTo(0), again.output + again.error);
            Assert.That(MissingNotes(), Does.Not.ContainKey("Mini/Finale"));
            var res = await Run("--results", "Mini");
            Assert.That(res.output, Does.Not.Contain("notée manquante"));
        }

        [Test]
        public async Task P05c_ANoteOlderThanTheRecordDoesNotBlock()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Today);
            new PageCache(CacheDir).NoteMissing("Mini/Finale", Yesterday);
            TournamentResults r = TournamentResultsReader.Read(new PageCache(CacheDir).TryRead, "Mini", null, new PageCache(CacheDir).MissingDay);
            Assert.That(r.Issues, Is.Empty);
            new PageCache(CacheDir).NoteMissing("Mini/Finale", Today);
            r = TournamentResultsReader.Read(new PageCache(CacheDir).TryRead, "Mini", null, new PageCache(CacheDir).MissingDay);
            Assert.That(r.Issues.Single(), Does.Contain("notée manquante le " + Today));
        }

        // ---------- P06 (M3, M8) : minuit local pendant l'exécution ----------
        [Test]
        public async Task P06_MidnightDuringRun()
        {
            _clock.Now = new DateTimeOffset(2026, 12, 14, 22, 59, 59, TimeSpan.Zero); // 23:59:59 local (+1)
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 8, Yesterday); // révision changée : une relecture après l'attente de 2 s, donc après minuit
            var first = await Run("--refresh", "Mini");
            Assert.That(first.code, Is.EqualTo(1), "minuit franchi : une page porte le jour suivant");
            Assert.That(first.output, Does.Contain("n'est pas entièrement en cache au 2026-12-14"));
            Assert.That(Cached("Mini/Finale").RetrievedLocalDay, Is.EqualTo("2026-12-15"));
            var second = await Run("--refresh", "Mini");
            Assert.That(second.code, Is.EqualTo(0), second.output + second.error);
            Assert.That(second.output, Does.Contain("jour courant : 2026-12-15"), "le jour local, pas le jour UTC (M8)");
        }

        // ---------- P06b (inversée, m4) : jour figé avant l'attente de cadence ----------
        [Test]
        public async Task P06b_MidnightCrossedDuringTheCadenceWaitGivesCodeOne()
        {
            _clock.Now = new DateTimeOffset(2026, 12, 14, 22, 59, 59, 500, TimeSpan.Zero); // 23:59:59.5 local
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Today);
            Directory.CreateDirectory(CacheDir);
            new CadenceState(Path.Combine(CacheDir, PageCache.CadenceFileName)).Write(_clock.Now - TimeSpan.FromMilliseconds(500));
            var (code, output, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Minuit franchi pendant l'exécution (début le 2026-12-14, fin le 2026-12-15)"));
            Assert.That(output, Does.Not.Contain("(code 0)"));
        }

        // ---------- P07 (inversée, m1) : page recréée le même jour ----------
        [Test]
        public async Task P07_PageRecreatedSameDayCanBeAskedAgainWithRetryMissing()
        {
            Page("Mini", MiniMain, 7, Today);
            var first = await Run("--refresh", "Mini");
            Assert.That(first.code, Is.EqualTo(1));
            _clock.Now += TimeSpan.FromHours(1);
            _wiki["Mini/Finale"] = (9, MiniBracket); // créée une heure plus tard
            _content.Clear();
            var second = await Run("--refresh", "Mini");
            Assert.That(second.code, Is.EqualTo(1), "sans l'option, la note du jour tient");
            Assert.That(_content, Is.Empty);
            Assert.That(second.output, Does.Contain("--retry-missing"));
            var third = await Run("--refresh", "Mini", "--retry-missing");
            Assert.That(third.code, Is.EqualTo(0), third.output + third.error);
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Finale" }));
            Assert.That(MissingNotes(), Does.Not.ContainKey("Mini/Finale"));
        }

        [Test]
        public async Task RetryMissingNeedsRefresh()
        {
            var (code, _, error) = await Run("--pages", "Mini", "--retry-missing");
            Assert.That(code, Is.EqualTo(2));
            Assert.That(error, Does.Contain("--retry-missing"));
            Assert.That(_handler.Requests, Is.Empty);
            Assert.That(Cli.Usage, Does.Contain("--retry-missing"));
        }

        // ---------- P08 (M7) : cache négatif corrompu ----------
        [TestCase("{oops")]
        [TestCase("[]")]
        [TestCase("{\"Mini/Finale\": 5}")]
        [TestCase("null")]
        public async Task P08_CorruptedNegativeCacheFailsOpen(string body)
        {
            Page("Mini", MiniMain, 7, Today);
            Directory.CreateDirectory(CacheDir);
            File.WriteAllText(MissingFile, body);
            var (code, _, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(_content, Is.EqualTo(new[] { "Mini/Finale" }), "fiche illisible : la page est redemandée (échec ouvert)");
        }

        // ---------- P09 (M6) : casse et soulignés ----------
        [Test]
        public void P09_CaseOfTheTitleInTheNegativeCache()
        {
            var cache = new PageCache(CacheDir);
            cache.NoteMissing("mini/Finale", Today);
            Assert.That(cache.IsKnownMissingOn("Mini/Finale", Today), Is.True);
            Assert.That(cache.IsKnownMissingOn("mini/Finale", Today), Is.True, "titre brut, première lettre minuscule");
            cache.NoteMissing("Mini/Grande Finale", Today);
            Assert.That(cache.IsKnownMissingOn("Mini/Grande_Finale", Today), Is.True, "titre brut avec soulignés");
            Assert.That(cache.IsKnownMissingOn("Mini/finale", Today), Is.False, "casse après la première lettre : autre page");
            Assert.That(cache.IsKnownMissingOn("Mini/Finale", Yesterday), Is.False);
            Assert.That(cache.MissingDay("mini/Grande_Finale"), Is.EqualTo(Today));
            Assert.That(cache.MissingDay("Mini/Autre"), Is.Null);
            cache.NoteMissing("Mini/Finale", Yesterday);
            Assert.That(cache.IsKnownMissingOn("Mini/Finale", Today), Is.False, "la note la plus récente remplace l'ancienne");
        }

        [Test]
        public void TheNoteOfARequestedTitleIsErasedWhenTheTargetIsReadThroughAnAlias()
        {
            var cache = new PageCache(CacheDir);
            cache.NoteMissing("mini_x", Today);
            var record = Fixtures.Page("Mini X", "{{Foo}}", Today);
            cache.Write(record);
            Assert.That(cache.MissingDay("mini_x"), Is.Not.Null, "l'écriture de la cible n'efface que le titre de la cible");
            cache.WriteAlias(record, "mini_x");
            Assert.That(cache.MissingDay("mini_x"), Is.Null, "la note du titre demandé est effacée avec l'alias");
        }

        [Test]
        public void MarkVerifiedWritesTheDayUnderTheRequestedTitleAndKeepsTheAlias()
        {
            var cache = new PageCache(CacheDir);
            var record = Fixtures.Page("Mini X", "{{Foo}}", Yesterday);
            cache.Write(record);
            cache.WriteAlias(record, "mini_x");
            cache.NoteMissing("mini_x", Yesterday);
            PageRecord alias = cache.TryRead("mini_x");
            cache.MarkVerified("mini_x", alias, Today, "2026-12-14T10:00:00Z");
            PageRecord again = cache.TryRead("mini_x");
            Assert.That(again.VerifiedLocalDay, Is.EqualTo(Today));
            Assert.That(again.VerifiedAt, Is.EqualTo("2026-12-14T10:00:00Z"));
            Assert.That(again.RetrievedLocalDay, Is.EqualTo(Yesterday));
            Assert.That(again.Aliases, Is.EqualTo(new[] { "Mini x" }));
            Assert.That(cache.MissingDay("mini_x"), Is.Null);
        }

        [Test]
        public void OldRecordsWithoutVerifiedDayStayReadableAndTheKeysAreNotWrittenWhenAbsent()
        {
            var cache = new PageCache(CacheDir);
            cache.Write(Fixtures.Page("Mini", "{{Foo}}", Yesterday));
            string json = File.ReadAllText(Directory.GetFiles(CacheDir, "Mini-*.json").Single());
            Assert.That(json, Does.Not.Contain("verifiedLocalDay").And.Not.Contain("verifiedAt"));
            PageRecord r = cache.TryRead("Mini");
            Assert.That(r.VerifiedLocalDay, Is.Null);
            Assert.That(r.ConsultedLocalDay, Is.EqualTo(Yesterday), "à défaut, le jour de lecture");
            r.VerifiedLocalDay = Today;
            Assert.That(r.ConsultedLocalDay, Is.EqualTo(Today));
            Assert.That(new PageRecord().ConsultedLocalDay, Is.EqualTo(""));
        }

        // ---------- P10 (inversée, m3) : sous-page retirée de la page du tournoi puis supprimée ----------
        [Test]
        public async Task P10_SubpageRemovedFromTheTournamentAndDeletedIsNeitherProcessedNorCounted()
        {
            Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=Mini/Bonus", 4), 7, Yesterday);
            _wiki["Mini"] = (8, MiniMain); // nouvelle version : Bonus retirée
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Page("Mini/Bonus", "{{Foo}}", 7, Yesterday);
            _wiki.Remove("Mini/Bonus"); // et supprimée du wiki
            var first = await Run("--refresh", "Mini");
            Assert.That(first.code, Is.EqualTo(0), first.output + first.error);
            Assert.That(first.output, Does.Not.Contain("Bonus"));
            Assert.That(first.output, Does.Contain("Pages : 2 ; ").And.Contain("manquantes ou bloquées : 0"));
            Assert.That(MissingNotes(), Does.Not.ContainKey("Mini/Bonus"));
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
        }

        // ---------- P10b : sous-page retirée mais encore présente ----------
        [Test]
        public async Task P10b_SubpageRemovedFromTheTournamentButStillThereIsNotReread()
        {
            Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=Mini/Bonus", 4), 7, Yesterday);
            _wiki["Mini"] = (8, MiniMain);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Page("Mini/Bonus", "{{Foo}}", 9, Yesterday); // révision changée : relue si elle était traitée
            var first = await Run("--refresh", "Mini");
            var res = await Run("--results", "Mini");
            Assert.That(first.code, Is.EqualTo(0));
            Assert.That(_content, Is.EqualTo(new[] { "Mini" }), "seule la page du tournoi est relue");
            Assert.That(res.output, Does.Not.Contain("Mini/Bonus"));
        }

        // ---------- P11 : cadence, légère puis contenu, d'une exécution à l'autre ----------
        [Test]
        public async Task P11_CadenceAcrossLightContentAndRuns()
        {
            Page("Mini", MiniMain, 8, Yesterday);
            Page("Mini/Finale", MiniBracket, 8, Yesterday);
            await Run("--refresh", "Mini");
            _wiki["Mini/Finale"] = (10, MiniBracket);
            await Run("--refresh", "Mini");
            var gaps = new List<double>();
            for (int i = 1; i < _handler.Times.Count; i++) gaps.Add((_handler.Times[i] - _handler.Times[i - 1]).TotalSeconds);
            Assert.That(_handler.Times.Count, Is.EqualTo(5), "1) légère, 2) page du tournoi, 3) sous-page ; puis 4) légère, 5) sous-page");
            Assert.That(gaps, Has.All.GreaterThanOrEqualTo(2.0));
        }

        // ---------- P12 : le contact n'est nulle part ----------
        [Test]
        public async Task P12_ContactNowhere()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 8, Yesterday);
            var r = await Run("--refresh", "Mini");
            _wiki.Remove("Mini/Finale");
            _clock.Now += TimeSpan.FromDays(1);
            var r2 = await Run("--refresh", "Mini");
            Assert.That(r.output + r.error + r2.output + r2.error, Does.Not.Contain(Contact));
            foreach (HttpRequestMessage m in _handler.Requests) Assert.That(m.RequestUri.ToString(), Does.Not.Contain(Contact));
            foreach (string f in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
                Assert.That(File.ReadAllText(f), Does.Not.Contain(Contact), f);
            Assert.That(_handler.Requests.All(m => m.Headers.UserAgent.ToString().Contains(Contact)), Is.True);
        }

        // ---------- P13 (inversée, m2) : page en cache devenue manquante ----------
        [Test]
        public async Task P13_CachedPageFoundMissingIsNotedAndNotAskedAgainTheSameDay()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Today);
            _wiki.Remove("Mini/Finale");
            var a = await Run("--refresh", "Mini");
            Assert.That(a.code, Is.EqualTo(1));
            Assert.That(a.output, Does.Contain("notée le " + Today).And.Contain("--results la refuse"));
            Assert.That(MissingNotes()["Mini/Finale"], Is.EqualTo(Today));
            int afterFirst = _handler.Requests.Count;
            var b = await Run("--refresh", "Mini");
            Assert.That(b.code, Is.EqualTo(1));
            Assert.That(_handler.Requests.Count - afterFirst, Is.EqualTo(1), "une requête légère, pour la seule page du tournoi");
            Assert.That(_light.Last(), Is.EqualTo("Mini"), "la page notée n'est pas redemandée");
            Assert.That(b.output, Does.Contain("Mini/Finale : manquante (constatée aujourd'hui, non redemandée"));
            int afterSecond = _handler.Requests.Count;
            await Run("--refresh", "Mini", "--retry-missing");
            Assert.That(_light.Last(), Is.EqualTo("Mini|Mini/Finale"), "--retry-missing la redemande");
            Assert.That(_handler.Requests.Count - afterSecond, Is.EqualTo(1));
        }

        // ---------- P14 (version fictive) : répétition de l'essai réel, cache d'un autre jour, révisions inchangées ----------
        [Test]
        public async Task P14_FiveCachedPagesOfAnotherDayCostOneLightRequestAndNoContent()
        {
            string subs = string.Join("", Enumerable.Range(1, 4).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, Yesterday);
            for (int i = 1; i <= 4; i++) Page("Mini/P" + i, "{{Foo}}", 7, Yesterday);
            _clock.Now = new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            Assert.That(_handler.Requests.Count, Is.EqualTo(1));
            Assert.That(_light.Single().Split('|').Length, Is.EqualTo(5));
            Assert.That(_content, Is.Empty);
            Assert.That(output, Does.Contain("inchangées : 5").And.Contain("vérifiée le 2026-12-16, lue le 2026-12-13"));
            var again = await Run("--refresh", "Mini");
            Assert.That(again.code, Is.EqualTo(0));
            Assert.That(_handler.Requests.Count, Is.EqualTo(2));
            Assert.That(again.output, Does.Contain("vérifiée le 2026-12-16)"));
            Assert.That(Cached("Mini/P1").VerifiedAt, Does.StartWith("2026-12-16T"));
        }

        // ---------- P16 (inversée, m5) : « continue » dans le second lot de contenu ----------
        [Test]
        public async Task P16_ContinueInTheLastContentBatchSaysWhatWasWritten()
        {
            string subs = string.Join("", Enumerable.Range(1, 54).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 8, Yesterday);
            for (int i = 1; i <= 54; i++) Page("Mini/P" + i, "{{Foo}}", 8, Yesterday);
            _continueOnContentCall = 3; // 1) page du tournoi, 2) 50 sous-pages, 3) les 4 dernières
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(error, Does.Contain("Ce lot n'a pas été mis en cache").And.Not.Contain("Rien n'a été mis en cache"));
            int today = Directory.GetFiles(CacheDir, "Mini*.json").Count(f => File.ReadAllText(f).Contains("\"retrievedLocalDay\": \"" + Today + "\""));
            Assert.That(today, Is.EqualTo(51), "la page du tournoi et 50 sous-pages sont écrites");
            Assert.That(output, Does.Contain("État partiel à l'arrêt (55 page(s) entamée(s))"));
            Assert.That(Regex(output, "relue avant l'arrêt"), Is.EqualTo(50));
            Assert.That(Regex(output, "non traitée"), Is.EqualTo(4));
            Assert.That(Regex(output, "Mini : relue"), Is.EqualTo(1));
        }

        private static int Regex(string text, string pattern) => System.Text.RegularExpressions.Regex.Matches(text, System.Text.RegularExpressions.Regex.Escape(pattern)).Count;

        // ---------- P17 (inversée, I2) : page du tournoi sans TeamPrizePool ----------
        [Test]
        public async Task P17_MainPageWithoutPrizePoolGivesCodeOne()
        {
            Page("Mini", "{{Infobox league|name=x|team_number=4}}\nSous-pages : [[Mini/Finale]]", 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            var (code, output, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Constat : TeamPrizePool attendu une fois, trouvé 0 fois"));
            Assert.That(output, Does.Contain("ne se lit pas"));
        }

        [Test]
        public async Task StructureFindingsOfTheTournamentPageGiveCodeOne()
        {
            Page("Mini", "{{TeamPrizePool|\n|tournament1=Mini/Finale\n|{{Slot|usdprize=1,000}}\n}}", 7, Yesterday); // sans Infobox league
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            var (code, output, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("Infobox league attendue une fois"));
        }

        // ---------- plafond et découverte ----------
        [Test]
        public async Task MoreThanTheCapOfPagesIsRefusedBeforeAnyRequest()
        {
            string subs = string.Join("", Enumerable.Range(1, Cli.MaxTournamentPages).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, Today); // 1 + 200 = 201 pages
            var (code, output, _) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("plafond de 200 dépassé"));
            Assert.That(_handler.Requests, Is.Empty);
        }

        [Test]
        public async Task ExactlyTheCapOfPagesIsAccepted()
        {
            string subs = string.Join("", Enumerable.Range(1, Cli.MaxTournamentPages - 1).Select(i => "|tournament" + i + "=Mini/P" + i));
            Page("Mini", Fixtures.MainPage("1", subs, 4), 7, Today);
            for (int i = 1; i < Cli.MaxTournamentPages; i++) Page("Mini/P" + i, "{{Foo}}", 7, Today);
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            Assert.That(_light.Select(l => l.Split('|').Length).ToArray(), Is.EqualTo(new[] { 50, 50, 50, 50 }));
        }

        [Test]
        public async Task DiscoveryAlwaysEndsWithoutAPassLimitWhenTheTournamentPageChangesAndGrows()
        {
            // La branche « découverte instable » est retirée : seule la page du tournoi définit les sous-pages, la boucle se termine
            // dès qu'une passe ne trouve plus de titre nouveau (3 passes au plus dans les cas réels), le plafond de pages borne le reste.
            Page("Mini", MiniMain, 7, Yesterday);
            _wiki["Mini"] = (8, Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale|tournament2=Mini/Bonus|tournament3=Mini/Autre", 4));
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            _wiki["Mini/Bonus"] = (2, "{{Foo}}");
            _wiki["Mini/Autre"] = (2, "{{Foo}}");
            var (code, output, error) = await Run("--refresh", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            Assert.That(output, Does.Contain("Pages : 4 ;").And.Not.Contain("instable"));
        }

        // ---------- I3 : jour de vérification lu par --results ----------
        [Test]
        public async Task ResultsReadsTheVerificationDayAndShowsItPerPage()
        {
            Page("Mini", MiniMain, 7, Yesterday);
            Page("Mini/Finale", MiniBracket, 7, Yesterday);
            Assert.That((await Run("--refresh", "Mini")).code, Is.EqualTo(0));
            _clock.Now += TimeSpan.FromSeconds(60);
            Assert.That((await Run("--teamcodes", "Mini", "--refresh-codes")).code, Is.EqualTo(0));
            var (code, output, error) = await Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(0), output + error);
            Assert.That(output, Does.Not.Contain("jours différents"));
            Assert.That(output, Does.Contain("Page lue : Mini : ").And.Contain("(consulté le 2026-12-14 ; jour de vérification, lue le 2026-12-13)"));
        }

        [Test]
        public async Task ResultsShowsTheReadDayWhenThereIsNoVerificationDay()
        {
            Page("Mini", MiniMain, 7, Today);
            Page("Mini/Finale", MiniBracket, 7, Today);
            var (_, output, _) = await Run("--results", "Mini");
            Assert.That(output, Does.Contain("(consulté le 2026-12-14 ; jour de lecture)"));
        }

        [Test]
        public void TheReaderPrefersTheVerificationDayToTheReadingDay()
        {
            PageRecord main = Fixtures.Page("Mini", MiniMain, "2026-12-10");
            PageRecord sub = Fixtures.Page("Mini/Finale", MiniBracket, "2026-12-14");
            main.VerifiedLocalDay = "2026-12-14";
            Func<string, PageRecord> source = t => t == "Mini" ? main : t == "Mini/Finale" ? sub : null;
            TournamentResults r = TournamentResultsReader.Read(source, "Mini");
            Assert.That(r.Issues, Is.Empty, "vérifiée le jour de la sous-page : un seul jour");
            Assert.That(r.PageDays.Select(d => d.Value), Is.All.EqualTo("2026-12-14"));
            main.VerifiedLocalDay = "2026-12-12";
            Assert.That(TournamentResultsReader.Read(source, "Mini").Issues.Single(), Does.Contain("jours différents").And.Contain("Mini : 2026-12-12"));
        }
    }
}
