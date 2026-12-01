using System;
using System.Collections.Generic;
using System.Globalization;

namespace EM.Sim.Core.Common
{
    /// <summary>
    /// Période [ValidFrom, ValidUntil[ aux dates éventuellement partielles ; ValidUntil absent = période ouverte.
    /// Pour la simulation, chaque borne se résout à son premier jour possible : une appartenance « de 2019-05 à 2020 »
    /// court du 2019-05-01 au 2020-01-01 exclu.
    /// </summary>
    public abstract class DatedPeriod
    {
        /// <summary>Début (inclus), obligatoire.</summary>
        public PartialDate ValidFrom { get; set; }

        /// <summary>Premier jour hors de la période (exclu) ; null = période ouverte, écrit explicitement.</summary>
        [MustBeWritten]
        public PartialDate? ValidUntil { get; set; }

        /// <summary>Début résolu : premier jour possible.</summary>
        public DateTime Start => ValidFrom.Earliest;

        /// <summary>Fin résolue (exclue) : premier jour possible de ValidUntil ; null = période ouverte.</summary>
        public DateTime? End => ValidUntil?.Earliest;

        public bool Covers(DateTime date) => ValidFrom.IsSet && date >= Start && (End == null || date < End.Value);

        /// <summary>Chevauchement certain : quelle que soit la lecture des dates partielles.</summary>
        public bool CertainlyOverlaps(DatedPeriod other)
        {
            if (other == null || !ValidFrom.IsSet || !other.ValidFrom.IsSet) return false;
            DateTime start = LatestStart(this);
            DateTime otherStart = LatestStart(other);
            DateTime? end = ValidUntil?.Earliest;
            DateTime? otherEnd = other.ValidUntil?.Earliest;
            return (otherEnd == null || start < otherEnd.Value) && (end == null || otherStart < end.Value)
                && (end == null || start < end.Value) && (otherEnd == null || otherStart < otherEnd.Value);
        }

        /// <summary>Chevauchement possible : pour au moins une lecture des dates partielles.</summary>
        public bool PossiblyOverlaps(DatedPeriod other)
        {
            if (other == null || !ValidFrom.IsSet || !other.ValidFrom.IsSet) return false;
            // ValidUntil est le premier jour hors période : au plus tard, le dernier jour que sa précision permet.
            DateTime? end = ValidUntil?.LatestExclusive.AddDays(-1);
            DateTime? otherEnd = other.ValidUntil?.LatestExclusive.AddDays(-1);
            return (otherEnd == null || ValidFrom.Earliest < otherEnd.Value) && (end == null || other.ValidFrom.Earliest < end.Value);
        }

        /// <summary>Dernier jour où la période peut avoir commencé.</summary>
        private static DateTime LatestStart(DatedPeriod period) => period.ValidFrom.LatestExclusive.AddDays(-1);
    }

    public static class DatedPeriods
    {
        /// <summary>
        /// Début renseigné ; fin qui peut être postérieure au début ; sans chevauchement si la liste l'exige.
        /// Un chevauchement certain est une erreur ; un chevauchement seulement possible, dû à des dates partielles,
        /// est un avertissement si une liste d'avertissements est fournie.
        /// </summary>
        public static void Validate<T>(IReadOnlyList<T> periods, string label, bool allowOverlap, List<string> errors, List<string> warnings = null)
            where T : DatedPeriod
        {
            if (periods == null) return;
            foreach (var period in periods)
            {
                if (period == null)
                {
                    errors.Add(label + " : entrée vide");
                    continue;
                }

                if (!period.ValidFrom.IsSet)
                {
                    errors.Add(label + " : début manquant");
                    continue;
                }

                if (period.ValidUntil != null && period.ValidUntil.Value.IsSet && period.ValidUntil.Value.LatestExclusive.AddDays(-1) <= period.ValidFrom.Earliest)
                {
                    errors.Add(label + " : fin (" + period.ValidUntil.Value + ") au plus tôt à son début (" + period.ValidFrom + ")");
                }

                if (period.ValidUntil != null && !period.ValidUntil.Value.IsSet) errors.Add(label + " : fin écrite mais vide");
            }

            if (allowOverlap) return;
            for (int i = 0; i < periods.Count; i++)
            {
                for (int j = i + 1; j < periods.Count; j++)
                {
                    var a = periods[i];
                    var b = periods[j];
                    if (a == null || b == null) continue;
                    if (a.CertainlyOverlaps(b))
                    {
                        errors.Add(label + " : périodes qui se chevauchent (début " + a.ValidFrom + " et début " + b.ValidFrom + ")");
                    }
                    else if (warnings != null && a.PossiblyOverlaps(b))
                    {
                        warnings.Add(label + " : périodes qui se chevauchent peut-être, faute de dates précises (début " + a.ValidFrom + " et début " + b.ValidFrom + ")");
                    }
                }
            }
        }

