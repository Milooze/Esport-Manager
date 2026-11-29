using System;
using System.Collections.Generic;
using EM.Data;

namespace EM.Runner
{
    /// <summary>Période continue pendant laquelle la même donnée est en vigueur ; Id null : aucune.</summary>
    internal sealed class ValiditySpan
    {
        public ValiditySpan(DateTime from, string id)
        {
            From = from;
            Id = id;
        }

        public DateTime From { get; }

        /// <summary>Lendemain du dernier jour (borne exclue).</summary>
        public DateTime Until { get; set; }

        public string Id { get; }
    }

    /// <summary>Écosystèmes successifs d'une région.</summary>
    internal sealed class RegionTimeline
    {
        public RegionTimeline(string regionId)
        {
            RegionId = regionId;
        }

        public string RegionId { get; }

        public List<ValiditySpan> Ecosystems { get; } = new List<ValiditySpan>();
    }

    /// <summary>
    /// Avance le calendrier jour par jour sur la période et relève les règles datées et l'écosystème en vigueur
    /// dans chaque région. Aucun événement n'est simulé : le moteur de saison arrive en phase 5.
    /// </summary>
    internal sealed class CalendarSurvey
    {
        private CalendarSurvey()
        {
        }

        public int Days { get; private set; }

        public List<ValiditySpan> Rulesets { get; } = new List<ValiditySpan>();

        /// <summary>Une entrée par région citée par un écosystème, dans l'ordre ordinal des identifiants.</summary>
        public List<RegionTimeline> Regions { get; } = new List<RegionTimeline>();

        public static CalendarSurvey Run(GameDataCatalog catalog, DateTime from, DateTime until)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (until <= from) throw new ArgumentException("La période est vide.", nameof(until));

            var survey = new CalendarSurvey();
            foreach (string regionId in RegionIds(catalog)) survey.Regions.Add(new RegionTimeline(regionId));

            // Les règles sont triées par date d'entrée en vigueur ; avant la première, aucune ne s'applique.
            DateTime firstRules = catalog.Rulesets.All[0].ValidFrom;
            for (DateTime day = from; day < until; day = day.AddDays(1))
            {
                survey.Days++;
                Track(survey.Rulesets, day, day < firstRules ? null : catalog.Rulesets.GetAt(day).Id);
                foreach (var region in survey.Regions)
                {
                    Track(region.Ecosystems, day, catalog.EcosystemAt(day, region.RegionId)?.Id);
                }
            }

            Close(survey.Rulesets, until);
            foreach (var region in survey.Regions) Close(region.Ecosystems, until);
            return survey;
        }

        private static List<string> RegionIds(GameDataCatalog catalog)
        {
            var ids = new List<string>();
            foreach (var ecosystem in catalog.Ecosystems)
            {
                foreach (string regionId in ecosystem.RegionIds)
                {
                    if (!ids.Contains(regionId)) ids.Add(regionId);
                }
            }

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static void Track(List<ValiditySpan> spans, DateTime day, string id)
        {
            if (spans.Count > 0 && spans[spans.Count - 1].Id == id) return;
            if (spans.Count > 0) spans[spans.Count - 1].Until = day;
            spans.Add(new ValiditySpan(day, id));
        }

        private static void Close(List<ValiditySpan> spans, DateTime until)
        {
            if (spans.Count > 0) spans[spans.Count - 1].Until = until;
        }
    }
}
