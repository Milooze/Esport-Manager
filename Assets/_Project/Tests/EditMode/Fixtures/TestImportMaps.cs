using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;

namespace EM.Tests.Fixtures
{
    /// <summary>Tables d'import de test (ADR-046) : valeurs inventées, circuits et régions de TestWorld.Ecosystem().</summary>
    public static class TestImportMaps
    {
        public static ImportMap Map(string id = "import-test", string source = "source-test", string gameModuleId = "cs") => new ImportMap
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = id,
            GameModuleId = gameModuleId,
            Source = source,
            Tiers =
            {
                new ImportTier { SourceTier = "niveau-a", SourcePublisherTier = "editeur-x", CircuitId = "major", RegionId = null },
                new ImportTier { SourceTier = "niveau-a", SourcePublisherTier = null, CircuitId = "tier2", RegionId = "europe" },
                new ImportTier { SourceTier = "niveau-b", SourcePublisherTier = null, CircuitId = "league", RegionId = null },
            },
            Regions = { new ImportRegion { SourceRegion = "reg-1", RegionId = "europe" } },
            Provenance = TestWorld.TestProvenance(),
        };
    }
}