        /// <summary>Première période de la liste qui couvre la date (bornes résolues) ; null s'il n'y en a pas.</summary>
        public static T At<T>(IReadOnlyList<T> periods, DateTime date) where T : DatedPeriod
        {
            if (periods == null) return null;
            foreach (var period in periods)
            {
                if (period != null && period.Covers(date)) return period;
            }

            return null;
        }

        /// <summary>Date au format des fichiers (AAAA-MM-JJ), pour les messages.</summary>
        public static string Day(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// État daté : il vaut de sa date jusqu'à l'instantané suivant. Une date absente (null) veut dire « depuis toujours » ;
    /// seul le premier instantané d'une liste peut l'avoir (gabarit d'un joueur personnalisé, par exemple).
    /// </summary>
    public interface ISnapshot
    {
        DateTime? AsOf { get; }
    }

    public static class Snapshots
    {
        /// <summary>Date d'un instantané pour les messages : « depuis toujours » si elle est absente.</summary>
        public static string Label(DateTime? asOf) => asOf == null ? "depuis toujours" : "du " + DatedPeriods.Day(asOf.Value);

        /// <summary>
        /// Seul le premier instantané peut être sans date ; les dates sont renseignées et strictement croissantes ; au
        /// moins un instantané si la liste l'exige.
        /// </summary>
        public static void Validate<T>(IReadOnlyList<T> snapshots, string label, bool required, List<string> errors) where T : class, ISnapshot
        {
            if (snapshots == null || snapshots.Count == 0)
            {
                if (required) errors.Add(label + " : aucun instantané");
                return;
            }

            T previous = null;
            for (int i = 0; i < snapshots.Count; i++)
            {
                var snapshot = snapshots[i];
                if (snapshot == null)
                {
                    errors.Add(label + " : instantané vide");
                    continue;
                }

                if (snapshot.AsOf == null)
                {
                    if (i > 0) errors.Add(label + " : seul le premier instantané peut valoir « depuis toujours »");
                }
                else if (snapshot.AsOf.Value == default) errors.Add(label + " : date d'instantané vide");
                else if (previous?.AsOf != null && snapshot.AsOf.Value <= previous.AsOf.Value)
                {
                    errors.Add(label + " : instantanés non triés par date croissante ou en double (" + DatedPeriods.Day(snapshot.AsOf.Value) + ")");
                }

                previous = snapshot;
            }
        }

        /// <summary>
        /// Dernier instantané dont la date est antérieure ou égale à la date demandée (un instantané sans date vaut depuis
        /// toujours) ; null s'il n'y en a pas.
        /// </summary>
        public static T At<T>(IReadOnlyList<T> snapshots, DateTime date) where T : class, ISnapshot
        {
            if (snapshots == null) return null;
            T best = null;
            DateTime bestDate = DateTime.MinValue;
            foreach (var snapshot in snapshots)
            {
                if (snapshot == null) continue;
                DateTime asOf = snapshot.AsOf ?? DateTime.MinValue;
                if (asOf <= date && (best == null || asOf > bestDate))
                {
                    best = snapshot;
                    bestDate = asOf;
                }
            }

            return best;
        }
    }
}
