using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using NUnit.Framework;

namespace EM.Ingestion.Tests
{
    /// <summary>
    /// Extraits fictifs écrits pour ces tests (codes et scores inventés, jamais copiés de Liquipedia), sur le modèle de
    /// la structure décrite dans Research/ecosysteme/essai-liquipedia-wikitext.md. Aucun réseau, aucun cache réel.
    /// </summary>
    internal static class Fixtures
    {
        public static string Team(string code) => "{{TeamOpponent|" + code + "}}";

        /// <summary>Carte gagnée par l'équipe 1 (W), par l'équipe 2 (L), ignorée (S), non finie (N) ou à égalité (T).</summary>
        public static string Map(char kind)
        {
            switch (kind)
            {
                case 'W': return "{{Map|map=Alpha|finished=true|t1firstside=ct|t1t=7|t1ct=6|t2t=3|t2ct=2|vod=x}}";
                case 'L': return "{{Map|map=Alpha|finished=true|t1t=2|t1ct=3|t2t=7|t2ct=6}}";
                case 'S': return "{{Map|map=Alpha|finished=skip}}";
                case 'N': return "{{Map|map=Alpha|finished=}}";
                case 'T': return "{{Map|map=Alpha|finished=true|t1t=6|t1ct=6|t2t=6|t2ct=6}}";
                default: throw new ArgumentException("kind");
            }
        }

        public static string Match(string a, string b, string kinds)
        {
            var sb = new StringBuilder();
            sb.Append("{{Match\n\t|opponent1=").Append(Team(a)).Append("|opponent2=").Append(Team(b));
            sb.Append("\n\t|date=January 1, 2030 - 10:00 {{Abbr/CDT}}|finished=\n");
            for (int i = 0; i < kinds.Length; i++)
                sb.Append("\t|map").Append(i + 1).Append('=').Append(Map(kinds[i])).Append('\n');
            sb.Append("\t|hltv=1\n\t}}");
            return sb.ToString();
        }

        /// <summary>Match dont les cartes sont données telles quelles (cases mapN, vides comprises).</summary>
        public static string MatchWithRawMaps(string a, string b, params string[] rawMaps)
        {
            var sb = new StringBuilder("{{Match|opponent1=" + Team(a) + "|opponent2=" + Team(b) + "|finished=");
            for (int i = 0; i < rawMaps.Length; i++) sb.Append("|map").Append(i + 1).Append('=').Append(rawMaps[i]);
            return sb.Append("}}").ToString();
        }

        public static string WinnerMatch(string a, string b) => Match(a, b, "WW"); // team1 gagne 2-0

        /// <summary>Tableau à élimination simple : tour 1 dans l'ordre (a1, b1, a2, b2…), le plus petit code gagne toujours.</summary>
        public static string Bracket(IList<string> firstRound, out string winner)
        {
            int size = firstRound.Count;
            var sb = new StringBuilder("{{Bracket|Bracket/" + size + "|id=zz\n<!-- tour 1 -->\n");
            var current = firstRound.ToList();
            int round = 1;
            while (current.Count > 1)
            {
                var next = new List<string>();
                for (int n = 0; n < current.Count / 2; n++)
                {
                    string a = current[2 * n], b = current[2 * n + 1];
                    bool aWins = string.CompareOrdinal(a, b) < 0;
                    sb.Append("|R" + round + "M" + (n + 1) + "=").Append(Match(a, b, aWins ? "WW" : "LL")).Append('\n');
                    next.Add(aWins ? a : b);
                }
                current = next;
                round++;
            }
            sb.Append("}}");
            winner = current[0];
            return sb.ToString();
        }

        /// <summary>Phase suisse de 16 équipes t01 à t16, 5 rondes ; le plus petit code gagne toujours (ordre des groupes par code).</summary>
        public static string Swiss(out Dictionary<string, int> wins, out Dictionary<string, int> losses, int rounds = 5, bool dropTeamList = false, IList<string> teamCodes = null)
        {
            var teams = teamCodes != null ? teamCodes.ToList() : Enumerable.Range(1, 16).Select(i => "t" + i.ToString("00")).ToList();
            var w = teams.ToDictionary(t => t, t => 0);
            var l = teams.ToDictionary(t => t, t => 0);
            wins = w;
            losses = l;
            int threshold = (rounds + 1) / 2;
            var sb = new StringBuilder("{{SwissTableLeague|rounds=" + rounds + "|tiebreaker1=series|show_buchholz=true\n");
            if (!dropTeamList)
            {
                var shuffled = teams.OrderByDescending(t => t, StringComparer.Ordinal).ToList(); // ordre affiché sans valeur
                for (int i = 0; i < shuffled.Count; i++)
                    sb.Append("|bg" + (i + 1) + "=up|team" + (i + 1) + "=" + shuffled[i] + "|temp_tie" + (i + 1) + "=" + (16 - i) + "\n");
            }
            sb.Append("}}\n");
            for (int r = 1; r <= rounds; r++)
            {
                sb.Append("====Round " + r + "====\n{{Matchlist|id=q|title=Round " + r + "|M1header=Day\n");
                var active = teams.Where(t => w[t] < threshold && l[t] < threshold).ToList();
                foreach (var group in active.GroupBy(t => (w[t], l[t])).ToList())
                {
                    var members = group.OrderBy(t => t, StringComparer.Ordinal).ToList();
                    for (int i = 0; i + 1 < members.Count; i += 2)
                    {
                        sb.Append('|').Append(Match(members[i], members[i + 1], "W")).Append('\n');
                        w[members[i]]++;
                        l[members[i + 1]]++;
                    }
                }
                sb.Append("}}\n");
            }
            return sb.ToString();
        }

