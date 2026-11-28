using System.Collections.Generic;

namespace EM.Sim.Core.People
{
    /// <summary>Heures de scrim hebdomadaires selon l'occupation (données).</summary>
    public sealed class AvailabilityRules
    {
        public List<OccupationHours> WeeklyScrimHours { get; set; } = new List<OccupationHours>();

        public int HoursFor(Occupation occupation)
        {
            foreach (var entry in WeeklyScrimHours)
            {
                if (entry.Occupation == occupation) return entry.Hours;
            }

            throw new KeyNotFoundException("Aucune disponibilité définie pour " + occupation);
        }

        /// <summary>
        /// Une équipe ne scrime ensemble que lorsque tout le monde est là : on retient le joueur le moins disponible.
        /// </summary>
        public int TeamScrimHours(IEnumerable<Occupation> occupations)
        {
            int min = int.MaxValue;
            foreach (var occupation in occupations)
            {
                int hours = HoursFor(occupation);
                if (hours < min) min = hours;
            }

            return min == int.MaxValue ? 0 : min;
        }
    }

    public sealed class OccupationHours
    {
        public Occupation Occupation { get; set; }
        public int Hours { get; set; }
    }
}
