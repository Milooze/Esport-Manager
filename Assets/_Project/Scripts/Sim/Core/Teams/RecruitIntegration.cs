using System;
using System.Globalization;
using EM.Sim.Core.Common;
using EM.Sim.Core.Diagnostics;

namespace EM.Sim.Core.Teams
{
    /// <summary>Coefficients de l'intégration d'une recrue (données).</summary>
    public sealed class IntegrationRules
    {
        /// <summary>Perte de cohésion maximale : recrue totalement incompatible dans un système totalement rigide.</summary>
        public double MaxCohesionLoss { get; set; }

        /// <summary>Friction supplémentaire quand une recrue à fort ego arrive dans une équipe déjà tendue.</summary>
        public double EgoFrictionWeight { get; set; }

        /// <summary>Semaines d'adaptation pour une recrue au profil opposé à un système rigide.</summary>
        public int MaxAdaptationWeeks { get; set; }
    }

    public readonly struct IntegrationForecast
    {
        public IntegrationForecast(double cohesionDelta, int adaptationWeeks)
        {
            CohesionDelta = cohesionDelta;
            AdaptationWeeks = adaptationWeeks;
        }

        /// <summary>Variation attendue de la cohésion à l'arrivée (négative = synergie abîmée).</summary>
        public double CohesionDelta { get; }

        public int AdaptationWeeks { get; }
    }

    /// <summary>Intégrer une recrue dans un système tactique existant sans casser la synergie.</summary>
    public static class RecruitIntegration
    {
        /// <param name="systemFit">0..1 : adéquation de la recrue avec le style et les rôles du système.</param>
        /// <param name="recruitEgo">0..1.</param>
        public static IntegrationForecast Forecast(TeamDna dna, TeamClimate climate, double systemFit, double recruitEgo, IntegrationRules rules, DecisionLog log = null)
        {
            if (dna == null) throw new ArgumentNullException(nameof(dna));
            if (climate == null) throw new ArgumentNullException(nameof(climate));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            double rigidity = MathUtil.Clamp01(dna.SystemRigidity);
            double misfit = 1.0 - MathUtil.Clamp01(systemFit);
            double structuralLoss = rules.MaxCohesionLoss * rigidity * misfit;
            double egoLoss = rules.EgoFrictionWeight * MathUtil.Clamp01(recruitEgo) * MathUtil.Clamp01(climate.EgoTension);
            double delta = -(structuralLoss + egoLoss);
            int weeks = (int)Math.Round(rules.MaxAdaptationWeeks * misfit * rigidity, MidpointRounding.AwayFromZero);

            log?.Add("Recrutement", string.Format(CultureInfo.InvariantCulture,
                "Adéquation au système {0:0.00}, rigidité {1:0.00} : cohésion {2:+0.00;-0.00;0.00}, adaptation {3} semaine(s).",
                systemFit, rigidity, delta, weeks));

            return new IntegrationForecast(delta, weeks);
        }
    }
}
