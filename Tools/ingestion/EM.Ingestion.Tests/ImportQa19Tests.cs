using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EM.Data;
using EM.Data.Json;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Organizations;
using NUnit.Framework;

namespace EM.Ingestion.Tests
{
    /// <summary>
    /// Relecture QA 19 de l'import (ADR-046) : promotion sûre (journal, sauvegardes, restauration), réimport (index complet, tournois
    /// revérifiés avec leurs pages citées), garde des fiches possédées, verrou, chemins de --out. Racines fictives seulement.
    /// </summary>
    [TestFixture]
    public class ImportPromotionTests
    {
        private ImportWorld _w;

        [SetUp]
        public void SetUp()
        {
            _w = new ImportWorld();
            _w.PutTournament();
        }

        [TearDown]
        public void TearDown() => _w.Dispose();

        private static string Blocking(ImportReport r) => string.Join("\n", r.Blocking);

        private static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        private ImportReport Apply(Action<string> hook) =>
            Importer.Run(new ImportOptions { ProjectRoot = _w.Root, Title = ImportWorld.Main, Apply = true, PromotionStep = hook });

        private List<string> RecordSteps()
        {
            var steps = new List<string>();
            using (var probe = new ImportWorld())
            {
                probe.PutTournament();
                var r = Importer.Run(new ImportOptions { ProjectRoot = probe.Root, Title = ImportWorld.Main, Apply = true, PromotionStep = steps.Add });
                Assert.That(r.Refused, Is.False, string.Join("\n", r.Blocking));
            }

            return steps;
        }

        [Test]
        public void ThePromotionStepsAreSaveJournalOneReplacementPerFileThenEnd()
        {
            List<string> steps = RecordSteps();
            Assert.That(steps.Take(2), Is.EqualTo(new[] { "sauvegarde", "journal" }));
            Assert.That(steps.Last(), Is.EqualTo("fin"));
            Assert.That(steps[steps.Count - 2], Is.EqualTo("remplacement:Data/world/data-state/etat-cs.json"), "la date d'état est remplacée en dernier");
            Assert.That(steps.Count(x => x.StartsWith("remplacement:", StringComparison.Ordinal)), Is.EqualTo(7));
        }

        [Test]
        public void ASuccessfulApplyLeavesNoJournalNoBackupAndNoTemporaryFile()
        {
            ImportReport r = Apply(null);
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(r.Written, Is.EqualTo(r.Promoted));
            Assert.That(Directory.Exists(Path.Combine(_w.Root, "Data", Importer.JournalFolder)), Is.False);
            Assert.That(Directory.GetFiles(Path.Combine(_w.Root, "Data"), "*" + Importer.TempSuffix, SearchOption.AllDirectories), Is.Empty);
            Assert.That(r.PromotionFailure, Is.Null);
        }

        [Test]
        public void AFailureAtAnyStepOfAFirstImportRestoresDataExactly()
        {
            List<string> steps = RecordSteps();
            for (int i = 0; i < steps.Count; i++)
            {
                using (var world = new ImportWorld())
                {
                    world.PutTournament();
                    string before = world.Fingerprint();
                    int at = i;
                    int seen = 0;
                    ImportReport r = Importer.Run(new ImportOptions
                    {
                        ProjectRoot = world.Root, Title = ImportWorld.Main, Apply = true,
                        PromotionStep = step => { if (seen++ == at) throw new IOException("échec injecté"); },
                    });
                    string label = "étape " + i + " (" + steps[i] + ")";
                    Assert.That(r.PromotionFailure, Does.Contain("IOException").And.Contain(steps[i]), label);
                    Assert.That(r.RestoreProblems, Is.Empty, label);
                    Assert.That(world.Fingerprint(), Is.EqualTo(before), label);
                    Assert.That(Importer.JournalExists(world.Root), Is.False, label);
                    Assert.That(r.Removed.Count + r.Restored.Count, Is.EqualTo(r.Written.Count), label + " : ce qui a été écrit est exactement ce qui est annulé");
                    Assert.That(world.Load().StateDateOf("cs"), Is.Null, label);
                }
            }
        }

