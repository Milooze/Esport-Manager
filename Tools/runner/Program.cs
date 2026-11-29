using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using EM.Data;

namespace EM.Runner
{
    /// <summary>
    /// Runner headless de calibration (skill simuler-periode). Phase 3 : il charge Data/, parcourt le calendrier
    /// de la période et écrit le rapport ; le moteur de saison qui simulera chaque graine arrive en phase 5.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            RunnerOptions options;
            try
            {
                options = RunnerOptions.Parse(args);
            }
            catch (UsageException e)
            {
                Console.Error.WriteLine(e.Message);
                Console.Error.WriteLine();
                Console.Error.Write(RunnerOptions.Usage);
                return 2;
            }

            if (options.ShowHelp)
            {
                Console.Write(RunnerOptions.Usage);
                return 0;
            }

            // Horloge réservée aux métadonnées du rapport (date, durée) : elle n'entre jamais dans la simulation.
            DateTime reportDate = options.ReportDate ?? DateTime.Today;
            var stopwatch = Stopwatch.StartNew();

            string root;
            GameDataCatalog catalog;
            CalendarSurvey survey;
            try
            {
                root = ProjectPaths.FindRoot(AppContext.BaseDirectory);
                catalog = GameDataCatalog.Load(root);
                survey = CalendarSurvey.Run(catalog, options.From, options.Until);
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                Console.Error.WriteLine("Données illisibles, aucun rapport écrit : " + e.Message);
                return 1;
            }

            stopwatch.Stop();

            string directory = options.OutDirectory ?? Path.Combine(root, "Docs", "Calibration");
            string path = Path.Combine(directory, RunnerOptions.FormatDate(reportDate) + "-" + options.Topic + ".md");
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(path, CalibrationReport.Build(options, reportDate, catalog, survey, stopwatch.Elapsed), new UTF8Encoding(false));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Console.Error.WriteLine("Rapport impossible à écrire (" + path + ") : " + e.Message);
                return 1;
            }

            Console.WriteLine("Rapport écrit : " + path);
            Console.WriteLine(survey.Days + " jours parcourus, " + options.Seeds.Count + " graine(s), aucune saison simulée (phase 5).");
            if (catalog.Errors.Count == 0) return 0;

            foreach (string error in catalog.Errors) Console.Error.WriteLine("Erreur de données : " + error);
            return 1;
        }
    }
}