        public static string MainPage(string slotCounts, string tournaments, int teamNumber) =>
            "{{Infobox league|name=Coupe fictive|team_number=" + teamNumber + "}}\n{{TeamPrizePool|" + tournaments + "\n" +
            string.Join("\n", slotCounts.Split(',').Select(c => "|{{Slot|usdprize=1,000" + (c.Trim() == "1" ? "" : "|count=" + c.Trim()) + "}}")) + "\n}}\n";

        public static PageRecord Page(string title, string text, string day = null) =>
            new PageRecord { Title = title, PageId = 1, RevisionId = 7, Wikitext = text, Permalink = "https://exemple.invalid/" + title, RetrievedLocalDay = day };
    }

    [TestFixture]
    public class WikiParserTests
    {
        private static List<WikiTemplate> Doc(string text, out List<string> errors)
        {
            errors = new List<string>();
            return WikiParser.ParseDocument(text, errors);
        }

        [Test]
        public void NestedTemplatesNamedAndPositionalParameters()
        {
            var t = Doc("avant {{A|x|k=v|{{B|1|2}}|n={{C|z}}}} après {{D}}", out var errors);
            Assert.That(errors, Is.Empty);
            Assert.That(t.Select(x => x.Name), Is.EqualTo(new[] { "A", "D" }));
            Assert.That(t[0].Positional(1), Is.EqualTo("x"));
            Assert.That(t[0].Named("k"), Is.EqualTo("v"));
            Assert.That(t[0].Named("K"), Is.EqualTo("v"), "clé insensible à la casse");
            Assert.That(t[0].Positional(2), Is.EqualTo("{{B|1|2}}"));
            Assert.That(WikiParser.Parse(t[0].Named("n"), null)[0].Positional(1), Is.EqualTo("z"));
        }

        [Test]
        public void PipesInsideLinksDoNotSplit()
        {
            var t = Doc("{{A|[[Page|libellé]]|k=[[X|y]] z}}", out _);
            Assert.That(t[0].Params.Count, Is.EqualTo(2));
            Assert.That(t[0].Positional(1), Is.EqualTo("[[Page|libellé]]"));
            Assert.That(t[0].Named("k"), Is.EqualTo("[[X|y]] z"));
        }

        [Test]
        public void EqualsSignInsideNestedTemplateDoesNotMakeAName()
        {
            var t = Doc("{{A|{{B|k=v}}}}", out _);
            Assert.That(t[0].Params[0].Key, Is.Null);
        }

        [Test]
        public void CommentsAndReferencesAreRemoved()
        {
            var t = Doc("{{A|x<!-- |y=1 -->|z=3<ref name=\"r\"/>|w=4<ref name=q>{{cite|url=u|t=1}}</ref>|v=5}}", out var errors);
            Assert.That(errors, Is.Empty);
            Assert.That(t[0].Params.Select(p => p.Key + "=" + p.Value), Is.EqualTo(new[] { "=x", "z=3", "w=4", "v=5" }));
        }

        [Test]
        public void AbbrIsReducedToItsValue()
        {
            var t = Doc("{{A|d={{abbr|2019-05|date approximative}}|e={{Abbr/Bo3}}|f={{ABBR|v}}}}", out _);
            Assert.That(t[0].Named("d"), Is.EqualTo("2019-05"));
            Assert.That(t[0].Named("e"), Is.EqualTo("{{Abbr/Bo3}}"));
            Assert.That(t[0].Named("f"), Is.EqualTo("v"));
        }

        [Test]
        public void FindAllDescendsButStopsAtAMatch()
        {
            string text = WikiParser.Preprocess("{{Outer|a={{Target|id=1}}|b={{X|{{Target|id=2}}}}}}{{Target|id=3|c={{Target|id=4}}}}", null);
            var found = WikiParser.FindAll(text, "target", null);
            Assert.That(found.Select(f => f.Named("id")), Is.EqualTo(new[] { "1", "2", "3" }));
        }

        [TestCase("{{A|{{B}}")]
        [TestCase("{{A|x")]
        [TestCase("<!-- jamais fermé {{A}}")]
        [TestCase("{{A|<ref>jamais fermée}}")]
        [TestCase("}}}}{{{{")]
        [TestCase("{{|}}{{=}}{{||}}")]
        [TestCase("")]
        [TestCase(null)]
        public void BrokenInputNeverThrows(string text)
        {
            var errors = new List<string>();
            Assert.DoesNotThrow(() => WikiParser.ParseDocument(text, errors));
            Assert.DoesNotThrow(() => WikiParser.FindAll(WikiParser.Preprocess(text, errors), "A", errors));
        }

        [Test]
        public void UnclosedTemplateIsReported()
        {
            Doc("{{A|{{B}}", out var errors);
            Assert.That(errors.Any(e => e.Contains("non fermé")));
            Doc("{{A}} <!-- x", out errors);
            Assert.That(errors.Any(e => e.Contains("commentaire")));
            Doc("{{A}} <ref>x", out errors);
            Assert.That(errors.Any(e => e.Contains("<ref>")));
        }

        [Test]
        public void EveryPrefixOfARealisticPageParsesWithoutException()
        {
            string text = Fixtures.Bracket(new[] { "t01", "t02", "t03", "t04" }, out _);
            for (int n = 0; n <= text.Length; n++)
            {
                string prefix = text.Substring(0, n);
                Assert.DoesNotThrow(() => PhaseStandings.Analyze("p", prefix), "préfixe de longueur " + n);
            }
        }

        [Test]
        public void ExtremeNestingDoesNotOverflow()
        {
            string text = string.Concat(Enumerable.Repeat("{{A|", 5000)) + string.Concat(Enumerable.Repeat("}}", 5000));
            var errors = new List<string>();
            Assert.DoesNotThrow(() => WikiParser.FindAll(WikiParser.Preprocess(text, errors), "Zzz", errors));
            Assert.That(errors, Is.Not.Empty);
        }
    }

