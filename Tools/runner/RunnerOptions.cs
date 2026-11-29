using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace EM.Runner
{
    /// <summary>Argument invalide : le runner affiche le message et l'aide, puis sort avec le code 2.</summary>
    internal sealed class UsageException : Exception
    {
        public UsageException(string message)
            : base(message)
        {
        }
    }

    /// <summary>Options de la ligne de commande du runner.</summary>
    internal sealed class RunnerOptions
    {
        public const string DefaultTopic = "runner";

        public const string Usage =
            "Runner headless d'Esport Manager : charge Data/, parcourt le calendrier de la période et écrit\n" +
            "un rapport de calibration en Markdown.\n" +
            "\n" +
            "Usage :\n" +
            "  dotnet run --project Tools/runner -- --from AAAA-MM-JJ --years N --seeds LISTE [options]\n" +
            "\n" +
            "Obligatoires :\n" +
            "  --from AAAA-MM-JJ   premier jour de la période\n" +
            "  --years N           nombre d'années de la période (N >= 1)\n" +
            "  --seeds LISTE       graines, par exemple 1-5, 1,2,7 ou 1-3,10\n" +
            "\n" +
            "Options :\n" +
            "  --out DOSSIER       dossier du rapport, relatif au dossier courant\n" +
            "                      (défaut : Docs/Calibration à la racine du projet)\n" +
            "  --name SUJET        sujet du rapport en kebab-case (défaut : runner) ;\n" +
            "                      le fichier s'appelle <date>-<sujet>.md\n" +
            "  --date AAAA-MM-JJ   date du rapport (défaut : aujourd'hui)\n" +
            "  --help              affiche cette aide\n" +
            "\n" +
            "Codes de sortie : 0 rapport écrit ; 1 données invalides (rapport écrit avec les erreurs)\n" +
            "ou illisibles (aucun rapport) ; 2 arguments invalides.\n";

        private const string DateFormat = "yyyy-MM-dd";

        /// <summary>Garde-fou de l'outil contre une plage de graines démesurée ; ce n'est pas un paramètre de jeu.</summary>
        private const int MaxSeeds = 1000;

        private static readonly Regex TopicPattern = new Regex("^[a-z0-9]+(-[a-z0-9]+)*$");

        private static readonly string[] KnownOptions = { "--from", "--years", "--seeds", "--out", "--name", "--date" };

        private RunnerOptions()
        {
        }

        public bool ShowHelp { get; private set; }

        /// <summary>Premier jour de la période.</summary>
        public DateTime From { get; private set; }

        public int Years { get; private set; }

        /// <summary>Lendemain du dernier jour de la période (borne exclue).</summary>
        public DateTime Until { get; private set; }

        /// <summary>Graines telles que l'utilisateur les a écrites (ex. « 1-5 »), pour la commande du rapport.</summary>
        public string SeedSpec { get; private set; }

        public IReadOnlyList<ulong> Seeds { get; private set; }

        /// <summary>Dossier du rapport demandé par --out ; null pour le dossier par défaut.</summary>
        public string OutDirectory { get; private set; }

        public string Topic { get; private set; } = DefaultTopic;

        /// <summary>Date du rapport demandée par --date ; null pour aujourd'hui.</summary>
        public DateTime? ReportDate { get; private set; }

        public static string FormatDate(DateTime date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

        public static RunnerOptions Parse(IReadOnlyList<string> args)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));
            foreach (string arg in args)
            {
                if (arg == "--help" || arg == "-h") return new RunnerOptions { ShowHelp = true };
            }

            var values = ReadValues(args);
            var options = new RunnerOptions();
            options.From = ParseDate(Required(values, "--from"), "--from");
            options.Years = ParseYears(Required(values, "--years"));
            try
            {
                options.Until = options.From.AddYears(options.Years);
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new UsageException("La période sort du calendrier : --from " + FormatDate(options.From) + " --years " + options.Years);
            }

            options.SeedSpec = Required(values, "--seeds");
            options.Seeds = ParseSeeds(options.SeedSpec);

            if (values.TryGetValue("--out", out string outDirectory)) options.OutDirectory = ParseDirectory(outDirectory);
            if (values.TryGetValue("--name", out string topic))
            {
                if (!TopicPattern.IsMatch(topic)) throw new UsageException("--name attend un sujet en kebab-case ASCII (ex. economie-cs2) : " + topic);
                options.Topic = topic;
            }

            if (values.TryGetValue("--date", out string reportDate)) options.ReportDate = ParseDate(reportDate, "--date");
            return options;
        }

        private static Dictionary<string, string> ReadValues(IReadOnlyList<string> args)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < args.Count; i++)
            {
                string arg = args[i];
                if (!arg.StartsWith("--", StringComparison.Ordinal)) throw new UsageException("Argument inattendu : " + arg);

                string name = arg;
                string value;
                int equals = arg.IndexOf('=');
                if (equals > 0)
                {
                    name = arg.Substring(0, equals);
                    value = arg.Substring(equals + 1);
                }
                else
                {
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new UsageException("Valeur manquante pour " + arg);
                    }

                    value = args[++i];
                }

                if (Array.IndexOf(KnownOptions, name) < 0) throw new UsageException("Option inconnue : " + name);
                if (values.ContainsKey(name)) throw new UsageException("Option donnée deux fois : " + name);
                if (value.Length == 0) throw new UsageException("Valeur vide pour " + name);
                values.Add(name, value);
            }

            return values;
        }

        private static string Required(Dictionary<string, string> values, string name)
        {
            if (!values.TryGetValue(name, out string value)) throw new UsageException("Option obligatoire absente : " + name);
            return value;
        }

        private static DateTime ParseDate(string value, string option)
        {
            if (!DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                throw new UsageException(option + " attend une date AAAA-MM-JJ : " + value);
            }

            return date;
        }

        private static int ParseYears(string value)
        {
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int years) || years < 1)
            {
                throw new UsageException("--years attend un entier supérieur ou égal à 1 : " + value);
            }

            return years;
        }

        private static List<ulong> ParseSeeds(string spec)
        {
            var seeds = new List<ulong>();
            var seen = new HashSet<ulong>();
            foreach (string part in spec.Split(','))
            {
                string item = part.Trim();
                if (item.Length == 0) throw new UsageException("Graine vide dans --seeds " + spec);

                int dash = item.IndexOf('-');
                ulong first = ParseSeed(dash < 0 ? item : item.Substring(0, dash), spec);
                ulong last = dash < 0 ? first : ParseSeed(item.Substring(dash + 1), spec);
                if (last < first) throw new UsageException("Plage de graines décroissante dans --seeds : " + item);
                if (last - first >= (ulong)(MaxSeeds - seeds.Count)) throw new UsageException("Plus de " + MaxSeeds + " graines dans --seeds " + spec);

                for (ulong seed = first; ; seed++)
                {
                    if (!seen.Add(seed)) throw new UsageException("Graine en double dans --seeds : " + seed.ToString(CultureInfo.InvariantCulture));
                    seeds.Add(seed);
                    if (seed == last) break;
                }
            }

            return seeds;
        }

        private static ulong ParseSeed(string value, string spec)
        {
            if (!ulong.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
            {
                throw new UsageException("Graine invalide dans --seeds " + spec + " : « " + value + " » (entier positif attendu)");
            }

            return seed;
        }

        private static string ParseDirectory(string value)
        {
            try
            {
                return Path.GetFullPath(value);
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            {
                throw new UsageException("--out attend un chemin de dossier valide : " + value);
            }
        }
    }
}