        [Test]
        public void AFailureAtAnyStepOfAReimportRestoresTheModifiedFilesToTheirOldContent()
        {
            Assert.That(_w.Apply().Refused, Is.False);
            string day = "2026-12-15";
            _w.Day = day;
            var cache = _w.Cache;
            foreach (string title in new[] { ImportWorld.Main, ImportWorld.Phase }.Concat(ImportWorld.Teams))
                cache.MarkVerified(title, cache.TryRead(title), day, "2026-12-15T09:00:00Z");
            _w.WriteCodes(ImportWorld.Codes.Zip(ImportWorld.Teams, (c, t) => (c, t)).ToArray());
            _w.Put("Equipe Deux", ImportWorld.TeamBox("Equipe Deux Renommee"), day, 9);
            string before = _w.Fingerprint();
            var steps = new List<string>();
            ImportReport dry = Importer.Run(new ImportOptions { ProjectRoot = _w.Root, Title = ImportWorld.Main, OutDir = _w.Out });
            Assert.That(dry.Refused, Is.False, Blocking(dry));
            int count = 2 + dry.Promoted.Count + 1;
            for (int i = 0; i < count; i++)
            {
                int at = i;
                int seen = 0;
                ImportReport r = Apply(step => { if (seen++ == at) throw new IOException("échec injecté"); });
                Assert.That(r.PromotionFailure, Is.Not.Null, "étape " + i);
                Assert.That(r.RestoreProblems, Is.Empty);
                Assert.That(_w.Fingerprint(), Is.EqualTo(before), "étape " + i);
                Assert.That(Importer.JournalExists(_w.Root), Is.False);
            }

            Assert.That(Apply(null).Refused, Is.False, "l'import complet réussit ensuite");
            Assert.That(_w.Read("Data/teams/equipe-deux.json"), Does.Contain("Equipe Deux Renommee"));
            Assert.That(steps, Is.Empty);
        }

        [Test]
        public void ACrashAtAnyStepLeavesAJournalThatTheNextApplyRestoresBeforeAnythingElse()
        {
            List<string> steps = RecordSteps();
            string cleanFingerprint;
            using (var clean = new ImportWorld())
            {
                clean.PutTournament();
                Assert.That(clean.Apply().Refused, Is.False);
                cleanFingerprint = clean.Fingerprint();
            }

            for (int i = 0; i < steps.Count; i++)
            {
                using (var world = new ImportWorld())
                {
                    world.PutTournament();
                    string before = world.Fingerprint();
                    int at = i;
                    int seen = 0;
                    string label = "étape " + i + " (" + steps[i] + ")";
                    Assert.Throws<SimulatedCrash>(() => Importer.Run(new ImportOptions
                    {
                        ProjectRoot = world.Root, Title = ImportWorld.Main, Apply = true,
                        PromotionStep = step => { if (seen++ == at) throw new SimulatedCrash(step); },
                    }), label);
                    if (i >= 1)
                    {
                        Assert.That(Importer.JournalExists(world.Root), Is.True, label);
                        ImportReport dry = world.Dry();
                        Assert.That(dry.Refused, Is.True, label);
                        Assert.That(string.Join("\n", dry.Blocking), Does.Contain("interrompu").And.Contain("--apply"), label);
                        Assert.That(ValidatorReport.RootErrors(world.Root).Any(e => e.Contains("interrompu")), Is.True, label);
                    }

                    // Relance : le journal est défait d'abord ; ici l'import est refusé, donc Data/ doit être comme avant.
                    File.Delete(world.Cache.PathFor("Equipe Un"));
                    ImportReport refused = world.Apply();
                    Assert.That(refused.Refused, Is.True, label);
                    Assert.That(world.Fingerprint(), Is.EqualTo(before), label);
                    Assert.That(Importer.JournalExists(world.Root), Is.False, label);
                    Assert.That(refused.RecoveryIncomplete, Is.False, label);

                    // Relance suivante, cache complet : l'import réussit comme sans interruption.
                    world.PutTournament();
                    ImportReport again = world.Apply();
                    Assert.That(again.Refused, Is.False, label + " : " + string.Join("\n", again.Blocking));
                    Assert.That(world.Fingerprint(), Is.EqualTo(cleanFingerprint), label);
                }
            }
        }