    [TestFixture]
    public class MatchReaderTests
    {
        private static MatchRecord Read(string matchText) =>
            MatchReader.Read(WikiParser.ParseDocument(matchText, null).First(t => t.NameIs("Match")));

        [Test]
        public void TwoZeroWinsForTeamOne()
        {
            var m = Read(Fixtures.Match("Aaa", "Bbb", "WW"));
            Assert.That(m.Completed, Is.True);
            Assert.That((m.Maps1, m.Maps2, m.Winner, m.Loser), Is.EqualTo((2, 0, "aaa", "bbb")), "les codes passent en minuscules");
        }

        [Test]
        public void TwoOneWithSkippedMapIgnoresTheSkip()
        {
            var m = Read(Fixtures.Match("a", "b", "WLWS"));
            Assert.That((m.Maps1, m.Maps2, m.Winner), Is.EqualTo((2, 1, "a")));
            m = Read(Fixtures.Match("a", "b", "LLS"));
            Assert.That((m.Maps1, m.Maps2, m.Winner), Is.EqualTo((0, 2, "b")));
        }

        [Test]
        public void MatchFinishedParameterIsNotASource()
        {
            var m = Read(Fixtures.Match("a", "b", "WW")); // finished= vide dans le fixture
            Assert.That(m.Completed, Is.True);
        }

        [Test]
        public void OvertimePointsDecideAMap()
        {
            // 12-12 en temps réglementaire ; prolongations 3-3 puis 3-2 : l'équipe 1 gagne 18-17.
            string map = "{{Map|map=a|finished=true|t1t=6|t1ct=6|t2t=6|t2ct=6|o1t1t=2|o1t1ct=1|o1t2t=2|o1t2ct=1|o2t1t=2|o2t1ct=1|o2t2t=1|o2t2ct=1}}";
            var m = Read("{{Match|opponent1={{TeamOpponent|a}}|opponent2={{TeamOpponent|b}}|map1=" + map + "}}");
            Assert.That(m.Completed, Is.True);
            Assert.That(m.Winner, Is.EqualTo("a"));
            string swapped = map.Replace("o2t1ct=1", "o2t1ct=0"); // 17-17 : égalité de points
            m = Read("{{Match|opponent1={{TeamOpponent|a}}|opponent2={{TeamOpponent|b}}|map1=" + swapped + "}}");
            Assert.That(m.Completed, Is.False);
            Assert.That(m.Issue, Does.Contain("égalité de points"));
        }

        [Test]
        public void TieNotFinishedMapAndMissingMapsAreNotTerminated()
        {
            Assert.That(Read(Fixtures.Match("a", "b", "WL")).Issue, Does.Contain("égalité de cartes"));
            Assert.That(Read(Fixtures.Match("a", "b", "WN")).Issue, Does.Contain("non finie"));
            Assert.That(Read(Fixtures.Match("a", "b", "T")).Issue, Does.Contain("égalité de points"));
            Assert.That(Read(Fixtures.Match("a", "b", "SS")).Issue, Does.Contain("aucune carte"));
            Assert.That(Read(Fixtures.Match("a", "b", "")).Completed, Is.False);
        }

        [Test]
        public void UnreadableOpponentsOrPointsAreReported()
        {
            Assert.That(Read("{{Match|opponent1=vide|opponent2={{TeamOpponent|b}}}}").Issue, Does.Contain("adversaire"));
            Assert.That(Read("{{Match|opponent1={{TeamOpponent|a}}|opponent2={{TeamOpponent|A}}}}").Issue, Does.Contain("même équipe"));
            var m = Read("{{Match|opponent1={{TeamOpponent|a}}|opponent2={{TeamOpponent|b}}|map1={{Map|map=x|finished=true|t1t=7}}}}");
            Assert.That(m.Completed, Is.False);
            Assert.That(m.Issue, Does.Contain("points"));
        }
    }

    [TestFixture]
    public class PhaseStandingsTests
    {
        [Test]
        public void Bracket4RanksWinnerFinalistAndSemifinalists()
        {
            string text = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out string winner);
            PhaseOutcome o = PhaseStandings.Analyze("p", "intro\n==Results==\n" + text);
            Assert.That(o.Issues, Is.Empty);
            Assert.That(o.Kind, Is.EqualTo(PhaseKind.Bracket));
            Assert.That(winner, Is.EqualTo("t01"));
            var byTeam = o.Placements.ToDictionary(p => p.Team, p => (p.From, p.To));
            Assert.That(byTeam["t01"], Is.EqualTo((1, 1)));
            Assert.That(byTeam["t02"], Is.EqualTo((2, 2)));
            Assert.That(byTeam["t04"], Is.EqualTo((3, 4)));
            Assert.That(byTeam["t03"], Is.EqualTo((3, 4)));
        }

        [Test]
        public void Bracket8RanksQuarterfinalLosersFiveToEight()
        {
            string text = Fixtures.Bracket(new[] { "t01", "t08", "t04", "t05", "t02", "t07", "t03", "t06" }, out _);
            PhaseOutcome o = PhaseStandings.Analyze("p", text);
            Assert.That(o.Issues, Is.Empty);
            Assert.That(o.Placements.Count, Is.EqualTo(8));
            var ranges = o.Placements.GroupBy(p => (p.From, p.To)).OrderBy(g => g.Key.From).Select(g => (g.Key.From, g.Key.To, g.Count())).ToList();
            Assert.That(ranges, Is.EqualTo(new[] { (1, 1, 1), (2, 2, 1), (3, 4, 2), (5, 8, 4) }));
            Assert.That(o.Placements.Where(p => p.From == 5).Select(p => p.Team).OrderBy(x => x), Is.EqualTo(new[] { "t05", "t06", "t07", "t08" }));
        }

