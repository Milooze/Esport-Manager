using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace EM.Ingestion
{
    /// <summary>Plage de places d'une équipe (codes de modèle d'équipe, pas encore résolus vers les pages d'équipe).</summary>
    public sealed class Placement
    {
        public string Team { get; set; }
        public int From { get; set; }
        public int To { get; set; }
    }

    public enum PhaseKind { Unknown, Bracket, Swiss }

    /// <summary>Classement d'une phase. Phase suisse : places relatives des seules éliminées (1 = la meilleure) et liste des qualifiées.</summary>
    public sealed class PhaseOutcome
    {
        public string Title { get; set; }
        public PhaseKind Kind { get; set; }
        public List<string> Teams { get; } = new List<string>();
        public List<Placement> Placements { get; } = new List<Placement>();
        public List<string> Qualified { get; } = new List<string>();
        public List<string> Issues { get; } = new List<string>();
        public bool Ok => Issues.Count == 0;
    }

    /// <summary>
    /// Classement d'une phase depuis ses matchs : élimination simple (Bracket/N) ou phase suisse (Matchlist +
    /// SwissTableLeague). Format inconnu ou match non terminé : aucun classement, un constat. L'ordre affiché de
    /// SwissTableLeague n'est jamais utilisé.
    /// </summary>
    public static class PhaseStandings
    {
        /// <summary>
        /// Taille de tableau au-delà de laquelle on refuse de lire un Bracket/N : les tableaux des tournois réels vont
        /// jusqu'à 64 ou 128 équipes ; 256 laisse de la marge et borne le nombre de constats à produire (une taille
        /// comme 1073741824 ferait épuiser la mémoire).
        /// </summary>
        public const int MaxBracketSize = 256;

        private static readonly Regex BracketName = new Regex(@"^Bracket/(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SlotKey = new Regex(@"^R(\d+)M(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        // Rencontres de classement d'un Bracket (RxMTP pour la 3e place, RxMBR…) : lettres seules après le M.
        private static readonly Regex ExtraMatchKey = new Regex(@"^R(?:\d+|x)M[A-Za-z]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TeamKey = new Regex(@"^team\d+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Analyse le wikitexte d'une page de phase.</summary>
        public static PhaseOutcome Analyze(string title, string wikitext, Func<string, string> map = null)
        {
            var outcome = new PhaseOutcome { Title = title };
            var parseErrors = new List<string>();
            string text = WikiParser.Preprocess(wikitext, parseErrors);
            List<WikiTemplate> swiss = WikiParser.FindAll(text, "SwissTableLeague", parseErrors);
            List<WikiTemplate> brackets = WikiParser.FindAll(text, "Bracket", parseErrors);
            foreach (string e in parseErrors.Distinct()) outcome.Issues.Add("texte mal formé : " + e);

            if (swiss.Count == 1 && brackets.Count == 0)
            {
                outcome.Kind = PhaseKind.Swiss;
                RankSwiss(outcome, swiss[0], text, map);
            }
            else if (brackets.Count == 1 && swiss.Count == 0)
            {
                outcome.Kind = PhaseKind.Bracket;
                RankBracket(outcome, brackets[0], map);
            }
            else
            {
                outcome.Issues.Add("format inconnu (" + swiss.Count + " SwissTableLeague, " + brackets.Count + " Bracket)");
            }
            return outcome;
        }

        // ---------- élimination simple ----------

        private static void RankBracket(PhaseOutcome outcome, WikiTemplate bracket, Func<string, string> map)
        {
            Match nameMatch = BracketName.Match((bracket.Positional(1) ?? "").Trim());
            if (!nameMatch.Success || !int.TryParse(nameMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int size)
                || size < 2 || (size & (size - 1)) != 0)
            {
                outcome.Issues.Add("tableau de taille illisible ou qui n'est pas une puissance de deux (« " + bracket.Positional(1) + " »)");
                return;
            }
            if (size > MaxBracketSize)
            {
                outcome.Issues.Add("tableau de " + size + " équipes : au-delà de la borne de " + MaxBracketSize + ", non lu");
                return;
            }
            int rounds = 0;
            while ((1 << rounds) < size) rounds++;

            var matches = new Dictionary<(int, int), MatchRecord>();
            foreach (WikiParam p in bracket.Params)
            {
                if (p.Key == null) continue;
                Match m = SlotKey.Match(p.Key);
                if (!m.Success)
                {
                    if (ExtraMatchKey.IsMatch(p.Key) && p.Value.IndexOf("{{Match", StringComparison.OrdinalIgnoreCase) >= 0)
                        outcome.Issues.Add("rencontre de classement « " + p.Key + " » non prise en charge (match pour la 3e place ou autre format hors élimination simple) : classement non déduit");
                    continue;
                }
                if (!int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int r)
                    || !int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int n)
                    || r < 1 || r > rounds || n < 1 || n > (size >> r))
                {
                    outcome.Issues.Add("rencontre " + p.Key + " hors du tableau de " + size);
                    continue;
                }
                WikiTemplate match = WikiParser.Parse(p.Value, null).FirstOrDefault(t => t.NameIs("Match"));
                if (match == null) { outcome.Issues.Add(p.Key + " : modèle Match illisible"); continue; }
                if (matches.ContainsKey((r, n))) { outcome.Issues.Add(p.Key + " : rencontre en double"); continue; }
                matches[(r, n)] = MatchReader.Read(match, map);
            }

            for (int r = 1; r <= rounds; r++)
                for (int n = 1; n <= (size >> r); n++)
                {
                    if (!matches.TryGetValue((r, n), out MatchRecord rec))
                        outcome.Issues.Add("rencontre R" + r + "M" + n + " manquante");
                    else if (!rec.Completed)
                        outcome.Issues.Add("rencontre R" + r + "M" + n + " non terminée : " + rec.Issue);
                }
            if (!outcome.Ok) return;

            for (int n = 1; n <= size / 2; n++)
            {
                outcome.Teams.Add(matches[(1, n)].Team1);
                outcome.Teams.Add(matches[(1, n)].Team2);
            }
            if (outcome.Teams.Distinct().Count() != outcome.Teams.Count)
            {
                outcome.Issues.Add("une équipe figure deux fois au premier tour");
                return;
            }
            for (int r = 2; r <= rounds; r++)
                for (int n = 1; n <= (size >> r); n++)
                {
                    var expected = new[] { matches[(r - 1, 2 * n - 1)].Winner, matches[(r - 1, 2 * n)].Winner }.OrderBy(x => x, StringComparer.Ordinal);
                    var actual = new[] { matches[(r, n)].Team1, matches[(r, n)].Team2 }.OrderBy(x => x, StringComparer.Ordinal);
                    if (!expected.SequenceEqual(actual))
                        outcome.Issues.Add("R" + r + "M" + n + " : les adversaires ne sont pas les vainqueurs de R" + (r - 1) + "M" + (2 * n - 1) + " et R" + (r - 1) + "M" + (2 * n));
                }
            if (!outcome.Ok) return;

            outcome.Placements.Add(new Placement { Team = matches[(rounds, 1)].Winner, From = 1, To = 1 });
            for (int r = rounds; r >= 1; r--)
            {
                int count = size >> r;
                for (int n = 1; n <= count; n++)
                    outcome.Placements.Add(new Placement { Team = matches[(r, n)].Loser, From = count + 1, To = 2 * count });
            }
        }

        // ---------- phase suisse ----------

        private static void RankSwiss(PhaseOutcome outcome, WikiTemplate table, string text, Func<string, string> map)
        {
            if (!int.TryParse((table.Named("rounds") ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int rounds)
                || rounds < 1 || rounds % 2 == 0)
            {
                outcome.Issues.Add("nombre de rondes illisible ou pair (rounds=« " + table.Named("rounds") + " ») : seuils non déduits");
                return;
            }
            // Un tour impair de rondes se joue jusqu'à (rondes + 1) / 2 victoires ou défaites.
            int threshold = (rounds + 1) / 2;

            var errors = new List<string>();
            var matches = new List<MatchRecord>();
            foreach (WikiTemplate list in WikiParser.FindAll(text, "Matchlist", errors))
                foreach (WikiParam p in list.Params)
                    if (p.Value.IndexOf("{{", StringComparison.Ordinal) >= 0)
                        foreach (WikiTemplate t in WikiParser.Parse(p.Value, errors))
                            if (t.NameIs("Match")) matches.Add(MatchReader.Read(t, map));
            foreach (string e in errors.Distinct()) outcome.Issues.Add("texte mal formé : " + e);
            if (matches.Count == 0) { outcome.Issues.Add("aucun match dans les Matchlist"); return; }

            int index = 0;
            foreach (MatchRecord m in matches)
            {
                index++;
                if (!m.Completed) outcome.Issues.Add("match " + index + " (" + (m.Team1 ?? "?") + " contre " + (m.Team2 ?? "?") + ") non terminé : " + m.Issue);
            }
            if (!outcome.Ok) return;

            var wins = new Dictionary<string, int>(StringComparer.Ordinal);
            var losses = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (MatchRecord m in matches)
            {
                foreach (string t in new[] { m.Team1, m.Team2 })
                {
                    if (!wins.ContainsKey(t)) { wins[t] = 0; losses[t] = 0; }
                }
                wins[m.Winner]++;
                losses[m.Loser]++;
            }
            outcome.Teams.AddRange(wins.Keys.OrderBy(x => x, StringComparer.Ordinal));

            var listed = new List<string>();
            bool listProblem = false;
            foreach (WikiParam p in table.Params)
            {
                if (p.Key == null || !TeamKey.IsMatch(p.Key) || string.IsNullOrWhiteSpace(p.Value)) continue;
                string c = TeamCodeRules.Normalize(p.Value);
                if (c == null)
                {
                    outcome.Issues.Add("code d'équipe illisible dans la liste du tableau suisse : « " + p.Value.Trim() + " »");
                    listProblem = true;
                    continue;
                }
                listed.Add(map == null ? c : map(c));
            }
            foreach (string twice in listed.GroupBy(x => x, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).OrderBy(x => x, StringComparer.Ordinal))
            {
                outcome.Issues.Add("équipe listée deux fois dans le tableau suisse : " + twice);
                listProblem = true;
            }
            if (!listProblem && listed.Count > 0 && !listed.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(outcome.Teams))
                outcome.Issues.Add("les équipes du tableau (" + listed.Count + ") ne sont pas celles des matchs (" + outcome.Teams.Count + ")");

            foreach (string team in outcome.Teams)
            {
                int w = wins[team], l = losses[team];
                if (w > threshold || l > threshold || (w == threshold && l == threshold))
                    outcome.Issues.Add(team + " : bilan " + w + "-" + l + " impossible pour " + rounds + " rondes");
                else if (w < threshold && l < threshold)
                    outcome.Issues.Add(team + " : bilan " + w + "-" + l + ", ni qualifiée ni éliminée");
            }
            if (!outcome.Ok) return;

            foreach (string team in outcome.Teams)
                if (wins[team] == threshold) outcome.Qualified.Add(team);

            int start = 1;
            foreach (var group in outcome.Teams.Where(t => losses[t] == threshold)
                .GroupBy(t => wins[t]).OrderByDescending(g => g.Key))
            {
                List<string> teams = group.OrderBy(x => x, StringComparer.Ordinal).ToList();
                foreach (string t in teams)
                    outcome.Placements.Add(new Placement { Team = t, From = start, To = start + teams.Count - 1 });
                start += teams.Count;
            }
        }
    }
}
