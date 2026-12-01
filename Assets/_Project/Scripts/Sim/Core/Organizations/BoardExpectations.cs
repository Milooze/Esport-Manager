using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.Organizations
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

        public void Validate(string label, List<string> errors)
        {
            if (MinimumTierRank < 0) errors.Add(label + " : palier minimal attendu négatif");
            ValueChecks.Unit(Patience, label + " : patience de la direction", errors);
            ValueChecks.Unit(FanPressure, label + " : pression des fans", errors);
        }
    }
}
