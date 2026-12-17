using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EM.Data;
using EM.Data.Json;
using EM.Data.Migrations;
using EM.Sim.Core.Common;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Sim.Core.World;
using EM.Sim.Games.CounterStrike.Meta;
using EM.Sim.Core.Competition;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>DataJsonWriter (style des fichiers, aller-retour) et DataMigrator (version 0 vers version 1).</summary>
    public sealed class WriterAndMigrationTests
    {
        /// <summary>Fixture, et lecture du fichier écrit : validée, puis réécrite à l'identique.</summary>
        private static readonly object[] RoundTrips =
        {
            new object[] { "joueur fictif", (Func<IDataEntity>)(() => TestPeople.FictionalPlayer()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<Player>(p)) },
            new object[] { "joueur réel", (Func<IDataEntity>)(() => TestPeople.RealPlayer()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<Player>(p)) },
            new object[] { "joueur personnalisé", (Func<IDataEntity>)(() => TestPeople.CustomPlayer()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<Player>(p)) },
            new object[] { "staff", (Func<IDataEntity>)(() => TestPacks.RealStaff()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<StaffMember>(p)) },
            new object[] { "structure", (Func<IDataEntity>)(() => TestWorld.Organization()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<Organization>(p)) },
            new object[] { "structure réelle", (Func<IDataEntity>)(() => TestPacks.RealOrganization()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<Organization>(p)) },
            new object[] { "tournoi", (Func<IDataEntity>)(() => TestCompetitionAndMeta.Tournament()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<Tournament>(p)) },
            new object[] { "technologie", (Func<IDataEntity>)(() => TestCompetitionAndMeta.Technology()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<TacticalTechnology>(p)) },
            new object[] { "paramètres du monde", (Func<IDataEntity>)(() => TestWorld.WorldParams()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<WorldParams>(p)) },
            new object[] { "modèle de niveau", (Func<IDataEntity>)(() => TestRatings.Model()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<RatingModel>(p)) },
            new object[] { "date d'état sans date", (Func<IDataEntity>)(() => TestDataStates.State(null)), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<DataState>(p)) },
            new object[] { "date d'état écrite", (Func<IDataEntity>)(() => TestDataStates.State(new DateTime(2026, 3, 5))), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<DataState>(p)) },
            new object[] { "table d'import", (Func<IDataEntity>)(() => TestImportMaps.Map()), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<ImportMap>(p)) },
            new object[] { "manifeste", (Func<IDataEntity>)(() => TestPacks.Manifest("reel-test", PackKind.Real)), (Func<string, IDataEntity>)(p => JsonDataLoader.LoadFile<PackManifest>(p)) },
        };

        [TestCaseSource(nameof(RoundTrips))]
        public void A_written_entity_is_read_back_valid_and_identical(string name, Func<IDataEntity> make, Func<string, IDataEntity> load)
        {
            using (var root = TestRoot.Create(false))
            {
                var original = make();
                string path = root.Write(Path.Combine(root.Data, original.Id + ".json"), DataJsonWriter.Serialize(original));
                var loaded = load(path);
                Assert.That(loaded.Validate(), Is.Empty, name + " : " + string.Join(" ; ", loaded.Validate()));
                Assert.That(DataJsonWriter.Serialize(loaded), Is.EqualTo(DataJsonWriter.Serialize(original)), name);
            }
        }

        /// <summary>
        /// Chaque dossier que lit le catalogue est connu du migrateur (sinon ses fichiers ne migrent pas) et de l'écrivain,
        /// et l'écrivain n'écrit que là où le catalogue lit (relecture du 2026-12-13, constat 10). Listes privées, lues par
        /// réflexion : un nouveau type oublié dans l'une d'elles fait échouer ce test.
        /// </summary>
        [Test]
        public void Every_base_folder_is_known_to_the_migrator_and_the_writer()
        {
            var read = PrivateStatic<string[]>(typeof(GameDataCatalog), "BaseFolders");
            var migrated = PrivateStatic<string[]>(typeof(DataMigrator), "DataFolders");
            var written = PrivateStatic<Dictionary<Type, string>>(typeof(DataJsonWriter), "DataFolders");
            Assert.That(read, Is.Not.Empty);
            foreach (var folder in read)
            {
                Assert.That(migrated, Has.Member(folder), "migrateur : " + folder);
                Assert.That(written.Values.ToList(), Has.Member(folder), "écrivain : " + folder);
            }

            foreach (var folder in written.Values) Assert.That(read, Has.Member(folder), "l'écrivain écrit hors des dossiers lus : " + folder);
        }

        private static T PrivateStatic<T>(Type type, string name)
        {
            var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(field, Is.Not.Null, type.Name + "." + name);
            return (T)field.GetValue(null);
        }

        [Test]
        public void A_read_back_player_keeps_its_partial_dates_decimals_and_provenance()
        {
            using (var root = TestRoot.Create(false))
            {
                var original = TestPeople.RealPlayer();
                string path = root.Write(Path.Combine(root.Data, "p.json"), DataJsonWriter.Serialize(original));
                var loaded = JsonDataLoader.LoadFile<Player>(path);
                Assert.That(loaded.Birth.Date, Is.EqualTo(new PartialDate(2001)));
                Assert.That(loaded.Memberships[0].ValidUntil, Is.EqualTo(new PartialDate(2021, 3)));
                Assert.That(loaded.Memberships[1].ValidUntil, Is.Null);
                Assert.That(loaded.Ratings[0].AsOf, Is.EqualTo(new DateTime(2026, 1, 1)));
                Assert.That(loaded.Ratings[0].Technical.Awp, Is.EqualTo(16.5));
                Assert.That(loaded.Ratings[0].Provenance.Status, Is.EqualTo(ProvenanceStatus.Estimated));
                Assert.That(loaded.Provenance.Sources, Is.EqualTo(original.Provenance.Sources));
            }
        }

        [Test]
        public void The_writer_follows_the_style_of_the_data_files()
        {
            string text = DataJsonWriter.Serialize(TestPeople.FictionalPlayer());
            Assert.That(text, Does.EndWith("}\n"));
            Assert.That(text, Does.Not.Contain("\r"));
            Assert.That(text, Does.StartWith("{\n  \"schemaVersion\": 1,\n"));
            StringAssert.Contains("\"origin\": \"Fictional\"", text);
            StringAssert.Contains("\"nationalities\": [\"fr\"]", text);
            StringAssert.Contains("\"date\": \"2003-04-12\"", text);
            StringAssert.Contains("\"expires\": \"2026-12\"", text);
            StringAssert.Contains("\"validUntil\": null", text);
            Assert.That(text, Does.Not.Contain("externalIds"), "un champ nul sans [MustBeWritten] est omis");
            Assert.That(text, Does.Not.Contain("effectivePersonality"), "une propriété calculée ne s'écrit pas");
        }

        [Test]
        public void The_writer_creates_the_folder_and_writes_utf8_without_a_bom()
        {
            using (var root = TestRoot.Create(false))
            {
                string path = Path.Combine(root.Root, "sous", "dossier", "x.json");
                DataJsonWriter.WriteFile(path, "{\n  \"nom\": \"é\"\n}\n");
                byte[] bytes = File.ReadAllBytes(path);
                Assert.That(bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }));
                Assert.That(bytes, Does.Contain((byte)0xC3));
            }
        }

        // --- Migration ---

        private static JObject ClubV0(object until)
        {
            return new JObject
            {
                ["id"] = "club-ancien",
                ["defaultName"] = "Club ancien",
                ["regionId"] = "europe",
                ["activeFromYear"] = 2015,
                ["activeUntilYear"] = until == null ? JValue.CreateNull() : new JValue(until),
                ["startingCash"] = 2000000,
                ["monthlyUpkeep"] = 150000,
                ["transferBudget"] = 500000,
                ["sponsorIds"] = new JArray("sponsor-a"),
                ["hasGamingHouse"] = true,
                ["reputation"] = 0.8,
                ["fanBase"] = 500000,
                ["currentCircuitId"] = "tier2",
                ["dna"] = new JObject
                {
                    ["playstyle"] = "Structured",
                    ["iglAuthority"] = "Dictatorial",
                    ["hierarchy"] = "IglCentric",
                    ["systemRigidity"] = 0.8,
                    ["cohesion"] = 0.75,
                    ["morale"] = 0.7,
                    ["egoTension"] = 0.2,
                    ["inCrisis"] = false,
                    ["mapBooks"] = new JArray(new JObject { ["mapId"] = "map-a", ["maturity"] = 0.9 }),
                },
                ["expectations"] = new JObject { ["minimumTierRank"] = 2, ["patience"] = 0.5, ["fanPressure"] = 0.7 },
                ["provenance"] = new JObject { ["status"] = "Design", ["sources"] = new JArray(), ["notes"] = "Valeurs de test." },
            };
        }

        /// <summary>Racine avec deux écosystèmes qui contiennent le circuit « tier2 » : le premier commence le 2018-01-01.</summary>
        private static TestRoot RootWithEcosystemsAndClub(object until)
        {
            var root = TestRoot.Create(false);
            var late = TestWorld.Ecosystem();
            root.WriteBase("world/ecosystems", late);
            var early = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(late), "test");
            early["id"] = "eco-ancien";
            early["validFrom"] = "2018-01-01";
            root.Write(Path.Combine(root.Data, "world", "ecosystems", "eco-ancien.json"), early.ToString());
            root.Write(Path.Combine(root.Data, "teams", "archetypes", "club-ancien.json"), ClubV0(until).ToString());
            return root;
        }

        [Test]
        public void A_club_profile_becomes_an_organization_with_separate_dna_and_climate_on_a_dated_snapshot()
        {
            using (var root = RootWithEcosystemsAndClub(2022))
            {
                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors, Is.Empty, string.Join("\n", report.Errors));

                string target = Path.Combine(root.Data, "teams", "club-ancien.json");
                Assert.That(File.Exists(target), Is.True);
                Assert.That(Directory.Exists(Path.Combine(root.Data, "teams", "archetypes")), Is.False, "le dossier vide est supprimé");

                var club = JsonDataLoader.LoadFile<Organization>(target);
                Assert.That(club.Validate(), Is.Empty);
                Assert.That(club.Origin, Is.EqualTo(EntityOrigin.Fictional));
                Assert.That(club.FoundedOn, Is.EqualTo(new PartialDate(2015)));
                Assert.That(club.DissolvedOn, Is.EqualTo(new PartialDate(2023)), "activeUntilYear était inclus, dissolvedOn est exclu");
                var snapshot = club.Snapshots.Single();
                Assert.That(snapshot.AsOf, Is.EqualTo(new DateTime(2018, 1, 1)), "début du premier écosystème qui contient le circuit");
                Assert.That(snapshot.Dna.IglAuthority, Is.EqualTo(Sim.Core.Teams.IglAuthority.Dictatorial));
                Assert.That(snapshot.Dna.SystemRigidity, Is.EqualTo(0.8));
                Assert.That(snapshot.Climate.Cohesion, Is.EqualTo(0.75));
                Assert.That(snapshot.Climate.MapBooks.Single().MapId, Is.EqualTo("map-a"));
                Assert.That(snapshot.Expectations.MinimumTierRank, Is.EqualTo(2));
                Assert.That(snapshot.Cash, Is.EqualTo(2000000));
            }
        }

        [Test]
        public void A_club_without_an_end_year_stays_active_and_a_second_run_changes_nothing()
        {
            using (var root = RootWithEcosystemsAndClub(null))
            {
                Assert.That(DataMigrator.Run(root.Root, false).Errors, Is.Empty);
                var club = JsonDataLoader.LoadFile<Organization>(Path.Combine(root.Data, "teams", "club-ancien.json"));
                Assert.That(club.DissolvedOn, Is.Null);

                var second = DataMigrator.Run(root.Root, false);
                Assert.That(second.Changes, Is.Empty);
                Assert.That(second.Errors, Is.Empty);
            }
        }

        [Test]
        public void A_dry_run_reports_without_touching_the_files()
        {
            using (var root = RootWithEcosystemsAndClub(2022))
            {
                var report = DataMigrator.Run(root.Root, true);
                Assert.That(report.Changes, Is.Not.Empty);
                Assert.That(File.Exists(Path.Combine(root.Data, "teams", "archetypes", "club-ancien.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(root.Data, "teams", "club-ancien.json")), Is.False);
            }
        }

        [Test]
        public void A_club_whose_circuit_is_in_no_ecosystem_is_reported_and_left_in_place()
        {
            using (var root = TestRoot.Create(false))
            {
                root.Write(Path.Combine(root.Data, "teams", "archetypes", "club-ancien.json"), ClubV0(2022).ToString());
                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors.Exists(e => e.Contains("aucun écosystème ne contient le circuit tier2")), Is.True);
                Assert.That(File.Exists(Path.Combine(root.Data, "teams", "archetypes", "club-ancien.json")), Is.True);
            }
        }

        [Test]
        public void A_club_profile_with_an_unexpected_field_stops_its_migration()
        {
            var club = ClubV0(2022);
            club["surnom"] = "x";
            var e = Assert.Throws<InvalidDataException>(() => DataMigrator.ClubProfileToOrganization(club, new DateTime(2018, 1, 1)));
            StringAssert.Contains("surnom", e.Message);
        }

        [Test]
        public void A_loose_name_pack_becomes_a_pack_folder_with_a_backup_copy()
        {
            using (var root = TestRoot.Create())
            {
                string loose = Path.Combine(root.Packs, "anciens-noms.json");
                root.Write(loose, "{\n  \"id\": \"anciens-noms\",\n  \"names\": [ { \"id\": \"ladder\", \"name\": \"Nom d'échelle\" } ]\n}\n");
                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors, Is.Empty, string.Join("\n", report.Errors));

                Assert.That(File.Exists(loose), Is.False);
                Assert.That(File.Exists(loose + ".v0.bak"), Is.True, "copie du fichier d'origine");
                Assert.That(File.Exists(Path.Combine(root.Packs, "anciens-noms", "pack.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(root.Packs, "anciens-noms", "names", "anciens-noms.json")), Is.True);

                var catalog = GameDataCatalog.Load(root.Root, new[] { "anciens-noms" });
                Assert.That(catalog.PackIssues, Is.Empty, string.Join("\n", catalog.PackIssues));
                Assert.That(catalog.Packs.Single().Kind, Is.EqualTo(PackKind.Names));
                Assert.That(catalog.Packs.Single().Provenance.Status, Is.EqualTo(ProvenanceStatus.Unverified));
                Assert.That(catalog.Names.Resolve("ladder", "neutre"), Is.EqualTo("Nom d'échelle"));

                var second = DataMigrator.Run(root.Root, false);
                Assert.That(second.Changes, Is.Empty);
                Assert.That(second.Errors, Is.Empty);
            }
        }

        [Test]
        public void A_loose_file_that_is_not_a_name_pack_is_reported()
        {
            using (var root = TestRoot.Create())
            {
                root.Write(Path.Combine(root.Packs, "autre.json"), "{ \"id\": \"autre\" }");
                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors.Exists(e => e.Contains("fichier isolé")), Is.True);
            }
        }

        [Test]
        public void A_versionless_file_gets_its_version_and_only_a_user_file_gets_a_backup()
        {
            using (var root = TestRoot.Create())
            {
                var player = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(TestPeople.FictionalPlayer()), "test");
                player.Remove("schemaVersion");
                string basePath = root.Write(Path.Combine(root.Data, "players", "joueur-test.json"), player.ToString());
                root.WritePack(TestPacks.Manifest("perso-test", PackKind.Custom));
                var custom = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(TestPeople.CustomPlayer()), "test");
                custom.Remove("schemaVersion");
                string packPath = root.Write(Path.Combine(root.Packs, "perso-test", "players", "custom-joueur-1.json"), custom.ToString());

                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors, Is.Empty, string.Join("\n", report.Errors));
                Assert.That(JsonDataLoader.LoadFile<Player>(basePath).Validate(), Is.Empty);
                Assert.That(JsonDataLoader.LoadFile<Player>(packPath).Validate(), Is.Empty);
                Assert.That(File.Exists(basePath + ".v0.bak"), Is.False);
                Assert.That(File.Exists(packPath + ".v0.bak"), Is.True);
                Assert.That(DataMigrator.Run(root.Root, false).Changes, Is.Empty);
            }
        }

        [Test]
        public void A_file_from_a_future_version_is_refused_and_left_untouched()
        {
            using (var root = TestRoot.Create())
            {
                var player = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(TestPeople.FictionalPlayer()), "test");
                player["schemaVersion"] = 2;
                string path = root.Write(Path.Combine(root.Data, "players", "joueur-test.json"), player.ToString());
                string before = File.ReadAllText(path);

                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors.Exists(e => e.Contains("plus récente que ce code")), Is.True);
                Assert.That(File.ReadAllText(path), Is.EqualTo(before));
            }
        }

        [Test]
        public void The_schema_version_is_inserted_first_and_keeps_the_line_endings()
        {
            string migrated = DataMigrator.InsertSchemaVersion("{\r\n  \"id\": \"a\"\r\n}\r\n");
            Assert.That(migrated, Is.EqualTo("{\r\n  \"schemaVersion\": 1,\r\n  \"id\": \"a\"\r\n}\r\n"));
            Assert.That(JsonDataLoader.ReadSchemaVersion(JsonDataLoader.ParseObject(migrated, "test"), "test"), Is.EqualTo(1));
        }
    }
}
