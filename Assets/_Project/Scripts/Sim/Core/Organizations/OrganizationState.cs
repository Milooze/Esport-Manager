using System.Collections.Generic;

namespace EM.Sim.Core.Organizations
{
    /// <summary>État d'une structure : trésorerie, sponsors, installations, notoriété.</summary>
    public sealed class OrganizationState
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public long Cash { get; set; }
        public long MonthlyUpkeep { get; set; }
        public List<string> SponsorIds { get; set; } = new List<string>();

        /// <summary>Sans gaming house, les joueurs jouent depuis chez eux.</summary>
        public bool HasGamingHouse { get; set; }

        /// <summary>0..1 : notoriété auprès des joueurs, des sponsors et des organisateurs.</summary>
        public double Reputation { get; set; }

        public long FanBase { get; set; }

        /// <summary>Mois de survie au rythme actuel ; null si la structure ne perd pas d'argent.</summary>
        public long? MonthsOfRunway(long monthlyIncome)
        {
            long burn = MonthlyUpkeep - monthlyIncome;
            if (burn <= 0) return null;
            return Cash / burn;
        }
    }
}
