using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Core.People;

namespace EM.Sim.Core.Careers
{
    /// <summary>Paramètres de départ du mode From Zero to Major, chargés depuis Data/world/careers.</summary>
    public sealed class ModeAProfile : IDataEntity
    {
        private const double ShareTolerance = 1e-6;

        public int SchemaVersion { get; set; }
        public string Id { get; set; }

        /// <summary>Trésorerie de départ, quasi nulle.</summary>
        public long StartingCash { get; set; }

        /// <summary>Frais mensuels incompressibles (inscriptions, serveurs, matériel).</summary>
        public long MonthlyUpkeep { get; set; }

        /// <summary>Circuit d'entrée dans la pyramide.</summary>
        public string EntryCircuitId { get; set; }

        public int RosterSize { get; set; }

        /// <summary>Niveau global des recrues de départ, sur l'échelle d'attributs du jeu.</summary>
        public int RosterSkillMin { get; set; }
        public int RosterSkillMax { get; set; }

        public List<FlawChance> FlawChances { get; set; } = new List<FlawChance>();

        /// <summary>Répartition des occupations des recrues (somme = 1).</summary>
        public List<OccupationShare> Occupations { get; set; } = new List<OccupationShare>();

        public AvailabilityRules Availability { get; set; }
        public PoachingRules Poaching { get; set; }
        public Provenance Provenance { get; set; }

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("identifiant manquant");
            if (StartingCash < 0) errors.Add("trésorerie de départ négative");
            if (string.IsNullOrWhiteSpace(EntryCircuitId)) errors.Add("circuit d'entrée manquant");
            if (RosterSize <= 0) errors.Add("taille de roster invalide");
            if (RosterSkillMin > RosterSkillMax) errors.Add("fourchette de niveau inversée");
            // Comparaisons écrites pour refuser aussi NaN, qu'aucune comparaison ne situe dans l'intervalle.
            foreach (var flaw in FlawChances)
            {
                if (flaw.Flaw == Flaw.Unknown) errors.Add("défaut manquant ou Unknown");
                if (!(flaw.Chance >= 0 && flaw.Chance <= 1)) errors.Add("probabilité hors de [0, 1] pour le défaut " + flaw.Flaw);
            }

            double total = 0;
            foreach (var share in Occupations)
            {
                if (share.Occupation == Occupation.Unknown) errors.Add("occupation manquante ou Unknown");
                if (!(share.Share >= 0)) errors.Add("part négative ou invalide pour " + share.Occupation);
                total += share.Share;
            }

            if (Occupations.Count > 0 && !(Math.Abs(total - 1.0) <= ShareTolerance)) errors.Add("les parts d'occupation ne font pas 100 %");
            if (Availability == null) errors.Add("disponibilités manquantes");
            else
            {
                foreach (var hours in Availability.WeeklyScrimHours)
                {
                    if (hours.Occupation == Occupation.Unknown) errors.Add("heures de scrim d'une occupation Unknown");
                }
            }

            if (Poaching == null) errors.Add("règles de débauchage manquantes");
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }

    public sealed class FlawChance
    {
        public Flaw Flaw { get; set; }
        public double Chance { get; set; }
    }

    public sealed class OccupationShare
    {
        public Occupation Occupation { get; set; }
        public double Share { get; set; }
    }
}