        [Test]
        public void ACrashThenAnApplyThatContinuesReportsWhatItRestored()
        {
            int seen = 0;
            string last = null;
            string stopAt = RecordSteps().Last(s => s.StartsWith("remplacement:", StringComparison.Ordinal));
            Assert.Throws<SimulatedCrash>(() => Apply(step => { last = step; if (step == stopAt) throw new SimulatedCrash(step); seen++; }));
            Assert.That(seen, Is.GreaterThan(2));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(r.Recovery[0], Does.Contain("Data/ restauré (1 fichier(s) remis en l'état, 5 fichier(s) créé(s) supprimé(s))"), "licences remises, quatre structures et le tournoi retirés avant la reprise");
            Assert.That(r.Recovery, Does.Contain("restauré : Data/LICENSES.md"));
            Assert.That(_w.Load().Errors, Is.Empty);
            Assert.That(last, Is.EqualTo(stopAt));
        }

        [Test]
        public void ACrashAfterTheJournalIsCompleteButBeforeTheFirstReplacementRestoresNothingAndSaysSo()
        {
            Assert.Throws<SimulatedCrash>(() => Apply(step => { if (step.StartsWith("remplacement:", StringComparison.Ordinal)) throw new SimulatedCrash(step); }));
            string before = _w.Fingerprint();
            Assert.That(Importer.JournalExists(_w.Root), Is.True);
            ImportReport r = _w.Apply();
            Assert.That(r.Recovery[0], Does.Contain("0 fichier(s) remis en l'état, 0 fichier(s) créé(s) supprimé(s)"));
            Assert.That(r.Refused, Is.False);
            Assert.That(before, Is.Not.EqualTo(_w.Fingerprint()), "puis l'import se fait");
        }

        [Test]
        public void ARestorationThatFailsKeepsTheJournalAndTheNextApplyFinishesIt()
        {
            Assume.That(IsWindows, "verrou de fichier propre à Windows");
            FileStream held = null;
            try
            {
                ImportReport r = Apply(step =>
                {
                    if (step == "remplacement:Data/world/data-state/etat-cs.json")
                    {
                        // Un fichier déjà créé est tenu ouvert : la restauration ne peut pas le supprimer.
                        held = new FileStream(Path.Combine(_w.Root, "Data", "tournaments", "coupe-fictive-alpha.json"), FileMode.Open, FileAccess.Read, FileShare.Read);
                        throw new IOException("échec injecté");
                    }
                });
                Assert.That(r.PromotionFailure, Is.Not.Null);
                Assert.That(r.RestoreProblems.Single(), Does.Contain("coupe-fictive-alpha.json"));
                Assert.That(Importer.JournalExists(_w.Root), Is.True, "journal conservé");
                Assert.That(ValidatorReport.RootErrors(_w.Root).Any(e => e.Contains("interrompu")), Is.True);

                ImportReport stuck = _w.Apply();
                Assert.That(stuck.RecoveryIncomplete, Is.True);
                Assert.That(stuck.RestoreProblems, Is.Not.Empty);
                Assert.That(stuck.Written, Is.Empty, "rien de plus n'est écrit tant que la restauration n'est pas finie");
            }
            finally
            {
                held?.Dispose();
            }

            ImportReport done = _w.Apply();
            Assert.That(done.Refused, Is.False, Blocking(done));
            Assert.That(done.Recovery[0], Does.Contain("Data/ restauré"));
            Assert.That(Importer.JournalExists(_w.Root), Is.False);
            Assert.That(_w.Load().Errors, Is.Empty);
        }

