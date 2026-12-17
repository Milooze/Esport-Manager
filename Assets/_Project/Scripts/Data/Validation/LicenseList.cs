using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace EM.Data.Validation
{
    /// <summary>
    /// Liste des fichiers de Data/ tirés de Liquipedia, tenue dans Data/LICENSES.md entre deux marqueurs (ADR-046). L'import
    /// réécrit le bloc ; Tools/validators refuse (code 1) un fichier de Data/ sourcé de liquipedia.net qui n'y figure pas.
    /// Un fichier est repéré par toute provenance qu'il porte, de premier niveau ou de bloc (<c>provenance</c>, <c>nameProvenance</c>…) :
    /// une source qui contient « liquipedia.net ». Une ligne de la liste qui vise un fichier supprimé est une erreur.
    /// </summary>
    public static class LicenseList
    {
        public const string BeginMarker = "<!-- liste-liquipedia:debut (bloc généré par Tools/ingestion, ADR-046 : ne pas éditer) -->";
        public const string EndMarker = "<!-- liste-liquipedia:fin -->";
        public const string LicensesFileName = "LICENSES.md";
        public const string HostFragment = "liquipedia.net";

        private static readonly Regex PageSource = new Regex(
            @"^Liquipedia, « (?<title>.+?) » \(CC-BY-SA 3\.0\) — \S*oldid=(?<rev>\d+) — consulté le (?<day>\d{4}-\d{2}-\d{2})$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex ListedPath = new Regex(@"^- `(?<path>[^`]+)` :(?<rest>[^\r\n]*)", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.CultureInvariant);

        /// <summary>Un fichier de Data/ sourcé de Liquipedia : chemin relatif à la racine (« Data/… », barres obliques) et ses sources.</summary>
        public sealed class Entry
        {
            public string Path { get; set; }
            public List<string> Sources { get; set; } = new List<string>();
        }

        /// <summary>Fichiers de Data/ (hors _cache/) dont une source de provenance contient liquipedia.net, triés par chemin (ordre ordinal).</summary>
        public static List<Entry> Scan(string root)
        {
            var entries = new List<Entry>();
            string data = ProjectPaths.DataDirectory(root);
            if (!Directory.Exists(data)) return entries;
            string cache = System.IO.Path.GetFullPath(System.IO.Path.Combine(data, "_cache")).TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;
            foreach (string file in Directory.GetFiles(data, "*.json", SearchOption.AllDirectories))
            {
                if (System.IO.Path.GetFullPath(file).StartsWith(cache, StringComparison.OrdinalIgnoreCase)) continue;
                JObject json;
                try { json = JObject.Parse(File.ReadAllText(file)); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is Newtonsoft.Json.JsonException) { continue; }
                var mine = new List<string>();
                foreach (var property in json.Descendants().OfType<JProperty>())
                {
                    if (!property.Name.EndsWith("provenance", StringComparison.OrdinalIgnoreCase)) continue;
                    var sources = (property.Value as JObject)?["sources"] as JArray;
                    if (sources == null) continue;
                    foreach (var source in sources)
                    {
                        if (source.Type != JTokenType.String) continue;
                        string text = (string)source;
                        if (text.IndexOf(HostFragment, StringComparison.OrdinalIgnoreCase) >= 0 && !mine.Contains(text)) mine.Add(text);
                    }
                }

                if (mine.Count == 0) continue;
                string relative = RelativePath(root, file);
                entries.Add(new Entry { Path = relative, Sources = mine });
            }

            entries.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
            return entries;
        }

        private static string RelativePath(string root, string file)
        {
            string full = System.IO.Path.GetFullPath(file);
            string start = System.IO.Path.GetFullPath(root).TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;
            string relative = full.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? full.Substring(start.Length) : full;
            return relative.Replace(System.IO.Path.DirectorySeparatorChar, '/');
        }

        /// <summary>Le bloc complet, marqueurs compris, sans fin de ligne finale ; une ligne par fichier.</summary>
        public static string RenderBlock(IEnumerable<Entry> entries)
        {
            var builder = new StringBuilder();
            builder.Append(BeginMarker).Append('\n');
            var list = entries.OrderBy(e => e.Path, StringComparer.Ordinal).ToList();
            if (list.Count == 0) builder.Append("Aucun fichier de Data/ n'est tiré de Liquipedia.\n");
            foreach (var entry in list)
            {
                builder.Append(RenderLine(entry)).Append('\n');
            }

            builder.Append(EndMarker);
            return builder.ToString();
        }

        /// <summary>La ligne que l'import écrit pour ce fichier, sans fin de ligne.</summary>
        public static string RenderLine(Entry entry) =>
            "- `" + entry.Path + "` : " + string.Join(" ; ", entry.Sources.Select(Short));

        private static string Short(string source)
        {
            var match = PageSource.Match(source.Trim());
            if (!match.Success) return source.Trim();
            return "« " + match.Groups["title"].Value + " » (révision " + match.Groups["rev"].Value + ", consulté le " + match.Groups["day"].Value + ")";
        }

        /// <summary>Remplace le bloc entre les marqueurs ; le reste du texte n'est pas touché. Faux (problem renseigné) si les marqueurs manquent ou sont mal placés.</summary>
        public static bool TryUpdate(string licensesText, IEnumerable<Entry> entries, out string updated, out string problem)
        {
            updated = licensesText;
            problem = null;
            if (licensesText == null)
            {
                problem = LicensesFileName + " absent";
                return false;
            }

            int begin = licensesText.IndexOf(BeginMarker, StringComparison.Ordinal);
            int end = licensesText.IndexOf(EndMarker, StringComparison.Ordinal);
            if (begin < 0 || end < 0 || end < begin || licensesText.IndexOf(BeginMarker, begin + 1, StringComparison.Ordinal) >= 0)
            {
                problem = LicensesFileName + " : marqueurs du bloc généré absents, en double ou dans le mauvais ordre";
                return false;
            }

            updated = licensesText.Substring(0, begin) + RenderBlock(entries) + licensesText.Substring(end + EndMarker.Length);
            return true;
        }

        /// <summary>
        /// Contrôle de Tools/validators : chaque fichier de Data/ sourcé de Liquipedia figure dans le bloc de Data/LICENSES.md.
        /// Liste vide si tout y est (ou si aucun fichier n'est sourcé de Liquipedia).
        /// </summary>
        public static List<string> Check(string root)
        {
            var errors = new List<string>();
            var entries = Scan(root);
            string path = System.IO.Path.Combine(ProjectPaths.DataDirectory(root), LicensesFileName);
            string text;
            try { text = File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { text = null; }
            if (entries.Count == 0 && (text == null || text.IndexOf(BeginMarker, StringComparison.Ordinal) < 0)) return errors;
            if (text == null)
            {
                errors.Add("licences : Data/" + LicensesFileName + " illisible ou absent alors que " + entries.Count + " fichier(s) de Data/ sont tirés de Liquipedia");
                return errors;
            }

            int begin = text.IndexOf(BeginMarker, StringComparison.Ordinal);
            int end = text.IndexOf(EndMarker, StringComparison.Ordinal);
            if (begin < 0 || end < begin)
            {
                errors.Add("licences : Data/" + LicensesFileName + " n'a pas son bloc généré (marqueurs absents) : relancer l'import ou les ajouter");
                return errors;
            }

            string block = text.Substring(begin, end - begin);
            foreach (var entry in entries)
            {
                if (block.IndexOf("`" + entry.Path + "`", StringComparison.Ordinal) < 0)
                {
                    errors.Add("licences : " + entry.Path + " est sourcé de Liquipedia mais absent de la liste de Data/" + LicensesFileName);
                }
            }

            // Le contenu de chaque ligne (page, révision, jour de consultation) est celui de la provenance de la fiche (QA 20, m-d).
            var listedLines = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Match line in ListedPath.Matches(block))
            {
                string listed = line.Groups["path"].Value;
                if (!listedLines.ContainsKey(listed)) listedLines[listed] = ("- `" + listed + "` :" + line.Groups["rest"].Value).TrimEnd();
            }

            foreach (var entry in entries)
            {
                if (!listedLines.TryGetValue(entry.Path, out string actual)) continue;
                string expected = RenderLine(entry);
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                {
                    errors.Add("licences : la ligne de " + entry.Path + " dans Data/" + LicensesFileName + " ne reprend pas la provenance de la fiche (page, révision ou jour de consultation différents) : relancer l'import ou la remettre à l'identique (« " + expected + " »)");
                }
            }

            // Une ligne de la liste vise un fichier qui n'existe plus (ou qui n'est plus sourcé de Liquipedia).
            var scanned = new HashSet<string>(entries.Select(e => e.Path), StringComparer.Ordinal);
            foreach (Match line in ListedPath.Matches(block))
            {
                string listed = line.Groups["path"].Value;
                if (scanned.Contains(listed)) continue;
                string file = System.IO.Path.Combine(root, listed.Replace('/', System.IO.Path.DirectorySeparatorChar));
                errors.Add(File.Exists(file)
                    ? "licences : " + listed + " figure dans la liste de Data/" + LicensesFileName + " mais n'est plus sourcé de Liquipedia"
                    : "licences : " + listed + " figure dans la liste de Data/" + LicensesFileName + " mais le fichier n'existe plus");
            }

            return errors;
        }
    }
}
