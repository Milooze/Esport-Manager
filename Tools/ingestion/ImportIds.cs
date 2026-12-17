using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EM.Data;
using EM.Sim.Core.Common;

namespace EM.Ingestion
{
    /// <summary>Identifiant d'une fiche importée (ADR-046) : transformation mécanique du titre canonique, sans table.</summary>
    public static class ImportSlug
    {
        public const string TeamPrefix = "team-";
        public const string EventPrefix = "event-";

        /// <summary>
        /// NFKD, marques retirées, minuscules, tout caractère hors [a-z0-9] devient un tiret, tirets fusionnés et rognés. Un slug
        /// qui commence par un préfixe réservé (custom-, gen-) reçoit celui du type. Null (problem renseigné) si le slug est vide
        /// ou n'est pas un identifiant valide.
        /// </summary>
        public static string Make(string title, string typePrefix, out string problem)
        {
            problem = null;
            string normalized = (title ?? string.Empty).Normalize(NormalizationForm.FormKD);
            var builder = new StringBuilder();
            bool pendingDash = false;
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                char lower = char.ToLowerInvariant(c);
                if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
                {
                    if (pendingDash && builder.Length > 0) builder.Append('-');
                    pendingDash = false;
                    builder.Append(lower);
                }
                else pendingDash = true;
            }

            string slug = builder.ToString();
            if (slug.Length == 0)
            {
                problem = "titre sans caractère latin ni chiffre : identifiant impossible";
                return null;
            }

            if (slug.StartsWith(EntityOrigins.CustomIdPrefix, StringComparison.Ordinal) || slug.StartsWith(EntityOrigins.GeneratedIdPrefix, StringComparison.Ordinal))
            {
                slug = typePrefix + slug;
            }

            if (!DataIds.IsValid(slug))
            {
                problem = "identifiant invalide pour le titre";
                return null;
            }

            return slug;
        }
    }

    /// <summary>
    /// Index titre canonique vers identifiant, reconstruit depuis externalIds.liquipedia des fiches réelles de Data/ (structures
    /// et tournois) : aucune table à part (ADR-046). Le titre est comparé sous sa forme normalisée (espaces, première lettre).
    /// </summary>
    public sealed class ImportIndex
    {
        private readonly Dictionary<string, string> _idByTitle = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> _organizations = new List<string>();
        private readonly List<string> _tournaments = new List<string>();

        public List<string> Issues { get; } = new List<string>();

        /// <summary>Titres des structures de l'index, triés (ordre ordinal).</summary>
        public IEnumerable<string> OrganizationTitles => _organizations.OrderBy(t => t, StringComparer.Ordinal);

        /// <summary>Titres des tournois de l'index, triés (ordre ordinal).</summary>
        public IEnumerable<string> TournamentTitles => _tournaments.OrderBy(t => t, StringComparer.Ordinal);

        public IEnumerable<string> AllTitles => OrganizationTitles.Concat(TournamentTitles).OrderBy(t => t, StringComparer.Ordinal);

        public int Count => _idByTitle.Count;

        public string IdOf(string title) => _idByTitle.TryGetValue(PageCache.NormalizeTitle(title), out string id) ? id : null;

        public static ImportIndex Build(GameDataCatalog catalog)
        {
            var index = new ImportIndex();
            foreach (var organization in catalog.Organizations) index.Add(organization?.Origin, organization?.Id, organization?.ExternalIds?.Liquipedia, index._organizations);
            foreach (var tournament in catalog.Tournaments) index.Add(tournament?.Origin, tournament?.Id, tournament?.ExternalIds?.Liquipedia, index._tournaments);
            return index;
        }

        private void Add(EntityOrigin? origin, string id, string title, List<string> kind)
        {
            if (origin != EntityOrigin.Real || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title)) return;
            string key = PageCache.NormalizeTitle(title);
            if (_idByTitle.TryGetValue(key, out string first))
            {
                Issues.Add("deux fiches de Data/ portent le même titre Liquipedia « " + key + " » (" + first + " et " + id + ")");
                return;
            }

            _idByTitle[key] = id;
            kind.Add(key);
        }
    }
}