        [Test]
        public async Task ALockedStateFileGivesTheExactMessageWhatWasWrittenAndRestored()
        {
            Assume.That(IsWindows, "verrou de fichier propre à Windows");
            string before = _w.Fingerprint();
            var o = new StringWriter();
            int code;
            using (new FileStream(Path.Combine(_w.Root, "Data", "world", "data-state", "etat-cs.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--apply", "--root", _w.Root }, n => null,
                    () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, o, new StringWriter(), CancellationToken.None);
                Assert.That(_w.Fingerprint(), Is.EqualTo(before), "Data/ est comme avant");
            }

            string text = o.ToString();
            Assert.That(code, Is.EqualTo(1));
            Assert.That(text, Does.Contain("Échec pendant l'écriture dans Data/").And.Contain("Exception").And.Contain("remplacement:Data/world/data-state/etat-cs.json"));
            Assert.That(text, Does.Contain("Écrits avant l'échec : Data/teams/equipe-deux.json").And.Contain("Data/tournaments/coupe-fictive-alpha.json").And.Contain("Data/LICENSES.md"));
            Assert.That(text, Does.Contain("Restauration complète : 1 fichier(s) remis en l'état, 5 fichier(s) créé(s) supprimé(s). Data/ est comme avant."));
            Assert.That(text.Split(new[] { "Restauré : Data/LICENSES.md" }, StringSplitOptions.None).Length, Is.EqualTo(2), "chaque restauration n'est dite qu'une fois");
            Assert.That(text, Does.Not.Contain("Rien n'a été écrit").And.Not.Contain("rien n'a été écrit"));
        }

        [Test]
        public async Task ARefusalSaysThisImportWroteNothing()
        {
            File.Delete(_w.Cache.PathFor("Equipe Un"));
            var o = new StringWriter();
            int code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--apply", "--root", _w.Root }, n => null,
                () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, o, new StringWriter(), CancellationToken.None);
            Assert.That(code, Is.EqualTo(1));
            Assert.That(o.ToString(), Does.Contain("Import refusé : cet import n'a rien écrit dans Data/"));
        }

        [Test]
        public async Task AnImportHoldingTheCacheLockIsRefusedByAnotherImport()
        {
            string before = _w.Fingerprint();
            var e = new StringWriter();
            int code;
            using (RunLock.Acquire(Path.Combine(_w.CacheDir, PageCache.LockFileName)))
            {
                code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--apply", "--root", _w.Root }, n => null,
                    () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, new StringWriter(), e, CancellationToken.None);
            }