        [Test]
        public void BracketWithMissingUnfinishedOrInconsistentMatchGivesNoRanking()
        {
            string good = Fixtures.Bracket(new[] { "t01", "t02", "t03", "t04" }, out _);

            string missing = good.Replace("|R2M1=", "|X2M1=");
            Assert.That(PhaseStandings.Analyze("p", missing).Issues.Any(i => i.Contains("manquante")));

            string tie = good.Replace("|R1M1=" + Fixtures.Match("t01", "t02", "WW"), "|R1M1=" + Fixtures.Match("t01", "t02", "WL"));
            PhaseOutcome o = PhaseStandings.Analyze("p", tie);
            Assert.That(o.Issues.Any(i => i.Contains("R1M1") && i.Contains("non terminée")));
            Assert.That(o.Placements, Is.Empty);

            string wrongFinal = good.Replace("|R2M1=" + Fixtures.Match("t01", "t03", "WW"), "|R2M1=" + Fixtures.Match("t01", "t04", "WW"));
            Assert.That(PhaseStandings.Analyze("p", wrongFinal).Issues.Any(i => i.Contains("vainqueurs")));

            Assert.That(PhaseStandings.Analyze("p", "{{Bracket|Bracket/6|R1M1=" + Fixtures.WinnerMatch("a", "b") + "}}").Issues.Any(i => i.Contains("puissance de deux")));
            Assert.That(PhaseStandings.Analyze("p", good.Substring(0, good.LastIndexOf("}}", StringComparison.Ordinal)) + "|R9M9=" + Fixtures.WinnerMatch("a", "b") + "}}").Issues.Any(i => i.Contains("hors du tableau")));
        }

