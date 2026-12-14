using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace EM.Ingestion
{
    /// <summary>Code d'équipe résolu : page de l'équipe, jour local de consultation, instant de lecture en UTC.</summary>
    public sealed class TeamCodeEntry
    {
        [JsonPropertyName("page")] public string Page { get; set; }
        [JsonPropertyName("retrievedLocalDay")] public string RetrievedLocalDay { get; set; }
        [JsonPropertyName("retrievedAt")] public string RetrievedAt { get; set; }
    }

    /// <summary>Code d'équipe non résolu : date de la demande et raison (lien rouge, pas de lien, ligne absente).</summary>
    public sealed class TeamCodeMiss
    {
        [JsonPropertyName("reason")] public string Reason { get; set; }
        [JsonPropertyName("retrievedLocalDay")] public string RetrievedLocalDay { get; set; }
        [JsonPropertyName("retrievedAt")] public string RetrievedAt { get; set; }
    }

    /// <summary>Contenu de teamcodes.json. Aucun contact dedans.</summary>
    public sealed class TeamCodeFile
    {
        [JsonPropertyName("source")] public string Source { get; set; } = LiquipediaClient.ExpandSourceName;
        [JsonPropertyName("codes")] public Dictionary<string, TeamCodeEntry> Codes { get; set; } = new Dictionary<string, TeamCodeEntry>(StringComparer.Ordinal);
        [JsonPropertyName("unresolved")] public Dictionary<string, TeamCodeMiss> Unresolved { get; set; } = new Dictionary<string, TeamCodeMiss>(StringComparer.Ordinal);
    }

    /// <summary>Cache des codes d'équipe : Data/_cache/liquipedia/teamcodes.json (ignoré par git).</summary>
    public sealed class TeamCodeCache
    {
        public const string FileName = "teamcodes.json";

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly string _path;

        public TeamCodeCache(string directory) { _path = Path.Combine(directory, FileName); }

        public string FilePath => _path;

        /// <summary>Faux : fichier absent (problem null) ou illisible (problem renseigné, jamais de contenu).</summary>
        public bool TryLoad(out TeamCodeFile file, out string problem)
        {
            file = null;
            problem = null;
            if (!File.Exists(_path)) return false;
            try
            {
                var read = JsonSerializer.Deserialize<TeamCodeFile>(File.ReadAllText(_path, Encoding.UTF8), Options);
                if (read == null || read.Codes == null || read.Unresolved == null
                    || read.Codes.Values.Any(e => e == null || string.IsNullOrWhiteSpace(e.Page)))
                {
                    problem = "cache de codes d'équipe incomplet (" + FileName + ")";
                    return false;
                }
                file = read;
                return true;
            }
            catch (JsonException) { problem = "cache de codes d'équipe illisible (" + FileName + " : JSON invalide)"; return false; }
            catch (IOException) { problem = "cache de codes d'équipe illisible (" + FileName + " : lecture impossible)"; return false; }
            catch (UnauthorizedAccessException) { problem = "cache de codes d'équipe illisible (" + FileName + " : lecture impossible)"; return false; }
        }

        public void Save(TeamCodeFile file)
        {
            try
            {
                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string temp = _path + ".tmp";
                string json = JsonSerializer.Serialize(file, Options).Replace("\r\n", "\n");
                File.WriteAllText(temp, json + "\n", new UTF8Encoding(false));
                File.Move(temp, _path, true);
            }
            catch (IOException ex) { throw new IngestionException("Arrêt : écriture du cache impossible (" + ex.GetType().Name + ")."); }
            catch (UnauthorizedAccessException ex) { throw new IngestionException("Arrêt : écriture du cache impossible (" + ex.GetType().Name + ")."); }
        }
    }

    /// <summary>Codes d'équipe d'un texte : premier paramètre de {{TeamOpponent}} et paramètres teamN de {{SwissTableLeague}}.</summary>
    public static class TeamCodeCollector
    {
        private static readonly Regex TeamKey = new Regex(@"^team\d+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static SortedSet<string> Collect(IEnumerable<PageRecord> pages)
        {
            var codes = new SortedSet<string>(StringComparer.Ordinal);
            foreach (PageRecord page in pages)
            {
                if (page?.Wikitext == null) continue;
                string text = WikiParser.Preprocess(page.Wikitext, null);
                foreach (WikiTemplate t in WikiParser.FindAll(text, "TeamOpponent", null))
                    Add(codes, t.Positional(1));
                foreach (WikiTemplate t in WikiParser.FindAll(text, "SwissTableLeague", null))
                    foreach (WikiParam p in t.Params)
                        if (p.Key != null && TeamKey.IsMatch(p.Key)) Add(codes, p.Value);
            }
            return codes;
        }

        private static void Add(ISet<string> codes, string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            string code = raw.Trim().ToLowerInvariant();
            if (code.IndexOfAny(new[] { '\t', '\n', '\r', '{', '}', '[', ']', '|' }) >= 0) return; // pas un code
            codes.Add(code);
        }
    }

    /// <summary>Texte envoyé à expandtemplates et lecture de la réponse, ligne par ligne. Aucune devinette.</summary>
    public static class TeamCodeExpansion
    {
        private static readonly Regex WikiLink = new Regex(@"\[\[\s*([^\[\]|]*?)\s*(?:\|[^\[\]]*)?\]\]", RegexOptions.Compiled);
        private static readonly Regex RedClass = new Regex(@"class\s*=\s*[""'][^""']*\bnew\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Anchor = new Regex(@"<a\s[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TitleAttr = new Regex(@"\btitle\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Une ligne par code : « code, tabulation, {{Team|code}} ».</summary>
        public static string BuildText(IEnumerable<string> codes) =>
            string.Join("\n", codes.Select(c => c + "\t{{Team|" + c + "}}"));

        /// <summary>Lecture de la réponse : page (ou null) et raison du refus pour chaque code demandé ; constats sur les lignes inattendues.</summary>
        public static Dictionary<string, (string page, string reason)> Parse(IReadOnlyList<string> codes, string wikitext, List<string> issues)
        {
            var result = new Dictionary<string, (string page, string reason)>(StringComparer.Ordinal);
            var asked = new HashSet<string>(codes, StringComparer.Ordinal);
            foreach (string raw in (wikitext ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                int tab = raw.IndexOf('\t');
                string code = tab > 0 ? raw.Substring(0, tab).Trim() : null;
                if (code == null || !asked.Contains(code))
                {
                    issues.Add("ligne inattendue dans la réponse (ignorée) : " + Shorten(raw));
                    continue;
                }
                if (result.ContainsKey(code))
                {
                    issues.Add("code répété dans la réponse (ignoré) : " + code);
                    continue;
                }
                result[code] = ReadLine(raw.Substring(tab + 1));
            }
            foreach (string code in codes)
                if (!result.ContainsKey(code)) result[code] = (null, "ligne absente de la réponse");
            return result;
        }

        private static string Shorten(string s) => s.Length <= 80 ? s : s.Substring(0, 80) + "…";

        /// <summary>
        /// Page de l'équipe : premier lien [[Cible|…]] ou [[Cible]] (les liens de fichier et de catégorie ne comptent pas).
        /// Lien rouge (redlink=1, classe « new ») ou pas de lien : non résolu.
        /// </summary>
        public static (string page, string reason) ReadLine(string line)
        {
            if (line.IndexOf("redlink=1", StringComparison.OrdinalIgnoreCase) >= 0 || RedClass.IsMatch(line))
                return (null, "lien rouge (page inexistante)");
            foreach (Match m in WikiLink.Matches(line))
            {
                string target = m.Groups[1].Value;
                if (target.StartsWith(":", StringComparison.Ordinal)) target = target.Substring(1).Trim();
                if (IsNonPageLink(target)) continue;
                string title = Clean(target);
                if (title.Length > 0) return (title, null);
                return (null, "lien sans cible");
            }
            Match a = Anchor.Match(line);
            if (a.Success)
            {
                Match t = TitleAttr.Match(a.Value);
                if (t.Success)
                {
                    string title = Clean(System.Net.WebUtility.HtmlDecode(t.Groups[1].Value));
                    if (title.Length > 0) return (title, null);
                }
                return (null, "lien HTML sans titre lisible");
            }
            return (null, "pas de lien");
        }

        private static bool IsNonPageLink(string target)
        {
            int colon = target.IndexOf(':');
            if (colon <= 0) return false;
            string ns = target.Substring(0, colon).Trim();
            return ns.Equals("File", StringComparison.OrdinalIgnoreCase) || ns.Equals("Image", StringComparison.OrdinalIgnoreCase)
                || ns.Equals("Category", StringComparison.OrdinalIgnoreCase) || ns.Equals("Media", StringComparison.OrdinalIgnoreCase);
        }

        private static string Clean(string target)
        {
            int hash = target.IndexOf('#');
            if (hash >= 0) target = target.Substring(0, hash);
            return PageCache.NormalizeTitle(target);
        }
    }
}
