using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EM.Ingestion
{
    /// <summary>Cache local : un fichier JSON par page dans Data/_cache/liquipedia/ (ignoré par git).</summary>
    public sealed class PageCache
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public const string LockFileName = ".lock";
        public const string CadenceFileName = ".cadence";

        /// <summary>État de la cadence propre à expandtemplates (30 s entre deux requêtes), distinct de .cadence.</summary>
        public const string ExpandCadenceFileName = ".cadence-expand";

        /// <summary>Cache négatif daté : titre (normalisé) vers le jour local où la page a été constatée manquante.</summary>
        public const string MissingFileName = "missing-pages.json";

        private readonly string _directory;
        private readonly Action<string> _notify;

        public PageCache(string directory, Action<string> notify = null)
        {
            _directory = directory;
            _notify = notify;
        }

        public string Directory => _directory;

        /// <summary>Vrai en lecture seule (--results) : une fiche inutilisable est ignorée, rien n'est redemandé ni remplacé.</summary>
        public bool Offline { get; set; }

        /// <summary>Forme canonique d'un titre MediaWiki : espaces, première lettre en majuscule.</summary>
        public static string NormalizeTitle(string title)
        {
            string t = (title ?? "").Replace('_', ' ').Trim();
            while (t.Contains("  ")) t = t.Replace("  ", " ");
            if (t.Length > 0) t = char.ToUpperInvariant(t[0]) + t.Substring(1);
            return t;
        }

        /// <summary>
        /// Nom de fichier sûr : caractères ASCII sûrs gardés, autres en ~XX (octets UTF-8), suffixe de hachage
        /// (deux titres qui ne diffèrent que par la casse ne se heurtent pas sur un disque insensible à la casse).
        /// </summary>
        public static string FileNameFor(string title)
        {
            string normalized = NormalizeTitle(title);
            var sb = new StringBuilder();
            foreach (byte b in Encoding.UTF8.GetBytes(normalized))
            {
                char c = (char)b;
                if (b < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '(' || c == ')' || c == ','))
                    sb.Append(c);
                else if (c == ' ')
                    sb.Append('_');
                else
                    sb.Append('~').Append(b.ToString("X2"));
                if (sb.Length >= 80) break;
            }
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
            string suffix = Convert.ToHexString(hash, 0, 4).ToLowerInvariant();
            return sb.ToString() + "-" + suffix + ".json";
        }

        public string PathFor(string title) => Path.Combine(_directory, FileNameFor(title));

        /// <summary>
        /// Fiche de la page demandée, ou null (page à redemander). Une fiche illisible, incomplète ou d'un autre titre est
        /// signalée avant d'être remplacée. Un titre demandé que l'API a normalisé se retrouve par la fiche d'alias.
        /// </summary>
        public PageRecord TryRead(string title)
        {
            string path = PathFor(title);
            if (!File.Exists(path)) return null;
            try
            {
                var record = JsonSerializer.Deserialize<PageRecord>(File.ReadAllText(path, Encoding.UTF8), Options);
                if (record == null || string.IsNullOrEmpty(record.Wikitext) || record.RevisionId <= 0)
                    return Unusable(title, "fiche incomplète");
                string wanted = NormalizeTitle(title);
                bool sameTitle = NormalizeTitle(record.Title) == wanted;
                bool aliased = record.Aliases != null && record.Aliases.Contains(wanted);
                if (!sameTitle && !aliased) return Unusable(title, "titre différent");
                return record;
            }
            catch (JsonException) { return Unusable(title, "JSON invalide"); }
            catch (IOException) { return Unusable(title, "lecture impossible"); }
            catch (UnauthorizedAccessException) { return Unusable(title, "lecture impossible"); }
        }

        private PageRecord Unusable(string title, string reason)
        {
            _notify?.Invoke("Cache illisible pour « " + title + " » (" + reason + ") : "
                + (Offline ? "fiche ignorée, rien n'a été demandé ni remplacé ; relance --pages pour la reprendre." : "page redemandée, fiche remplacée."));
            return null;
        }

        public const string TemplatesPrefix = "templates~";

        public string TemplatesPathFor(string title) => Path.Combine(_directory, TemplatesPrefix + FileNameFor(title));

        /// <summary>Liste de modèles en cache pour ce titre (ou son alias normalisé), ou null.</summary>
        public TemplateListRecord TryReadTemplates(string title)
        {
            string path = TemplatesPathFor(title);
            if (!File.Exists(path)) return null;
            try
            {
                var record = JsonSerializer.Deserialize<TemplateListRecord>(File.ReadAllText(path, Encoding.UTF8), Options);
                if (record == null || record.Templates == null || string.IsNullOrEmpty(record.Title))
                    return UnusableTemplates(title, "fiche incomplète");
                string wanted = NormalizeTitle(title);
                bool ok = NormalizeTitle(record.Title) == wanted || (record.Aliases != null && record.Aliases.Contains(wanted));
                return ok ? record : UnusableTemplates(title, "titre différent");
            }
            catch (JsonException) { return UnusableTemplates(title, "JSON invalide"); }
            catch (IOException) { return UnusableTemplates(title, "lecture impossible"); }
            catch (UnauthorizedAccessException) { return UnusableTemplates(title, "lecture impossible"); }
        }

        private TemplateListRecord UnusableTemplates(string title, string reason)
        {
            _notify?.Invoke("Cache illisible pour la liste de modèles de « " + title + " » (" + reason + ") : liste redemandée, fiche remplacée.");
            return null;
        }

        public void WriteTemplates(TemplateListRecord record, string requestedTitle)
        {
            if (NormalizeTitle(requestedTitle) != NormalizeTitle(record.Title))
                record.Aliases = new System.Collections.Generic.List<string> { NormalizeTitle(requestedTitle) };
            WriteJson(TemplatesPathFor(requestedTitle), record);
            if (NormalizeTitle(requestedTitle) != NormalizeTitle(record.Title))
                WriteJson(TemplatesPathFor(record.Title), record);
        }

        public void Write(PageRecord record)
        {
            WriteFile(PathFor(record.Title), record);
            ForgetMissing(record.Title);
        }

        public string MissingPath => Path.Combine(_directory, MissingFileName);

        private System.Collections.Generic.Dictionary<string, string> ReadMissing()
        {
            var map = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                if (!File.Exists(MissingPath)) return map;
                var read = JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string>>(File.ReadAllText(MissingPath, Encoding.UTF8), Options);
                if (read != null) foreach (var kv in read) if (kv.Key != null && kv.Value != null) map[kv.Key] = kv.Value;
            }
            catch (JsonException) { _notify?.Invoke("Cache négatif illisible (JSON invalide) : ignoré, remplacé à la prochaine écriture."); }
            catch (IOException) { _notify?.Invoke("Cache négatif illisible (lecture impossible) : ignoré."); }
            catch (UnauthorizedAccessException) { _notify?.Invoke("Cache négatif illisible (lecture impossible) : ignoré."); }
            return map;
        }

        /// <summary>Vrai si la page a été constatée manquante ce jour local (AAAA-MM-JJ) : elle n'est pas redemandée le même jour.</summary>
        public bool IsKnownMissingOn(string title, string day) =>
            !string.IsNullOrEmpty(day) && ReadMissing().TryGetValue(NormalizeTitle(title), out string d) && d == day;

        /// <summary>Note (titre, jour) d'une page manquante.</summary>
        public void NoteMissing(string title, string day)
        {
            var map = ReadMissing();
            map[NormalizeTitle(title)] = day;
            WriteJson(MissingPath, new System.Collections.Generic.SortedDictionary<string, string>(map, StringComparer.Ordinal));
        }

        /// <summary>Retire la note quand la page est lue en cache.</summary>
        public void ForgetMissing(string title)
        {
            if (!File.Exists(MissingPath)) return;
            var map = ReadMissing();
            if (map.Remove(NormalizeTitle(title)))
                WriteJson(MissingPath, new System.Collections.Generic.SortedDictionary<string, string>(map, StringComparer.Ordinal));
        }

        /// <summary>Écrit aussi la fiche sous le titre demandé quand l'API l'a normalisé autrement que <see cref="NormalizeTitle"/>.</summary>
        public void WriteAlias(PageRecord record, string requestedTitle)
        {
            if (NormalizeTitle(requestedTitle) == NormalizeTitle(record.Title)) return;
            var alias = new PageRecord
            {
                Title = record.Title, PageId = record.PageId, RevisionId = record.RevisionId,
                RevisionTimestamp = record.RevisionTimestamp, RetrievedAt = record.RetrievedAt, Source = record.Source,
                Permalink = record.Permalink, Wikitext = record.Wikitext, RetrievedLocalDay = record.RetrievedLocalDay,
                Aliases = new System.Collections.Generic.List<string> { NormalizeTitle(requestedTitle) }
            };
            WriteFile(PathFor(requestedTitle), alias);
        }

        private void WriteFile(string path, PageRecord record) => WriteJson(path, record);

        private void WriteJson<T>(string path, T record)
        {
            try
            {
                System.IO.Directory.CreateDirectory(_directory);
                string temp = path + ".tmp";
                string json = JsonSerializer.Serialize(record, Options).Replace("\r\n", "\n");
                File.WriteAllText(temp, json + "\n", new UTF8Encoding(false));
                File.Move(temp, path, true);
            }
            catch (IOException ex) { throw new IngestionException("Arrêt : écriture du cache impossible (" + ex.GetType().Name + ")."); }
            catch (UnauthorizedAccessException ex) { throw new IngestionException("Arrêt : écriture du cache impossible (" + ex.GetType().Name + ")."); }
        }
    }
}
