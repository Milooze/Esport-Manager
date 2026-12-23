using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using EM.Data;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using NUnit.Framework;

namespace EM.Ingestion.Tests
{
    /// <summary>
    /// Racine de projet fictive : ne reprend du Data/ du dépôt que sa structure (règles, écosystèmes, tables d'import, entités
    /// fictives) ; aucun fichier d'une entité réelle, une date d'état neutre (null) et une liste de licences vide, donc le premier
    /// import réel dans Data/ ne change aucun test. Pages et codes d'un tournoi inventé de quatre équipes dans le cache. Aucun
    /// réseau, aucune donnée réelle : titres et noms inventés.
    /// </summary>
    internal sealed class ImportWorld : IDisposable
    {
        public const string Main = "Coupe Fictive Alpha";
        public const string Phase = "Coupe Fictive Alpha/Finale";
        public static readonly string[] Codes = { "t01", "t02", "t03", "t04" };
        public static readonly string[] Teams = { "Equipe Un", "Equipe Deux", "Equipe Trois", "Equipe Quatre" };

        public string Root { get; }
        public string Day { get; set; } = "2026-12-14";

        public ImportWorld()
        {
            Root = Path.Combine(Path.GetTempPath(), "em-import-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            File.WriteAllText(Path.Combine(Root, "PROMPT_MAITRE.md"), "repère\n");
            CopyStructure(Path.Combine(RealRoot(), "Data"), Path.Combine(Root, "Data"));
            WriteNeutralState();
            ResetLicenses();
            Directory.CreateDirectory(CacheDir);
        }

        public string CacheDir => Path.Combine(Root, "Data", "_cache", "liquipedia");

        public PageCache Cache => new PageCache(CacheDir);

        public static string RealRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "PROMPT_MAITRE.md"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "racine du dépôt introuvable");
            return dir.FullName;
        }

        private static readonly System.Text.RegularExpressions.Regex RealOrigin = new System.Text.RegularExpressions.Regex("\"origin\"\\s*:\\s*\"Real\"", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        /// <summary>Copie ce qui ne dépend pas d'un import : ni _cache, ni journal, ni date d'état, ni fiche d'une entité réelle.</summary>
        private static void CopyStructure(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                if (f.EndsWith(".json", StringComparison.Ordinal) && RealOrigin.IsMatch(File.ReadAllText(f))) continue;
                File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
            }

            foreach (string d in Directory.GetDirectories(from))
            {
                string name = Path.GetFileName(d);
                if (name == "_cache" || name == "data-state" || name == Importer.JournalFolder) continue;
                CopyStructure(d, Path.Combine(to, name));
            }
        }

