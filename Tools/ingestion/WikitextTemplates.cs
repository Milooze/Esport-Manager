using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace EM.Ingestion
{
    /// <summary>Repère les modèles de premier niveau d'un wikitexte (ex. Infobox player), sans l'interpréter.</summary>
    public static class WikitextTemplates
    {
        public static List<string> TopLevelNames(string wikitext)
        {
            var names = new List<string>();
            if (string.IsNullOrEmpty(wikitext)) return names;
            string text = Regex.Replace(wikitext, "<!--.*?-->", "", RegexOptions.Singleline);
            text = Regex.Replace(text, "<nowiki>.*?</nowiki>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            int depth = 0;
            for (int i = 0; i < text.Length - 1; i++)
            {
                if (text[i] == '{' && text[i + 1] == '{')
                {
                    if (depth == 0)
                    {
                        int start = i + 2;
                        int end = start;
                        while (end < text.Length && text[end] != '|' && text[end] != '}' && text[end] != '\n' && text[end] != '{') end++;
                        string name = text.Substring(start, end - start).Trim();
                        if (name.Length > 0) names.Add(name);
                    }
                    depth++;
                    i++;
                }
                else if (text[i] == '}' && text[i + 1] == '}')
                {
                    if (depth > 0) depth--;
                    i++;
                }
            }
            return names;
        }

        public static string Summarize(IReadOnlyList<string> names, int maxDistinct = 25)
        {
            if (names.Count == 0) return "(aucun)";
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            foreach (string n in names)
            {
                if (counts.TryGetValue(n, out int c)) counts[n] = c + 1;
                else { counts[n] = 1; order.Add(n); }
            }
            var sb = new StringBuilder();
            for (int i = 0; i < order.Count && i < maxDistinct; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(order[i]);
                if (counts[order[i]] > 1) sb.Append(" x").Append(counts[order[i]]);
            }
            if (order.Count > maxDistinct) sb.Append(", ... (").Append(order.Count - maxDistinct).Append(" de plus)");
            return sb.ToString();
        }
    }
}