            Assert.That(code, Is.EqualTo(1));
            Assert.That(e.ToString(), Does.Contain("verrou"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public async Task TheImportReleasesTheCacheLockWhenItEnds()
        {
            int code = await Cli.RunAsync(new[] { "--import", ImportWorld.Main, "--out", _w.Out, "--root", _w.Root }, n => null,
                () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, new StringWriter(), new StringWriter(), CancellationToken.None);
            Assert.That(code, Is.EqualTo(0));
            using (RunLock.Acquire(Path.Combine(_w.CacheDir, PageCache.LockFileName))) { }
        }
    }

    [TestFixture]
    public class ImportReimportTests
    {
        private const string Beta = "Coupe Fictive Beta";
        private ImportWorld _w;

        [SetUp]
        public void SetUp() => _w = new ImportWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        private static string Blocking(ImportReport r) => string.Join("\n", r.Blocking);

        private void NewDay(string day)
        {
            _w.Day = day;
            var cache = _w.Cache;
            foreach (string title in new[] { ImportWorld.Main, ImportWorld.Phase }.Concat(ImportWorld.Teams))
                cache.MarkVerified(title, cache.TryRead(title), day, day + "T09:00:00Z");
            _w.WriteCodes(ImportWorld.Codes.Zip(ImportWorld.Teams, (c, t) => (c, t)).ToArray());
        }

        private void PutBeta(string day)
        {
            string main = Fixtures.MainPage("1,1,2", "|tournament1=#Finale", 4).Replace("{{Infobox league|name=Coupe fictive|team_number=4}}",
                ImportWorld.LeagueBox(sdate: "2025-04-03", edate: "2025-04-09", name: "Beta"));
            _w.Put(Beta, main, day);
            _w.Put(Beta + "/Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _), day);
        }

        private ImportReport ImportBeta() => Importer.Run(new ImportOptions { ProjectRoot = _w.Root, Title = Beta, Apply = true });

        // --- I1 : toute entité réelle doit se relire ---

        [Test]
        public void ARealFicheWithoutALiquipediaIdentifierBlocksTheStateDateAndIsListed()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            Organization stray = JsonDataLoader.LoadFile<Organization>(Path.Combine(_w.Root, "Data", "teams", "equipe-un.json"));
            stray.Id = "equipe-sourcee-ailleurs";
            stray.ExternalIds = new ExternalIds();
            stray.DefaultName = "Equipe Sourcee Ailleurs";
            stray.Provenance.Sources = new List<string> { "Source fictive hors Liquipedia, consulté le 2026-12-14" };
            DataJsonWriter.WriteEntity(_w.Root, stray);
            Assert.That(_w.Load().Errors, Is.Empty, "fiche de départ valide");
            NewDay("2026-12-15");
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("hors de l'index").And.Contain("structure equipe-sourcee-ailleurs"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
            Assert.That(_w.Load().StateDateOf("cs"), Is.EqualTo(new DateTime(2026, 12, 14)), "la date d'état n'avance pas");
        }

        // --- I2 : tournois de l'index revérifiés avec leurs pages ---

        [Test]
        public void ATournamentWrittenWithoutResultsThenFinishedBlocksTheNextImportAndGivesTheCommand()
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: "2026-12-10", edate: "2026-12-14"));
            Assert.That(_w.Apply().Refused, Is.False);
            Assert.That(_w.Load().Tournaments.Single().Results, Is.Empty);
            NewDay("2026-12-15");
            PutBeta("2026-12-15");
            string before = _w.Fingerprint();
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("« Coupe Fictive Alpha » : fini le 2026-12-14 et écrit sans résultats").And.Contain("--import \"Coupe Fictive Alpha\" --apply"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void ReimportingThatTournamentItselfThenWritesItsResults()
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: "2026-12-10", edate: "2026-12-14"));
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Load().Tournaments.Single().Results.Count, Is.EqualTo(4));
            Assert.That(_w.Load().StateDateOf("cs"), Is.EqualTo(new DateTime(2026, 12, 15)));
        }

        [Test]
        public void ASubPageCitedByAnIndexedTournamentLeftOnAnotherDayBlocks()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            var cache = _w.Cache;
            PageRecord phase = cache.TryRead(ImportWorld.Phase);
            phase.VerifiedLocalDay = "2026-12-14";
            cache.Write(phase);
            PutBeta("2026-12-15");
            string before = _w.Fingerprint();
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("jours de consultation différents").And.Contain(ImportWorld.Phase));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void ASubPageCitedByAnIndexedTournamentAbsentFromTheCacheBlocks()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            File.Delete(_w.Cache.PathFor(ImportWorld.Phase));
            PutBeta("2026-12-15");
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("page citée par une fiche de Data/").And.Contain(ImportWorld.Phase));
        }

        [TestCase("main")]
        [TestCase("sub")]
        public void AnIndexedTournamentWhosePageChangedRevisionBlocksTheOtherImport(string which)
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            string title = which == "main" ? ImportWorld.Main : ImportWorld.Phase;
            _w.Put(title, _w.Cache.TryRead(title).Wikitext, "2026-12-15", 9);
            PutBeta("2026-12-15");
            string before = _w.Fingerprint();
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("« " + ImportWorld.Main + " »").And.Contain("« " + title + " » a une autre révision (9) que sa fiche (7)").And.Contain("--import \"" + ImportWorld.Main + "\" --apply"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
            Assert.That(_w.Exists("Data/tournaments/coupe-fictive-beta.json"), Is.False);
        }

        [Test]
        public void ARevisionWhoseNumberIsOnlyAPrefixOfTheOneInTheSourceIsStillADifference()
        {
            // « oldid=7 » est une sous-chaîne de « oldid=71 » : la comparaison se fait sur le nombre analysé.
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            _w.Put(ImportWorld.Main, _w.Cache.TryRead(ImportWorld.Main).Wikitext, "2026-12-15", 71);
            PutBeta("2026-12-15");
            Assert.That(Blocking(ImportBeta()), Does.Contain("autre révision (71) que sa fiche (7)"));
        }

        // --- M10 : un titre d'équipe qui est celui d'un tournoi de Data/ ---

        [Test]
        public void ARankedTeamWhoseTitleIsAnIndexedTournamentIsRefusedWithThatReason()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            PutBeta("2026-12-15");
            _w.WriteCodes(("t01", "Equipe Un"), ("t02", "Equipe Deux"), ("t03", "Equipe Trois"), ("t04", ImportWorld.Main));
            string before = _w.Fingerprint();
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("ce titre est déjà celui d'un tournoi de Data/"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        // --- M9 : région disparue de la table pour une fiche de l'index ---

        [Test]
        public void AnIndexedStructureWhoseRegionLeftTheImportMapRefusesEverythingAndKeepsData()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            string path = Path.Combine(_w.Root, "Data", "world", "import-maps", "liquipedia-cs.json");
            ImportMap map = JsonDataLoader.LoadFile<ImportMap>(path);
            map.Regions.RemoveAll(r => r.SourceRegion == "eu");
            File.WriteAllText(path, DataJsonWriter.Serialize(map));
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("n'a plus de correspondance").And.Contain("la fiche de Data/ ne se régénère pas"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
        }

        // --- M2 : garde de propriété d'un fichier ---

        [Test]
        public void AFileOfARealFicheOfAnotherTitleIsNotFreeButTheSameTitleIsOurs()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            GameDataCatalog catalog = _w.Load();
            Assert.That(Importer.FileIsFreeOrOwned(_w.Root, catalog, Importer.TeamsFolder, "equipe-un", "Equipe Un"), Is.True);
            Assert.That(Importer.FileIsFreeOrOwned(_w.Root, catalog, Importer.TeamsFolder, "equipe-un", "equipe_Un"), Is.True, "titre normalisé");
            Assert.That(Importer.FileIsFreeOrOwned(_w.Root, catalog, Importer.TeamsFolder, "equipe-un", "Autre Titre"), Is.False);
            Assert.That(Importer.FileIsFreeOrOwned(_w.Root, catalog, Importer.TeamsFolder, "equipe-libre", "Autre Titre"), Is.True);
            Assert.That(Importer.FileIsFreeOrOwned(_w.Root, catalog, Importer.TournamentsFolder, "coupe-fictive-alpha", ImportWorld.Main), Is.True);
            Assert.That(Importer.FileIsFreeOrOwned(_w.Root, catalog, Importer.TournamentsFolder, "coupe-fictive-alpha", "Autre Coupe"), Is.False);
        }

        // --- m1 : --out contourné ---

        [Test]
        public void AnExtendedLengthOutPathInsideTheProjectIsRefused()
        {
            Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), "préfixe \\\\?\\ propre à Windows");
            _w.PutTournament();
            string inside = @"\\?\" + Path.Combine(_w.Root, "essai-a");
            Assert.That(Importer.IsInsideProject(_w.Root, inside), Is.True);
            ImportReport r = _w.Dry(inside);
            Assert.That(r.Refused, Is.True);
            Assert.That(Directory.Exists(Path.Combine(_w.Root, "essai-a")), Is.False);
            Assert.That(Directory.Exists(Path.Combine(_w.Root, "Data", "essai-a")), Is.False);
        }

        [Test]
        public void AnExtendedLengthProjectRootAndADotDotPathResolveToTheSameFolder()
        {
            Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), "préfixe \\\\?\\ propre à Windows");
            Assert.That(Importer.IsInsideProject(@"\\?\" + _w.Root, Path.Combine(_w.Root, "x", "..", "y")), Is.True);
            Assert.That(Importer.IsInsideProject(_w.Root, Path.Combine(Path.GetTempPath(), "em-hors-projet-" + Guid.NewGuid().ToString("N"))), Is.False);
        }

        [Test]
        public void AJunctionFromOutsideTheProjectToTheProjectIsRefused()
        {
            Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), "jonction propre à Windows");
            string link = Path.Combine(Path.GetTempPath(), "em-jonction-" + Guid.NewGuid().ToString("N"));
            var start = new ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + _w.Root + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                Assume.That(process.ExitCode, Is.EqualTo(0), "jonction non créée");
            }

            try
            {
                string through = Path.Combine(link, "essai");
                Assert.That(Importer.IsInsideProject(_w.Root, through), Is.True);
                _w.PutTournament();
                ImportReport r = _w.Dry(through);
                Assert.That(r.Refused, Is.True);
                Assert.That(Directory.Exists(Path.Combine(_w.Root, "essai")), Is.False);
            }
            finally
            {
                Directory.Delete(link, false); // ne supprime que la jonction
            }
        }
    }
}
