using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace EM.Ingestion
{
    /// <summary>Résultat de la lecture d'un tournoi : plages finales (seulement si complet et contrôlé) et constats.</summary>
    public sealed class TournamentResults
    {
        public string Title { get; set; }
        public List<Placement> Placements { get; } = new List<Placement>();
        public List<string> Issues { get; } = new List<string>();

        /// <summary>
        /// Constats sur la structure de la page du tournoi (page absente ou mal formée, Infobox league, TeamPrizePool, Slot,
        /// tournamentN vide, team_number) : ils empêchent de découvrir les sous-pages avec certitude. Déjà inclus dans <see cref="Issues"/>.
        /// </summary>
        public List<string> StructureIssues { get; } = new List<string>();
        public List<PhaseOutcome> Phases { get; } = new List<PhaseOutcome>();

        /// <summary>Pages lues (titre et permalien à citer dans la provenance).</summary>
        public List<KeyValuePair<string, string>> PagesRead { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>Jour local de consultation de chaque page lue (titre et jour AAAA-MM-JJ ; vide si non gardé).</summary>
        public List<KeyValuePair<string, string>> PageDays { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>Jours de consultation des codes d'équipe de ce tournoi (rendu, puis vérification) : libellé et jour AAAA-MM-JJ.</summary>
        public List<KeyValuePair<string, string>> CodeDays { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>Pages lues en cache : la page du tournoi puis ses sous-pages de phase (pour collecter les codes d'équipe).</summary>
        public List<PageRecord> AllPages { get; } = new List<PageRecord>();

        /// <summary>Pages de phase lues (celles dont les matchs servent au classement).</summary>
        public List<PageRecord> PhasePages { get; } = new List<PageRecord>();

        /// <summary>Vrai si les codes d'équipe ont été remplacés par les pages d'équipe (cache de codes présent).</summary>
        public bool TeamsResolved { get; set; }

        public bool Complete => Issues.Count == 0 && Placements.Count > 0;
    }

    /// <summary>
    /// Compose le classement d'un tournoi depuis sa page et ses sous-pages en cache (ADR-044). La phase la plus tardive
    /// classe le haut ; chaque phase suisse antérieure classe ses éliminées sous les équipes qui l'ont quittée
    /// qualifiées. Les tailles des plages doivent reproduire les count des Slot (dans l'ordre) et team_number ; sinon
    /// aucun classement. Aucune requête : une page absente du source est un constat.
    /// </summary>
    public static class TournamentResultsReader
    {
        private static readonly Regex TournamentKey = new Regex(@"^tournament(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <param name="codes">Cache de codes d'équipe ; null : codes tels quels (comportement d'avant l'ADR-045).</param>
        /// <param name="missingDay">
        /// Note de page manquante (missing-pages.json, ou missingLocalDay de la fiche, la plus récente des deux) : titre vers le jour de la note, ou null. Une note datée du jour de
        /// consultation de la fiche ou après l'emporte sur la fiche (I1, QA 17) : constat bloquant.
        /// </param>
        public static TournamentResults Read(Func<string, PageRecord> source, string title, TeamCodeFile codes = null, Func<string, string> missingDay = null)
        {
            var result = new TournamentResults { Title = title, TeamsResolved = codes != null };
            Func<string, string> map = null;
            if (codes != null) // seuls les codes vérifiés se traduisent ; un autre bloque plus bas
                map = c => codes.Codes.TryGetValue(c, out TeamCodeEntry e) && e.IsVerified ? e.Page : c;
            void Structure(string issue) { result.Issues.Add(issue); result.StructureIssues.Add(issue); }
            string NoteIssue(string requested, PageRecord record, string prefix)
            {
                string note = missingDay?.Invoke(requested);
                string onRecord = record.MissingLocalDay; // double de la note dans la fiche : la perte du fichier de notes ne lève pas la garde
                if (!string.IsNullOrEmpty(onRecord) && (note == null || string.CompareOrdinal(onRecord, note) > 0)) note = onRecord;
                if (note == null) return null;
                string consulted = record.ConsultedLocalDay;
                if (consulted.Length > 0 && string.CompareOrdinal(note, consulted) < 0) return null; // note plus ancienne que la fiche
                return prefix + " (notée manquante le " + note + ", fiche consultée le " + (consulted.Length == 0 ? "jour non gardé" : consulted) + ") : " + requested;
            }
            PageRecord main = source(title);
            if (main == null)
            {
                Structure("page du tournoi absente du cache : " + title);
                return result;
            }
            string mainNote = NoteIssue(title, main, "page du tournoi absente");
            if (mainNote != null) Structure(mainNote);
            result.AllPages.Add(main);
            result.PagesRead.Add(new KeyValuePair<string, string>(main.Title ?? title, main.Permalink));
            result.PageDays.Add(new KeyValuePair<string, string>(main.Title ?? title, main.ConsultedLocalDay));

            var errors = new List<string>();
            string text = WikiParser.Preprocess(main.Wikitext, errors);
            List<WikiTemplate> infobox = WikiParser.FindAll(text, "Infobox league", errors);
            List<WikiTemplate> pools = WikiParser.FindAll(text, "TeamPrizePool", errors);
            foreach (string e in errors.Distinct()) Structure("page du tournoi mal formée : " + e);

            int? teamNumber = null;
            if (infobox.Count != 1) Structure("Infobox league attendue une fois, trouvée " + infobox.Count + " fois");
            else
            {
                string raw = (infobox[0].Named("team_number") ?? "").Trim();
                if (raw.Length == 0) Structure("team_number absent de l'Infobox league : contrôle impossible");
                else if (int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int tn) && tn > 0) teamNumber = tn;
                else Structure("team_number illisible (« " + raw + " »)");
            }

            var slotCounts = new List<int>();
            var phaseTitles = new List<string>();
            if (pools.Count != 1) Structure("TeamPrizePool attendu une fois, trouvé " + pools.Count + " fois : contrôle impossible");
            else
            {
                foreach (WikiParam p in pools[0].Params)
                {
                    if (p.Key == null)
                    {
                        WikiTemplate slot = WikiParser.Parse(p.Value, null).FirstOrDefault(t => t.NameIs("Slot"));
                        if (slot == null) continue;
                        string count = (slot.Named("count") ?? "").Trim();
                        if (count.Length == 0) slotCounts.Add(1);
                        else if (int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out int c) && c > 0) slotCounts.Add(c);
                        else Structure("Slot avec un count illisible (« " + count + " »)");
                    }
                }
                var numbered = new List<KeyValuePair<int, string>>();
                foreach (WikiParam p in pools[0].Params)
                {
                    if (p.Key == null) continue;
                    Match m = TournamentKey.Match(p.Key);
                    if (m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int n))
                        numbered.Add(new KeyValuePair<int, string>(n, p.Value.Trim()));
                }
                foreach (KeyValuePair<int, string> entry in numbered.OrderBy(x => x.Key))
                {
                    string value = entry.Value;
                    if (value.Length == 0) { Structure("tournament" + entry.Key + " est vide"); continue; }
                    phaseTitles.Add(ResolvePhaseTitle(main.Title ?? title, value));
                }
                if (slotCounts.Count == 0) Structure("aucun Slot dans TeamPrizePool : contrôle impossible");
            }
            if (phaseTitles.Count == 0 && pools.Count == 1) phaseTitles.Add(main.Title ?? title);

            foreach (string phaseTitle in phaseTitles)
            {
                PageRecord page = string.Equals(PageCache.NormalizeTitle(phaseTitle), PageCache.NormalizeTitle(main.Title ?? title), StringComparison.Ordinal)
                    ? main : source(phaseTitle);
                if (page == null)
                {
                    result.Issues.Add("sous-page manquante : " + phaseTitle);
                    continue;
                }
                if (!ReferenceEquals(page, main))
                {
                    string subNote = NoteIssue(phaseTitle, page, "sous-page manquante");
                    if (subNote != null) result.Issues.Add(subNote);
                    result.AllPages.Add(page);
                    result.PagesRead.Add(new KeyValuePair<string, string>(page.Title ?? phaseTitle, page.Permalink));
                    result.PageDays.Add(new KeyValuePair<string, string>(page.Title ?? phaseTitle, page.ConsultedLocalDay));
                }
                result.PhasePages.Add(page);
                PhaseOutcome outcome = PhaseStandings.Analyze(phaseTitle, page.Wikitext, map);
                result.Phases.Add(outcome);
                foreach (string issue in outcome.Issues) result.Issues.Add(phaseTitle + " : " + issue);
            }
            if (codes != null)
            {
                var rejected = new List<string>();
                SortedSet<string> used = TeamCodeCollector.Collect(result.PhasePages, rejected);
                foreach (string code in used)
                {
                    if (codes.Codes.TryGetValue(code, out TeamCodeEntry entry))
                    {
                        if (!entry.IsVerified)
                            result.Issues.Add("code d'équipe non vérifié : " + code + " (page « " + entry.Page + " » : existence non contrôlée ; lance --teamcodes)");
                        continue;
                    }
                    result.Issues.Add(codes.Unresolved.ContainsKey(code)
                        ? "code d'équipe non résolu : " + code + " (" + (codes.Unresolved[code]?.Reason ?? "raison inconnue") + ")"
                        : "code d'équipe absent du cache de codes : " + code + " (lance --teamcodes)");
                }
                foreach (string bad in rejected.Distinct(StringComparer.Ordinal))
                    result.Issues.Add("code d'équipe illisible, refusé : « " + bad + " »");
                var entries = used.Where(c => codes.Codes.ContainsKey(c)).Select(c => codes.Codes[c]).ToList();
                foreach (string day in entries.Select(e => e.RetrievedLocalDay ?? "").Distinct(StringComparer.Ordinal).OrderBy(d => d, StringComparer.Ordinal))
                    result.CodeDays.Add(new KeyValuePair<string, string>("codes d'équipe rendus", day));
                foreach (string day in entries.Where(e => e.IsVerified).Select(e => e.VerifiedLocalDay ?? "").Distinct(StringComparer.Ordinal).OrderBy(d => d, StringComparer.Ordinal))
                    result.CodeDays.Add(new KeyValuePair<string, string>("codes d'équipe vérifiés", day));
            }
            if (result.PageDays.Concat(result.CodeDays).Select(d => d.Value).Distinct(StringComparer.Ordinal).Count() > 1)
                result.Issues.Add("pages lues des jours différents (" + string.Join(", ", result.PageDays.Concat(result.CodeDays).Select(d => d.Key + " : " + (d.Value.Length == 0 ? "jour non gardé" : d.Value))) + ") : relis tout le tournoi le même jour avant de citer une date de consultation");
            if (result.Issues.Count > 0) return result;

            Compose(result, slotCounts, teamNumber);
            if (codes != null) EnsureTeamsAreVerifiedPages(result, codes);
            return result;
        }

        /// <summary>
        /// Postcondition (I2) : chaque équipe classée est une page de la table des codes vérifiés. Sinon un constat et aucune
        /// plage. Couvre toute asymétrie entre le collecteur de codes et le lecteur de matchs.
        /// </summary>
        public static void EnsureTeamsAreVerifiedPages(TournamentResults result, TeamCodeFile codes)
        {
            var pages = new HashSet<string>(codes.Codes.Values.Where(e => e.IsVerified).Select(e => e.Page), StringComparer.Ordinal);
            var bad = result.Placements.Select(p => p.Team).Where(t => !pages.Contains(t)).Distinct(StringComparer.Ordinal).ToList();
            if (bad.Count == 0) return;
            foreach (string t in bad)
                result.Issues.Add("équipe classée « " + t + " » qui n'est pas une page de la table des codes vérifiés");
            result.Placements.Clear();
        }

        /// <summary>« #Stage 1 » devient « &lt;page&gt;/Stage 1 » ; un titre complet reste tel quel.</summary>
        public static string ResolvePhaseTitle(string pageTitle, string value)
        {
            string v = value.Trim();
            if (v.StartsWith("#", StringComparison.Ordinal)) return pageTitle.TrimEnd() + "/" + v.Substring(1).Trim();
            return v;
        }

        private static void Compose(TournamentResults result, List<int> slotCounts, int? teamNumber)
        {
            var placements = new List<Placement>();
            var ranked = new HashSet<string>(StringComparer.Ordinal);
            int next = 1;
            for (int k = result.Phases.Count - 1; k >= 0; k--)
            {
                PhaseOutcome phase = result.Phases[k];
                bool last = k == result.Phases.Count - 1;
                if (last)
                {
                    if (phase.Kind != PhaseKind.Bracket)
                    {
                        result.Issues.Add(phase.Title + " : la dernière phase n'est pas un tableau à élimination, ses qualifiées ne sont pas départagées");
                        return;
                    }
                    foreach (Placement p in phase.Placements)
                    {
                        placements.Add(new Placement { Team = p.Team, From = p.From, To = p.To });
                        ranked.Add(p.Team);
                    }
                    next = phase.Teams.Count + 1;
                    continue;
                }
                if (phase.Kind != PhaseKind.Swiss)
                {
                    result.Issues.Add(phase.Title + " : un tableau à élimination en phase intermédiaire n'est pas pris en charge");
                    return;
                }
                foreach (string q in phase.Qualified)
                    if (!ranked.Contains(q)) result.Issues.Add(phase.Title + " : qualifiée « " + q + " » absente des phases suivantes");
                foreach (Placement p in phase.Placements)
                {
                    if (!ranked.Add(p.Team))
                    {
                        result.Issues.Add(phase.Title + " : éliminée « " + p.Team + " » déjà classée par une phase suivante");
                        continue;
                    }
                    placements.Add(new Placement { Team = p.Team, From = next + p.From - 1, To = next + p.To - 1 });
                }
                next += phase.Placements.Count;
            }
            if (result.Issues.Count > 0) return;

            placements = placements.OrderBy(p => p.From).ThenBy(p => p.Team, StringComparer.Ordinal).ToList();
            string problem = ControlPlacements(placements, slotCounts, teamNumber);
            if (problem != null)
            {
                result.Issues.Add(problem);
                return;
            }
            result.Placements.AddRange(placements);
        }

        /// <summary>
        /// Contrôle final (null si tout concorde) : chaque équipe classée une seule fois, plages contiguës et de la bonne
        /// taille, tailles égales aux count des Slot (dans l'ordre), nombre d'équipes égal à team_number.
        /// </summary>
        public static string ControlPlacements(List<Placement> placements, List<int> slotCounts, int? teamNumber)
        {
            if (placements.Select(p => p.Team).Distinct(StringComparer.Ordinal).Count() != placements.Count)
                return "une équipe est classée plusieurs fois";
            var sizes = new List<int>();
            int expectedFrom = 1;
            foreach (var group in placements.GroupBy(p => (p.From, p.To)).OrderBy(g => g.Key.From))
            {
                if (group.Key.From != expectedFrom || group.Count() != group.Key.To - group.Key.From + 1)
                    return "plages incohérentes autour de la place " + group.Key.From + " (" + group.Count() + " équipes pour " + group.Key.From + "-" + group.Key.To + ")";
                sizes.Add(group.Count());
                expectedFrom = group.Key.To + 1;
            }
            if (!sizes.SequenceEqual(slotCounts))
                return "contrôle des Slot raté : plages calculées [" + string.Join(", ", sizes) + "], Slot [" + string.Join(", ", slotCounts) + "]";
            if (teamNumber.HasValue && placements.Count != teamNumber.Value)
                return "contrôle de team_number raté : " + placements.Count + " équipes classées, team_number " + teamNumber.Value;
            return null;
        }
    }
}
