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

        /// <summary>« unverified » (rendu par expandtemplates, existence non contrôlée ; valeur par défaut d'un ancien fichier) ou « verified » (action=query&amp;prop=info).</summary>
        [JsonPropertyName("state")] public string State { get; set; } = Unverified;

        /// <summary>Jour local et instant UTC de la vérification d'existence (vides tant que l'état est « unverified »).</summary>
        [JsonPropertyName("verifiedLocalDay")] public string VerifiedLocalDay { get; set; }
        [JsonPropertyName("verifiedAt")] public string VerifiedAt { get; set; }

        /// <summary>Titre rendu quand la vérification a suivi une redirection ; null sinon.</summary>
        [JsonPropertyName("redirectedFrom")] public string RedirectedFrom { get; set; }

        public const string Unverified = "unverified";
        public const string Verified = "verified";

        [JsonIgnore] public bool IsVerified => State == Verified;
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
                    || read.Codes.Values.Any(e => e == null || string.IsNullOrWhiteSpace(e.Page))
                    || read.Unresolved.Values.Any(e => e == null))
                {
                    problem = "cache de codes d'équipe incomplet (" + FileName + ")";
                    return false;
                }
                string invalid = Validate(read);
                if (invalid != null)
                {
                    problem = "cache de codes d'équipe invalide (" + FileName + " : " + invalid + ")";
                    return false;
                }
                file = read;
                return true;
            }
            catch (JsonException) { problem = "cache de codes d'équipe illisible (" + FileName + " : JSON invalide)"; return false; }
            catch (IOException) { problem = "cache de codes d'équipe illisible (" + FileName + " : lecture impossible)"; return false; }
            catch (UnauthorizedAccessException) { problem = "cache de codes d'équipe illisible (" + FileName + " : lecture impossible)"; return false; }
        }

        /// <summary>Contrôle du contenu (m4) : clés normalisées, pages valides, état connu. Null si tout va bien ; jamais de contact.</summary>
        public static string Validate(TeamCodeFile file)
        {
            foreach (KeyValuePair<string, TeamCodeEntry> kv in file.Codes)
            {
                if (TeamCodeRules.Normalize(kv.Key) != kv.Key) return "code non normalisé « " + kv.Key + " »";
                TeamCodeEntry e = kv.Value;
                if (!TeamCodeRules.IsValidPageTitle(e.Page)) return "page illisible pour le code « " + kv.Key + " »";
                if (e.State != TeamCodeEntry.Unverified && e.State != TeamCodeEntry.Verified) return "état inconnu pour le code « " + kv.Key + " »";
                if (e.IsVerified && (string.IsNullOrWhiteSpace(e.VerifiedLocalDay) || string.IsNullOrWhiteSpace(e.VerifiedAt)))
                    return "code vérifié sans jour ou instant de vérification « " + kv.Key + " »";
            }
            foreach (string key in file.Unresolved.Keys)
                if (TeamCodeRules.Normalize(key) != key) return "code non résolu non normalisé « " + key + " »";
            return null;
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

    /// <summary>
    /// Règle unique des codes d'équipe (I2) : le collecteur, le lecteur de matchs et la liste du tableau suisse l'utilisent.
    /// Un code est rogné et passé en minuscules ; un code qui contient une tabulation, un retour à la ligne, { } [ ] ou | est refusé.
    /// </summary>
    public static class TeamCodeRules
    {
        private static readonly char[] ForbiddenInCode = { '\t', '\n', '\r', '{', '}', '[', ']', '|' };
        private static readonly char[] ForbiddenInTitle = { '\t', '\n', '\r', '{', '}', '[', ']', '|', '<', '>', '#' };

        // Espaces de noms qui ne sont que de la décoration dans un rendu d'équipe (icône, catégorie) : on les saute.
        private static readonly HashSet<string> Decoration = new HashSet<string>(StringComparer.Ordinal) { "file", "image", "media", "category" };

        // Autres espaces de noms de MediaWiki et de Liquipedia : jamais une page d'équipe.
        private static readonly HashSet<string> OtherNamespaces = new HashSet<string>(StringComparer.Ordinal)
        {
            "template", "special", "user", "help", "module", "talk", "mediawiki", "liquipedia", "project", "portal", "draft", "gadget", "topic"
        };

        /// <summary>Code normalisé, ou null si le texte est vide ou refusé (voir <see cref="IsRejected"/>).</summary>
        public static string Normalize(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string code = raw.Trim().ToLowerInvariant();
            return code.IndexOfAny(ForbiddenInCode) >= 0 ? null : code;
        }

        /// <summary>Vrai si le texte n'est pas vide mais ne peut pas être un code (il doit bloquer, jamais passer inaperçu).</summary>
        public static bool IsRejected(string raw) => !string.IsNullOrWhiteSpace(raw) && Normalize(raw) == null;

        /// <summary>Préfixe d'espace de noms connu d'une cible (« template », « user talk »…), ou null pour l'espace principal.</summary>
        public static string NamespaceOf(string target)
        {
            int colon = (target ?? "").IndexOf(':');
            if (colon <= 0) return null;
            string prefix = target.Substring(0, colon).Replace('_', ' ').Trim().ToLowerInvariant();
            if (Decoration.Contains(prefix) || OtherNamespaces.Contains(prefix)) return prefix;
            if (prefix.EndsWith(" talk", StringComparison.Ordinal)) return prefix;
            return null;
        }

        /// <summary>Vrai pour File, Image, Media, Category : décoration, pas une cible de page.</summary>
        public static bool IsDecoration(string ns) => ns != null && Decoration.Contains(ns);

        /// <summary>Titre de page acceptable : normalisé, espace principal, sans caractère de balisage, ni « : » ni « / » en tête.</summary>
        public static bool IsValidPageTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return false;
            if (title.IndexOfAny(ForbiddenInTitle) >= 0) return false;
            if (title.StartsWith(":", StringComparison.Ordinal) || title.StartsWith("/", StringComparison.Ordinal)) return false;
            if (PageCache.NormalizeTitle(title) != title) return false;
            return NamespaceOf(title) == null;
        }
    }

    /// <summary>Codes d'équipe d'un texte : premier paramètre de {{TeamOpponent}} et paramètres teamN de {{SwissTableLeague}}.</summary>
    public static class TeamCodeCollector
    {
        private static readonly Regex TeamKey = new Regex(@"^team\d+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <param name="rejected">Reçoit les valeurs refusées par <see cref="TeamCodeRules"/> (elles doivent bloquer) ; peut être null.</param>
        public static SortedSet<string> Collect(IEnumerable<PageRecord> pages, List<string> rejected = null)
        {
            var codes = new SortedSet<string>(StringComparer.Ordinal);
            foreach (PageRecord page in pages)
            {
                if (page?.Wikitext == null) continue;
                string text = WikiParser.Preprocess(page.Wikitext, null);
                foreach (WikiTemplate t in WikiParser.FindAll(text, "TeamOpponent", null))
                    Add(codes, rejected, t.Positional(1));
                foreach (WikiTemplate t in WikiParser.FindAll(text, "SwissTableLeague", null))
                    foreach (WikiParam p in t.Params)
                        if (p.Key != null && TeamKey.IsMatch(p.Key)) Add(codes, rejected, p.Value);
            }
            return codes;
        }

        private static void Add(ISet<string> codes, List<string> rejected, string raw)
        {
            string code = TeamCodeRules.Normalize(raw);
            if (code != null) codes.Add(code);
            else if (TeamCodeRules.IsRejected(raw)) rejected?.Add(raw.Trim());
        }
    }

    /// <summary>Texte envoyé à expandtemplates et lecture de la réponse, ligne par ligne. Aucune devinette.</summary>
    public static class TeamCodeExpansion
    {
        private static readonly Regex WikiLink = new Regex(@"\[\[\s*([^\[\]|]*?)\s*(?:\|[^\[\]]*)?\]\]", RegexOptions.Compiled);
        private static readonly Regex RedClass = new Regex(@"class\s*=\s*[""'][^""']*\bnew\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Anchor = new Regex(@"<a\s[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex HrefAttr = new Regex(@"\bhref\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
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
        /// Page de l'équipe : premier lien [[Cible|…]] ou [[Cible]] de l'espace de noms principal (les liens de fichier et de
        /// catégorie ne comptent pas). Refusés : « : » en tête, espace de noms connu (Template, Special, Liquipedia, User…),
        /// lien relatif (« / » ou « ../ »), lien externe. Lien rouge HTML (redlink=1, classe « new ») ou pas de lien : non résolu.
        /// En wikitexte un lien rouge ressemble à un autre : l'existence se vérifie ensuite par prop=info (I1).
        /// </summary>
        public static (string page, string reason) ReadLine(string line)
        {
            if (line.IndexOf("redlink=1", StringComparison.OrdinalIgnoreCase) >= 0 || RedClass.IsMatch(line))
                return (null, "lien rouge (page inexistante)");
            foreach (Match m in WikiLink.Matches(line))
            {
                string target = m.Groups[1].Value.Trim();
                if (target.Length == 0) return (null, "lien sans cible");
                if (TeamCodeRules.IsDecoration(TeamCodeRules.NamespaceOf(target))) continue;
                return CheckTarget(target);
            }
            Match a = Anchor.Match(line);
            if (a.Success)
            {
                Match href = HrefAttr.Match(a.Value);
                if (href.Success)
                {
                    string h = href.Groups[1].Value;
                    if (h.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || h.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || h.StartsWith("//", StringComparison.Ordinal))
                        return (null, "lien HTML externe");
                }
                Match t = TitleAttr.Match(a.Value);
                if (t.Success)
                {
                    string target = System.Net.WebUtility.HtmlDecode(t.Groups[1].Value).Trim();
                    if (target.Length > 0) return CheckTarget(target);
                }
                return (null, "lien HTML sans titre lisible");
            }
            return (null, "pas de lien");
        }

        private static (string page, string reason) CheckTarget(string target)
        {
            if (target.StartsWith(":", StringComparison.Ordinal)) return (null, "lien hors de l'espace principal (« : » en tête)");
            if (target.StartsWith("/", StringComparison.Ordinal) || target.StartsWith("../", StringComparison.Ordinal))
                return (null, "lien relatif (sous-page du contexte)");
            string ns = TeamCodeRules.NamespaceOf(target);
            if (ns != null) return (null, "lien hors de l'espace principal (" + ns + ")");
            string title = Clean(target);
            if (title.Length == 0) return (null, "lien sans cible");
            if (!TeamCodeRules.IsValidPageTitle(title)) return (null, "titre de page invalide");
            return (title, null);
        }

        private static string Clean(string target)
        {
            int hash = target.IndexOf('#');
            if (hash >= 0) target = target.Substring(0, hash);
            return PageCache.NormalizeTitle(target);
        }
    }
}
