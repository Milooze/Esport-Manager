using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace EM.Ingestion
{
    /// <summary>Un paramètre de modèle : clé (null si positionnel) et valeur déjà nettoyée.</summary>
    public sealed class WikiParam
    {
        public string Key { get; set; }
        public string Value { get; set; }
    }

    /// <summary>Un modèle wikitext : nom et paramètres, dans l'ordre d'écriture.</summary>
    public sealed class WikiTemplate
    {
        public string Name { get; set; }
        public List<WikiParam> Params { get; } = new List<WikiParam>();

        /// <summary>Paramètre positionnel (numéroté à partir de 1, sans compter les paramètres nommés) ou null.</summary>
        public string Positional(int index)
        {
            int n = 0;
            foreach (WikiParam p in Params)
            {
                if (p.Key != null) continue;
                if (++n == index) return p.Value;
            }
            return null;
        }

        /// <summary>Paramètre nommé (casse ignorée ; le dernier gagne, comme MediaWiki) ou null.</summary>
        public string Named(string key)
        {
            string found = null;
            foreach (WikiParam p in Params)
                if (p.Key != null && string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)) found = p.Value;
            return found;
        }

        public bool NameIs(string name) => WikiParser.SameName(Name, name);
    }

    /// <summary>
    /// Analyseur de wikitext minimal : modèles imbriqués, paramètres nommés et positionnels, commentaires, références,
    /// {{abbr|valeur|note}} réduit à sa valeur. Ne lève jamais d'exception sur une entrée mal formée : l'erreur est
    /// ajoutée à la liste fournie et l'analyse s'arrête sur ce qui est lisible.
    /// </summary>
    public static class WikiParser
    {
        /// <summary>Profondeur d'imbrication au-delà de laquelle une recherche récursive s'arrête (garde contre une entrée hostile).</summary>
        public const int MaxNesting = 64;

        private static readonly Regex SelfClosingRef = new Regex(@"<ref\b[^>]*/\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex FullRef = new Regex(@"<ref\b[^>]*>.*?</ref\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex StrayRef = new Regex(@"<ref\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Literal = new Regex(@"<(nowiki|pre|noinclude)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex SelfClosingLiteral = new Regex(@"<(?:nowiki|pre|noinclude)\b[^>]*/\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex StrayLiteral = new Regex(@"<(?:nowiki|pre|noinclude)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Abbr = new Regex(@"\{\{\s*abbr\s*\|([^|{}]*)(?:\|[^{}]*)?\}\}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool SameName(string a, string b) =>
            string.Equals(Canon(a), Canon(b), StringComparison.OrdinalIgnoreCase);

        private static string Canon(string s) => (s ?? "").Replace('_', ' ').Trim();

        /// <summary>Retire commentaires, références et blocs nowiki, pre, noinclude (leurs modèles ne comptent pas), réduit abbr à sa valeur.</summary>
        public static string Preprocess(string text, List<string> errors)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf("<!--", i, StringComparison.Ordinal);
                if (open < 0) { sb.Append(text, i, text.Length - i); break; }
                sb.Append(text, i, open - i);
                int close = text.IndexOf("-->", open + 4, StringComparison.Ordinal);
                if (close < 0)
                {
                    errors?.Add("commentaire non fermé : le reste du texte est ignoré");
                    break;
                }
                i = close + 3;
            }
            string t = sb.ToString();
            t = SelfClosingRef.Replace(t, "");
            t = FullRef.Replace(t, "");
            if (StrayRef.IsMatch(t))
            {
                errors?.Add("balise <ref> non fermée : le texte est coupé à cet endroit");
                t = t.Substring(0, StrayRef.Match(t).Index);
            }
            t = SelfClosingLiteral.Replace(t, "");
            t = Literal.Replace(t, "");
            if (StrayLiteral.IsMatch(t))
            {
                errors?.Add("balise <nowiki>, <pre> ou <noinclude> non fermée : le texte est coupé à cet endroit");
                t = t.Substring(0, StrayLiteral.Match(t).Index);
            }
            string previous;
            do
            {
                previous = t;
                t = Abbr.Replace(t, "$1");
            } while (!ReferenceEquals(previous, t) && previous != t);
            return t;
        }

        /// <summary>Modèles de premier niveau d'un texte déjà prétraité (ou d'une valeur de paramètre).</summary>
        public static List<WikiTemplate> Parse(string text, List<string> errors)
        {
            var result = new List<WikiTemplate>();
            if (string.IsNullOrEmpty(text)) return result;
            int i = 0;
            while (i < text.Length - 1)
            {
                if (text[i] == '{' && text[i + 1] == '{')
                {
                    int end = FindEnd(text, i);
                    if (end < 0)
                    {
                        errors?.Add("modèle non fermé (position " + i + ") : le reste du texte est ignoré");
                        break;
                    }
                    result.Add(Build(text.Substring(i + 2, end - i - 4)));
                    i = end;
                }
                else i++;
            }
            return result;
        }

        /// <summary>Prétraite puis analyse un document entier.</summary>
        public static List<WikiTemplate> ParseDocument(string wikitext, List<string> errors) =>
            Parse(Preprocess(wikitext, errors), errors);

        /// <summary>
        /// Tous les modèles de ce nom, en descendant dans les valeurs des autres modèles ; ne descend pas dans un
        /// modèle trouvé. Texte déjà prétraité.
        /// </summary>
        public static List<WikiTemplate> FindAll(string text, string name, List<string> errors)
        {
            var found = new List<WikiTemplate>();
            Collect(Parse(text, errors), name, errors, found, 0);
            return found;
        }

        private static void Collect(List<WikiTemplate> templates, string name, List<string> errors, List<WikiTemplate> found, int depth)
        {
            foreach (WikiTemplate t in templates)
            {
                if (t.NameIs(name)) { found.Add(t); continue; }
                if (depth >= MaxNesting)
                {
                    errors?.Add("imbrication trop profonde : recherche arrêtée");
                    return;
                }
                foreach (WikiParam p in t.Params)
                    if (p.Value.IndexOf("{{", StringComparison.Ordinal) >= 0)
                        Collect(Parse(p.Value, errors), name, errors, found, depth + 1);
            }
        }

        /// <summary>Position juste après le « }} » qui ferme le « {{ » de start, ou -1.</summary>
        private static int FindEnd(string s, int start)
        {
            int depth = 0;
            int i = start;
            while (i < s.Length - 1)
            {
                if (s[i] == '{' && s[i + 1] == '{') { depth++; i += 2; }
                else if (s[i] == '}' && s[i + 1] == '}')
                {
                    depth--;
                    i += 2;
                    if (depth == 0) return i;
                }
                else i++;
            }
            return -1;
        }

        private static WikiTemplate Build(string inner)
        {
            List<string> segments = SplitTop(inner);
            var template = new WikiTemplate { Name = segments[0].Trim() };
            for (int k = 1; k < segments.Count; k++)
            {
                string seg = segments[k];
                int eq = FirstTopEquals(seg);
                if (eq > 0)
                {
                    string key = seg.Substring(0, eq).Trim();
                    if (IsPlainKey(key))
                    {
                        template.Params.Add(new WikiParam { Key = key, Value = seg.Substring(eq + 1).Trim() });
                        continue;
                    }
                }
                template.Params.Add(new WikiParam { Key = null, Value = seg.Trim() });
            }
            return template;
        }

        private static bool IsPlainKey(string key) =>
            key.Length > 0 && key.IndexOfAny(new[] { '{', '}', '[', ']', '<', '>', '\n', '|' }) < 0;

        private static List<string> SplitTop(string s)
        {
            var parts = new List<string>();
            int brace = 0, link = 0, last = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                char n = i + 1 < s.Length ? s[i + 1] : '\0';
                if (c == '{' && n == '{') { brace++; i++; }
                else if (c == '}' && n == '}') { if (brace > 0) brace--; i++; }
                else if (c == '[' && n == '[') { link++; i++; }
                else if (c == ']' && n == ']') { if (link > 0) link--; i++; }
                else if (c == '|' && brace == 0 && link == 0)
                {
                    parts.Add(s.Substring(last, i - last));
                    last = i + 1;
                }
            }
            parts.Add(s.Substring(last));
            return parts;
        }

        private static int FirstTopEquals(string s)
        {
            int brace = 0, link = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                char n = i + 1 < s.Length ? s[i + 1] : '\0';
                if (c == '{' && n == '{') { brace++; i++; }
                else if (c == '}' && n == '}') { if (brace > 0) brace--; i++; }
                else if (c == '[' && n == '[') { link++; i++; }
                else if (c == ']' && n == ']') { if (link > 0) link--; i++; }
                else if (c == '=' && brace == 0 && link == 0) return i;
            }
            return -1;
        }
    }
}