        [Test]
        public void SwissSixteenTeamsFiveRoundsGivesRecordsAndRanges()
        {
            string text = Fixtures.Swiss(out var wins, out var losses);
            PhaseOutcome o = PhaseStandings.Analyze("s", text);
            Assert.That(o.Issues, Is.Empty);
            Assert.That(o.Kind, Is.EqualTo(PhaseKind.Swiss));
            Assert.That(wins.Values.Count(w => w == 3), Is.EqualTo(8));
            Assert.That(o.Qualified.OrderBy(x => x), Is.EqualTo(wins.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x)));
            // Bilans attendus : 3-0 x2, 3-1 x3, 3-2 x3 ; éliminées 2-3 x3, 1-3 x3, 0-3 x2.
            var eliminatedRecords = o.Placements.Select(p => (wins[p.Team], losses[p.Team])).Distinct().OrderByDescending(r => r.Item1).ToList();
            Assert.That(eliminatedRecords, Is.EqualTo(new[] { (2, 3), (1, 3), (0, 3) }));
            var ranges = o.Placements.GroupBy(p => (p.From, p.To)).OrderBy(g => g.Key.From).Select(g => (g.Key.From, g.Key.To, g.Count())).ToList();
            Assert.That(ranges, Is.EqualTo(new[] { (1, 3, 3), (4, 6, 3), (7, 8, 2) }));
            foreach (Placement p in o.Placements)
                Assert.That(o.Qualified, Does.Not.Contain(p.Team));
        }

        [Test]
        public void SwissDisplayedOrderIsNeverUsed()
        {
            string a = Fixtures.Swiss(out _, out _);
            string b = Fixtures.Swiss(out _, out _, dropTeamList: true);
            var oa = PhaseStandings.Analyze("s", a);
            var ob = PhaseStandings.Analyze("s", b);
            Assert.That(oa.Issues, Is.Empty);
            Assert.That(ob.Issues, Is.Empty);
            Assert.That(oa.Placements.Select(p => (p.Team, p.From, p.To)), Is.EqualTo(ob.Placements.Select(p => (p.Team, p.From, p.To))));
        }

        [Test]
        public void SwissUnfinishedMatchOrWrongTeamListOrUnfinishedRoundsGiveNoRanking()
        {
            string text = Fixtures.Swiss(out _, out _);
            string unfinished = text.Replace(Fixtures.Match("t01", "t02", "W"), Fixtures.Match("t01", "t02", "N"));
            Assert.That(PhaseStandings.Analyze("s", unfinished).Issues.Any(i => i.Contains("non terminé")));

            string wrongTable = text.Replace("team1=t16", "team1=t99");
            Assert.That(PhaseStandings.Analyze("s", wrongTable).Issues.Any(i => i.Contains("ne sont pas celles")));

            string evenRounds = text.Replace("rounds=5", "rounds=4");
            Assert.That(PhaseStandings.Analyze("s", evenRounds).Issues.Any(i => i.Contains("pair")));

            string threeRounds = Fixtures.Swiss(out _, out _, rounds: 3); // matchs de 3 rondes, seuil 2 : cohérent
            Assert.That(PhaseStandings.Analyze("s", threeRounds).Issues, Is.Empty);
            string cut = Fixtures.Swiss(out _, out _, rounds: 3).Replace("rounds=3", "rounds=5");
            Assert.That(PhaseStandings.Analyze("s", cut).Issues.Any(i => i.Contains("ni qualifiée ni éliminée")));
        }

        [Test]
        public void UnknownFormatGivesAFindingAndNoRanking()
        {
            PhaseOutcome o = PhaseStandings.Analyze("x", "{{Infobox league|name=a}}\n{{GroupTableLeague|x=1}}");
            Assert.That(o.Kind, Is.EqualTo(PhaseKind.Unknown));
            Assert.That(o.Issues.Any(i => i.Contains("format inconnu")));
            Assert.That(o.Placements, Is.Empty);
            Assert.That(PhaseStandings.Analyze("x", "{{SwissTableLeague|rounds=3}}{{Bracket|Bracket/4}}").Issues.Any(i => i.Contains("format inconnu")));
        }
    }

    [TestFixture]
    public class TournamentResultsTests
    {
        private const string Slots16 = "1,1,2,4,3,3,2";

        private static Func<string, PageRecord> Source(params PageRecord[] pages) =>
            title => pages.FirstOrDefault(p => PageCache.NormalizeTitle(p.Title) == PageCache.NormalizeTitle(title));

        private static (PageRecord[] pages, Dictionary<string, int> wins, Dictionary<string, int> losses, string winner) TwoPhases(string slots = Slots16, int teamNumber = 16)
        {
            string swiss = Fixtures.Swiss(out var wins, out var losses);
            var qualified = wins.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            // Tour 1 : 1-8, 4-5, 2-7, 3-6 (têtes de série).
            var order = new[] { 0, 7, 3, 4, 1, 6, 2, 5 }.Select(i => qualified[i]).ToList();
            string bracket = Fixtures.Bracket(order, out string winner);
            var pages = new[]
            {
                Fixtures.Page("Coupe/2030", Fixtures.MainPage(slots, "|tournament1=#Phase A|tournament2=Coupe/2030/Finale", teamNumber)),
                Fixtures.Page("Coupe/2030/Phase A", swiss),
                Fixtures.Page("Coupe/2030/Finale", "==Results==\n" + bracket)
            };
            return (pages, wins, losses, winner);
        }

        [Test]
        public void TwoPhasesComposeAndPassTheSlotCheck()
        {
            var (pages, wins, losses, winner) = TwoPhases();
            TournamentResults r = TournamentResultsReader.Read(Source(pages), "Coupe/2030");
            Assert.That(r.Issues, Is.Empty);
            Assert.That(r.Complete, Is.True);
            Assert.That(r.Placements.Count, Is.EqualTo(16));
            var ranges = r.Placements.GroupBy(p => (p.From, p.To)).OrderBy(g => g.Key.From).Select(g => (g.Key.From, g.Key.To, g.Count())).ToList();
            Assert.That(ranges, Is.EqualTo(new[] { (1, 1, 1), (2, 2, 1), (3, 4, 2), (5, 8, 4), (9, 11, 3), (12, 14, 3), (15, 16, 2) }));
            Assert.That(r.Placements.Single(p => p.From == 1).Team, Is.EqualTo(winner));
            // Les éliminées de la phase suisse sont sous toutes les qualifiées, 2-3 d'abord.
            foreach (Placement p in r.Placements.Where(p => p.From >= 9))
                Assert.That(wins[p.Team], Is.LessThan(3));
            Assert.That(r.Placements.Where(p => p.From >= 9 && p.To <= 11).All(p => wins[p.Team] == 2 && losses[p.Team] == 3));
            Assert.That(r.Placements.Where(p => p.From >= 15).All(p => wins[p.Team] == 0));
            Assert.That(r.PagesRead.Select(x => x.Key), Is.EqualTo(new[] { "Coupe/2030", "Coupe/2030/Phase A", "Coupe/2030/Finale" }));
        }

        [Test]
        public void SlotCheckFailureGivesNoRankingAndAnExplicitFinding()
        {
            var (pages, _, _, _) = TwoPhases(slots: "1,1,2,4,3,3,1,1");
            TournamentResults r = TournamentResultsReader.Read(Source(pages), "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Complete, Is.False);
            Assert.That(r.Issues.Single(), Does.Contain("contrôle des Slot raté"));

            (pages, _, _, _) = TwoPhases(teamNumber: 24);
            r = TournamentResultsReader.Read(Source(pages), "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues.Single(), Does.Contain("team_number"));
        }

        [Test]
        public void MissingSubpageIsAFindingNotARequest()
        {
            var (pages, _, _, _) = TwoPhases();
            int calls = 0;
            Func<string, PageRecord> source = t => { calls++; return Source(pages.Where(p => !p.Title.EndsWith("Phase A")).ToArray())(t); };
            TournamentResults r = TournamentResultsReader.Read(source, "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues, Does.Contain("sous-page manquante : Coupe/2030/Phase A"));
            Assert.That(calls, Is.EqualTo(3));
        }

        [Test]
        public void MissingMainPageAndUnknownFormatGiveFindings()
        {
            Assert.That(TournamentResultsReader.Read(Source(), "Rien").Issues.Single(), Does.Contain("absente du cache"));

            var pages = new[]
            {
                Fixtures.Page("Coupe/2030", Fixtures.MainPage("1,1,2", "|tournament1=#Poules", 4)),
                Fixtures.Page("Coupe/2030/Poules", "{{GroupTableLeague|a=1}}")
            };
            TournamentResults r = TournamentResultsReader.Read(Source(pages), "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues.Any(i => i.Contains("format inconnu")));
        }

        [Test]
        public void AnchorsResolveToSubpagesAndFullTitlesStay()
        {
            Assert.That(TournamentResultsReader.ResolvePhaseTitle("A/B/C", "#Stage 1"), Is.EqualTo("A/B/C/Stage 1"));
            Assert.That(TournamentResultsReader.ResolvePhaseTitle("A/B/C", "A/B/C/Playoffs"), Is.EqualTo("A/B/C/Playoffs"));
            Assert.That(TournamentResultsReader.ResolvePhaseTitle("A", "# Poules "), Is.EqualTo("A/Poules"));
        }

        [Test]
        public void SinglePhaseBracketIsEnoughAndLastPhaseSwissIsRefused()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            var pages = new[]
            {
                Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)),
                Fixtures.Page("Mini/Finale", bracket)
            };
            Assert.That(TournamentResultsReader.Read(Source(pages), "Mini").Complete, Is.True);

            var swissOnly = new[]
            {
                Fixtures.Page("S", Fixtures.MainPage("1,1,2,4,3,3,2", "|tournament1=S/A", 16)),
                Fixtures.Page("S/A", Fixtures.Swiss(out _, out _))
            };
            TournamentResults r = TournamentResultsReader.Read(Source(swissOnly), "S");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues.Any(i => i.Contains("dernière phase")));
        }

        [Test]
        public void QualifiedTeamAbsentFromTheNextPhaseIsAFinding()
        {
            var (pages, wins, _, _) = TwoPhases();
            string finalText = pages[2].Wikitext;
            string someQualified = wins.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).Last();
            pages[2].Wikitext = finalText.Replace("TeamOpponent|" + someQualified + "}}", "TeamOpponent|zzz}}");
            TournamentResults r = TournamentResultsReader.Read(Source(pages), "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues.Any(i => i.Contains("absente des phases suivantes") || i.Contains("vainqueurs") || i.Contains("zzz")));
        }
    }

    [TestFixture]
    public class ResultsCommandTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-results-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "PROMPT_MAITRE.md"), "repère\n");
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_root, true); } catch (IOException) { }
        }

        private (int code, string output, string error) Run(params string[] args)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            // Aucune variable de contact, aucun gestionnaire HTTP : toute requête ferait échouer le test.
            int code = Cli.RunAsync(args, _ => null, () => throw new InvalidOperationException("requête réseau interdite"),
                new FakeClock(), () => _root, o, e, CancellationToken.None).GetAwaiter().GetResult();
            return (code, o.ToString(), e.ToString());
        }

        private void Cache(params PageRecord[] pages)
        {
            var cache = new PageCache(Path.Combine(_root, "Data", "_cache", "liquipedia"));
            foreach (PageRecord p in pages) cache.Write(p);
        }

        [Test]
        public void CompleteTournamentWithoutCodeCacheExitsOneAndPrintsRangesWithoutContactOrRequest()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            Cache(Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4)), Fixtures.Page("Mini/Finale", bracket));
            var (code, output, error) = Run("--results", "Mini");
            // Sans cache de codes, les plages portent des codes d'équipe : le classement n'est pas utilisable (m5, code 1).
            Assert.That(code, Is.EqualTo(1), error + output);
            Assert.That(output, Does.Contain("Codes non résolus : lancer --teamcodes"));
            Assert.That(output, Does.Contain("   1 : t01"));
            Assert.That(output, Does.Contain("   3-4 : t03, t04"));
            Assert.That(output, Does.Contain("Page lue : Mini/Finale"));
        }

        [Test]
        public void IncompleteTournamentExitsOne()
        {
            Cache(Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=#Absente", 4)));
            var (code, output, _) = Run("--results", "Mini");
            Assert.That(code, Is.EqualTo(1));
            Assert.That(output, Does.Contain("sous-page manquante : Mini/Absente"));
            Assert.That(output, Does.Contain("aucune plage écrite"));
        }

        [Test]
        public void ArgumentsAreChecked()
        {
            Assert.That(Run("--results", "A", "--pages", "B").code, Is.EqualTo(2));
            Assert.That(Run("--results").code, Is.EqualTo(2));
            Assert.That(Run("--results", "  ").code, Is.EqualTo(2));
            Assert.That(Run("--results", "A", "--root", Path.Combine(_root, "absent")).code, Is.EqualTo(2));
            Assert.That(Run("--help").output, Does.Contain("--results"));
        }
    }

    /// <summary>Corrections de la relecture QA 12 (ADR-044) : cartes prévues, contrôles finaux, formats hors périmètre.</summary>
    [TestFixture]
    public class ResultsCorrectionsTests
    {
        private static Func<string, PageRecord> Source(params PageRecord[] pages) =>
            title => pages.FirstOrDefault(p => PageCache.NormalizeTitle(p.Title) == PageCache.NormalizeTitle(title));

        private static MatchRecord Read(string text) => MatchReader.Read(WikiParser.ParseDocument(text, null)[0]);

        private static List<string> ElimSizes(Dictionary<string, int> wins, Dictionary<string, int> losses)
        {
            return wins.Keys.Where(t => losses[t] == 3).GroupBy(t => wins[t]).OrderByDescending(g => g.Key).Select(g => g.Count().ToString()).ToList();
        }

        // ---------- I1 : cartes prévues ----------

        [Test]
        public void BestOfThreePlayedOneZeroWithEmptyCasesIsNotFinished()
        {
            MatchRecord m = Read(Fixtures.MatchWithRawMaps("a", "b", Fixtures.Map('W'), "", ""));
            Assert.That(m.Completed, Is.False);
            Assert.That(m.Issue, Does.Contain("majorité"));
            // Une carte « skip » ne compte pas comme prévue : 1-0 avec une seule carte restante non jouée reste incomplet,
            // mais 1-0 avec seulement des cartes skip derrière est un Bo1.
            Assert.That(Read(Fixtures.MatchWithRawMaps("a", "b", Fixtures.Map('W'), Fixtures.Map('S'), Fixtures.Map('S'))).Completed, Is.True);
            Assert.That(Read(Fixtures.MatchWithRawMaps("a", "b", Fixtures.Map('W'), Fixtures.Map('W'), "")).Completed, Is.True, "2-0 sur 3 prévues");
            Assert.That(Read(Fixtures.MatchWithRawMaps("a", "b", Fixtures.Map('W'), Fixtures.Map('L'), "")).Completed, Is.False);
        }

        // ---------- I2 : vainqueur ----------

        [Test]
        public void OvertimeTSidePointsDecideAMap()
        {
            // 12-12 ; prolongation : équipe 1 T 3 + CT 1 = 4, équipe 2 T 0 + CT 2 = 2 : équipe 1 gagne, grâce aux points T.
            string map = "{{Map|map=a|finished=true|t1t=6|t1ct=6|t2t=6|t2ct=6|o1t1t=3|o1t1ct=1|o1t2t=0|o1t2ct=2}}";
            MatchRecord m = Read("{{Match|opponent1={{TeamOpponent|a}}|opponent2={{TeamOpponent|b}}|map1=" + map + "}}");
            Assert.That(m.Completed, Is.True);
            Assert.That(m.Winner, Is.EqualTo("a"));
        }

        [Test]
        public void FinalWonByOpponentTwoMakesThatTeamChampion()
        {
            // t02 bat t04 ; t01 (opponent2 de R1M2) bat t03 ; en finale t01 (opponent2) bat t02.
            string text = Fixtures.Bracket(new[] { "t02", "t04", "t03", "t01" }, out string winner);
            Assert.That(winner, Is.EqualTo("t01"));
            PhaseOutcome o = PhaseStandings.Analyze("p", text);
            Assert.That(o.Issues, Is.Empty);
            Assert.That(o.Placements.Single(p => p.From == 1).Team, Is.EqualTo("t01"));
            Assert.That(o.Placements.Single(p => p.From == 2).Team, Is.EqualTo("t02"));
        }

        [Test]
        public void ControlRejectsATeamRankedTwiceAndAGap()
        {
            var twice = new List<Placement>
            {
                new Placement { Team = "a", From = 1, To = 1 }, new Placement { Team = "a", From = 2, To = 2 }
            };
            Assert.That(TournamentResultsReader.ControlPlacements(twice, new List<int> { 1, 1 }, 2), Does.Contain("plusieurs fois"));
            var gap = new List<Placement>
            {
                new Placement { Team = "a", From = 1, To = 1 }, new Placement { Team = "b", From = 3, To = 3 }
            };
            Assert.That(TournamentResultsReader.ControlPlacements(gap, new List<int> { 1, 1 }, 2), Does.Contain("incohérentes"));
            var fine = new List<Placement>
            {
                new Placement { Team = "a", From = 1, To = 1 }, new Placement { Team = "b", From = 2, To = 2 }
            };
            Assert.That(TournamentResultsReader.ControlPlacements(fine, new List<int> { 1, 1 }, 2), Is.Null);
            Assert.That(TournamentResultsReader.ControlPlacements(fine, new List<int> { 1, 1 }, 3), Does.Contain("team_number"));
        }

        // ---------- I3 : composition et contrôles ----------

        private const string Slots16 = "1,1,2,4,3,3,2";

        private static PageRecord[] OnePhaseThenBracket(string slots = Slots16, int teamNumber = 16, string tournaments = "|tournament1=#Phase A|tournament2=Coupe/2030/Finale", bool dropTeamNumber = false)
        {
            string swiss = Fixtures.Swiss(out var wins, out _);
            var qualified = wins.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var order = new[] { 0, 7, 3, 4, 1, 6, 2, 5 }.Select(i => qualified[i]).ToList();
            string main = Fixtures.MainPage(slots, tournaments, teamNumber);
            if (dropTeamNumber) main = main.Replace("|team_number=" + teamNumber, "");
            return new[]
            {
                Fixtures.Page("Coupe/2030", main),
                Fixtures.Page("Coupe/2030/Phase A", swiss),
                Fixtures.Page("Coupe/2030/Finale", Fixtures.Bracket(order, out _))
            };
        }

        [Test]
        public void TwoSwissPhasesThenABracketLikeAMajor()
        {
            // Phase A : t01 à t16. Phase B : les 8 qualifiées de A et u01 à u08. Tableau : les 8 qualifiées de B.
            string swissA = Fixtures.Swiss(out var winsA, out var lossesA);
            var qualA = winsA.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var teamsB = qualA.Concat(Enumerable.Range(1, 8).Select(i => "u" + i.ToString("00"))).ToList();
            string swissB = Fixtures.Swiss(out var winsB, out var lossesB, teamCodes: teamsB);
            var qualB = winsB.Where(kv => kv.Value == 3).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var order = new[] { 0, 7, 3, 4, 1, 6, 2, 5 }.Select(i => qualB[i]).ToList();
            string bracket = Fixtures.Bracket(order, out string champion);

            string slots = "1,1,2,4," + string.Join(",", ElimSizes(winsB, lossesB)) + "," + string.Join(",", ElimSizes(winsA, lossesA));
            var pages = new[]
            {
                Fixtures.Page("Major/2030", Fixtures.MainPage(slots, "|tournament1=#Stage 1|tournament2=#Stage 2|tournament3=#Playoffs", 24)),
                Fixtures.Page("Major/2030/Stage 1", swissA),
                Fixtures.Page("Major/2030/Stage 2", swissB),
                Fixtures.Page("Major/2030/Playoffs", bracket)
            };
            TournamentResults r = TournamentResultsReader.Read(Source(pages), "Major/2030");
            Assert.That(r.Issues, Is.Empty);
            Assert.That(r.Complete, Is.True);
            Assert.That(r.Placements.Count, Is.EqualTo(24));
            Assert.That(r.Placements.Single(p => p.From == 1).Team, Is.EqualTo(champion));
            var elimA = winsA.Keys.Where(t => lossesA[t] == 3).ToList();
            var elimB = winsB.Keys.Where(t => lossesB[t] == 3).ToList();
            Assert.That(r.Placements.Where(p => elimB.Contains(p.Team)).Min(p => p.From), Is.EqualTo(9));
            Assert.That(r.Placements.Where(p => elimB.Contains(p.Team)).Max(p => p.To), Is.EqualTo(16));
            Assert.That(r.Placements.Where(p => elimA.Contains(p.Team)).Min(p => p.From), Is.EqualTo(17));
            Assert.That(r.Placements.Where(p => elimA.Contains(p.Team)).Max(p => p.To), Is.EqualTo(24));
        }

        [Test]
        public void SlotsAreComparedInTheirWrittenOrder()
        {
            // Même multiensemble que « 1,1,2,4,3,3,2 », autre ordre.
            TournamentResults r = TournamentResultsReader.Read(Source(OnePhaseThenBracket(slots: "1,1,2,4,3,2,3")), "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues.Single(), Does.Contain("contrôle des Slot raté"));
        }

        [Test]
        public void MissingTeamNumberGivesNoRanking()
        {
            TournamentResults r = TournamentResultsReader.Read(Source(OnePhaseThenBracket(dropTeamNumber: true)), "Coupe/2030");
            Assert.That(r.Placements, Is.Empty);
            Assert.That(r.Issues.Single(), Does.Contain("team_number absent"));
        }

        [Test]
        public void PhasesAreTakenInTheirNumberedOrderNotTheirWrittenOrder()
        {
            var pages = OnePhaseThenBracket(tournaments: "|tournament2=Coupe/2030/Finale|tournament1=#Phase A");
            TournamentResults r = TournamentResultsReader.Read(Source(pages), "Coupe/2030");
            Assert.That(r.Issues, Is.Empty);
            Assert.That(r.Complete, Is.True);
        }

        [Test]
        public void SwissRecordsImpossibleForTheDeclaredRoundsAreRefused()
        {
            string text = Fixtures.Swiss(out _, out _).Replace("rounds=5", "rounds=3"); // matchs de 5 rondes
            PhaseOutcome o = PhaseStandings.Analyze("p", text);
            Assert.That(o.Placements, Is.Empty);
            Assert.That(o.Issues.Any(i => i.Contains("impossible")), Is.True, string.Join(" | ", o.Issues));
        }

        // ---------- mineurs ----------

        [Test]
        public void ThirdPlaceMatchGivesAnExplicitFindingNamingIt()
        {
            string text = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            text = text.Substring(0, text.Length - 2) + "|RxMTP=" + Fixtures.Match("t04", "t03", "WW") + "\n}}";
            PhaseOutcome o = PhaseStandings.Analyze("p", text);
            Assert.That(o.Placements, Is.Empty);
            Assert.That(o.Issues.Single(), Does.Contain("RxMTP").And.Contain("non prise en charge"));
            // Une clé vide ou un paramètre ordinaire ne gêne pas.
            string plain = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            plain = plain.Substring(0, plain.Length - 2) + "|RxMTP=|R1M1header=Jour 1\n}}";
            Assert.That(PhaseStandings.Analyze("p", plain).Issues, Is.Empty);
        }

        [Test]
        public void BracketSizeIsBoundedAndNamedInTheCode()
        {
            Assert.That(PhaseStandings.MaxBracketSize, Is.EqualTo(256));
            PhaseOutcome o = PhaseStandings.Analyze("p", "{{Bracket|Bracket/1073741824|R1M1=" + Fixtures.Match("a", "b", "WW") + "}}");
            Assert.That(o.Issues.Single(), Does.Contain("borne"));
            Assert.That(PhaseStandings.Analyze("p", "{{Bracket|Bracket/512}}").Issues.Single(), Does.Contain("borne"));
        }

        [Test]
        public void LiteralBlocksAreRemovedBeforeParsing()
        {
            var t = WikiParser.ParseDocument("{{A|x=1}}<nowiki>{{B|y=2}}</nowiki><pre>{{C}}</pre><noinclude>{{D}}</noinclude><nowiki/>{{E}}", null);
            Assert.That(t.Select(x => x.Name), Is.EqualTo(new[] { "A", "E" }));
            var errors = new List<string>();
            WikiParser.ParseDocument("{{A}}<nowiki>{{B}}", errors);
            Assert.That(errors.Any(e => e.Contains("non fermée")), Is.True);
            // Un Bracket d'exemple dans un nowiki ne compte pas.
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            PhaseOutcome o = PhaseStandings.Analyze("p", bracket + "\n<nowiki>{{Bracket|Bracket/4}}</nowiki>");
            Assert.That(o.Issues, Is.Empty);
        }

        [Test]
        public void PagesReadOnDifferentDaysGiveAFinding()
        {
            string bracket = Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _);
            PageRecord main = Fixtures.Page("Mini", Fixtures.MainPage("1,1,2", "|tournament1=Mini/Finale", 4), "2026-12-13");
            PageRecord sub = Fixtures.Page("Mini/Finale", bracket, "2026-12-13");
            Assert.That(TournamentResultsReader.Read(Source(main, sub), "Mini").Complete, Is.True);
            Assert.That(TournamentResultsReader.Read(Source(main, sub), "Mini").PageDays.Select(d => d.Value), Is.All.EqualTo("2026-12-13"));
            sub.RetrievedLocalDay = "2026-12-14";
            TournamentResults r = TournamentResultsReader.Read(Source(main, sub), "Mini");
            Assert.That(r.Complete, Is.False);
            Assert.That(r.Issues.Single(), Does.Contain("jours différents"));
        }

        [Test]
        public void OfflineCacheMessageDoesNotClaimARefetch()
        {
            string dir = Path.Combine(Path.GetTempPath(), "em-offline-" + Guid.NewGuid().ToString("N"));
            try
            {
                var messages = new List<string>();
                var cache = new PageCache(dir, messages.Add) { Offline = true };
                Directory.CreateDirectory(dir);
                File.WriteAllText(cache.PathFor("Mini"), "{ pas du json");
                Assert.That(cache.TryRead("Mini"), Is.Null);
                Assert.That(messages.Single(), Does.Contain("fiche ignorée").And.Not.Contain("redemandée"));
                messages.Clear();
                var online = new PageCache(dir, messages.Add);
                online.TryRead("Mini");
                Assert.That(messages.Single(), Does.Contain("redemandée"));
            }
            finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
        }
    }
}