        /// <summary>Date d'état neutre : aucune date écrite, comme avant tout import.</summary>
        private void WriteNeutralState()
        {
            string folder = Path.Combine(Root, "Data", "world", "data-state");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "etat-cs.json"),
                "{\n  \"schemaVersion\": 1,\n  \"id\": \"etat-cs\",\n  \"gameModuleId\": \"cs\",\n  \"stateDate\": null,\n  \"provenance\": {\n    \"status\": \"Design\",\n    \"sources\": [],\n    \"notes\": \"Date d'état neutre des tests.\",\n    \"uncertain\": false\n  }\n}\n");
        }

        /// <summary>Liste des licences sans fichier : le bloc généré est vidé, le reste du texte est gardé.</summary>
        private void ResetLicenses()
        {
            string path = Path.Combine(Root, "Data", LicenseList.LicensesFileName);
            Assert.That(LicenseList.TryUpdate(File.ReadAllText(path), new List<LicenseList.Entry>(), out string text, out string problem), Is.True, problem);
            File.WriteAllText(path, text);
        }

        public void Dispose()
        {
            try { Directory.Delete(Root, true); } catch (IOException) { }
        }

        public void Put(string title, string wikitext, string day = null, long revision = 7)
        {
            var record = new PageRecord
            {
                Title = title,
                PageId = 1,
                RevisionId = revision,
                Wikitext = wikitext,
                Permalink = LiquipediaClient.Permalink(title, revision),
                RetrievedLocalDay = day ?? Day,
                RetrievedAt = "2026-12-14T09:00:00Z",
            };
            Cache.Write(record);
        }

        public static string LeagueBox(string sdate = "2025-03-03", string edate = "2025-03-09", string type = "Offline", string prize = "10,000",
            string tier = "S-Tier", string publisher = "Major", string name = "Coupe fictive", string tierType = null) =>
            "{{Infobox league|name=" + name + "|type=" + type + "|prizepoolusd=" + prize + "|liquipediatier=" + tier + "|publishertier=" + publisher
            + (tierType == null ? "" : "|liquipediatiertype=" + tierType) + "|sdate=" + sdate + "|edate=" + edate + "|team_number=4}}";

        public static string TeamBox(string name, string region = "eu", string disbanded = null) =>
            "{{Infobox team|name=" + name + "|region=" + region + (disbanded == null ? "" : "|disbanded=" + disbanded) + "|created={{Org}}: 2010-01-01}}\nTexte libre.";

        public void PutTournament(string leagueBox = null, string[] teamBoxes = null)
        {
            leagueBox ??= LeagueBox();
            string main = Fixtures.MainPage("1,1,2", "|tournament1=#Finale", 4).Replace("{{Infobox league|name=Coupe fictive|team_number=4}}", leagueBox);
            Put(Main, main);
            Put(Phase, Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _));
            for (int i = 0; i < Teams.Length; i++) Put(Teams[i], teamBoxes != null ? teamBoxes[i] : TeamBox(Teams[i]));
            WriteCodes(Codes.Zip(Teams, (c, t) => (c, t)).ToArray());
        }

        public void WriteCodes(params (string code, string page)[] pairs)
        {
            var file = new TeamCodeFile();
            foreach (var (code, page) in pairs)
            {
                file.Codes[code] = new TeamCodeEntry
                {
                    Page = page,
                    RetrievedLocalDay = Day,
                    RetrievedAt = "2026-12-14T09:00:00Z",
                    State = TeamCodeEntry.Verified,
                    VerifiedLocalDay = Day,
                    VerifiedAt = "2026-12-14T09:00:05Z",
                };
            }

            new TeamCodeCache(CacheDir).Save(file);
        }

        public string Out => Path.Combine(Path.GetTempPath(), "em-import-out-" + GetHashCode().ToString("x") + "-" + Path.GetFileName(Root));

        public ImportReport Dry(string outDir = null) => Importer.Run(new ImportOptions { ProjectRoot = Root, Title = Main, OutDir = outDir ?? Out });

        public ImportReport Apply() => Importer.Run(new ImportOptions { ProjectRoot = Root, Title = Main, Apply = true });

        public string Read(string relative) => File.ReadAllText(Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)));

        public bool Exists(string relative) => File.Exists(Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)));

        /// <summary>Empreinte de tout Data/ (hors _cache) : chemin et octets.</summary>
        public string Fingerprint()
        {
            using var sha = SHA256.Create();
            var builder = new System.Text.StringBuilder();
            string data = Path.Combine(Root, "Data");
            foreach (string f in Directory.GetFiles(data, "*", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "_cache" + Path.DirectorySeparatorChar)).OrderBy(f => f, StringComparer.Ordinal))
                builder.Append(f.Substring(Root.Length)).Append(':').Append(Convert.ToHexString(sha.ComputeHash(File.ReadAllBytes(f)))).Append('\n');
            return builder.ToString();
        }

        public GameDataCatalog Load() => GameDataCatalog.Load(Root);
    }

    [TestFixture]
    public class ImportSlugTests
    {
        [TestCase("Team Example", "team-example")]
        [TestCase("Équipe Étoilée", "equipe-etoilee")]
        [TestCase("Coupe/2025/Ville Fictive", "coupe-2025-ville-fictive")]
        [TestCase("  A -- B!! C  ", "a-b-c")]
        [TestCase("Ａｌｐｈａ９", "alpha9")]
        [TestCase("Equipe_Un", "equipe-un")]
        public void SlugIsMechanical(string title, string expected)
        {
            Assert.That(ImportSlug.Make(title, ImportSlug.TeamPrefix, out string problem), Is.EqualTo(expected), problem);
        }

        [TestCase("Команда")]
        [TestCase("!!!")]
        [TestCase("")]
        public void NonLatinOrEmptyTitleIsRefused(string title)
        {
            Assert.That(ImportSlug.Make(title, ImportSlug.TeamPrefix, out string problem), Is.Null);
            Assert.That(problem, Is.Not.Empty);
        }

        [TestCase("Custom Club", ImportSlug.TeamPrefix, "team-custom-club")]
        [TestCase("Gen 7 Team", ImportSlug.TeamPrefix, "team-gen-7-team")]
        [TestCase("Custom Cup", ImportSlug.EventPrefix, "event-custom-cup")]
        [TestCase("Customer Team", ImportSlug.TeamPrefix, "customer-team")]
        public void ReservedPrefixesGetTheTypePrefix(string title, string prefix, string expected)
        {
            Assert.That(ImportSlug.Make(title, prefix, out string problem), Is.EqualTo(expected), problem);
        }

        [Test]
        public void SlugIsDeterministic()
        {
            Assert.That(ImportSlug.Make("Équipe  Un", "team-", out _), Is.EqualTo(ImportSlug.Make("Équipe  Un", "team-", out _)));
        }
    }

    [TestFixture]
    public class InfoboxReaderTests
    {
        [TestCase("Offline", Venue.Lan)]
        [TestCase("Online", Venue.Online)]
        [TestCase("Offline/Online", Venue.Hybrid)]
        [TestCase("Online / Offline", Venue.Hybrid)]
        [TestCase("LAN", Venue.Lan)]
        public void VenueMapsTheThreeValues(string raw, Venue expected) => Assert.That(InfoboxReader.VenueOf(raw), Is.EqualTo(expected));

        [TestCase("")]
        [TestCase("Mixte")]
        [TestCase(null)]
        public void UnknownVenueIsNull(string raw) => Assert.That(InfoboxReader.VenueOf(raw), Is.Null);

        [TestCase("10,000", 10000L)]
        [TestCase("1250000", 1250000L)]
        [TestCase("<!-- x -->500,000", 500000L)]
        public void PrizeIsAnInteger(string raw, long expected) => Assert.That(InfoboxReader.PrizeUsd(raw), Is.EqualTo(expected));

        [TestCase("")]
        [TestCase("0")]
        [TestCase("10.5")]
        [TestCase("dix mille")]
        [TestCase("10,00")]
        [TestCase("$10,000")]
        [TestCase(null)]
        public void UnreadablePrizeIsNullNeverZero(string raw) => Assert.That(InfoboxReader.PrizeUsd(raw), Is.Null);

        [TestCase("2025-03-03", true)]
        [TestCase("2025-03", false)]
        [TestCase("2025", false)]
        [TestCase("mars 2025", false)]
        [TestCase("", false)]
        public void OnlyCompleteDatesAreRead(string raw, bool read) => Assert.That(InfoboxReader.FullDate(raw).HasValue, Is.EqualTo(read));

        [Test]
        public void CleanRemovesLinksTagsTemplatesAndReferences()
        {
            Assert.That(InfoboxReader.Clean("[[Page|Nom]] <br/>'''gras''' {{Flag|xx}}<ref>note</ref> [https://exemple.invalid Texte]  fin"), Is.EqualTo("Nom gras Texte fin"));
            Assert.That(InfoboxReader.Clean("[[Simple]]"), Is.EqualTo("Simple"));
        }
    }

    [TestFixture]
    public class ImportTests
    {
        private ImportWorld _w;

        [SetUp]
        public void SetUp()
        {
            _w = new ImportWorld();
            _w.PutTournament();
        }

        [TearDown]
        public void TearDown()
        {
            try { if (Directory.Exists(_w.Out)) Directory.Delete(_w.Out, true); } catch (IOException) { }
            _w.Dispose();
        }

        private static string Blocking(ImportReport r) => string.Join("\n", r.Blocking);

        [Test]
        public void DryRunWritesOnlyInTheWorkFolderAndLoadsCleanly()
        {
            string before = _w.Fingerprint();
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before), "Data/ n'a pas bougé");
            Assert.That(File.Exists(Path.Combine(_w.Out, "Data", "tournaments", "coupe-fictive-alpha.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(_w.Out, "Data", "teams", "equipe-un.json")), Is.True);
            Assert.That(r.Created.Count, Is.EqualTo(5), string.Join(", ", r.Created));
            var catalog = GameDataCatalog.Load(_w.Out);
            Assert.That(catalog.Errors, Is.Empty);
            Assert.That(r.StateDay, Is.EqualTo("2026-12-14"));
        }

        [Test]
        public void ApplyWritesEntitiesStateAndLicensesAndTheResultIsValid()
        {
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            GameDataCatalog catalog = _w.Load();
            Assert.That(catalog.Errors, Is.Empty);
            Assert.That(LicenseList.Check(_w.Root), Is.Empty);
            Assert.That(catalog.StateDateOf("cs"), Is.EqualTo(new DateTime(2026, 12, 14)));
            Tournament t = catalog.Tournaments.Single();
            Assert.That(t.Id, Is.EqualTo("coupe-fictive-alpha"));
            Assert.That(t.Origin, Is.EqualTo(EntityOrigin.Real));
            Assert.That(t.CircuitId, Is.EqualTo("major"));
            Assert.That(t.RegionId, Is.Null);
            Assert.That(t.Venue, Is.EqualTo(Venue.Lan));
            Assert.That(t.PrizePool, Is.EqualTo(10000));
            Assert.That(t.StartDate, Is.EqualTo(new DateTime(2025, 3, 3)));
            var places = t.Results.ToDictionary(x => x.OrganizationId, x => (x.PlaceFrom, x.PlaceTo));
            Assert.That(places["equipe-un"], Is.EqualTo((1, 1)));
            Assert.That(places["equipe-deux"], Is.EqualTo((2, 2)));
            Assert.That(places["equipe-trois"], Is.EqualTo((3, 4)));
            Assert.That(places["equipe-quatre"], Is.EqualTo((3, 4)));
            Assert.That(t.Results.Count, Is.EqualTo(4));
            Assert.That(catalog.Organizations.Count(o => o.Origin == EntityOrigin.Real), Is.EqualTo(4));
            Assert.That(_w.Read("Data/LICENSES.md"), Does.Contain("`Data/teams/equipe-un.json`").And.Contain("`Data/world/data-state/etat-cs.json`"));
        }

        [Test]
        public void StateFileIsWrittenLastAndLicensesBeforeIt()
        {
            ImportReport r = _w.Apply();
            Assert.That(r.Promoted.Last(), Is.EqualTo("Data/world/data-state/etat-cs.json"));
            Assert.That(r.Promoted[r.Promoted.Count - 2], Is.EqualTo("Data/LICENSES.md"));
            Assert.That(r.Promoted.Count(p => p.Contains("etat-cs")), Is.EqualTo(1), "une seule date d'état");
            Assert.That(Directory.GetFiles(Path.Combine(_w.Root, "Data", "world", "data-state"), "*.json").Length, Is.EqualTo(1));
        }

        [Test]
        public void ProvenanceIsSourcedWithOneSourcePerPageReadAndNoPersonName()
        {
            _w.Apply();
            GameDataCatalog catalog = _w.Load();
            Tournament t = catalog.Tournaments.Single();
            Assert.That(t.Provenance.Status, Is.EqualTo(ProvenanceStatus.Sourced));
            Assert.That(t.Provenance.Sources.Count, Is.EqualTo(2), "page principale et sous-page");
            foreach (string s in t.Provenance.Sources)
                Assert.That(s, Does.StartWith("Liquipedia, « ").And.Contain("CC-BY-SA 3.0").And.Contain("oldid=7").And.Contain("consulté le 2026-12-14"));
            Organization o = catalog.Organizations.Single(x => x.Id == "equipe-un");
            Assert.That(o.Provenance.Sources.Single(), Does.Contain("title=Equipe_Un&oldid=7"));
            Assert.That(o.Provenance.Uncertain, Is.False);
            Assert.That(o.ExternalIds.Liquipedia, Is.EqualTo("Equipe Un"));
            Assert.That(o.DissolvedOn, Is.Null);
            Assert.That(o.RegionId, Is.EqualTo("europe"));
            Assert.That(o.Snapshots, Is.Empty);
        }

        [Test]
        public void SecondApplyOnTheSameDayWritesNothing()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            string after = _w.Fingerprint();
            ImportReport again = _w.Apply();
            Assert.That(again.Refused, Is.False, Blocking(again));
            Assert.That(again.Promoted, Is.Empty);
            Assert.That(again.Created, Is.Empty);
            Assert.That(again.Modified, Is.Empty);
            Assert.That(again.Unchanged.Count, Is.EqualTo(7));
            Assert.That(_w.Fingerprint(), Is.EqualTo(after));
        }

        private void NewDaySameRevisions(string newDay)
        {
            _w.Day = newDay;
            var cache = _w.Cache;
            foreach (string title in new[] { ImportWorld.Main, ImportWorld.Phase }.Concat(ImportWorld.Teams))
                cache.MarkVerified(title, cache.TryRead(title), newDay, "2026-12-15T09:00:00Z");
            _w.WriteCodes(ImportWorld.Codes.Zip(ImportWorld.Teams, (c, t) => (c, t)).ToArray());
        }

        [Test]
        public void AnotherDaySameRevisionsOnlyChangesTheStateDate()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-15");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            CollectionAssert.AreEquivalent(new[] { "Data/world/data-state/etat-cs.json", "Data/LICENSES.md" }, r.Modified); // la liste des licences cite le jour de la date d'état
            Assert.That(r.Created, Is.Empty);
            Assert.That(_w.Read("Data/LICENSES.md"), Does.Contain("consulté le 2026-12-14").And.Contain("`Data/world/data-state/etat-cs.json` : Liquipedia (https://liquipedia.net/counterstrike/), API MediaWiki — consulté le 2026-12-15"));
            Assert.That(_w.Load().StateDateOf("cs"), Is.EqualTo(new DateTime(2026, 12, 15)));
            Assert.That(_w.Read("Data/teams/equipe-un.json"), Does.Contain("consulté le 2026-12-14"), "fiche inchangée gardée telle quelle");
        }

        [Test]
        public void ChangedRevisionRegeneratesOnlyThatFiche()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-15");
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux Renommee"), "2026-12-15", 9);
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            CollectionAssert.AreEquivalent(new[] { "Data/teams/equipe-deux.json", "Data/world/data-state/etat-cs.json", "Data/LICENSES.md" }, r.Modified);
            Assert.That(_w.Read("Data/teams/equipe-deux.json"), Does.Contain("Equipe Deux Renommee").And.Contain("oldid=9"));
        }

        [Test]
        public void AFileEditedByHandAndImportedIsRegenerated()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            string path = Path.Combine(_w.Root, "Data", "teams", "equipe-un.json");
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"defaultName\": \"Equipe Un\"", "\"defaultName\": \"Equipe Un modifiee\""));
            ImportReport r = _w.Apply();
            Assert.That(r.Modified, Is.EqualTo(new[] { "Data/teams/equipe-un.json" }));
            Assert.That(_w.Read("Data/teams/equipe-un.json"), Does.Not.Contain("modifiee"));
        }

        [Test]
        public void AnIndexedFicheNotReadAgainBlocksTheWholeImport()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-15");
            File.Delete(_w.Cache.PathFor("Equipe Trois")); // placée aussi : absente du cache
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("Equipe Trois"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void AnIndexedFicheLeftOnAnotherDayBlocksAndNoDateChanges()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-15");
            // une fiche de l'index relue la veille seulement : jour différent
            var cache = _w.Cache;
            PageRecord rec = cache.TryRead("Equipe Un");
            rec.VerifiedLocalDay = "2026-12-14";
            cache.Write(rec);
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("jours de consultation différents"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
            Assert.That(_w.Load().StateDateOf("cs"), Is.EqualTo(new DateTime(2026, 12, 14)));
        }

        [TestCase("page")]
        [TestCase("subpage")]
        [TestCase("code")]
        [TestCase("team")]
        public void AnotherDayOnAnyPageOrCodeRefusesEverything(string which)
        {
            switch (which)
            {
                case "page": _w.Put(ImportWorld.Main, _w.Cache.TryRead(ImportWorld.Main).Wikitext, "2026-12-13"); break;
                case "subpage": _w.Put(ImportWorld.Phase, _w.Cache.TryRead(ImportWorld.Phase).Wikitext, "2026-12-13"); break;
                case "team": _w.Put("Equipe Un", ImportWorld.TeamBox("Equipe Un"), "2026-12-13"); break;
                default:
                    _w.Day = "2026-12-13";
                    _w.WriteCodes(ImportWorld.Codes.Zip(ImportWorld.Teams, (c, t) => (c, t)).ToArray());
                    _w.Day = "2026-12-14";
                    break;
            }

            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("différents").Or.Contain("jour"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
            Assert.That(_w.Exists("Data/tournaments/coupe-fictive-alpha.json"), Is.False);
        }

        [Test]
        public void APageWithoutAKeptDayRefusesEverything()
        {
            _w.Put("Equipe Un", ImportWorld.TeamBox("Equipe Un"), "");
            var rec = _w.Cache.TryRead("Equipe Un");
            rec.RetrievedLocalDay = null;
            _w.Cache.Write(rec);
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("jour de consultation non gardé"));
        }

        [Test]
        public void UnverifiedCodeRefusesTheRanking()
        {
            var file = new TeamCodeFile();
            new TeamCodeCache(_w.CacheDir).TryLoad(out file, out _);
            file.Codes["t02"].State = TeamCodeEntry.Unverified;
            new TeamCodeCache(_w.CacheDir).Save(file);
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("non vérifié"));
            Assert.That(Directory.Exists(Path.Combine(_w.Out, "Data")), Is.False);
        }

        [Test]
        public void MissingTeamPageRefusesAndNamesIt()
        {
            File.Delete(_w.Cache.PathFor("Equipe Quatre"));
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("Equipe Quatre").And.Contain("--teams"));
        }

        [Test]
        public void TeamPageNotedMissingRefuses()
        {
            _w.Cache.NoteMissing("Equipe Quatre", "2026-12-14");
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("manquante"));
        }

        [Test]
        public void TeamPageWithoutInfoboxOrWithTwoRefuses()
        {
            _w.Put("Equipe Un", "Aucune infobox ici.");
            Assert.That(Blocking(_w.Dry()), Does.Contain("Infobox team attendue une fois, trouvée 0"));
            _w.Put("Equipe Un", ImportWorld.TeamBox("A") + ImportWorld.TeamBox("B"));
            Assert.That(Blocking(_w.Dry()), Does.Contain("trouvée 2"));
        }

        [Test]
        public void ARenamedTitleBlocksWithTheNewName()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-15");
            var rec = _w.Cache.TryRead("Equipe Un");
            rec.Title = "Equipe Un Nouveau Nom";
            rec.Aliases = new List<string> { "Equipe Un" };
            _w.Cache.Write(rec);
            // fiche d'alias seule pour l'ancien titre
            File.WriteAllText(_w.Cache.PathFor("Equipe Un"), System.Text.Json.JsonSerializer.Serialize(rec));
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("renommée en « Equipe Un Nouveau Nom »"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void ARedirectTextBlocks()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-15");
            _w.Put("Equipe Un", "#REDIRECT [[Autre]]", "2026-12-15");
            Assert.That(Blocking(_w.Apply()), Does.Contain("redirection"));
        }

        [Test]
        public void UnmappedRegionGivesNoFicheAndAResultByName()
        {
            _w.Put("Equipe Trois", ImportWorld.TeamBox("Equipe Trois", "ap"));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            GameDataCatalog catalog = _w.Load();
            Assert.That(catalog.Organizations.Any(o => o.Id == "equipe-trois"), Is.False);
            Assert.That(_w.Exists("Data/teams/equipe-trois.json"), Is.False);
            var result = catalog.Tournaments.Single().Results.Single(x => x.OrganizationName != null);
            Assert.That(result.OrganizationName, Is.EqualTo("Equipe Trois"));
            Assert.That(result.OrganizationId, Is.Null);
            Assert.That(r.Notes.Any(n => n.Contains("Equipe Trois") && n.Contains("ap")), Is.True);
        }

        [Test]
        public void MissingRegionIsTreatedAsUnmapped()
        {
            _w.Put("Equipe Trois", "{{Infobox team|name=Equipe Trois}}");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Exists("Data/teams/equipe-trois.json"), Is.False);
        }

        [Test]
        public void DissolutionIsWrittenWhenReadableAndIsNullOtherwise()
        {
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", "2025-06"));
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Read("Data/teams/equipe-deux.json"), Does.Contain("\"dissolvedOn\": \"2025-06\""));
            Assert.That(_w.Read("Data/teams/equipe-un.json"), Does.Contain("\"dissolvedOn\": null"));
        }

        // QA 21, B21-5 : « disbanded » est le jour de la dissolution ; dissolvedOn, le premier jour sans la structure (exclu).
        [TestCase("2026-01-01", "2026-01-02")]
        [TestCase("2025-12-31", "2026-01-01")]
        [TestCase("2028-02-28", "2028-02-29")]
        [TestCase("2025", "2025")]
        public void ACompleteDissolutionDateIsWrittenAsTheNextDayAndAPartialOneAsIs(string disbanded, string written)
        {
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", disbanded));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Read("Data/teams/equipe-deux.json"), Does.Contain("\"dissolvedOn\": \"" + written + "\""));
        }

        [Test]
        public void ATeamDissolvedOnTheFirstDayOfTheTournamentKeepsItsResult()
        {
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", "2025-03-03"));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Read("Data/teams/equipe-deux.json"), Does.Contain("\"dissolvedOn\": \"2025-03-04\""));
            Assert.That(_w.Load().Tournaments.Single().Results.Any(x => x.OrganizationId == "equipe-deux"), Is.True);
        }

        [Test]
        public void ATeamDissolvedTheDayBeforeTheTournamentRefusesTheImport()
        {
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", "2025-03-02"));
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("equipe-deux").And.Contain("2025-03-03"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void ADissolutionOnTheLastAdmittedDayWritesNoFiche()
        {
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", "9998-12-31"));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Exists("Data/teams/equipe-deux.json"), Is.False);
            Assert.That(r.Notes.Any(n => n.Contains("Equipe Deux") && n.Contains("hors des dates admises")), Is.True);
        }

        [TestCase("bientot")]
        [TestCase("?")]
        public void UnreadableDissolutionWritesNoFicheAndKeepsAResultByName(string disbanded)
        {
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", disbanded));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Exists("Data/teams/equipe-deux.json"), Is.False, "jamais écrite comme active");
            Assert.That(r.Notes.Any(n => n.Contains("Equipe Deux") && n.Contains("dissolution illisible")), Is.True);
            var results = _w.Load().Tournaments.Single().Results;
            Assert.That(results.Single(x => x.OrganizationName == "Equipe Deux").OrganizationId, Is.Null);
            Assert.That(results.Count(x => x.OrganizationId != null), Is.EqualTo(3));
        }

        [Test]
        public void UnreadableDissolutionOfAFicheAlreadyInDataRefusesTheWholeImport()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux", "eu", "?"));
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("Equipe Deux").And.Contain("dissolution illisible").And.Contain("ne se régénère pas"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void NameFallsBackToTheTitle()
        {
            _w.Put("Equipe Un", "{{Infobox team|region=eu}}");
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Read("Data/teams/equipe-un.json"), Does.Contain("\"defaultName\": \"Equipe Un\""));
        }

        [Test]
        public void SlugCollisionRefusesTheSecondTitleAndKeepsItAsAName()
        {
            // « Équipe Un » et « Equipe Un » donnent le même identifiant : l'ordre ordinal (E avant É) décide, jamais l'ordre d'import.
            string accented = "Équipe Un";
            _w.Put(accented, ImportWorld.TeamBox(accented));
            _w.WriteCodes(("t01", "Equipe Un"), ("t02", "Equipe Deux"), ("t03", "Equipe Trois"), ("t04", accented));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            GameDataCatalog catalog = _w.Load();
            Assert.That(catalog.Organizations.Single(o => o.Id == "equipe-un").ExternalIds.Liquipedia, Is.EqualTo("Equipe Un"));
            Assert.That(catalog.Tournaments.Single().Results.Any(x => x.OrganizationName == accented), Is.True);
            Assert.That(r.Notes.Any(n => n.Contains("déjà pris")), Is.True);
        }

        [Test]
        public void AnExistingFileThatIsNotOurImportIsNeverOverwritten()
        {
            string fictional = File.ReadAllText(Path.Combine(_w.Root, "Data", "teams", "club-crown-static.json")).Replace("club-crown-static", "equipe-un");
            string path = Path.Combine(_w.Root, "Data", "teams", "equipe-un.json");
            File.WriteAllText(path, fictional);
            Assert.That(_w.Load().Errors, Is.Empty, "fiche fictive de départ valide");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(File.ReadAllText(path), Is.EqualTo(fictional));
            Assert.That(_w.Load().Tournaments.Single().Results.Any(x => x.OrganizationName == "Equipe Un"), Is.True);
            Assert.That(r.Notes.Any(n => n.Contains("n'est pas une fiche importée")), Is.True);
        }

        [Test]
        public void ASecondTitleWithTheSameSlugKeepsTheFirstFicheAndIsKeptAsAName()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            // la page « Equipe Un » devient une autre page dont le slug retombe sur le même fichier : on simule par un titre sans index
            string accented = "Équipe Un";
            _w.Put(accented, ImportWorld.TeamBox(accented));
            _w.WriteCodes(("t01", accented), ("t02", "Equipe Deux"), ("t03", "Equipe Trois"), ("t04", "Equipe Quatre"));
            string before = _w.Read("Data/teams/equipe-un.json");
            ImportReport r = _w.Apply();
            Assert.That(_w.Read("Data/teams/equipe-un.json"), Is.EqualTo(before));
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(r.Notes.Any(n => n.Contains("déjà pris")), Is.True);
        }

        [Test]
        public void TournamentEndingOnTheStateDayIsWrittenWithoutResultsAndWithoutTeams()
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: "2026-12-10", edate: "2026-12-14"));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            GameDataCatalog catalog = _w.Load();
            Assert.That(catalog.Tournaments.Single().Results, Is.Empty);
            Assert.That(catalog.Organizations.Count(o => o.Origin == EntityOrigin.Real), Is.EqualTo(0));
            Assert.That(r.Notes.Any(n => n.Contains("sans résultats")), Is.True);
            Assert.That(catalog.Tournaments.Single().Provenance.Notes, Does.Contain("Résultats non écrits"));
        }

        [Test]
        public void TournamentEndingTheDayBeforeGetsItsResults()
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: "2026-12-10", edate: "2026-12-13"));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Load().Tournaments.Single().Results.Count, Is.EqualTo(4));
        }

        [TestCase("D-Tier", "Major", "sans correspondance")]
        [TestCase("", "", "absent")]
        public void UnknownTierRefusesTheTournament(string tier, string publisher, string expected)
        {
            _w.PutTournament(ImportWorld.LeagueBox(tier: tier, publisher: publisher));
            Assert.That(Blocking(_w.Dry()), Does.Contain(expected));
        }

        [TestCase("S-Tier", "Other", "tier1-circuit")]
        [TestCase("S-Tier", "", "tier1-circuit")]
        [TestCase("A-Tier", "Other", "tier1-circuit")]
        [TestCase("B-Tier", "", "tier2-circuit")]
        [TestCase("C-Tier", "", "tier2-circuit")]
        public void TiersAreRangedByTheImportMap(string tier, string publisher, string circuit)
        {
            _w.PutTournament(ImportWorld.LeagueBox(tier: tier, publisher: publisher));
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Load().Tournaments.Single().CircuitId, Is.EqualTo(circuit));
        }

        [TestCase("B-Tier", "", "Qualifier")]
        [TestCase("S-Tier", "", "Showmatch")]
        [TestCase("A-Tier", "", "Misc")]
        [TestCase("S-Tier", "Major", "Showmatch")]
        public void ATierTypeWithoutAnEntryRefusesTheTournament(string tier, string publisher, string tierType)
        {
            _w.PutTournament(ImportWorld.LeagueBox(tier: tier, publisher: publisher, tierType: tierType));
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("type « " + tierType + " »").And.Contain("sans correspondance"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void AMajorQualifierTypeReachesTheMajorQualifierCircuit()
        {
            _w.PutTournament(ImportWorld.LeagueBox(tier: "S-Tier", publisher: "Major", tierType: "Qualifier"));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Load().Tournaments.Single().CircuitId, Is.EqualTo("major-qualifier"));
            Assert.That(_w.Load().Errors, Is.Empty);
        }

        [TestCase("2025-03", "2025-03-09")]
        [TestCase("2025-03-03", "2025")]
        [TestCase("", "2025-03-09")]
        public void PartialOrMissingDatesRefuseTheTournament(string s, string e)
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: s, edate: e));
            Assert.That(Blocking(_w.Dry()), Does.Contain("dates"));
        }

        [Test]
        public void UnknownVenueRefusesAndHybridIsAccepted()
        {
            _w.PutTournament(ImportWorld.LeagueBox(type: "Mixte"));
            Assert.That(Blocking(_w.Dry()), Does.Contain("lieu"));
            _w.PutTournament(ImportWorld.LeagueBox(type: "Online/Offline"));
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Load().Tournaments.Single().Venue, Is.EqualTo(Venue.Hybrid));
        }

        [TestCase("")]
        [TestCase("0")]
        [TestCase("beaucoup")]
        public void MissingOrUnreadablePrizeIsNullNotZero(string prize)
        {
            _w.PutTournament(ImportWorld.LeagueBox(prize: prize));
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Load().Tournaments.Single().PrizePool, Is.Null);
            Assert.That(_w.Read("Data/tournaments/coupe-fictive-alpha.json"), Does.Not.Contain("\"prizePool\": 0"));
        }

        [Test]
        public void CircuitAbsentFromTheEcosystemsOfTheDateGivesAClearReason()
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: "2019-03-03", edate: "2019-03-09"));
            Assert.That(Blocking(_w.Dry()), Does.Contain("aucun écosystème en vigueur le 2019-03-03"));
        }

        [Test]
        public void LeagueInfoboxMissingRefuses()
        {
            _w.PutTournament("Texte sans infobox");
            Assert.That(Blocking(_w.Dry()), Does.Contain("Infobox league attendue une fois"));
        }

        [Test]
        public void IncompleteRankingOfAFinishedTournamentRefusesEverything()
        {
            _w.Put(ImportWorld.Main, _w.Cache.TryRead(ImportWorld.Main).Wikitext.Replace("team_number=4", "team_number=5"));
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("classement"));
            Assert.That(_w.Fingerprint(), Does.Not.Contain("tournaments"));
        }

        [Test]
        public void AStateDateOlderThanTheOneWrittenIsRefused()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            NewDaySameRevisions("2026-12-13");
            Assert.That(Blocking(_w.Apply()), Does.Contain("plus récente"));
        }

        [Test]
        public void OutInsideTheProjectIsRefusedAndNothingIsWritten()
        {
            string inside = Path.Combine(_w.Root, "essai");
            ImportReport r = _w.Dry(inside);
            Assert.That(r.Refused, Is.True);
            Assert.That(Directory.Exists(inside), Is.False);
            Assert.That(Importer.IsInsideProject(_w.Root, _w.Root), Is.True);
            Assert.That(Importer.IsInsideProject(_w.Root, Path.Combine(_w.Root, "..", Path.GetFileName(_w.Root) + "-autre")), Is.False);
            Assert.That(Importer.IsInsideProject(_w.Root, _w.Root.ToUpperInvariant() + Path.DirectorySeparatorChar + "x"), Is.True);
        }

        [Test]
        public void AWorkFolderThatHoldsAnotherDataFolderIsNotDeleted()
        {
            string other = Path.Combine(Path.GetTempPath(), "em-import-foreign-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(other, "Data"));
            File.WriteAllText(Path.Combine(other, "Data", "precieux.txt"), "x");
            try
            {
                ImportReport r = _w.Dry(other);
                Assert.That(r.Refused, Is.True);
                Assert.That(File.Exists(Path.Combine(other, "Data", "precieux.txt")), Is.True);
            }
            finally { Directory.Delete(other, true); }
        }

        [Test]
        public void DryRunTwiceReusesItsOwnWorkFolder()
        {
            Assert.That(_w.Dry().Refused, Is.False);
            ImportReport again = _w.Dry();
            Assert.That(again.Refused, Is.False, Blocking(again));
            Assert.That(again.Created.Count, Is.EqualTo(5));
        }

        [Test]
        public void NoCacheRefusesWithoutThrowing()
        {
            Directory.Delete(Path.Combine(_w.Root, "Data", "_cache"), true);
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("cache absent"));
        }

        [Test]
        public void ADataFolderWithErrorsRefusesTheImport()
        {
            // Deux fiches de même identifiant : le dossier se charge, avec une erreur de validation.
            File.Copy(Path.Combine(_w.Root, "Data", "teams", "club-crown-static.json"), Path.Combine(_w.Root, "Data", "teams", "club-copie.json"));
            ImportReport r = _w.Dry();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("Data/ ne se charge pas sans erreur"));
            Assert.That(Directory.Exists(_w.Out), Is.False, "aucun dossier de travail créé");
        }

        [Test]
        public void ApplyLeavesNoTemporaryFolderBehind()
        {
            string before = string.Join("|", Directory.GetDirectories(Path.GetTempPath(), "em-import-????????????????????????????????").Select(Path.GetFileName).OrderBy(x => x));
            _w.Apply();
            string after = string.Join("|", Directory.GetDirectories(Path.GetTempPath(), "em-import-????????????????????????????????").Select(Path.GetFileName).OrderBy(x => x));
            Assert.That(after, Is.EqualTo(before));
        }

        [Test]
        public void ImportNeverTouchesTheCache()
        {
            string Snapshot() => string.Join("\n", Directory.GetFiles(_w.CacheDir).OrderBy(f => f, StringComparer.Ordinal).Select(f => f + ":" + File.GetLastWriteTimeUtc(f).Ticks + ":" + new FileInfo(f).Length));
            string before = Snapshot();
            _w.Dry();
            _w.Apply();
            Assert.That(Snapshot(), Is.EqualTo(before));
        }

        [Test]
        public async Task CliImportNeedsNoContactAndNoNetwork()
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--out", _w.Out, "--root", _w.Root }, name => null,
                () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, o, e, CancellationToken.None);
            Assert.That(code, Is.EqualTo(0), o.ToString() + e);
            Assert.That(o.ToString(), Does.Contain("essai à blanc").And.Contain("Créés : 5"));
            Assert.That(o.ToString(), Does.Not.Contain("Texte libre"), "aucun contenu de page dans le rapport");
        }

        [Test]
        public async Task CliApplyMovesTheFilesAndReportsThem()
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--apply", "--root", _w.Root }, name => null,
                () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, o, e, CancellationToken.None);
            Assert.That(code, Is.EqualTo(0), o.ToString() + e);
            Assert.That(o.ToString(), Does.Contain("fichier(s) écrit(s) dans Data/"));
            Assert.That(_w.Exists("Data/tournaments/coupe-fictive-alpha.json"), Is.True);
        }

        [TestCase("--import|T|--out|{INSIDE}", 2)]
        [TestCase("--import|T", 2)]
        [TestCase("--import|T|--apply|--out|x", 2)]
        [TestCase("--out|x", 2)]
        [TestCase("--apply", 2)]
        [TestCase("--import|T|--pages|A", 2)]
        [TestCase("--import|T|--teams|T", 2)]
        public async Task CliArgumentErrorsGiveCode2(string args, int expected)
        {
            string[] list = args.Replace("{INSIDE}", Path.Combine(_w.Root, "essai")).Replace("|T", "|" + ImportWorld.Main).Split('|');
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(list.Concat(new[] { "--root", _w.Root }).ToArray(), n => null, () => throw new InvalidOperationException("aucune connexion"),
                new FakeClock(), () => _w.Root, o, e, CancellationToken.None);
            Assert.That(code, Is.EqualTo(expected), o.ToString() + e);
            Assert.That(Directory.Exists(Path.Combine(_w.Root, "essai")), Is.False);
        }

        [Test]
        public async Task CliRefusalGivesCode1AndWritesNothing()
        {
            File.Delete(_w.Cache.PathFor("Equipe Un"));
            string before = _w.Fingerprint();
            var o = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--apply", "--root", _w.Root }, name => null,
                () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, o, new StringWriter(), CancellationToken.None);
            Assert.That(code, Is.EqualTo(1));
            Assert.That(o.ToString(), Does.Contain("Import refusé"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void HandmadeCustomPrefixedTitleGetsATypePrefixedId()
        {
            string title = "Custom Club Fictif";
            _w.Put(title, ImportWorld.TeamBox(title));
            _w.WriteCodes(("t01", title), ("t02", "Equipe Deux"), ("t03", "Equipe Trois"), ("t04", "Equipe Quatre"));
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Exists("Data/teams/team-custom-club-fictif.json"), Is.True);
            Assert.That(_w.Load().Errors, Is.Empty);
        }

        [Test]
        public void ReimportWithAnotherTournamentKeepsTheFirstOneUntouched()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            string first = _w.Read("Data/tournaments/coupe-fictive-alpha.json");
            // une seconde page de tournoi, mêmes équipes, jour inchangé
            string second = "Coupe Fictive Beta";
            string main = Fixtures.MainPage("1,1,2", "|tournament1=#Finale", 4).Replace("{{Infobox league|name=Coupe fictive|team_number=4}}", ImportWorld.LeagueBox(sdate: "2025-04-03", edate: "2025-04-09", name: "Beta"));
            _w.Put(second, main);
            _w.Put(second + "/Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _));
            ImportReport r = Importer.Run(new ImportOptions { ProjectRoot = _w.Root, Title = second, Apply = true });
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Read("Data/tournaments/coupe-fictive-alpha.json"), Is.EqualTo(first));
            Assert.That(_w.Exists("Data/tournaments/coupe-fictive-beta.json"), Is.True);
            Assert.That(_w.Load().Errors, Is.Empty);
        }
    }
}
