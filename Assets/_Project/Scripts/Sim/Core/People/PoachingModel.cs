using System;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.People
{
    /// <summary>Paramètres du débauchage des joueurs par des clubs plus gros (données).</summary>
    public sealed class PoachingRules
    {
        /// <summary>Probabilité mensuelle de base qu'un club mieux placé approche un joueur repéré.</summary>
        public double BaseMonthlyChance { get; set; }

        /// <summary>Protection apportée par chaque statut contractuel (1 = aucune protection).</summary>
        public double NoContractMultiplier { get; set; }
        public double AmateurContractMultiplier { get; set; }
        public double SemiProContractMultiplier { get; set; }
        public double ProContractMultiplier { get; set; }

        /// <summary>Poids de la visibilité du joueur (performances, classement, réseaux).</summary>
        public double VisibilityWeight { get; set; }

        public double MaxMonthlyChance { get; set; }
    }

    /// <summary>Risque de se faire prendre ses meilleurs éléments avant de pouvoir les signer sous contrat pro.</summary>
    public static class PoachingModel
    {
        /// <param name="visibility">0..1 : le joueur se fait remarquer.</param>
        /// <param name="reputationGap">0..1 : écart de notoriété avec le club qui approche.</param>
        public static double MonthlyApproachChance(ContractStatus status, double visibility, double reputationGap, PoachingRules rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            double exposure = 1.0 + rules.VisibilityWeight * MathUtil.Clamp01(visibility);
            double chance = rules.BaseMonthlyChance * ContractFactor(status, rules) * exposure * MathUtil.Clamp01(reputationGap);
            return Math.Min(chance, rules.MaxMonthlyChance);
        }

        private static double ContractFactor(ContractStatus status, PoachingRules rules)
        {
            switch (status)
            {
                case ContractStatus.None: return rules.NoContractMultiplier;
                case ContractStatus.Amateur: return rules.AmateurContractMultiplier;
                case ContractStatus.SemiPro: return rules.SemiProContractMultiplier;
                default: return rules.ProContractMultiplier;
            }
        }
    }
}
