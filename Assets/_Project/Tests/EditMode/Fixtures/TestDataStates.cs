using System;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;

namespace EM.Tests.Fixtures
{
    /// <summary>Dates d'état de Data/ de test (ADR-043).</summary>
    public static class TestDataStates
    {
        /// <summary>
        /// Date d'état du jeu cs : écrite et Sourced, ou null et Design (aucun état réel importé), comme les fichiers de Data/.
        /// </summary>
        public static DataState State(DateTime? date, string id = "etat-cs", string gameModuleId = "cs") => new DataState
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = id,
            GameModuleId = gameModuleId,
            StateDate = date,
            Provenance = date == null
                ? new Provenance { Status = ProvenanceStatus.Design, Notes = "Aucun état réel importé (test)." }
                : new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consulté le " + date.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) } },
        };
    }
}
