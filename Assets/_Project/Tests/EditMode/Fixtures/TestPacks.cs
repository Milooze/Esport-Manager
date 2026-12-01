using System;
using System.IO;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Tests.DataFiles;

namespace EM.Tests.Fixtures
{
    /// <summary>
    /// Entités réelles et packs de test, tous inventés (aucun nom ni fait d'une vraie personne ou d'une vraie équipe), et
    /// racine de projet temporaire où les écrire.
    /// </summary>
    public static class TestPacks
    {
        /// <summary>Structure réelle inventée : état estimé, climat absent (neutre), pas d'IGL contesté.</summary>
        public static Organization RealOrganization()
        {
            var snapshot = TestWorld.Snapshot(new DateTime(2026, 1, 1));
            snapshot.Climate = null;
            snapshot.Provenance = TestPeople.Estimated("Trésorerie et ADN estimés d'après le palier (méthode de test).");
            return new Organization
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = "equipe-reelle-test",
                Origin = EntityOrigin.Real,
                GameModuleId = "cs",
                ExternalIds = new ExternalIds { Liquipedia = "Equipe_Inventee" },
                DefaultName = "Équipe Inventée",
                RegionId = "europe",
                FoundedOn = new PartialDate(2018),
                Snapshots = { snapshot },
                Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-11-30" } },
            };
        }

        /// <summary>Membre du staff réel inventé : attributs estimés, gestion humaine neutre.</summary>
        public static StaffMember RealStaff()
        {
            var ratings = TestPeople.StaffRatings(new DateTime(2026, 1, 1));
            ratings.ManManagement = AttributeScale.Neutral;
            ratings.Provenance = TestPeople.Estimated("Attributs estimés d'après le palier (méthode de test).");
            return new StaffMember
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = "coach-reel-test",
                Origin = EntityOrigin.Real,
                GameModuleId = "cs",
                Identity = new PersonIdentity { Nickname = "Coach Inventé", Nationalities = { "dk" } },
                Positions = { new StaffAssignment { OrganizationId = "equipe-reelle-test", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2025) } },
                Ratings = { ratings },
                Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-11-30" } },
            };
        }

        public static PackManifest Manifest(string id, PackKind kind)
        {
            bool real = kind == PackKind.Real;
            return new PackManifest
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = id,
                Kind = kind,
                Label = "Pack de test",
                GameModuleId = "cs",
                ReferenceDate = real ? new DateTime(2026, 1, 1) : (DateTime?)null,
                Attribution = real ? "Source de test (licence de test)" : null,
                Provenance = real
                    ? new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-11-30" } }
                    : new Provenance { Status = ProvenanceStatus.Design, Notes = "Pack de test." },
            };
        }
    }

    /// <summary>Racine de projet temporaire (Data/ minimal, UserData/packs/) supprimée à la fin du test.</summary>
    public sealed class TestRoot : IDisposable
    {
        private TestRoot(string root)
        {
            Root = root;
        }

        public string Root { get; }

        public string Data => ProjectPaths.DataDirectory(Root);

        public string Packs => ProjectPaths.PacksDirectory(Root);

        /// <summary>Racine avec la règle datée et le profil d'achat que le catalogue exige ; sans, rien d'autre.</summary>
        public static TestRoot Create(bool withBaseData = true)
        {
            var root = new TestRoot(DataValidationTests.TemporaryRoot());
            Directory.CreateDirectory(root.Root);
            if (withBaseData)
            {
                root.WriteBase("eras/rulesets", TestRules.Ruleset());
                root.WriteBase("eras/buy-policies", TestRules.Policy());
            }

            return root;
        }

        public string WriteBase(string folder, IDataEntity entity) =>
            Write(Path.Combine(Data, folder.Replace('/', Path.DirectorySeparatorChar), entity.Id + ".json"), DataJsonWriter.Serialize(entity));

        public string WritePack(PackManifest manifest) =>
            Write(Path.Combine(Packs, manifest.Id, "pack.json"), DataJsonWriter.Serialize(manifest));

        public string WritePackEntity(string packId, string folder, IDataEntity entity) =>
            Write(Path.Combine(Packs, packId, folder, entity.Id + ".json"), DataJsonWriter.Serialize(entity));

        public string Write(string path, string text)
        {
            DataJsonWriter.WriteFile(path, text);
            return path;
        }

        public void Dispose() => DataValidationTests.DeleteQuietly(Root);
    }
}
