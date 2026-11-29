using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Core.Teams;

namespace EM.Sim.Core.Careers
{
    /// <summary>Ce que la direction et les fans attendent du manager (mode B).</summary>
    public sealed class BoardExpectations
    {
        /// <summary>Rang de palier minimal attendu en fin de saison (voir EcosystemDefinition.Tiers).</summary>
        public int MinimumTierRank { get; set; }

        /// <summary>0..1 : patience de la direction avant un ultimatum.</summary>
        public double Patience { get; set; }

        /// <summary>0..1 : pression des fans.</summary>
        public double FanPressure { get; set; }

        public BoardExpectations Clone() => (BoardExpectations)MemberwiseClone();
    }

    /// <summary>Club repris en mode B, chargé depuis Data/teams (archétypes fictifs) ou depuis un pack réel.</summary>
    public sealed class ClubProfile
    {
        public string Id { get; set; }
        public string DefaultName { get; set; }
        public string RegionId { get; set; }
        public int ActiveFromYear { get; set; }
        public int? ActiveUntilYear { get; set; }
        public long StartingCash { get; set; }
        public long MonthlyUpkeep { get; set; }

        /// <summary>Budget de transferts : de l'ordre de plusieurs centaines de milliers de dollars pour un club du haut.</summary>
        public long TransferBudget { get; set; }

        public List<string> SponsorIds { get; set; } = new List<string>();
        public bool HasGamingHouse { get; set; }
        public double Reputation { get; set; }
        public long FanBase { get; set; }
        public string CurrentCircuitId { get; set; }
        public TeamDna Dna { get; set; }
        public BoardExpectations Expectations { get; set; }
        public Provenance Provenance { get; set; }

        public bool IsActiveIn(int year) => year >= ActiveFromYear && (ActiveUntilYear == null || year <= ActiveUntilYear.Value);

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("identifiant manquant");
            if (string.IsNullOrWhiteSpace(CurrentCircuitId)) errors.Add("circuit actuel manquant");
            if (Expectations == null) errors.Add("attentes de la direction manquantes");
            if (Dna == null) errors.Add("ADN manquant");
            else errors.AddRange(Dna.Validate());
            if (!(Reputation >= 0 && Reputation <= 1)) errors.Add("réputation hors de [0, 1]");
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }
}
