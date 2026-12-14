using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace EM.Ingestion
{
    /// <summary>Un match lu : adversaires (codes de modèle d'équipe), cartes gagnées, vainqueur ou raison de l'échec.</summary>
    public sealed class MatchRecord
    {
        public string Team1 { get; set; }
        public string Team2 { get; set; }
        public int Maps1 { get; set; }
        public int Maps2 { get; set; }

        /// <summary>Vrai si le vainqueur est connu (cartes finies, pas d'égalité).</summary>
        public bool Completed { get; set; }

        public string Winner { get; set; }
        public string Loser { get; set; }

        /// <summary>Raison pour laquelle le match n'est pas terminé ou illisible ; null si terminé.</summary>
        public string Issue { get; set; }
    }

    /// <summary>
    /// Lit {{Match}} et {{Map}}. Une carte gagnée a plus de points (temps réglementaire et prolongations, toutes
    /// mi-temps) ; une carte « skip » est ignorée ; une carte non finie, une égalité de points ou de cartes rend le
    /// match non terminé. Une case mapN vide compte comme une carte prévue : un camp doit gagner la majorité des
    /// cartes prévues non skip. Le paramètre finished du match n'est pas une source (il reste parfois vide).
    /// </summary>
    public static class MatchReader
    {
        private static readonly Regex MapKey = new Regex(@"^map(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex OvertimeKey = new Regex(@"^o\d+t([12])(?:t|ct)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <param name="codeMap">Code d'équipe vers page d'équipe (fusion des alias) ; null : codes tels quels.</param>
        public static MatchRecord Read(WikiTemplate match, Func<string, string> codeMap = null)
        {
            var record = new MatchRecord
            {
                Team1 = Mapped(TeamCode(match.Named("opponent1")), codeMap),
                Team2 = Mapped(TeamCode(match.Named("opponent2")), codeMap)
            };
            if (record.Team1 == null || record.Team2 == null)
                return Fail(record, "adversaire illisible (modèle TeamOpponent attendu)");
            if (record.Team1 == record.Team2)
                return Fail(record, "les deux adversaires sont la même équipe (" + record.Team1 + ")");

            var maps = new List<KeyValuePair<int, string>>();
            foreach (WikiParam p in match.Params)
            {
                if (p.Key == null) continue;
                Match m = MapKey.Match(p.Key);
                if (m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int n))
                    maps.Add(new KeyValuePair<int, string>(n, p.Value));
            }
            maps.Sort((a, b) => a.Key.CompareTo(b.Key));

            // Une case mapN vide est une carte prévue et non jouée : elle compte dans le total qui fixe la majorité.
            int planned = 0;
            foreach (KeyValuePair<int, string> entry in maps)
            {
                if (string.IsNullOrWhiteSpace(entry.Value)) { planned++; continue; }
                var errors = new List<string>();
                WikiTemplate map = null;
                foreach (WikiTemplate t in WikiParser.Parse(entry.Value, errors))
                    if (t.NameIs("Map")) { map = t; break; }
                if (map == null) return Fail(record, "carte " + entry.Key + " illisible (modèle Map attendu)");

                string finished = (map.Named("finished") ?? "").Trim().ToLowerInvariant();
                if (finished == "skip") continue;
                planned++;
                if (finished != "true") return Fail(record, "carte " + entry.Key + " non finie");

                if (!TryScores(map, out int p1, out int p2, out string problem))
                    return Fail(record, "carte " + entry.Key + " : " + problem);
                if (p1 == p2) return Fail(record, "carte " + entry.Key + " à égalité de points (" + p1 + ")");
                if (p1 > p2) record.Maps1++; else record.Maps2++;
            }

            if (record.Maps1 + record.Maps2 == 0) return Fail(record, "aucune carte jouée");
            if (record.Maps1 == record.Maps2) return Fail(record, "égalité de cartes (" + record.Maps1 + "-" + record.Maps2 + ")");
            int most = Math.Max(record.Maps1, record.Maps2);
            if (most * 2 <= planned)
                return Fail(record, "cartes prévues non toutes jouées (" + record.Maps1 + "-" + record.Maps2 + " sur " + planned + " cartes prévues) : aucun camp n'a la majorité");
            record.Completed = true;
            record.Winner = record.Maps1 > record.Maps2 ? record.Team1 : record.Team2;
            record.Loser = record.Maps1 > record.Maps2 ? record.Team2 : record.Team1;
            return record;
        }

        private static string Mapped(string code, Func<string, string> map) => code == null || map == null ? code : map(code);

        private static MatchRecord Fail(MatchRecord r, string issue)
        {
            r.Completed = false;
            r.Winner = null;
            r.Loser = null;
            r.Issue = issue;
            return r;
        }

        private static bool TryScores(WikiTemplate map, out int team1, out int team2, out string problem)
        {
            team1 = 0;
            team2 = 0;
            problem = null;
            foreach (string key in new[] { "t1t", "t1ct", "t2t", "t2ct" })
            {
                if (!TryInt(map.Named(key), out int v)) { problem = "points « " + key + " » absents ou illisibles"; return false; }
                if (key.StartsWith("t1", StringComparison.Ordinal)) team1 += v; else team2 += v;
            }
            foreach (WikiParam p in map.Params)
            {
                if (p.Key == null) continue;
                Match m = OvertimeKey.Match(p.Key);
                if (!m.Success) continue;
                if (!TryInt(p.Value, out int v)) { problem = "points de prolongation « " + p.Key + " » illisibles"; return false; }
                if (m.Groups[1].Value == "1") team1 += v; else team2 += v;
            }
            return true;
        }

        private static bool TryInt(string s, out int value)
        {
            value = 0;
            return s != null && int.TryParse(s.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>Code (minuscules) du premier paramètre de {{TeamOpponent}} dans une valeur, ou null.</summary>
        public static string TeamCode(string opponentValue)
        {
            if (string.IsNullOrWhiteSpace(opponentValue)) return null;
            foreach (WikiTemplate t in WikiParser.Parse(opponentValue, null))
            {
                if (!t.NameIs("TeamOpponent")) continue;
                string code = t.Positional(1);
                if (string.IsNullOrWhiteSpace(code)) return null;
                return code.Trim().ToLowerInvariant();
            }
            return null;
        }
    }
}
