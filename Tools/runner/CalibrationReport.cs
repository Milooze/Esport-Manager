using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using EM.Data;
using EM.Sim.Core.Common;
using EM.Sim.Core.Rng;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Runner
{
    /// <summary>
    /// Rapport de calibration en Markdown. Tant que le moteur de saison n'existe pas (phase 5), il décrit
    /// l'exécution, les paramètres, les graines, les données chargées et le calendrier parcouru, sans aucun résultat simulé.
    /// </summary>
    internal static class CalibrationReport
    {
        private const string None = "—";

        public static string Build(RunnerOptions options, DateTime reportDate, GameDataCatalog catalog, CalendarSurvey survey, TimeSpan elapsed)
        {
            var md = new StringBuilder();
            Line(md, "# Rapport de calibration — " + options.Topic);
            Line(md);
            Line(md, "> **Aucune saison n'est simulée.** Le moteur de saison (compétitions, matchs, marché, finances) arrive en phase 5 (`Docs/BACKLOG.md`, P1).");
            Line(md, "> Ce rapport donne les paramètres, les graines, les données chargées et le calendrier parcouru ; aucun critère de calibration n'y est évalué.");
            Line(md);

            Line(md, "## Exécution");
            Line(md);
            Table(md, new[] { "Élément", "Valeur" }, new List<string[]>
            {
                new[] { "Date du rapport", RunnerOptions.FormatDate(reportDate) },
                new[] { "Commande", "`" + Command(options) + "`" },
                new[] { "Durée", Number((long)Math.Round(elapsed.TotalMilliseconds)) + " ms (chargement des données et parcours du calendrier)" },
            });
            Line(md);

            Line(md, "## Paramètres");
            Line(md);
            var parameterRows = new List<string[]>
            {
                new[] { "Période", "du " + RunnerOptions.FormatDate(options.From) + " au " + RunnerOptions.FormatDate(options.Until) + " (exclu)" },
                new[] { "Durée de la période", Years(options.Years) + ", " + Number(survey.Days) + " jours" },
                new[] { "Graines", Number(options.Seeds.Count) + " : " + SeedList(options.Seeds) },
                new[] { "Données", "`Data/` (jeu de base versionné)" },
                new[] { "Packs locaux", "non chargés : le runner ne lit que le jeu de base, et ce rapport versionné ne cite jamais de donnée réelle (ADR-034)" },
            };
            var stateWarnings = new List<string>();
            var games = new List<string>();
            foreach (var state in catalog.DataStates)
            {
                if (state != null && state.GameModuleId != null && !games.Contains(state.GameModuleId)) games.Add(state.GameModuleId);
            }

            games.Sort(StringComparer.Ordinal);
            foreach (var game in games)
            {
                var stateDate = catalog.StateDateOf(game);
                parameterRows.Add(new[] { "Date d'état de `Data/` (jeu `" + game + "`)", stateDate == null ? "aucune" : RunnerOptions.FormatDate(stateDate.Value) });
                if (stateDate != null && stateDate.Value != options.From)
                {
                    stateWarnings.Add("> La période commence le " + RunnerOptions.FormatDate(options.From) + ", la date d'état de `Data/` pour le jeu `" + game + "` est le " + RunnerOptions.FormatDate(stateDate.Value) + " : une carrière partirait de cette dernière (ADR-043) ; la calibration n'est pas refusée.");
                }
            }

            Table(md, new[] { "Paramètre", "Valeur" }, parameterRows);
            if (stateWarnings.Count > 0) Line(md);
            for (int i = 0; i < stateWarnings.Count; i++)
            {
                if (i > 0) Line(md);
                Line(md, stateWarnings[i]);
            }

            Line(md);

            Line(md, "## Graines");
            Line(md);
            Line(md, "L'empreinte est le premier tirage de `DeterministicRng` pour la graine : si elle change d'un rapport à l'autre, le générateur a changé et les résultats ne sont plus comparables.");
            Line(md);
            var seedRows = new List<string[]>();
            foreach (ulong seed in options.Seeds)
            {
                uint fingerprint = new DeterministicRng(seed).NextUInt();
                seedRows.Add(new[] { seed.ToString(CultureInfo.InvariantCulture), "`0x" + fingerprint.ToString("X8", CultureInfo.InvariantCulture) + "`", "non simulée (moteur de saison en phase 5)" });
            }

            Table(md, new[] { "Graine", "Empreinte", "Statut" }, seedRows);
            Line(md);

            Line(md, "## Contenu chargé");
            Line(md);
            Table(md, new[] { "Contenu", "Nombre", "Provenance" }, new List<string[]>
            {
                new[] { "Règles datées", Number(catalog.Rulesets.All.Count), Provenances(catalog.Rulesets.All, r => r.Provenance) },
                new[] { "Écosystèmes", Number(catalog.Ecosystems.Count), Provenances(catalog.Ecosystems, e => e.Provenance) },
                new[] { "Profils du mode A", Number(catalog.ModeAProfiles.Count), Provenances(catalog.ModeAProfiles, p => p.Provenance) },
                new[] { "Organisations", Number(catalog.Organizations.Count), Provenances(catalog.Organizations, o => o.Provenance) },
                new[] { "Joueurs", Number(catalog.Players.Count), Provenances(catalog.Players, p => p.Provenance) },
                new[] { "Membres du staff", Number(catalog.Staff.Count), Provenances(catalog.Staff, s => s.Provenance) },
                new[] { "Tournois", Number(catalog.Tournaments.Count), Provenances(catalog.Tournaments, t => t.Provenance) },
                new[] { "Paramètres annuels du monde", Number(catalog.WorldParams.Count), Provenances(catalog.WorldParams, w => w.Provenance) },
                new[] { "Modèles de niveau", Number(catalog.RatingModels.Count), Provenances(catalog.RatingModels, m => m.Provenance) },
                new[] { "Technologies tactiques", Number(catalog.Technologies.Count), Provenances(catalog.Technologies, t => t.Provenance) },
                new[] { "Profils d'achat d'IGL", Number(catalog.BuyPolicies.Count), Provenances(catalog.BuyPolicies, b => b.Provenance) },
            });
            Line(md);
            if (catalog.Errors.Count == 0)
            {
                Line(md, "Validation des données : aucune erreur.");
            }
            else
            {
                Line(md, "Validation des données : " + Number(catalog.Errors.Count) + " erreur(s).");
                Line(md, "Le détail est écrit sur la console du runner, jamais dans ce rapport versionné.");
            }

            Line(md);
            Line(md, "## Calendrier parcouru");
            Line(md);
            Line(md, "Le runner avance jour par jour sur la période (" + Number(survey.Days) + " jours) et relève ce qui est en vigueur ; il ne simule aucun événement.");
            Line(md);
            Line(md, "### Règles datées");
            Line(md);
            var rulesets = new Dictionary<string, CsRuleset>(StringComparer.Ordinal);
            foreach (var ruleset in catalog.Rulesets.All) rulesets[ruleset.Id] = ruleset;
            var rulesetRows = new List<string[]>();
            foreach (var span in survey.Rulesets)
            {
                CsRuleset ruleset = span.Id == null ? null : rulesets[span.Id];
                rulesetRows.Add(new[]
                {
                    RunnerOptions.FormatDate(span.From),
                    RunnerOptions.FormatDate(span.Until),
                    ruleset == null ? "aucune règle définie" : "`" + ruleset.Id + "`",
                    ruleset == null ? None : ruleset.GameVersion.ToString(),
                    ruleset == null ? None : Status(ruleset.Provenance),
                });
            }

            Table(md, new[] { "Du", "Au (exclu)", "Règles", "Version", "Provenance" }, rulesetRows);
            Line(md);
            Line(md, "### Écosystèmes par région");
            Line(md);
            var ecosystems = new Dictionary<string, Provenance>(StringComparer.Ordinal);
            foreach (var ecosystem in catalog.Ecosystems) ecosystems[ecosystem.Id] = ecosystem.Provenance;
            var ecosystemRows = new List<string[]>();
            foreach (var region in survey.Regions)
            {
                foreach (var span in region.Ecosystems)
                {
                    ecosystemRows.Add(new[]
                    {
                        "`" + region.RegionId + "`",
                        RunnerOptions.FormatDate(span.From),
                        RunnerOptions.FormatDate(span.Until),
                        span.Id == null ? "aucun écosystème défini" : "`" + span.Id + "`",
                        span.Id == null ? None : Status(ecosystems[span.Id]),
                    });
                }
            }

            if (ecosystemRows.Count == 0)
            {
                Line(md, "Aucun écosystème chargé.");
            }
            else
            {
                Table(md, new[] { "Région", "Du", "Au (exclu)", "Écosystème", "Provenance" }, ecosystemRows);
            }

            Line(md);
            Line(md, "## Critères de calibration");
            Line(md);
            Line(md, "Les critères chiffrés de `Docs/GDD.md` (section Calibration) ne sont pas évalués : ils demandent le moteur de saison de la phase 5.");
            Line(md, "Ce rapport donnera alors, pour chaque critère, la valeur simulée (moyenne et dispersion entre graines), la cible et le verdict (`.claude/skills/simuler-periode/SKILL.md`).");
            return md.ToString();
        }

        /// <summary>Commande équivalente, sans --out pour ne pas écrire de chemin local dans un rapport versionné.</summary>
        private static string Command(RunnerOptions options)
        {
            string command = "dotnet run --project Tools/runner -- --from " + RunnerOptions.FormatDate(options.From)
                + " --years " + Number(options.Years)
                + " --seeds " + options.SeedSpec
                + " --name " + options.Topic;
            if (options.ReportDate.HasValue) command += " --date " + RunnerOptions.FormatDate(options.ReportDate.Value);
            return command;
        }

        private static string Provenances<T>(IReadOnlyList<T> items, Func<T, Provenance> provenanceOf)
        {
            if (items.Count == 0) return None;
            var counts = new Dictionary<ProvenanceStatus, int>();
            int missing = 0;
            foreach (var item in items)
            {
                var provenance = provenanceOf(item);
                if (provenance == null)
                {
                    missing++;
                    continue;
                }

                counts.TryGetValue(provenance.Status, out int count);
                counts[provenance.Status] = count + 1;
            }

            // Ordre de l'énumération (Unknown, Sourced, Estimated, Unverified, Design), jamais celui du dictionnaire.
            var parts = new List<string>();
            foreach (ProvenanceStatus status in Enum.GetValues(typeof(ProvenanceStatus)))
            {
                if (counts.TryGetValue(status, out int count)) parts.Add(status + " " + Number(count));
            }

            if (missing > 0) parts.Add("sans provenance " + Number(missing));
            return string.Join(", ", parts);
        }

        private static string Status(Provenance provenance) => provenance == null ? "sans provenance" : provenance.Status.ToString();

        private static string Years(int years) => Number(years) + (years == 1 ? " an" : " ans");

        private static string SeedList(IReadOnlyList<ulong> seeds)
        {
            var parts = new string[seeds.Count];
            for (int i = 0; i < seeds.Count; i++) parts[i] = seeds[i].ToString(CultureInfo.InvariantCulture);
            return string.Join(", ", parts);
        }

        private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

        private static void Table(StringBuilder md, string[] header, List<string[]> rows)
        {
            Row(md, header);
            var separator = new string[header.Length];
            for (int i = 0; i < separator.Length; i++) separator[i] = "---";
            Row(md, separator);
            foreach (var row in rows)
            {
                if (row.Length != header.Length) throw new InvalidOperationException("Ligne de tableau mal formée : " + string.Join(" | ", row));
                Row(md, row);
            }
        }

        private static void Row(StringBuilder md, string[] cells)
        {
            var escaped = new string[cells.Length];
            for (int i = 0; i < cells.Length; i++) escaped[i] = SingleLine(cells[i]).Replace("|", "\\|");
            Line(md, "| " + string.Join(" | ", escaped) + " |");
        }

        private static string SingleLine(string text) => text.Replace("\r", " ").Replace("\n", " ");

        /// <summary>Fins de ligne LF, identiques sur toutes les plateformes.</summary>
        private static void Line(StringBuilder md, string text = "") => md.Append(text).Append('\n');
    }
}
